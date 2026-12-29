// Editor only. Use -batchmode -quit -executeMethod HidaPoseExport.Run.
// Read the serialized pose, never step an Animator, enter Play Mode or save a scene.
#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HidaPoseExport
{
    const string ScenePath = "Assets/Hida/Mizunose.unity";
    const string Horses = "Kaido - packhorse and groom";
    const string Header = "HIDAPO04";
    static readonly string[] Vehicles = {"ValleyPickup","YamabatoSedan","LakesideBus"};

    sealed class Entry
    {
        public byte role;
        public string actor;
        public Renderer draw;
        public Mesh mesh;
    }

    static void Require(bool condition,string message) {
        if(!condition) throw new InvalidDataException("People06: "+message);
    }

    static Transform Need(Transform parent,string name) {
        var t=parent.Find(name);
        Require(t!=null,"missing "+parent.name+"/"+name);
        return t;
    }

    static void Skin(List<Entry> entries,Transform actor,byte role) {
        var lod=actor.GetComponentInChildren<LODGroup>(true);
        SkinnedMeshRenderer selected=null;
        if(lod) {
            var levels=lod.GetLODs();
            Require(levels.Length>0 && levels[0].renderers.Length==1,"LOD0 "+actor.name);
            selected=levels[0].renderers[0] as SkinnedMeshRenderer;
        } else {
            var all=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Require(all.Length==1,"ambiguous rig "+actor.name);
            selected=all[0];
        }
        Require(selected && selected.sharedMesh,"missing skin "+actor.name);
        if(role==1 || role==2) Require(selected.name=="Near","wrong detail "+actor.name);
        entries.Add(new Entry { role=role,actor=actor.name,draw=selected,mesh=selected.sharedMesh });
    }

    static List<Entry> Gather(Scene scene) {
        Transform life=null;
        foreach(var root in scene.GetRootGameObjects()) {
            var t=root.transform.Find("Residents and traffic");
            if(!t) continue;
            Require(!life,"duplicate resident roots");
            life=t;
        }
        Require(life!=null,"missing Residents and traffic");
        var entries=new List<Entry>();
        string[] groups={"Hida Walkers","Hida Shopkeepers","Hida Morning Sellers"};
        int[] expected={9,8,6};
        for(byte i=0;i<3;i++) {
            var group=Need(life,groups[i]);
            Require(group.childCount==expected[i],"incorrect number of "+groups[i]);
            foreach(Transform t in group) Skin(entries,t,i);
        }
        var horse=Need(life,Horses);
        Need(horse,"Uma"); Need(horse,"Mago");
        Skin(entries,horse,3);
        foreach(string vehicle in Vehicles) {
            var car=Need(life,vehicle);
            foreach(string part in new[]{"Coachwork","Tire0","Tire1","Tire2","Tire3"}) {
                var t=Need(car,part);
                var filter=t.GetComponent<MeshFilter>();
                var draw=t.GetComponent<MeshRenderer>();
                Require(filter && draw && filter.sharedMesh,"missing "+vehicle+"/"+part);
                entries.Add(new Entry {role=4,actor=vehicle,draw=draw,mesh=filter.sharedMesh});
            }
        }
        Require(entries.Count==39,"incomplete pose");
        return entries;
    }

    sealed class Pixels {
        readonly Color32[] values;
        readonly int width,height;
        public Pixels(Texture2D map) {
            Require(map.isReadable && map.width<=256 && map.height<=128,
                    "expected readable palette "+map.name);
            values=map.GetPixels32(0);
            width=map.width; height=map.height;
        }
        public Color32 Sample(Vector2 uv) {
            int x=Mathf.Clamp(Mathf.FloorToInt(uv.x*width),0,width-1);
            int y=Mathf.Clamp(Mathf.FloorToInt(uv.y*height),0,height-1);
            return values[x+y*width];
        }
    }

    struct Paint {
        public Vector2 uv;
        public Color32 rgba;
        public byte metallic,rough;
    }

    sealed class Surface {
        readonly Pixels rgb,packed;
        readonly Color tint;
        readonly float metal,gloss;
        readonly Vector2 scale,offset;
        public Surface(Material m) {
            Require(m && m.shader && m.shader.name=="Standard","unsupported source material");
            tint=m.color;
            scale=m.mainTextureScale; offset=m.mainTextureOffset;
            var colorMap=m.mainTexture as Texture2D;
            var metalMap=m.GetTexture("_MetallicGlossMap") as Texture2D;
            if(colorMap) rgb=new Pixels(colorMap);
            if(metalMap && m.IsKeywordEnabled("_METALLICGLOSSMAP"))
                packed=new Pixels(metalMap);
            metal=m.GetFloat("_Metallic");
            gloss=m.GetFloat(packed==null?"_Glossiness":"_GlossMapScale");
        }
        static byte UNorm(float f) {
            return (byte)Mathf.RoundToInt(255f*Mathf.Clamp01(f));
        }
        public Paint At(Vector2 uv) {
            var p=Vector2.Scale(uv,scale)+offset;
            Color c=rgb==null?Color.white:(Color)rgb.Sample(p);
            float metallic=metal,smooth=gloss;
            if(packed!=null) {
                var map=packed.Sample(p);
                metallic=map.r/255f;
                smooth*=map.a/255f;
            }
            return new Paint {uv=uv,rgba=c*tint,metallic=UNorm(metallic),rough=UNorm(1-smooth)};
        }
    }

    static void Text(BinaryWriter w,string s) {
        byte[] b=Encoding.UTF8.GetBytes(s);
        Require(b.Length>0 && b.Length<=512,"invalid mesh label");
        w.Write((ushort)b.Length); w.Write(b);
    }

    static void Float(BinaryWriter w,float f) {
        Require(!float.IsNaN(f) && !float.IsInfinity(f),"non-finite coordinate");
        w.Write(f);
    }

    static short Normal(float v) {
        return (short)Mathf.RoundToInt(Mathf.Clamp(v,-1,1)*32767f);
    }

    // Restrict the matrix audit to the nine road walkers. Other residents,
    // the pack train and cars must retain the original binary conventions.
    static readonly string[] RoadWalkers = {
        "Market_01","Market_02","Market_03","Market_04","Market_05",
        "Pass_01","Pass_02","Pass_03","Pass_04"
    };

    static Matrix4x4 WalkerWorld(Entry item,Vector3[] baked,Matrix4x4 full) {
        var skin=item.draw as SkinnedMeshRenderer;
        Require(skin && skin.sharedMesh==item.mesh && skin.name=="Road",
                "unexpected walker renderer "+item.actor);
        var road=skin.transform;
        var rigid=Matrix4x4.TRS(road.position,road.rotation,Vector3.one);

        // Stripping a positive uniform scalar preserves normal directions and
        // winding. Do not infer a sign from lossyScale or normalize away shear.
        var x=full.MultiplyVector(Vector3.right);
        var y=full.MultiplyVector(Vector3.up);
        var z=full.MultiplyVector(Vector3.forward);
        float scale=(x.magnitude+y.magnitude+z.magnitude)/3f;
        float tol=scale*.00002f;
        bool removable=scale>1e-6f && full.determinant>1e-8f &&
            (x-scale*rigid.MultiplyVector(Vector3.right)).magnitude<=tol &&
            (y-scale*rigid.MultiplyVector(Vector3.up)).magnitude<=tol &&
            (z-scale*rigid.MultiplyVector(Vector3.forward)).magnitude<=tol;
        for(Transform t=road;t!=null;t=t.parent) {
            var s=t.localScale;
            if(!(s.x>0 && s.y>0 && s.z>0))removable=false;
        }

        // HidaWalkers binds every corner to exactly one bone at weight 1.
        // Do not silently truncate a future blended or morphed character.
        var source=item.mesh.vertices;
        var weights=item.mesh.boneWeights;
        var binds=item.mesh.bindposes;
        var bones=skin.bones;
        Require(source.Length==baked.Length && baked.Length>0 && weights.Length==source.Length &&
                binds.Length==bones.Length && item.mesh.blendShapeCount==0,
                "unsupported walker buffers "+item.actor);
        var toWorld=new Matrix4x4[bones.Length];
        for(int i=0;i<bones.Length;i++){
            Require(bones[i]!=null,"missing walker bone "+item.actor);
            toWorld[i]=bones[i].localToWorldMatrix*binds[i];
        }
        double sumA=0,sumB=0;
        float peakA=0,peakB=0;
        for(int i=0;i<source.Length;i++){
            var weight=weights[i];
            int bone=weight.boneIndex0;
            if(weight.weight0!=1f || weight.weight1!=0f || weight.weight2!=0f || weight.weight3!=0f ||
               bone<0 || bone>=toWorld.Length)
                throw new InvalidDataException("Expected single-weight walker "+item.actor+" vertex "+i);
            Vector3 target=toWorld[bone].MultiplyPoint3x4(source[i]);
            float a=(target-full.MultiplyPoint3x4(baked[i])).sqrMagnitude;
            float b=(target-rigid.MultiplyPoint3x4(baked[i])).sqrMagnitude;
            if(!(a>=0 && b>=0 && a<float.PositiveInfinity && b<float.PositiveInfinity))
                throw new InvalidDataException("Non-finite walker residual "+item.actor);
            sumA+=a;sumB+=b;
            peakA=Mathf.Max(peakA,a);peakB=Mathf.Max(peakB,b);
        }
        double rmsA=Math.Sqrt(sumA/baked.Length),rmsB=Math.Sqrt(sumB/baked.Length);
        peakA=Mathf.Sqrt(peakA);peakB=Mathf.Sqrt(peakB);
        const double rmsLimit=.00020,peakLimit=.00075;
        bool fitsA=rmsA<=rmsLimit && peakA<=peakLimit;
        bool fitsB=removable && rmsB<=rmsLimit && peakB<=peakLimit;
        // Keep the previous transform for a sub-micrometre tie.
        bool useB=fitsB && (!fitsA || (rmsB+.000001<rmsA && peakB<=peakA));
        string choice=useB?"rigid":fitsA?"full":"unresolved";
        Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "People06_MATRIX {0} choice={1} n={2} scale={3:F7} det={4:F7} uniformPositive={5} "+
            "fullRms_m={6:F8} fullMax_m={7:F8} rigidRms_m={8:F8} rigidMax_m={9:F8}",
            item.actor,choice,baked.Length,scale,full.determinant,removable,rmsA,peakA,rmsB,peakB));
        // The surrounding export already writes a temporary file first.
        // Reject an unsupported rig before replacing the prior snapshot.
        Require(fitsA || fitsB,"no verified walker matrix for "+item.actor);
        return useB?rigid:full;
    }

    static int WriteMesh(BinaryWriter w,Entry item,Mesh posed,Dictionary<Material,Surface> maps) {
        Mesh src=item.mesh;
        var pos=posed.vertices;
        var normal=posed.normals;
        var tex=src.uv;
        var materials=item.draw.sharedMaterials;
        Require(src.isReadable && pos.Length>0 && pos.Length<=65535 &&
                src.vertexCount==pos.Length && normal.Length==pos.Length && tex.Length==pos.Length,
                "inconsistent vertex buffers on "+item.actor);
        Require(src.subMeshCount==materials.Length,"material count on "+item.actor);
        var table=new List<Paint>();
        var ids=new List<ushort>();
        var indices=new List<ushort>();
        for(int s=0;s<src.subMeshCount;s++) {
            Material mat=materials[s];
            if(!maps.TryGetValue(mat,out var surface)) {
                surface=new Surface(mat);
                maps.Add(mat,surface);
            }
            Require(src.GetTopology(s)==MeshTopology.Triangles,"non-triangular "+src.name);
            var triangles=src.GetTriangles(s);
            var lookup=new Dictionary<Vector2,ushort>();
            for(int j=0;j<triangles.Length;j+=3) {
                int a=triangles[j], b=triangles[j+1], c=triangles[j+2];
                var uv=tex[a];
                Require(uv==tex[b] && uv==tex[c],"non-constant palette triangle "+src.name);
                if(!lookup.TryGetValue(uv,out ushort index)) {
                    Require(table.Count<65535,"too many swatches");
                    index=(ushort)table.Count;
                    lookup.Add(uv,index);
                    table.Add(surface.At(uv));
                }
                ids.Add(index);
                indices.Add((ushort)a); indices.Add((ushort)b); indices.Add((ushort)c);
            }
        }
        Require(ids.Count>0,"empty renderer "+item.actor);
        // All scalars little endian. Local positions and 3x4 world transform
        // remain in native Y-up. Each triangle has exactly one UV/swatch.
        w.Write(item.role);
        Text(w,item.actor); Text(w,item.draw.name); Text(w,src.name);
        var matrix=item.draw.transform.localToWorldMatrix;
        if(item.role==0 && Array.IndexOf(RoadWalkers,item.actor)>=0)
            matrix=WalkerWorld(item,pos,matrix);
        Require(Mathf.Abs(matrix.determinant)>1e-8f,"singular transform "+item.actor);
        for(int row=0;row<3;row++)
            for(int col=0;col<4;col++) Float(w,matrix[row,col]);
        w.Write((ushort)pos.Length);
        w.Write(ids.Count);
        w.Write((ushort)table.Count);
        foreach(var swatch in table) {
            Float(w,swatch.uv.x);Float(w,swatch.uv.y);
            var c=swatch.rgba;
            w.Write(c.r);w.Write(c.g);w.Write(c.b);w.Write(c.a);
            w.Write(swatch.metallic);w.Write(swatch.rough);
        }
        foreach(var p in pos) {Float(w,p.x);Float(w,p.y);Float(w,p.z);}
        foreach(var p in normal) {
            var n=p.normalized;
            w.Write(Normal(n.x));w.Write(Normal(n.y));w.Write(Normal(n.z));
        }
        // Delta-coded indices wrap modulo 65536. Long runs of adjacent
        // triangles now have identical byte sequences in the GZip stream.
        int previous=0;
        foreach(ushort index in indices) {
            w.Write(unchecked((ushort)(index-previous))); previous=index;
        }
        foreach(ushort id in ids) w.Write(id);
        return ids.Count;
    }

    static void Export(Scene scene) {
        var items=Gather(scene);
        var maps=new Dictionary<Material,Surface>();
        int vertices=0,triangles=0;
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Source"));
        var target=Path.Combine(dir,"People06.bin.gz");
        Require(Directory.Exists(dir),"Source directory missing");
        string temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var zip=new GZipStream(f,System.IO.Compression.CompressionLevel.Optimal))
            using(var w=new BinaryWriter(zip)) {
                w.Write(Encoding.ASCII.GetBytes(Header));
                w.Write((ushort)items.Count);
                foreach(var entry in items) {
                    Mesh baked=null;
                    try {
                        if(entry.draw is SkinnedMeshRenderer skin) {
                            baked=new Mesh();
                            // The nine road walkers verify scale against their saved bones in WriteMesh.
                            skin.BakeMesh(baked,false);
                        }
                        triangles+=WriteMesh(w,entry,baked?baked:entry.mesh,maps);
                        vertices+=entry.mesh.vertexCount;
                    } finally {
                        if(baked) UnityEngine.Object.DestroyImmediate(baked);
                    }
                }
            }
            long bytes=new FileInfo(temp).Length;
            Require(bytes>100,"empty GZip stream");
            if(File.Exists(target)) File.Replace(temp,target,null);
            else File.Move(temp,target);
            Debug.Log($"People06: {items.Count} renderers, {vertices} verts, {triangles} tris, {bytes} bytes. {target}");
        } finally {
            if(File.Exists(temp)) File.Delete(temp);
        }
    }

    public static void Run() {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("People06 needs Edit Mode.");
        Scene scene=SceneManager.GetSceneByPath(ScenePath);
        bool own=!scene.IsValid() || !scene.isLoaded;
        if(own) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        try {
            Require(scene.IsValid() && scene.isLoaded,"scene unavailable");
            Require(own || !scene.isDirty,"loaded scene has unsaved changes. Use a clean batch session.");
            Export(scene);
        } finally {
            if(own && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene,true);
        }
    }
}
#endif
