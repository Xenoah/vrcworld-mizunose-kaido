using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using VRC.SDK3.Components;
using VRC.Core;
using UdonSharp;
using UdonSharpEditor;
using Object=UnityEngine.Object;
public static class Mizunose {
 [Serializable] public class Hit{public string group;public float[] pos,size;public float yaw;}
 [Serializable] public class Point{public float[] p;}
 [Serializable] public class Route{public string name;public Point[] points;public Vector3[] Path()=>points.Select(a=>V(a.p)).ToArray();}
 [Serializable] public class Shot{public string name;public float[] eye,target;public float fov;public bool night;}
 [Serializable] public class Lamp{public float[] p;public float radius,intensity;}
 [Serializable] public class Sound{public float[] p;public float radius,vol;public string name;}
 [Serializable] public class Plan{
  public Hit[] hits;public Shot[] shots;public Route[] route;public Lamp[] lamps;public Sound[] sound;
  public Vector3[] Path(string key)=>route.First(r=>r.name==key).Path();
 }
 public const string scenePath="Assets/Hida/Mizunose.unity",gen="Assets/Hida/Generated/";
 public static string Root=>Directory.GetParent(Application.dataPath).Parent.FullName;
 public static Plan Read()=>JsonUtility.FromJson<Plan>(File.ReadAllText(Path.Combine(Root,"Source/layout.json")));
 public static Vector3 V(float[] p)=>new Vector3(p[0],p[1],p[2]);
 static GameObject Node(string name,Transform parent=null,Vector3 pos=default){
  var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=pos;return g;
 }
 static string Str(BinaryReader r){int n=r.ReadInt32();if(n<0||n>255)throw new InvalidDataException("Corrupt mesh label");return Encoding.UTF8.GetString(r.ReadBytes(n));}
 static Material asphalt;
 static Dictionary<string,Material> water=new Dictionary<string,Material>();
 static Material Mat(string k){
  if(k=="flow"||k=="brook"||k=="lake"){
   if(!water.TryGetValue(k,out Material m))water[k]=m=HidaSkyRig.Water(k);return m;
  }
  if(k!="asphalt")return HidaPalette.Get(k);
  if(asphalt)return asphalt;
  string path=gen+"Kaido.mat";var sh=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Hida/Asphalt.shader");
  if(sh==null)throw new InvalidOperationException("Missing Kagami asphalt adaptation");
  asphalt=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!asphalt){asphalt=new Material(sh);AssetDatabase.CreateAsset(asphalt,path);}
  asphalt.shader=sh;asphalt.SetTexture("_MainTex",HidaMapFiles.Load("asphalt"));
  asphalt.SetTexture("_BumpMap",HidaMapFiles.Load("asphalt_n"));
  if(asphalt.HasProperty("_ARH"))asphalt.SetTexture("_ARH",HidaMapFiles.Load("asphalt_arh"));
  asphalt.SetFloat("_MicroRelief",1);EditorUtility.SetDirty(asphalt);return asphalt;
 }
 // Only decorative districts opt into extra distance LODs. Keep the
 // authored building LODs, roads, physical colliders and walkable meshes.
 const float DetailFov=70f;
 const float CedarMinHeight=11.75f,OakMinHeight=8.15f;
 static float DecorationRange(string label){
  if(label.StartsWith("Hamlet_"))return 128f;
  if(label.StartsWith("Street_Fronts_"))return 105f;
  if(label.StartsWith("Edo_Gardens_"))return 108f;
  if(label.StartsWith("Verge_"))return 165f;
  if(label.StartsWith("TerracedBeds"))return 65f;
  if(label.StartsWith("Woods_"))return 224f;
  return 0;
 }
 // Record an optional distant mesh while reading the authored faces. Keep
 // the original close mesh intact. No triangles are fed back to physics.
 sealed class DistantMesh {
  readonly bool forest;
  readonly List<Vector3> positions=new List<Vector3>();
  readonly List<Vector2> uvs=new List<Vector2>();
  readonly List<Color32> colors=new List<Color32>();
  readonly Dictionary<Material,List<int>> indices=new Dictionary<Material,List<int>>();
  public DistantMesh(bool woods){forest=woods;}
  public void Face(string key,Material mat,Color32 tint,Vector3[] p,Vector2[] tex,int n){
   if(forest){
    // Preserve both orientations of each tall tree, including the ridgeline.
    // Only small understorey cards and cylindrical trunk detail are omitted.
    if(key=="bark")return;
    if(key=="cedarTree"&&p[1].y-p[0].y<CedarMinHeight)return;
    if(key=="oakTree"&&p[1].y-p[0].y<OakMinHeight)return;
   }else{
    // At distance, the soil, stone edges and planted rows carry the field
    // silhouette. Colour the rows themselves instead of drawing each head.
    if(key=="green"||key=="leaves")return;
    if(key=="field")tint=new Color32(114,164,74,255);
   }
   if(!indices.TryGetValue(mat,out var group))indices[mat]=group=new List<int>();
   int first=positions.Count;
   for(int j=0;j<n;j++){positions.Add(p[j]);uvs.Add(tex[j]);colors.Add(tint);}
   group.Add(first);group.Add(first+1);group.Add(first+2);
   if(n==4){group.Add(first);group.Add(first+2);group.Add(first+3);}
  }
  public MeshRenderer Emit(Transform parent,string name,ref int count,ref int tris){
   if(positions.Count==0)return null;
   string path=gen+name+".asset";
   var proxy=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   bool fresh=!proxy;
   if(fresh)proxy=new Mesh();else proxy.Clear();
   proxy.name=name;
   proxy.indexFormat=positions.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
   proxy.SetVertices(positions);proxy.SetUVs(0,uvs);proxy.SetColors(colors);
   proxy.subMeshCount=indices.Count;
   var mats=new List<Material>();
   foreach(var kv in indices){
    proxy.SetTriangles(kv.Value,mats.Count,false);
    mats.Add(kv.Key);tris+=kv.Value.Count/3;
   }
   proxy.RecalculateBounds();proxy.RecalculateNormals();proxy.RecalculateTangents();
   if(fresh)AssetDatabase.CreateAsset(proxy,path);else EditorUtility.SetDirty(proxy);
   var item=Node(name,parent);item.AddComponent<MeshFilter>().sharedMesh=proxy;
   var renderer=item.AddComponent<MeshRenderer>();
   renderer.sharedMaterials=mats.ToArray();renderer.shadowCastingMode=ShadowCastingMode.Off;
   renderer.lightProbeUsage=LightProbeUsage.Off;
   GameObjectUtility.SetStaticEditorFlags(item,StaticEditorFlags.OccludeeStatic|StaticEditorFlags.BatchingStatic);
   count++;return renderer;
  }
 }
 static void SetDetailLevels(MeshRenderer full,MeshRenderer far,float distance){
  // Mesh vertices are in world metres and all district transforms have scale
  // one. The half diagonal keeps even the nearest point of a long strip in
  // the full-detail band at the reference FOV and LOD bias of one.
  var bounds=full.GetComponent<MeshFilter>().sharedMesh.bounds;
  float size=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
  float ratio=size/(2f*Mathf.Tan(.5f*DetailFov*Mathf.Deg2Rad)*(distance+bounds.extents.magnitude));
  var group=full.gameObject.AddComponent<LODGroup>();
  var n=full.gameObject.name;
  float threshold=Mathf.Clamp(ratio,.0001f,.95f);
  if(n.StartsWith("Street_Fronts_")||n.StartsWith("Verge_")||n.StartsWith("Edo_Gardens_")||n.StartsWith("Hamlet_"))
   threshold=Mathf.Min(.89f,threshold*1.72f);
  else if(far && n.StartsWith("Woods_"))threshold=Mathf.Min(.87f,threshold*1.45f);
  var close=new LOD(threshold,new Renderer[]{full});
  if(far)group.SetLODs(new[]{close,new LOD(0f,new Renderer[]{far})});
  else group.SetLODs(new[]{close});
  group.localReferencePoint=bounds.center;group.size=size;
 }
 // Building UVs are adjusted only while assembling the Unity mesh. Positions,
 // topology, collider anchors and the source binary remain unchanged.
 // Returns true only if this face must also move to the shared wood batch.
 static bool TimberFace(Vector3[] p,Vector2[] t,bool room,int tier,string key,ref Color32 tint){
  Vector3 a=p[1]-p[0],b=p[3]-p[0];
  float u=a.magnitude,v=b.magnitude;
  if(Mathf.Min(u,v)<.001f||Mathf.Max(u,v)<.24f||
     Mathf.Abs(Vector3.Dot(a,b))>.003f*u*v||
     (p[2]-p[1]-b).sqrMagnitude>1e-6f)return false;
  // Only upper faces of the 208 mm strips and their single L1 proxy.
  // Geo.face stores local x,z divided by two (2 m per tile).
  bool plank=false;
  if(room&&Mathf.Abs(a.y)<.0005f&&Mathf.Abs(b.y)<.0005f&&Vector3.Cross(a,b).y>0){
   float width=2*Mathf.Abs(t[2].x-t[0].x),length=2*Mathf.Abs(t[2].y-t[0].y);
   plank=(tier==0&&Mathf.Abs(width-.208f)<.0005f&&length>2.33f&&length<4.75f)
      ||(tier==1&&Mathf.Abs(width-8.389f)<.0005f&&Mathf.Abs(length-11.32f)<.0005f);
  }
  if(!plank&&(key=="board"||Mathf.Max(u,v)<1.3f*Mathf.Min(u,v)))return false;
  // Hash the centre in centimetres, independent of batch order and camera.
  Vector3 mid=(p[0]+p[2])*.5f;
  uint h;
  unchecked{
   h=(uint)Mathf.RoundToInt(mid.x*100)*73856093u^(uint)Mathf.RoundToInt(mid.z*100)*19349663u
    ^(uint)Mathf.RoundToInt(mid.y*100)*83492791u;
   h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;h^=h>>16;
  }
  if(plank){
   // Keep the earlier average linear lightness while avoiding black wall
   // boards in the floor. Alpha 244..250 marks traffic polish, not opacity.
   float x=Mathf.Abs(t[0].x+t[2].x);
   float traffic=tier==1 ? .27f : Mathf.SmoothStep(1,0,Mathf.InverseLerp(.3f,1.85f,x));
   int l=Mathf.RoundToInt(219+21*traffic)+(int)((h>>16)%11u)-5;
   tint=new Color32((byte)(l+3),(byte)l,(byte)(l-3),(byte)Mathf.RoundToInt(250-6*traffic));
  }
  // Wood fibres run along U. Keep the cross-grain scale at 2 m and
  // stagger knots between neighbours. RecalculateTangents follows in Meshes.
  float along=.48f+.04f*(h>>24)/255f;
  Vector2 start=new Vector2((h&255u)/256f,((h>>8)&255u)/256f);
  Vector2 du=u>=v?new Vector2(u*along,0):new Vector2(0,u*.5f);
  Vector2 dv=u>=v?new Vector2(0,v*.5f):new Vector2(v*along,0);
  t[0]=start;t[1]=start+du;t[2]=start+du+dv;t[3]=start+dv;
  return plank;
 }
 static void Meshes(Transform root,Plan plan){
  // The binary source reuses amber for luminaires, crates and bottles.
  // Test against the authored fixture anchors, before the light-rig offset.
  // This is editor-only and keeps all three on the same solid draw material.
  var fixtureAnchors=plan.lamps.Select(a=>V(a.p)).ToArray();
  var tiers=new Dictionary<string,List<Renderer>>();var containers=new Dictionary<string,Transform>();
  int count=0,tris=0,decorationGroups=0;
  using(var r=new BinaryReader(File.OpenRead(Path.Combine(Root,"Source/district.bin")))){
   while(r.BaseStream.Position<r.BaseStream.Length){
    string label=Str(r);int tier=r.ReadInt32(),flags=r.ReadInt32(),parts=r.ReadInt32();
    string region=label.Split('_')[0];if(!containers.ContainsKey(region))containers.Add(region,Node(region,root).transform);
    Transform parent=containers[region];bool hasLods=(flags&2)>0;
    if(hasLods){
     if(!tiers.ContainsKey(label)){tiers[label]=new List<Renderer>();containers["node"+label]=Node(label,parent).transform;}
     parent=containers["node"+label];
    }
    string name=label+"_L"+tier;var g=Node(name,parent);
    var pos=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color32>();
    var groups=new Dictionary<Material,List<int>>();
    float range=flags==0?DecorationRange(label):0f;
    bool woods=label.StartsWith("Woods_");
    var farGeometry=range>0&&(woods||label=="TerracedBeds")?new DistantMesh(woods):null;
    var p=new Vector3[4];var t=new Vector2[4];
    for(int part=0;part<parts;part++){
     string key=Str(r);int faces=r.ReadInt32();
     Material mat=Mat(key);Color32 color=key=="asphalt"||water.ContainsKey(key)?new Color32(255,255,255,255):HidaPalette.VertexTint(key);
     if(!groups.TryGetValue(mat,out var indices))groups[mat]=indices=new List<int>();
     bool joinery=(region=="Interior"||region=="Town"||region=="Edo")&&
       (key=="wood"||key=="dark"||key=="cedar"||(key=="board"&&region=="Interior"));
     for(int i=0;i<faces;i++){
      for(int j=0;j<4;j++){
       p[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());t[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
      }
      int n=p[2]==p[3]?3:4,first=pos.Count;
      Color32 faceColor=color;
      var faceIndices=indices;
      if(joinery&&n==4&&TimberFace(p,t,region=="Interior",tier,key,ref faceColor)){
       Material floorMat=HidaFloorContact.Surface(Mat("wood"));
       if(!groups.TryGetValue(floorMat,out faceIndices))groups[floorMat]=faceIndices=new List<int>();
      }
      if(key=="amber"){
       bool luminous=false;
       if(region=="Interior"){
        foreach(var anchor in fixtureAnchors){
         if((anchor-p[0]).sqrMagnitude<.09f){luminous=true;break;}
        }
       }
       if(!luminous)faceColor=new Color32(181,112,49,255);
      }
      if(farGeometry!=null)farGeometry.Face(key,mat,faceColor,p,t,n);
      for(int j=0;j<n;j++){pos.Add(p[j]);uv.Add(t[j]);colors.Add(faceColor);}
      faceIndices.Add(first);faceIndices.Add(first+1);faceIndices.Add(first+2);
      if(n==4){faceIndices.Add(first);faceIndices.Add(first+2);faceIndices.Add(first+3);}
      tris+=n-2;
     }
    }
    string path=gen+name+".asset";
    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool fresh=!mesh;
    if(fresh)mesh=new Mesh();else mesh.Clear();
    mesh.name=name;mesh.indexFormat=pos.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
    mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.subMeshCount=groups.Count;
    int index=0;var materials=new List<Material>();
    foreach(var e in groups){mesh.SetTriangles(e.Value,index++,false);materials.Add(e.Key);}
    mesh.RecalculateBounds();mesh.RecalculateNormals();
    if(region=="Stall" && tier==0){
     // ProduceV5 emits two 21-bit payloads in a tiny, otherwise unused UV
     // rectangle on the untextured Solid batch. Leave all hard props alone.
     var normals=mesh.normals;
     bool touched=false;
     for(int j=0;j<uv.Count;j++){
      float a=128f*uv[j].x,b=256f*uv[j].y;
      if(a<1f||a>=1.25f||b<1f||b>=1.25f)continue;
      int n0=(int)((a-1f)*8388608f),rgb=(int)((b-1f)*8388608f);
      Vector3 f=normals[j],v=pos[j];
      if(n0!=0)normals[j]=new Vector3((n0>>14)-64,((n0>>7)&127)-64,(n0&127)-64).normalized;
      colors[j]=new Color32((byte)((rgb>>14)*2),(byte)(((rgb>>7)&127)*2),(byte)((rgb&127)*2),255);
      uv[j]=(Mathf.Abs(f.y)>.56f ? new Vector2(v.x,v.z) : Mathf.Abs(f.z)>Mathf.Abs(f.x)
              ? new Vector2(v.x,v.y) : new Vector2(v.z,v.y))*.5f;
      touched=true;
     }
     if(touched){mesh.normals=normals;mesh.SetColors(colors);mesh.SetUVs(0,uv);}
    }
    mesh.RecalculateTangents();
    HidaOcclusion.Bake(name,mesh,plan);
    if(region=="Interior")HidaFloorContact.Assign(label,tier,mesh,plan);
    if(fresh)AssetDatabase.CreateAsset(mesh,path);else EditorUtility.SetDirty(mesh);
    g.AddComponent<MeshFilter>().sharedMesh=mesh;
    var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials.ToArray();
    renderer.receiveShadows=true;renderer.lightProbeUsage=LightProbeUsage.Off;
    if(region=="Watercourse"||region=="Distant"||region=="Race")renderer.shadowCastingMode=ShadowCastingMode.Off;
    if(label=="Distant_Hida_slopes"||label=="Distant_Hida_ridges")
     renderer.sharedMaterial=HidaSkyRig.Horizon();
    if(hasLods)tiers[label].Add(renderer);
    if(range>0){
     var reduced=farGeometry==null?null:farGeometry.Emit(g.transform,label+"_Far",ref count,ref tris);
     if(farGeometry==null||reduced!=null){SetDetailLevels(renderer,reduced,range);decorationGroups++;}
    }
    if((flags&1)>0){var col=g.AddComponent<MeshCollider>();col.sharedMesh=mesh;}
    GameObjectUtility.SetStaticEditorFlags(g,StaticEditorFlags.OccludeeStatic|StaticEditorFlags.BatchingStatic);
    count++;
   }
  }
  foreach(var e in tiers){
   var group=containers["node"+e.Key].gameObject.AddComponent<LODGroup>();bool close=e.Key.StartsWith("Interior"),stall=e.Key.StartsWith("Stall");
   var sizes=close?new[]{.752f,.33f}:stall?new[]{.252f,.078f,.012f}:e.Value.Count==3?new[]{.321f,.114f,.014f}:new[]{.215f,.069f,.011f};
   group.SetLODs(e.Value.Select((v,i)=>new LOD(sizes[i],new Renderer[]{v})).ToArray());group.RecalculateBounds();
  }
  Debug.Log($"MIZUNOSE {count} mesh batches / {tris} triangles across all detail levels / {tiers.Count+decorationGroups} LOD groups");
 }
 static void Collision(Transform parent,Plan plan){
  foreach(Hit h in plan.hits){
   var g=Node(h.group,parent,V(h.pos));g.transform.rotation=Quaternion.Euler(0,h.yaw,0);var box=g.AddComponent<BoxCollider>();box.size=V(h.size);
  }
  for(int i=0;i<4;i++){
   var o=Node("Valley limit",parent,Quaternion.Euler(0,90*i,0)*new Vector3(0,151,500.17f));
   o.transform.rotation=Quaternion.Euler(0,i*90,0);o.AddComponent<BoxCollider>().size=new Vector3(1001,404,.34f);
  }
 }
 static void LightRig(GameObject obj,Vector3 dir,Color color,float intensity){
  var g=Node("Key light",obj.transform);var l=g.AddComponent<Light>();l.type=LightType.Directional;
  l.transform.rotation=Quaternion.LookRotation(-dir.normalized);l.color=color;l.intensity=intensity;
  l.shadows=LightShadows.Soft;l.shadowStrength=.88f;l.shadowBias=.025f;l.shadowNormalBias=.26f;
 }
 static void Atmosphere(Transform root,Plan plan){
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;
  RenderSettings.fogDensity=.00091f;RenderSettings.fogColor=new Color(.632f,.716f,.776f);
  RenderSettings.ambientSkyColor=new Color(.73f,.8f,.92f);RenderSettings.ambientEquatorColor=new Color(.56f,.57f,.59f);
  RenderSettings.ambientGroundColor=new Color(.37f,.33f,.28f);
  LightRig(HidaSkyRig.Day,new Vector3(.47f,.62f,-.72f),new Color(1,.88f,.735f),1.48f);
  LightRig(HidaSkyRig.Night,new Vector3(-.02526f,.48022f,-.87679f),new Color(.483f,.652f,1f),.328f);
  foreach(var lamp in plan.lamps){
   var l=Node("Wash",root,V(lamp.p)-Vector3.up*.29f).AddComponent<Light>();l.type=LightType.Point;l.range=lamp.radius;
   l.color=new Color(1,.69f,.39f);l.intensity=lamp.intensity*1.53f;l.renderMode=LightRenderMode.Auto;l.shadows=LightShadows.None;
  }
  Places(root,plan);
 }
 static AudioSource AmbientSource(Transform parent,string clip,Vector3 where,float amount,float radius,float near,float width){
  var g=Node("Sound | "+clip,parent,where);
  var a=g.AddComponent<AudioSource>();
  a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Hida/Sounds/"+clip+".wav");
  if(!a.clip)throw new FileNotFoundException(clip);
  a.minDistance=near;a.maxDistance=radius;
  a.loop=true;a.volume=amount;a.playOnAwake=true;
  a.spatialBlend=1;a.spatialize=true;a.dopplerLevel=0;
  a.rolloffMode=AudioRolloffMode.Linear;
  a.pitch=1+Mathf.Sin(where.z*1.41f+where.x*.34f)*.041f;
  a.priority=(clip=="room"||clip=="rill")?118:clip=="birds"?171:151;
  var sdk=g.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
  sdk.EnableSpatialization=true;sdk.UseAudioSourceVolumeCurve=true;
  sdk.Near=near;sdk.Far=radius;sdk.Gain=0f;sdk.VolumetricRadius=width;
  EditorUtility.SetDirty(a);EditorUtility.SetDirty(sdk);
  return a;
 }
 static AudioSource LocalLoop(Transform anchor,string clip,Vector3 offset,float volume,float far,float width,int priority){
  var a=AmbientSource(anchor,clip,anchor.TransformPoint(offset),volume,far,1.55f,width);
  // The animated bones and wheel suspension already determine positions.
  // Do not introduce the place-dependent detune used on distant ambience.
  a.pitch=1f;a.priority=priority;
  EditorUtility.SetDirty(a);
  return a;
 }
 static void Places(Transform root,Plan plan){
  Transform day=HidaSkyRig.Day.transform,night=HidaSkyRig.Night.transform;
  foreach(var evt in plan.sound){
   Vector3 loc=V(evt.p);bool big=evt.name=="river"||evt.name=="wind";
   AmbientSource(evt.name=="birds"?day:root,evt.name,loc,evt.vol,evt.radius,1.7f,big?3.1f:.86f);
  }
  var p=plan.Path("pier").Last();
  AmbientSource(root,"shore",p+new Vector3(-3.8f,-.38f,1.7f),.42f,29f,2.55f,1.3f);
  AmbientSource(root,"shore",p+new Vector3(13.1f,-.38f,18.6f),.31f,32f,3.2f,2.3f);
  AmbientSource(night,"evening",p+new Vector3(11,.72f,33f),.105f,57f,1.4f,2.1f);
  AmbientSource(night,"paddy",p+new Vector3(-16,.3f,28),.145f,46f,1.34f,1.18f);
  foreach(var pair in new[]{("highway",24),("edo",20)}){
   var a=plan.Path(pair.Item1);
   for(int i=4;i<a.Length;i+=pair.Item2){
    var e=a[i]+new Vector3((i/pair.Item2)%2==0?-17:19,1.6f,0);
    AmbientSource(night,"evening",e,.104f,52f,2,1.36f);
   }
  }
  AmbientSource(night,"paddy",new Vector3(101,13.4f,-10),.142f,54,1.75f,2.5f);
  AmbientSource(night,"paddy",new Vector3(99,11.8f,-71),.151f,54,1.75f,2.5f);
  var summit=plan.Path("ridge").Last();
  AmbientSource(root,"wind",summit+new Vector3(-9,4,-8),.30f,58,3,3.8f);
 }
 static void Switch(Transform root,Vector3 pos){
  var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="朝と星夜を切り替える";g.transform.SetParent(root,false);
  g.transform.position=pos;g.transform.localScale=new Vector3(1.03f,.31f,.07f);g.GetComponent<MeshRenderer>().sharedMaterial=HidaPalette.Get("switch");
  var post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);post.transform.SetParent(root,false);post.transform.position=pos+new Vector3(0,-.76f,.055f);
  post.transform.localScale=new Vector3(.086f,.805f,.086f);post.GetComponent<MeshRenderer>().sharedMaterial=HidaPalette.Get("wood");
  Object.DestroyImmediate(post.GetComponent<Collider>());
  var sw=g.AddUdonSharpComponent<HidaLight>();sw.morning=HidaSkyRig.Day;sw.festival=HidaSkyRig.Night;
  sw.skyAM=HidaSkyRig.SkyDay;sw.skyPM=HidaSkyRig.SkyNight;sw.waters=water.Values.ToArray();UdonSharpEditorUtility.CopyProxyToUdon(sw);
  var u=UdonSharpEditorUtility.GetBackingUdonBehaviour(sw);u.interactText="朝・星夜を切り替える";u.proximity=3.5f;EditorUtility.SetDirty(u);
 }
 static void Life(Transform parent,Plan plan){
  HidaWalkers.Place(parent,plan.Path("modern"),plan.Path("edo"));HidaHorse.Place(parent,plan.Path("edo"));
  // Keep only this pack train's world transform up to date when off camera,
  // so a stalled, invisible Uma transform cannot leave a sound behind.
  Transform horse=parent.Find("Kaido - packhorse and groom/Uma");
  if(!horse)throw new InvalidOperationException("Missing packhorse transform");
  var gait=horse.parent.GetComponent<Animator>();
  if(!gait||!gait.runtimeAnimatorController)throw new InvalidOperationException("Missing packhorse stride");
  gait.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  EditorUtility.SetDirty(gait);
  LocalLoop(horse,"kaido_hooves",new Vector3(0,.34f,-.02f),.216f,10.8f,.48f,142);
  HidaWalkers.PlaceShops(parent,plan);HidaWalkers.PlaceVendors(parent,plan);
  var traffic=Node("Local service",parent).AddUdonSharpComponent<HidaDrive>();
  traffic.road=plan.Path("highway");traffic.vehicles=new Transform[3];traffic.tires=new Transform[12];
  traffic.engineLoops=new AudioSource[3];traffic.tyreLoops=new AudioSource[3];
  traffic.people=parent.GetComponentsInChildren<Animator>().Where(x=>x.name.StartsWith("Market_")).Select(x=>x.transform.Find("Road")).Where(x=>x).ToArray();
  for(int j=0;j<3;j++){
   var vehicle=HidaMotors.Create(parent,j);traffic.vehicles[j]=vehicle;
   for(int k=0;k<4;k++)traffic.tires[j*4+k]=vehicle.Find("Tire"+k);
   int a=new[]{13,137,203}[j];Vector3 f=(traffic.road[a+1]-traffic.road[a-1]).normalized*(j==2?-1:1);
   vehicle.SetPositionAndRotation(traffic.road[a]+Vector3.Cross(f,Vector3.up)*1.65f,Quaternion.LookRotation(f));
   string motor=j==0?"kei_engine":j==1?"saloon_engine":"bus_engine";
   Vector3 engine=j==0?new Vector3(0,.48f,.62f):j==1?new Vector3(0,.53f,1.31f):new Vector3(0,.61f,-2.07f);
   float reach=j==0?12.6f:j==1?11.6f:15.2f;
   traffic.engineLoops[j]=LocalLoop(vehicle,motor,engine,0f,reach,.66f,153);
   traffic.tyreLoops[j]=LocalLoop(vehicle,"road_tyre",new Vector3(0,.17f,0),0f,reach-1.6f,j==2?1.04f:.79f,168);
  }
  UdonSharpEditorUtility.CopyProxyToUdon(traffic);
  traffic.SeatPreview();
 }
 [MenuItem("Mizunose/2. Generate playable scene")]
 public static void Generate(){
  if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  if(!AssetDatabase.IsValidFolder("Assets/Hida/Generated"))AssetDatabase.CreateFolder("Assets/Hida","Generated");
  var plan=Read();var path=plan.Path("modern");var ridge=plan.Path("ridge");
  var root=Node("水ノ瀬  |  MIZUNOSE  1000 m").transform;water.Clear();asphalt=null;
  HidaSkyRig.Place(root,path,ridge.Last());Meshes(Node("Districts",root).transform,plan);
  Collision(Node("Colliders",root).transform,plan);Atmosphere(Node("Ambience",root).transform,plan);
  Life(Node("Residents and traffic",root).transform,plan);
  var spawn=Node("Morning market arrival",root,path[15]+new Vector3(.6f,.14f,0)).transform;
  spawn.rotation=Quaternion.LookRotation(path[23]-path[15]);
  var desc=Node("VRCWorld",root).AddComponent<VRCSceneDescriptor>();
  desc.spawns=new[]{spawn};desc.RespawnHeightY=-11f;
  if(!desc.GetComponent<PipelineManager>())desc.gameObject.AddComponent<PipelineManager>();
  Switch(root,path[16]+new Vector3(4.72f,1.46f,0));
  Switch(root,plan.Path("pier").Last()+new Vector3(1.25f,1.46f,1));
  Switch(root,ridge.Last()+new Vector3(1.4f,1.46f,-2.5f));
  HidaSeats06.Place(root);
  AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,scenePath))throw new IOException("Unable to save Mizunose scene");
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};AssetDatabase.SaveAssets();
  Debug.Log("MIZUNOSE READY: "+scenePath);
 }
}
