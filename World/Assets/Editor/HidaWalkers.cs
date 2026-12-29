// Hida Kaido | original pedestrian rigs and baked looping walks.
// Editor only. No scripts on generated actors. Re-run HidaWalkers.Place to rebuild.
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System;
using System.Collections.Generic;

public static class HidaWalkers
{
    const string Folder = "Assets/Hida/People";
    const string Crowd = "Hida Walkers";
    static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);
    static Transform Child(Transform owner,string name,Vector3 pos = default)
    {
        var t = new GameObject(name).transform;
        t.SetParent(owner,false);
        t.localPosition = pos;
        return t;
    }
    static T Store<T>(T source,string file) where T : UnityEngine.Object
    {
        string path = Folder+"/"+file;
        var target = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!target) {
            AssetDatabase.CreateAsset(source,path);
            return source;
        }
        EditorUtility.CopySerialized(source,target);
        EditorUtility.SetDirty(target);
        UnityEngine.Object.DestroyImmediate(source);
        return target;
    }
    // RGB555 lookup, point filtered. A single draw for a fully dressed skinned person.
    static Material Palette()
    {
        var t = new Texture2D(256,128,TextureFormat.RGB24,false,false){
            name="Cloth and skin", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
        };
        var px = new Color32[256*128];
        for (int i=0;i<px.Length;++i)
            px[i]=new Color((i>>10)/31f,((i>>5)&31)/31f,(i&31)/31f);
        t.SetPixels32(px);
        t.Apply();
        var tex = Store(t,"ClothPalette.asset");
        var m = new Material(Shader.Find("Standard")){ name="Mountain townspeople", mainTexture=tex };
        m.SetFloat("_Glossiness",.135f);
        m.SetFloat("_Metallic",0f);
        m.enableInstancing = true;
        return Store(m,"Cloth.mat");
    }
    static Vector2 UV(int rgb)
    {
        int k=((rgb>>19)<<10)|(((rgb>>11)&31)<<5)|((rgb>>3)&31);
        return new Vector2(((k&255)+.5f)/256f,((k>>8)+.5f)/128f);
    }
    // Coordinates of one elliptical cross section from bottom to top.
    struct Ring {
        public float y,x,z,d;
        public Ring(float y,float x,float z,float d=0){this.y=y;this.x=x;this.z=z;this.d=d;}
    }
    static Ring R(float y,float x,float z,float d=0) => new Ring(y,x,z,d);
    class Rig {
        public Transform root,walk,hip,chest,head,eyes;
        public Transform[] leg=new Transform[2],shin=new Transform[2],foot=new Transform[2];
        public Transform[] arm=new Transform[2],forearm=new Transform[2];
        public List<Transform> bones=new List<Transform>();
        List<Vector3> coords = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tris = new List<int>();
        List<BoneWeight> skin = new List<BoneWeight>();
        public bool edo,skirt,pack,bag;
        public int index;
        public float scale;
        public Rig(Transform parent,string name,int id,bool old)
        {
            edo=old;index=id;
            skirt=old ? id==1 || id==3 : id==2;
            pack=old ? id==2 : id==0 || id==3;
            bag=old ? id==1 : id==1 || id==4;
            scale=new[]{1.013f,.924f,.962f,1.046f,.986f}[id%5]*(old? 0.96f:1f);
            root=Child(parent,name);
            walk=Child(root,"Road");
            hip=Child(walk,"Pelvis",P(0,.865f,0));
            chest=Child(hip,"Spine",P(0,.16f,0));
            head=Child(chest,"Head",P(0,.447f,.008f));
            eyes=Child(head,"Lids",P(0,.091f,.098f));
            for(int i=0;i<2;i++) {
                int s=i*2-1;
                string lr=i==0?"L":"R";
                leg[i]=Child(hip,"Thigh"+lr,P(s*.082f,0,0));
                shin[i]=Child(leg[i],"Knee",P(0,-.398f,0));
                foot[i]=Child(shin[i],"Ankle",P(0,-.392f,0));
                arm[i]=Child(chest,"Shoulder"+lr,P(s*.192f,.353f,0));
                forearm[i]=Child(arm[i],"Elbow",P(0,-.311f,0));
            }
        }
        void Tri(int a,int b,int c) { tris.Add(a);tris.Add(b);tris.Add(c); }
        void Loft(Transform t,int color,Vector3 center,Quaternion rot,int n,params Ring[] rings)
        {
            int bone=bones.IndexOf(t);
            if(bone<0){bone=bones.Count;bones.Add(t);}
            var wt=new BoneWeight{boneIndex0=bone,weight0=1};
            var mat=walk.worldToLocalMatrix*t.localToWorldMatrix*Matrix4x4.TRS(center,rot,Vector3.one);
            int b=coords.Count;
            var tex=UV(color);
            for(int j=0;j<rings.Length;j++) {
                Ring r=rings[j];
                for(int k=0;k<n;k++){
                    float a=2*Mathf.PI*(k+.5f)/n;
                    coords.Add(mat.MultiplyPoint3x4(P(r.x*Mathf.Sin(a),r.y,r.d+r.z*Mathf.Cos(a))));
                    uv.Add(tex);
                    skin.Add(wt);
                    if(j==0)continue;
                    int i=b+(j-1)*n+k,l=b+(j-1)*n+(k+1)%n;
                    Tri(i,l,i+n);Tri(i+n,l,l+n);
                }
            }
            int e=b+n*(rings.Length-1);
            for(int k=1;k<n-1;k++){Tri(b,b+k+1,b+k);Tri(e,e+k,e+k+1);}
        }
        void Form(Transform t,int col,params Ring[] rings)=>Loft(t,col,Vector3.zero,Quaternion.identity,14,rings);
        void O(Transform t,int col,float x,float y,float z,float w,float h,float d,int n=9)
        {
            Loft(t,col,P(x,y,z),Quaternion.identity,n,R(-h,w*.23f,d*.23f),R(-h*.63f,w*.81f,d*.81f),R(0,w,d),R(h*.63f,w*.81f,d*.81f),R(h,w*.23f,d*.23f));
        }
        void Band(Transform t,int col,Vector3 a,Vector3 b,float width,float depth,int n=8)
        {
            float h=Vector3.Distance(a,b)*.5f;
            Loft(t,col,(a+b)*.5f,Quaternion.FromToRotation(Vector3.up,b-a),n,R(-h,width,depth),R(h,width,depth));
        }
        public Mesh Model(string label)
        {
            int[] young={0x687353,0xbc7560,0xe3d7bc,0x344966,0x937b58};
            int[] old={0x345064,0x814a42,0x536264,0x514357};
            int[] pants={0x3c4451,0x464239,0x4c616a,0x625446,0x354457};
            int[] skins={0xc48e6d,0xe0af8b,0xdaaa88,0xc18b66,0xce9a73};
            int cloth=edo?old[index%4]:young[index%5],lower=skirt?cloth:pants[index%5];
            int skinColor=skins[index%5],hair=index==4?0x635c53:index==3?0x332723:0x211d1c;
            int cream=0xe4dbc5,belt=edo?(skirt?0xc69955:0x38332f):0x503d31;
            int trim=edo?0x253141:index==2?0xb69174:0x303739,sole=0x342d28;
            int shoes=edo?0xc29d69:index==1?0xe5dace:0x513f34;
            // Pelvis, haori, open collar, coat fastenings and sashes.
            Form(hip,lower,R(-.089f,.147f,.116f),R(.018f,.165f,.118f),R(.148f,.138f,.103f));
            if(skirt||edo)
                Form(hip,cloth,R(skirt?-.268f:-.135f,.203f,.177f),R(-.055f,.179f,.132f),R(.153f,.153f,.119f));
            Form(chest,cloth,R(-.155f,.162f,.129f),R(.025f,.141f,.115f),R(.188f,.16f,.114f,.005f),
                R(.295f,.181f,.112f,.004f),R(.359f,.194f,.095f),R(.39f,.145f,.083f),R(.41f,.075f,.064f));
            Form(chest,skinColor,R(.369f,.056f,.049f),R(.5f,.052f,.051f,.01f));
            Form(chest,cream,R(.394f,.082f,.085f),R(.425f,.07f,.07f));
            if(edo){
                Band(chest,cream,P(-.067f,.416f,.048f),P(.078f,.205f,.112f),.018f,.011f);
                Band(chest,cream,P(.067f,.416f,.048f),P(-.089f,.19f,.111f),.018f,.011f);
                Band(chest,trim,P(.088f,.40f,.058f),P(-.096f,.116f,.100f),.023f,.014f);
                Form(chest,belt,R(-.071f,.164f,.129f),R(.045f,.151f,.121f));
                Form(chest,cream,R(-.018f,.161f,.129f),R(-.006f,.161f,.129f));
                if(skirt) O(chest,belt,0,.034f,-.142f,.135f,.111f,.062f);
                Form(hip,trim,R(skirt?-.271f:-.138f,.206f,.180f),R(skirt?-.25f:-.117f,.205f,.179f));
            } else {
                Band(chest,trim,P(0,-.145f,.129f),P(0,.348f,.108f),.008f,.007f);
                for(int j=0;j<5;j++)O(chest,cream,.002f,-.093f+j*.095f,.13f-.002f*j,.006f,.006f,.005f,6);
                Form(chest,trim,R(-.155f,.165f,.132f),R(-.133f,.164f,.131f));
                if(index==3||index==4) {
                    Form(chest,trim,R(.364f,.102f,.106f),R(.438f,.078f,.092f));
                    O(chest,trim,0,.373f,-.094f,.119f,.12f,.063f);
                }
            }
            if(edo) {
                // Repeated tiny woven accents over the obi, with a tied cord.
                for(int i=-3;i<=3;i++) {
                    float x=i*.033f;
                    float z=.129f-.031f*Mathf.Pow(x/.103f,2);
                    Band(chest,0xbb9157,P(x-.006f,.008f,z),P(x,.02f,z),.003f,.003f,5);
                    Band(chest,0xbb9157,P(x+.006f,.008f,z),P(x,.02f,z),.003f,.003f,5);
                }
                O(chest,cream,.033f,-.014f,.133f,.016f,.013f,.01f,7);
                if(index%2==0) {
                    Band(chest,0x87613a,P(-.103f,.382f,.068f),P(.086f,.143f,.116f),.016f,.011f);
                    O(hip,0x80502f,.123f,.014f,.105f,.077f,.086f,.047f,8);
                }
            } else {
                // Folded plackets, shirt pockets, a small tack and zipper tab.
                for(int s=-1;s<=1;s+=2){
                    Band(chest,cloth,P(.058f*s,.409f,.058f),P(.092f*s,.324f,.091f),.027f,.012f);
                    Band(chest,trim,P(.025f*s,.365f,.103f),P(.061f*s,.409f,.068f),.005f,.006f,6);
                }
                if(!bag){
                    Loft(chest,trim,P(-.079f,.217f,.101f),Quaternion.Euler(0,-16,0),4,
                        R(-.041f,.048f,.008f),R(.041f,.052f,.008f));
                    Band(chest,cloth,P(-.114f,.246f,.087f),P(-.04f,.246f,.117f),.011f,.012f,6);
                    O(chest,cream,-.078f,.237f,.111f,.005f,.005f,.004f,6);
                }
                if(index==3)Band(chest,0xb79d6b,P(0,.317f,.122f),P(.008f,.283f,.125f),.006f,.004f,6);
            }
            if(pack) {
                O(chest,trim,0,.166f,-.171f,.163f,.242f,.099f);
                O(chest,belt,0,.132f,-.25f,.123f,.121f,.036f);
                Band(chest,0x8c7660,P(-.093f,.163f,-.271f),P(.093f,.163f,-.271f),.005f,.005f);
                Band(chest,0xc1a983,P(.047f,.166f,-.281f),P(.061f,.127f,-.283f),.005f,.005f);
                Band(chest,cloth,P(-.086f,.093f,-.276f),P(.086f,.093f,-.276f),.009f,.005f);
                for(int s=-1;s<=1;s+=2) {
                    Band(chest,belt,P(s*.103f,.395f,.068f),P(s*.115f,.18f,.097f),.023f,.016f);
                    Band(chest,belt,P(s*.103f,.395f,.068f),P(s*.119f,.38f,-.159f),.024f,.015f);
                    Band(chest,belt,P(s*.115f,.18f,.097f),P(s*.145f,.032f,.014f),.022f,.015f);
                }
            }
            if (bag) {
                Band(chest,belt,P(-.1f,.385f,.073f),P(.036f,.192f,.124f),.021f,.013f);
                Band(chest,belt,P(.036f,.192f,.124f),P(.141f,-.064f,.105f),.021f,.013f);
                O(hip,0x875839,.147f,.014f,.092f,.089f,.114f,.062f);
                Band(hip,belt,P(.073f,.034f,.133f),P(.214f,.042f,.139f),.013f,.012f);
            }
            for(int i=0;i<2;i++) {
                int s=i*2-1;
                Form(leg[i],lower,R(-.428f,.061f,.066f),R(-.33f,.067f,.08f),R(-.125f,.086f,.1f),R(.025f,.079f,.09f));
                Form(shin[i],lower,R(-.367f,.062f,.067f),R(-.267f,.062f,.068f),R(-.13f,.07f,.083f,-.012f),R(.029f,.063f,.071f));
                if(edo){
                    Form(shin[i],trim,R(-.37f,.068f,.07f),R(-.185f,.074f,.086f,-.007f));
                    for(int j=0;j<3;j++) {
                        float y=-.331f+j*.054f;
                        Form(shin[i],belt,R(y,.076f,.087f,-.007f),R(y+.011f,.076f,.087f,-.007f));
                    }
                }
                Form(foot[i],edo?cream:shoes,R(-.051f,.059f,.133f,.054f),R(-.016f,.06f,.129f,.052f),
                    R(.009f,.058f,.101f,.027f),R(.046f,.053f,.063f));
                Form(foot[i],edo?shoes:sole,R(-.075f,.06f,.135f,.055f),R(-.048f,.062f,.137f,.055f));
                if(edo) Band(foot[i],belt,P(-.053f,-.022f,.091f),P(.053f,-.022f,.091f),.013f,.016f);
                Form(arm[i],cloth,R(-.335f,.059f,.062f),R(-.241f,.059f,.068f),R(-.051f,.069f,.076f),R(.019f,.061f,.061f),R(.048f,.03f,.039f));
                Form(forearm[i],cloth,R(-.244f,.043f,.049f),R(-.134f,.056f,.065f),R(.024f,.061f,.067f));
                if(edo)Form(forearm[i],cloth,R(-.222f,.082f,.107f,-.03f),R(-.177f,.087f,.106f,-.031f),R(.021f,.066f,.078f));
                Form(forearm[i],trim,R(-.257f,.047f,.052f),R(-.221f,.049f,.055f));
                O(forearm[i],skinColor,0,-.311f,.005f,.031f,.074f,.042f);
                O(forearm[i],skinColor,-s*.02f,-.305f,.034f,.017f,.035f,.016f,7);
            }
            Form(head,skinColor,R(-.015f,.036f,.043f,.047f),R(.012f,.067f,.074f,.028f),
                R(.069f,.084f,.097f,.014f),R(.137f,.087f,.10f,.005f),R(.193f,.079f,.093f),R(.221f,.046f,.054f));
            Form(head,hair,R(.153f,.094f,.108f,.001f),R(.201f,.086f,.099f),R(.229f,.065f,.075f),R(.246f,.022f,.027f));
            O(head,hair,0,.112f,-.055f,.089f,.10f,.065f);
            for(int s=-1;s<=1;s+=2) {
                O(head,skinColor,s*.082f,.082f,.006f,.014f,.031f,.019f,7);
                O(head,hair,s*.075f,.136f,.003f,.018f,.05f,.056f);
                // Irises sit just forward of the tapered orbital contour.
                O(eyes,0xd5c7b1,s*.033f,0,.0036f,.0139f,.0051f,.0046f,8);
                O(eyes,0x412c21,s*.0321f,.0003f,.0075f,.0054f,.0058f,.0025f,8);
                O(eyes,0xf0decf,s*.0321f-.0019f,.0024f,.0101f,.0012f,.0011f,.0007f,5);
                Band(eyes,0x432e23,P(s*.018f,.0024f,.0094f),P(s*.033f,.0052f,.0084f),.0013f,.0014f,5);
                Band(eyes,0x432e23,P(s*.033f,.0052f,.0084f),P(s*.048f,.0029f,.0003f),.0014f,.0016f,5);
                Band(head,hair,P(s*.017f,.112f,.105f),P(s*.037f,.116f,.099f),.0034f,.0038f,6);
                Band(head,hair,P(s*.037f,.116f,.099f),P(s*.054f,.111f,.087f),.0026f,.0035f,6);
                O(head,0x874c39,s*.0076f,.052f,.117f,.0032f,.0013f,.0023f,6);
                Band(head,0x844a40,P(0,.034f,.1065f),P(s*.019f,.0359f,.101f),.0019f,.0022f,6);
                if(!edo&&index==4){
                    // Narrow wire spectacles, hinges, temples and a nose bridge.
                    for(int k=0;k<10;k++) {
                        float a=k*Mathf.PI*.2f,b=(k+1)*Mathf.PI*.2f;
                        Band(head,0x665543,P(s*(.034f+.025f*Mathf.Cos(a)),.091f+.017f*Mathf.Sin(a),.113f),
                            P(s*(.034f+.025f*Mathf.Cos(b)),.091f+.017f*Mathf.Sin(b),.113f),.0018f,.0015f,4);
                    }
                    Band(head,0x514638,P(.059f*s,.097f,.111f),P(.087f*s,.101f,.009f),.0021f,.002f,5);
                    Band(head,0x695744,P(.01f*s,.096f,.113f),P(0,.098f,.116f),.0017f,.0017f,5);
                }
                if(!edo && index==1)O(head,0xb9955b,s*.089f,.058f,.012f,.004f,.006f,.004f,6);
            }
            O(head,skinColor,0,.068f,.11f,.013f,.023f,.014f,8);
            O(head,0xb27162,0,.0307f,.1035f,.013f,.0024f,.0021f,8);
            if(!edo && index==4) {
                for(int s=-1;s<=1;s+=2) O(head,0x776a58,s*.072f,.126f,.042f,.015f,.032f,.038f,7);
            }
            if(skirt||index==1)O(head,hair,0,.143f,-.114f,.063f,.071f,.062f);
            if(edo && (index==0||index==2)) {
                Form(head,0xb18a54,R(.168f,.253f,.253f),R(.184f,.253f,.253f),R(.277f,.057f,.057f),R(.28f,.047f,.047f));
                Form(head,0x634731,R(.162f,.257f,.257f),R(.175f,.257f,.257f));
                for(int s=-1;s<=1;s+=2)Band(head,0x6a5132,P(s*.108f,.179f,.04f),P(s*.011f,-.021f,.074f),.003f,.003f);
            } else if(edo) {
                O(head,hair,0,.232f,-.055f,.057f,.046f,.052f);
                Band(head,0xc39d66,P(-.08f,.228f,-.072f),P(.082f,.246f,-.068f),.006f,.006f);
            } else if(index==0||index==3) {
                Form(head,trim,R(.151f,.098f,.113f),R(.212f,.09f,.102f),R(.243f,.057f,.054f),R(.25f,.012f,.02f));
                O(head,trim,0,.154f,.102f,.096f,.012f,.079f);
            } else O(head,hair,-.043f,.16f,.075f,.055f,.035f,.039f);
            Mesh mesh=new Mesh {name=label+" tailoring"};
            mesh.SetVertices(coords);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(tris,0);
            mesh.boneWeights=skin.ToArray();
            var bind=new Matrix4x4[bones.Count];
            for(int i=0;i<bind.Length;i++) bind[i]=bones[i].worldToLocalMatrix*walk.localToWorldMatrix;
            mesh.bindposes=bind;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return Store(mesh,label+".asset");
        }
    }

    // Arc-length sampling follows the actual road grade, even on bends.
    class Lane
    {
        Vector3[] points;
        float[] dist;
        public float length => dist[points.Length-1];
        public Lane(Vector3[] p) {
            points=p;dist=new float[p.Length];
            for(int i=1;i<p.Length;i++)dist[i]=dist[i-1]+Vector3.Distance(p[i],p[i-1]);
        }
        public Vector3 Sample(float s) {
            int j=Array.BinarySearch(dist,s);
            if(j>=0)return points[j];
            j=Mathf.Clamp(~j,1,points.Length-1);
            return Vector3.Lerp(points[j-1],points[j],Mathf.InverseLerp(dist[j-1],dist[j],s));
        }
        public Vector3 Forward(float s) {
            Vector3 f=Sample(s+.8f)-Sample(s-.8f);
            f.y=0;
            return f.sqrMagnitude<.0001f?Vector3.forward:f.normalized;
        }
    }
    // Reduce redundant channel keys, preserving linear segments and stationary holds.
    class Tracks
    {
        class Channel
        {
            public EditorCurveBinding binding;
            public List<Vector2> keys=new List<Vector2>();
            public float tolerance;
            public void Add(float time,float value)
            {
                int n=keys.Count;
                if(n>0 && Mathf.Abs(time-keys[n-1].x)<.00005f)keys.RemoveAt(--n);
                keys.Add(new Vector2(time,value));
            }
            void Subdivide(int lo,int hi,bool[] keep)
            {
                float limit=tolerance;
                int j=0;
                var a=keys[lo];var b=keys[hi];
                for(int i=lo+1;i<hi;i++) {
                    var p=keys[i];
                    float err=Mathf.Abs(p.y-Mathf.Lerp(a.y,b.y,(p.x-a.x)/(b.x-a.x)));
                    if(err>limit){j=i;limit=err;}
                }
                if(j==0)return;
                keep[j]=true;
                Subdivide(lo,j,keep);
                Subdivide(j,hi,keep);
            }
            public AnimationCurve Build()
            {
                int n=keys.Count;
                var keep=new bool[n];
                keep[0]=keep[n-1]=true;
                Subdivide(0,n-1,keep);
                List<Keyframe> final=new List<Keyframe>();
                for(int i=0;i<n;i++)if(keep[i])final.Add(new Keyframe(keys[i].x,keys[i].y));
                var result=final.ToArray();
                for(int i=1;i<result.Length;i++) {
                    float tangent=(result[i].value-result[i-1].value)/(result[i].time-result[i-1].time);
                    result[i].inTangent=tangent;
                    result[i-1].outTangent=tangent;
                }
                return new AnimationCurve(result);
            }
        }
        Dictionary<Transform,Channel[]> map=new Dictionary<Transform,Channel[]>();
        List<Channel> channels=new List<Channel>();
        Transform origin;
        public Tracks(Transform t){origin=t;}
        public void Pose(Transform bone,bool position,float sec,Vector3 v)
        {
            if(!map.TryGetValue(bone,out var c))map[bone]=c=new Channel[6];
            int shift=position?0:3;
            if(c[shift]==null) {
                string path=AnimationUtility.CalculateTransformPath(bone,origin);
                for(int i=0;i<3;i++) {
                    var binding=EditorCurveBinding.FloatCurve(path,typeof(Transform),(position?"m_LocalPosition.":"localEulerAnglesRaw.")+"xyz"[i]);
                    c[i+shift]=new Channel{binding=binding,tolerance=position? 0.0018f:.45f};
                    channels.Add(c[i+shift]);
                }
            }
            for(int i=0;i<3;i++) c[i+shift].Add(sec,v[i]);
        }
        Channel lids;
        public void Blink(Transform eyes,float sec,float value) {
            if(lids==null) {
                string path=AnimationUtility.CalculateTransformPath(eyes,origin);
                lids=new Channel { binding=EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalScale.y"),tolerance=.014f };
                channels.Add(lids);
            }
            lids.Add(sec,value);
        }
        public void Bake(AnimationClip clip)
        {
            var bindings=new EditorCurveBinding[channels.Count];
            var curves=new AnimationCurve[channels.Count];
            for(int i=0;i<channels.Count;i++){
                bindings[i]=channels[i].binding;
                curves[i]=channels[i].Build();
            }
            AnimationUtility.SetEditorCurves(clip,bindings,curves);
            var cfg=AnimationUtility.GetAnimationClipSettings(clip);
            cfg.loopTime=true; cfg.loopBlend=false; cfg.startTime=0; cfg.stopTime=clip.length;
            AnimationUtility.SetAnimationClipSettings(clip,cfg);
        }
    }
    static AnimationClip Route(Rig r,Lane road,float lo,float hi,string name)
    {
        var tracks=new Tracks(r.root);
        float span=hi-lo;
        int count=Mathf.Max(2,Mathf.RoundToInt(span/((r.skirt?1.01f:1.125f)*r.scale)));
        float stride=span/count;
        float cycle=(r.edo?1.102f:.991f)+.051f*(r.index%3);
        float ramp=.46f,duration=count*cycle+ramp;
        // Each market walker has a separate longitudinal segment. Keep their
        // centres clear of passing mirrors; the old road remains car free.
        float lane=(r.index%2==0?-1:1)*(r.edo ? 2.354f+.026f*(r.index%3) : .025f+.006f*(r.index%3));
        float clock=0;
        float yaw=0;
        bool first=true;
        void Draw(float t,float distance,float turn,float phase,float speed,float glance,float turning)
        {
            Vector3 dir=road.Forward(distance);
            Vector3 pos=road.Sample(distance)+P(dir.z,0,-dir.x)*lane;
            float heading=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
            yaw=first?heading:yaw+Mathf.DeltaAngle(yaw,heading);
            first=false;
            float crown=r.edo ? .049f*Mathf.Abs(lane)/2.97f : 0f;
            tracks.Pose(r.walk,true,t,r.root.InverseTransformPoint(pos+Vector3.up*(.009f-crown)));
            tracks.Pose(r.walk,false,t,P(0,yaw+turn,0));
            // Stagger the performers and leave both clip ends fully open.
            float next=Mathf.Repeat(t+.387f*r.index,3.08f+.23f*r.index);
            float blink=Mathf.Clamp01(1-Mathf.Abs(next-2.047f)/.123f);
            float durationAll=2*duration+7.63f+1.24f*(r.index%3);
            tracks.Blink(r.eyes,t,1-.93f*blink*Mathf.Clamp01(Mathf.Min(t,durationAll-t)*6));
            float wave=Mathf.Cos(phase*Mathf.PI*2);
            float sway=Mathf.Sin(phase*Mathf.PI*2);
            float bob=Mathf.Cos(phase*Mathf.PI*4);
            float h=Mathf.Lerp(.857f,.829f-.024f*bob,speed)-.013f*Mathf.Abs(turning);
            tracks.Pose(r.hip,true,t,P(-.021f*sway*speed,h,0));
            tracks.Pose(r.hip,false,t,P(0,-3.6f*wave*speed,1.65f*sway*speed));
            tracks.Pose(r.chest,false,t,P((r.pack?7:3)+1.3f*speed*bob,7.9f*wave*speed+glance*10,-1.8f*sway*speed));
            tracks.Pose(r.head,false,t,P(1.1f*Mathf.Sin(t*2.67f)*Mathf.Abs(glance)+Mathf.Abs(glance)*9,-4.3f*wave*speed+glance*26,glance*3.3f));
            for(int i=0;i<2;i++){
                int s=2*i-1;
                float q=Mathf.Repeat(phase+.5f*i,1);
                float swing=Mathf.Clamp01((q-.5f)*2);
                float swingWave=Mathf.Sin(swing*Mathf.PI);
                float z=(q<.5f? 0.25f-q:-.25f*Mathf.Cos(swing*Mathf.PI))*stride/r.scale*speed;
                float up=.104f*swingWave*speed+.059f*Mathf.Max(0,s*turning);
                float y=h-.075f-up;
                // Two-link leg solution. The supporting foot travels backward
                // at the same rate as the body advances along the road.
                float knee=Mathf.Acos(Mathf.Clamp((z*z+y*y-.398f*.398f-.392f*.392f)/(2*.398f*.392f),-1,1));
                float thigh=(-Mathf.Atan2(z,y)-Mathf.Atan2(.392f*Mathf.Sin(knee),.398f+.392f*Mathf.Cos(knee)))*Mathf.Rad2Deg;
                float ankle=-thigh-knee*Mathf.Rad2Deg+speed*swingWave*(16-25*swing);
                tracks.Pose(r.leg[i],false,t,P(thigh,0,0));
                tracks.Pose(r.shin[i],false,t,P(knee*Mathf.Rad2Deg,0,0));
                tracks.Pose(r.foot[i],false,t,P(ankle,0,0));
                float amp=(r.bag&&i==1)?5:r.edo?11:16;
                tracks.Pose(r.arm[i],false,t,P(4-s*amp*wave*speed,0,s*(r.edo?10:7)));
                tracks.Pose(r.forearm[i],false,t,P((r.bag&&i==1?-59:-16)-5.5f*speed*(1+s*wave)-Mathf.Abs(glance)*6,0,0));
            }
        }
        for(int pass=0;pass<2;pass++){
            bool outbound=pass==0;
            int frames=Mathf.CeilToInt(duration*16);
            for(int f=0;f<=frames;f++){
                float t=duration*f/frames,tail=duration-t;
                float travel=t<ramp?t*t/(2*ramp):tail<ramp?duration-ramp-tail*tail/(2*ramp):t-ramp*.5f;
                float unit=Mathf.Clamp01(travel/(duration-ramp));
                float running=Mathf.Clamp01(Mathf.Min(t,tail)/ramp);
                float glance=Mathf.SmoothStep(0,1,Mathf.Clamp01(1-Mathf.Abs(unit-.56f)*7))*(outbound? 0.63f:-.42f);
                Draw(clock+t,Mathf.Lerp(lo,hi,outbound?unit:1-unit),outbound?0:180,unit*count,running,glance,0);
            }
            clock+=duration;
            float dwell=(outbound?2.3f:1.45f)+.62f*(r.index%3);
            float hold=dwell+1.94f;
            int n=Mathf.CeilToInt(hold*14);
            for(int f=1;f<=n;f++){
                float t=hold*f/n;
                float a=Mathf.Clamp01(t/.97f),b=Mathf.Clamp01((t-.97f-dwell)/.97f);
                float step=(Mathf.SmoothStep(0,1,a)+Mathf.SmoothStep(0,1,b))*.5f;
                float turn=180*(outbound?step:1-step);
                float interest=Mathf.SmoothStep(0,1,Mathf.Min(t,hold-t)*1.6f)*(.52f+.46f*Mathf.Sin(Mathf.PI*t/hold));
                float shifting=Mathf.Sin(2*Mathf.PI*(a+b));
                Draw(clock+t,outbound?hi:lo,turn,0,0,interest*(outbound?1:-1),shifting);
            }
            clock+=hold;
        }
        var clip=new AnimationClip{name=name+" rounds",frameRate=30};
        tracks.Bake(clip);
        return Store(clip,name+".anim");
    }

    static void Populate(Transform group,Vector3[] points,bool edo,Material shared)
    {
        if(points==null||points.Length<2)return;
        var road=new Lane(points);
        if(road.length<8)return;
        int count=Mathf.Clamp(Mathf.FloorToInt(road.length/19f),1,edo?4:5);
        for(int i=0;i<count;i++) {
            string key=(edo?"Pass_":"Market_")+(i+1).ToString("00");
            float lo=i*road.length/count+1.5f,hi=(i+1)*road.length/count-1.5f;
            var rig=new Rig(group,key,i,edo);
            rig.root.position=road.Sample((lo+hi)*.5f);
            rig.root.rotation=Quaternion.identity;
            Mesh mesh=rig.Model(key);
            rig.walk.localScale=Vector3.one*rig.scale;
            var renderer=rig.walk.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=mesh;
            renderer.bones=rig.bones.ToArray();
            renderer.rootBone=rig.hip;
            renderer.localBounds=new Bounds(P(0,.12f,0),P(1.48f,2.32f,1.55f));
            renderer.quality=SkinQuality.Bone1;
            renderer.sharedMaterial=shared;
            renderer.updateWhenOffscreen=false;
            var cull=rig.walk.gameObject.AddComponent<LODGroup>();
            cull.SetLODs(new []{new LOD(.012f,new Renderer[]{renderer})});
            cull.localReferencePoint=P(0,.9f,0);
            cull.size=1.95f;
            var clip=Route(rig,road,lo,hi,key);
            string file=Folder+"/"+key+".controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
            if(!controller) controller=AnimatorController.CreateAnimatorControllerAtPath(file);
            var machine=controller.layers[0].stateMachine;
            var state=machine.defaultState;
            if(!state)state=machine.AddState("Village rounds");
            machine.defaultState=state;
            state.motion=clip;
            state.cycleOffset=Mathf.Repeat(.118f+.359f*i+(edo? 0.069f:0f),1f);
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            var animator=rig.root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController=controller;
            animator.applyRootMotion=false;
            animator.cullingMode=edo?AnimatorCullingMode.CullUpdateTransforms:AnimatorCullingMode.AlwaysAnimate;
            // The static editor preview shows a different phase for each actor.
            clip.SampleAnimation(rig.root.gameObject,state.cycleOffset*clip.length);
        }
    }

    public static void Place(Transform parent,Vector3[] modern,Vector3[] edo)
    {
        if(!parent)throw new ArgumentNullException(nameof(parent));
        if(!AssetDatabase.IsValidFolder("Assets/Hida"))AssetDatabase.CreateFolder("Assets","Hida");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Hida","People");
        var existing=parent.Find(Crowd);
        if(existing)UnityEngine.Object.DestroyImmediate(existing.gameObject);
        var group=Child(parent,Crowd);
        var material=Palette();
        Populate(group,modern,false,material);
        Populate(group,edo,true,material);
        AssetDatabase.SaveAssets();
        Debug.Log("Hida townspeople: "+group.childCount+" walking rigs. Animator preview clips saved to "+Folder);
    }
}

