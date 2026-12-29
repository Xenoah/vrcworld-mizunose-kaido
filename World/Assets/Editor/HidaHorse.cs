// Procedural Edo road pack train, baked entirely in the editor.
// Y up, +Z forward. No behaviours, triggers or collider components at runtime.
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;

public static partial class HidaHorse {
    const string Dir = "Assets/Hida/Horse/";
    const float Cycle=1.18f, Tau=2*PI;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 U=Vector3.up, Z=Vector3.forward, X=Vector3.right;
    static Transform Node(Transform p,string n) {
        var t=new GameObject(n).transform; t.SetParent(p,false); return t;
    }
    static T Save<T>(T obj,string file) where T:UnityEngine.Object {
        var asset=AssetDatabase.LoadAssetAtPath<T>(Dir+file);
        if(!asset){AssetDatabase.CreateAsset(obj,Dir+file);return obj;}
        EditorUtility.CopySerialized(obj,asset);
        EditorUtility.SetDirty(asset); UnityEngine.Object.DestroyImmediate(obj);
        return asset;
    }
    static Material Cloth(){
        // Point filtering prevents stray edges along the tiny silk and leather bands.
        string[] palette={"643722","472319","8C5130","271A16","1B1514","A97C4F","C5A46A","DCC28A",
            "E9DCBA","935036","24394C","344C5D","557067","A06946","A97C60","D19B72",
            "302B28","783332","C39446","55402E","A2937C","847152","313536","1A2631"};
        var map=new Texture2D(palette.Length,1,TextureFormat.RGBA32,false);
        map.name="Dyes"; map.filterMode=FilterMode.Point; map.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<palette.Length;i++){
            Color c;ColorUtility.TryParseHtmlString("#"+palette[i],out c);map.SetPixel(i,0,c);
        }
        map.Apply();
        var mat=new Material(Shader.Find("Standard")){name="Dyed fabric, hide and straw",mainTexture=Save(map,"Dyes.asset")};
        mat.SetFloat("_Glossiness",.148f);mat.enableInstancing=true;
        return Save(mat,"Caravan.mat");
    }
    sealed partial class Model {
        public Transform root; public List<Transform> bones=new List<Transform>();
        List<Vector3> v=new List<Vector3>(); List<int> tri=new List<int>();
        List<Vector2> uv=new List<Vector2>(); List<BoneWeight> weight=new List<BoneWeight>();
        int k;
        public Transform Bone(Transform parent,string name){
            Transform t=reuse?parent.Find(name):Node(parent,name);
            if(!t)throw new System.InvalidOperationException("Missing caravan joint "+name);
            k=bones.Count;bones.Add(t);return t;
        }
        void Vert(int col,Vector3 pos){
            v.Add(pos);uv.Add(new Vector2((col+.5f)/24,.5f));
            weight.Add(new BoneWeight{boneIndex0=k,weight0=1});
        }
        void Link(int n) {
            int j=v.Count-2*n;
            for(int i=0;i<n;i++){
                int a=j+i,b=j+(i+1)%n;
                tri.Add(a);tri.Add(b);tri.Add(a+n);
                tri.Add(a+n);tri.Add(b);tri.Add(b+n);
            }
        }
        public void Rod(int col,Vector3 a,Vector3 b,float r,float end=-1,int n=7){
            Vector3 d=(b-a).normalized;
            Vector3 u=Vector3.Cross(d,Abs(d.z)<.9f?Z:X).normalized, w=Vector3.Cross(d,u);
            if(end<0)end=r;
            for(int h=0;h<2;h++){
                for(int i=0;i<n;i++){
                    float f=i*Tau/n;
                    Vert(col,(h==0?a:b)+(h==0?r:end)*(Cos(f)*u+Sin(f)*w));
                }
            }
            Link(n);
            int j=v.Count-2*n;
            for(int i=1;i<n-1;i++){
                tri.Add(j);tri.Add(j+i+1);tri.Add(j+i);
                tri.Add(j+n);tri.Add(j+n+i);tri.Add(j+n+i+1);
            }
        }
        public void Ball(int col,float x,float y,float z,float rx,float ry,float rz,int n=9,int lat=6,float pitch=0) {
            var q=Quaternion.Euler(pitch,0,0);
            for(int h=0;h<=lat;h++){
                float t=PI*(h/(float)lat-.5f),r=Max(.001f,Cos(t));
                for(int j=0;j<n;j++){
                    float a=j*Tau/n;
                    Vert(col,P(x,y,z)+q*P(rx*r*Cos(a),ry*Sin(t),-rz*r*Sin(a)));
                }
                if(h>0) Link(n);
            }
        }
        public void Box(int col,Vector3 p,float x,float y,float z) {
            for(int i=0;i<6;i++){
                int a=i%3, b=(a+1)%3,c=(a+2)%3;
                float s=i>2?-1:1;
                int j=v.Count;
                for(int f=0;f<4;f++){
                    Vector3 d=Vector3.zero;d[a]=s;d[b]=f==0||f==3?-1:1;d[c]=(f<2?-1:1)*s;
                    Vert(col,p+.5f*Vector3.Scale(d,P(x,y,z)));
                }
                tri.AddRange(new int[]{j,j+1,j+2,j,j+2,j+3});
            }
        }
        public SkinnedMeshRenderer Bind(Transform owner,string file,Material dyes,Bounds bounds){
            var m=new Mesh{name="Uma and mago"};
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.boneWeights=weight.ToArray();
            m.bindposes=bones.Select(t=>Matrix4x4.identity).ToArray();
            m.RecalculateNormals();m.RecalculateBounds();
            CorrectSeam(m);
            var sm=owner.gameObject.AddComponent<SkinnedMeshRenderer>();
            sm.sharedMesh=Save(m,file);sm.bones=bones.ToArray();sm.rootBone=root;
            sm.quality=SkinQuality.Bone1;sm.sharedMaterial=dyes;
            sm.localBounds=bounds;sm.updateWhenOffscreen=false;
            return sm;
        }
    }
    // Two non-overlapping animation layers. The short, repeatable step cycle
    // keeps all leg keyframes independent of the length of the route.
    sealed class Bake {
        public Transform root; public float time;
        Dictionary<string,List<Keyframe>> curves=new Dictionary<string,List<Keyframe>>();
        Dictionary<Transform,Quaternion> last=new Dictionary<Transform,Quaternion>();
        void Add(string path,string field,float v){
            var id=path+"|"+field;
            if(!curves.ContainsKey(id))curves[id]=new List<Keyframe>();
            curves[id].Add(new Keyframe(time,v));
        }
        public void Pose(Transform t,Vector3 p,Quaternion q,float stretch=1,bool link=false){
            var path=AnimationUtility.CalculateTransformPath(t,root);
            if(last.ContainsKey(t)&&Quaternion.Dot(last[t],q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
            last[t]=q;
            if(time==0){t.localPosition=p;t.localRotation=q;if(link)t.localScale=P(1,stretch,1);}
            Add(path,"m_LocalPosition.x",p.x);Add(path,"m_LocalPosition.y",p.y);Add(path,"m_LocalPosition.z",p.z);
            Add(path,"m_LocalRotation.x",q.x);Add(path,"m_LocalRotation.y",q.y);Add(path,"m_LocalRotation.z",q.z);Add(path,"m_LocalRotation.w",q.w);
            if(link){Add(path,"m_LocalScale.x",1);Add(path,"m_LocalScale.y",stretch);Add(path,"m_LocalScale.z",1);}
        }
        public void Between(Transform t,Vector3 a,Vector3 b,float rest=.43f) {
            Pose(t,a,Quaternion.FromToRotation(-U,b-a),(b-a).magnitude/rest,true);
        }
        public AnimationClip SaveClip(string name) {
            var clip=new AnimationClip{name=name,frameRate=30,wrapMode=WrapMode.Loop};
            var bindings=new List<EditorCurveBinding>();var data=new List<AnimationCurve>();
            foreach(var item in curves){
                var fields=item.Key.Split('|');var ks=item.Value;
                for(int i=0;i<ks.Count;i++){
                    int j=Max(0,i-1),k=Min(i+1,ks.Count-1);
                    var a=ks[i]; a.inTangent=a.outTangent=(ks[k].value-ks[j].value)/(ks[k].time-ks[j].time);ks[i]=a;
                }
                bindings.Add(EditorCurveBinding.FloatCurve(fields[0],typeof(Transform),fields[1]));
                data.Add(new AnimationCurve(ks.ToArray()));
            }
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),data.ToArray());clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=true;settings.loopBlend=false;settings.startTime=0;settings.stopTime=time;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            return Save(clip,name+".anim");
        }
    }
    static void Horse(Model m,Transform h) {
        m.Bone(h,"Withers");
        m.Ball(0,0,1.112f,-.014f,.327f,.359f,.772f,14,9);
        m.Ball(0,0,1.121f,-.448f,.33f,.379f,.365f,12,8);
        m.Ball(0,0,1.111f,.414f,.31f,.381f,.378f,12,8);
        m.Ball(0,0,1.426f,.632f,.232f,.483f,.259f,12,8,31);
        m.Ball(3,0,1.575f,.517f,.099f,.388f,.107f,10,6,41);
        for(int i=0;i<11;i++){
            float t=i*.043f;
            m.Rod(3,P(0,1.456f+t,.364f+t),P(-.113f,1.293f+t,.384f+t),.059f,.011f,5);
        }
        m.Bone(h,"Bridle");
        m.Ball(0,0,.011f,.079f,.171f,.22f,.257f,12,8);
        m.Ball(0,0,-.098f,.229f,.139f,.283f,.161f,10,7,-36);
        m.Ball(1,0,-.282f,.37f,.127f,.126f,.139f);
        m.Ball(3,0,-.339f,.4f,.104f,.062f,.108f);
        m.Rod(2,P(0,.161f,.203f),P(0,-.172f,.384f),.032f,.015f);
        for(int s=-1;s<=1;s+=2){

            m.Ball(4,s*.137f,.046f,.202f,.028f,.026f,.023f,7,4);
            m.Ball(8,s*.153f,.055f,.213f,.008f,.008f,.008f,5,3);
            m.Ball(4,s*.079f,-.263f,.467f,.024f,.026f,.016f,6,4);
            m.Rod(17,P(s*.141f,.163f,.02f),P(s*.127f,-.245f,.312f),.019f);
            m.Rod(17,P(s*.091f,-.213f,.448f),P(s*.133f,-.245f,.31f),.015f);
            m.Ball(18,s*.13f,-.241f,.32f,.029f,.029f,.022f,7,4);
        }
        m.Rod(17,P(-.092f,-.213f,.444f),P(.092f,-.213f,.444f),.017f);
        m.Rod(3,P(0,.181f,.111f),P(-.056f,.096f,.318f),.069f,.013f);
        for(int s=-1;s<=1;s+=2){
            m.Bone(h,s<0?"EarL":"EarR");
            m.Rod(0,Vector3.zero,P(s*.043f,.215f,.054f),.062f,.009f);
            m.Rod(1,P(0,.009f,.033f),P(s*.04f,.184f,.068f),.039f,.003f);
        }
        m.Bone(h,"Tail");
        m.Rod(3,P(0,0,0),P(0,-.276f,-.121f),.074f,.108f);
        m.Bone(h,"TailFringe");
        m.Rod(3,Vector3.zero,P(0,-.732f,-.011f),.102f,.038f);
        for(int i=-2;i<=2;i++)m.Rod(4,P(.027f*i,.045f,-.058f),P(.044f*i,-.727f+.037f*i,-.061f),.028f,.009f,5);
        m.Bone(h,"Panniers");
        m.Ball(12,0,-.074f,-.052f,.377f,.169f,.503f);
        m.Box(19,P(0,.031f,-.049f),.74f,.081f,.693f);
        for(int s=-1;s<=1;s+=2) {
            float x=s*.384f;
            m.Box(10,P(x,-.133f,-.048f),.231f,.402f,.734f);
            m.Box(6,P(x,.06f,-.048f),.252f,.051f,.756f);
            for(int i=0;i<5;i++)m.Box(5,P(s*.503f,-.289f+i*.065f,-.048f),.018f,.018f,.708f);
            for(int k=-1;k<=1;k+=2){
                float z=-.048f+k*.218f;
                m.Rod(19,P(s*.325f,-.38f,z),P(s*.268f,.208f,z),.035f);
                m.Rod(7,P(s*.516f,-.32f,z),P(s*.516f,.073f,z),.017f);
                m.Rod(7,P(s*.516f,.073f,z),P(s*.184f,.246f,z),.017f);
                m.Rod(3,P(s*.319f,-.114f,z),P(s*.187f,-.601f,z),.025f);
                m.Rod(3,P(s*.187f,-.601f,z),P(0,-.662f,z),.025f);
            }
            m.Rod(6,P(s*.151f,.191f,-.416f),P(s*.151f,.191f,.321f),.141f,.136f,10);
            for(float z=-.281f;z<.3f;z+=.431f)m.Rod(19,P(s*.151f,.191f,z),P(s*.151f,.191f,z+.028f),.145f,.145f,10);
        }
        for(int j=0;j<4;j++){
            m.Bone(h,"Thigh"+j);
            m.Rod(0,Vector3.zero,-.43f*U,.113f,.052f);
            m.Ball(0,0,-.075f,0,.122f,.221f,.151f,8,5);
            m.Ball(1,0,-.43f,0,.063f,.073f,.066f,7,5);
            m.Bone(h,"Cannon"+j);
            m.Rod(1,Vector3.zero,-.43f*U,.049f,.036f);
            m.Ball(3,0,-.36f,.001f,.051f,.067f,.048f,7,4);
            m.Bone(h,"Pastern"+j);
            m.Rod(1,Vector3.zero,-.121f*U,.039f,.041f);
            m.Ball(3,0,-.014f,0,.049f,.045f,.047f,7,4);
            m.Bone(h,"Hoof"+j);
            m.Rod(3,P(0,.021f,-.012f),P(0,-.071f,.018f),.049f,.077f,8);
            m.Rod(16,P(0,-.07f,.019f),P(0,-.085f,.019f),.078f,.076f,8);
        }
    }

    static void Groom(Model m,Transform g) {
        m.Bone(g,"Hanten");
        m.Rod(10,P(0,-.151f,0),P(0,.359f,.031f),.176f,.196f,10);
        m.Rod(23,P(0,-.258f,0),P(0,-.091f,0),.221f,.17f,10);
        m.Rod(19,P(0,-.055f,0),P(0,.017f,0),.189f,.189f,10);
        m.Ball(10,0,.337f,.027f,.241f,.097f,.163f);
        for(int s=-1;s<=1;s+=2)m.Rod(20,P(.109f*s,.406f,.126f),P(-.031f*s,.149f,.213f),.02f);
        m.Rod(14,P(0,.384f,.022f),P(0,.504f,.034f),.068f);
        m.Ball(14,0,.556f,.049f,.093f,.127f,.107f,10,7);
        m.Ball(4,0,.604f,.018f,.103f,.101f,.105f);
        m.Ball(14,0,.533f,.15f,.018f,.026f,.022f,6,4);
        m.Rod(6,P(0,.623f,.082f),P(0,.782f,.045f),.336f,.048f,18);
        m.Rod(5,P(0,.606f,.082f),P(0,.623f,.082f),.337f,.337f,18);
        for(int i=0;i<12;i++){
            float t=i*Tau/12;
            m.Rod(5,P(.335f*Cos(t),.622f,.082f+.335f*Sin(t)),P(.046f*Cos(t),.783f,.045f+.046f*Sin(t)),.004f,.004f,4);
        }
        for(int s=-1;s<=1;s+=2){
            m.Ball(4,s*.041f,.563f,.146f,.016f,.006f,.006f,6,3);
            m.Rod(7,P(s*.115f,.615f,.081f),P(0,.435f,.114f),.006f);
        }
        m.Box(5,P(0,.197f,-.201f),.278f,.334f,.152f);
        for(int i=-1;i<=1;i+=2)m.Box(7,P(i*.093f,.197f,-.28f),.022f,.341f,.008f);
        for(int j=0;j<2;j++){
            m.Bone(g,"Haunch"+j);m.Rod(22,Vector3.zero,-U*.43f,.105f,.078f);
            m.Bone(g,"Shin"+j);m.Rod(23,Vector3.zero,-U*.43f,.078f,.044f);
            for(int i=0;i<3;i++)m.Rod(20,-U*(.346f+.032f*i),-U*(.364f+.032f*i),.054f,.051f);
            m.Bone(g,"Waraji"+j);
            m.Ball(16,0,-.022f,.049f,.061f,.049f,.131f);
            m.Box(6,P(0,-.062f,.049f),.118f,.026f,.242f);
            m.Rod(7,P(-.053f,-.044f,.042f),P(.051f,.012f,.124f),.012f);
            m.Bone(g,"Sleeve"+j);m.Rod(10,Vector3.zero,-U*.43f,.096f,.115f);
            m.Bone(g,"Cuff"+j);m.Rod(11,Vector3.zero,-U*.304f,.093f,.059f);
            m.Rod(14,-U*.254f,-U*.433f,.046f,.032f);
            m.Ball(14,0,-.441f,.013f,.045f,.063f,.046f,7,5);
        }
    }
    static Vector3 Step(float t,float stride,float ground,float lift) {
        t=Repeat(t,1);float d=ground*stride;
        if(t<ground)return Z*(d*.5f-stride*t);
        t=(t-ground)/(1-ground);
        // Hermite swing with matching backward velocity at ground contact.
        float s=Sin(PI*t);
        return Z*(d*(SmoothStep(0,1,t)-.5f)-stride*(1-ground)*t*(t-1)*(2*t-1))+U*(lift*s*s);
    }
    static AnimationClip Walk(Transform root,Transform h,Transform g,float stride) {
        var b=new Bake{root=root};
        for(int frame=0;frame<=36;frame++){
            b.time=frame*Cycle/36;
            float t=frame/36f,f=Tau*t,sy=Sin(f),cy=Cos(f),nod=Cos(2*f);
            Vector3 body=P(.021f*sy,.016f*nod,0);
            b.Pose(h.Find("Withers"),body,Quaternion.Euler(.48f*nod,1.28f*sy,.73f*sy));
            Vector3 skull=P(.028f*sy,1.681f+.037f*nod,.881f);
            Quaternion poll=Quaternion.Euler(-4*nod,3*sy,cy);
            b.Pose(h.Find("Bridle"),skull,poll);
            for(int side=-1;side<=1;side+=2) {
                float flick=Pow(Max(0,Sin(f+side*.83f)),6);
                b.Pose(h.Find(side<0?"EarL":"EarR"),skull+poll*P(side*.079f,.156f,.008f),
                    poll*Quaternion.Euler(-12*flick,side*15*flick,-side*(2+5*flick)));
            }
            Vector3 dock=P(.018f*sy,1.316f+.016f*nod,-.732f);
            Quaternion swish=Quaternion.Euler(3*nod,6*sy,11*cy+6*Sin(2*f));
            b.Pose(h.Find("Tail"),dock,swish);
            b.Pose(h.Find("TailFringe"),dock+swish*P(0,-.259f,-.119f),
                swish*Quaternion.Euler(6+3*sy,4*cy,11*Cos(f-.85f)));
            b.Pose(h.Find("Panniers"),body+1.418f*U,Quaternion.Euler(.68f*nod,1.7f*sy,2.41f*Sin(f-.55f)));
            for(int j=0;j<4;j++){
                int s=j%2==0?-1:1;bool front=j>=2;
                float phase=t+(j%2)*.5f-(front? .222f:0);
                Vector3 swing=Step(phase,stride,.596f,front? .137f:.113f);
                float z=front? .456f:-.475f,dx=s*.172f;
                Vector3 hip=P(dx,.949f,z)+body,foot=P(dx,.085f,z)+swing;
                Vector3 knee=Vector3.Lerp(hip,foot,.54f)+Z*(front? .054f+swing.y*1.061f:-.132f-swing.y*.535f);
                b.Between(h.Find("Thigh"+j),hip,knee);
                Vector3 fetlock=foot+P(0,.113f,-.04f-swing.y*.199f);
                b.Between(h.Find("Cannon"+j),knee,fetlock);
                b.Between(h.Find("Pastern"+j),fetlock,foot,.121f);
                b.Pose(h.Find("Hoof"+j),foot,Quaternion.Euler(swing.y*193,0,0));
            }
            Vector3 trunk=P(.029f*cy,.936f-.023f*nod,0);
            b.Pose(g.Find("Hanten"),trunk,Quaternion.Euler(4.6f+nod,-4.4f*sy,1.57f*cy));
            for(int j=0;j<2;j++){
                int s=j==0?-1:1;
                Vector3 swing=Step(t+j*.5f,stride,.607f,.097f);
                Vector3 hip=trunk+P(.083f*s,-.024f,.031f*s*sy),foot=P(.094f*s,.075f,0)+swing;
                Vector3 knee=(hip+foot)*.5f+Z*Sqrt(Max(.0008f,.455f*.455f-(hip-foot).sqrMagnitude*.25f));
                b.Between(g.Find("Haunch"+j),hip,knee);
                b.Between(g.Find("Shin"+j),knee,foot);
                b.Pose(g.Find("Waraji"+j),foot,Quaternion.Euler(swing.y*221f,0,0));
                Vector3 arm=trunk+P(s*.18f,.336f,-s*.039f*sy);
                Vector3 hand=j==1?P(.256f,.921f+.018f*nod,-.326f):
                    P(-.232f,.783f+.039f*Abs(sy),.042f+.205f*sy);
                Vector3 elbow=(arm+hand)*.5f+P(s*.05f,j==1?-.094f:-.01f,-.087f);
                b.Between(g.Find("Sleeve"+j),arm,elbow);
                b.Between(g.Find("Cuff"+j),elbow,hand);
            }
        }
        return b.SaveClip("FourBeatWalk");
    }
    sealed class Course {
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<float> lengths=new List<float>();
        readonly Vector3[] road;
        public float Length=>lengths[lengths.Count-1];
        void Add(float z,float dx) {
            int i=1;while(i<road.Length-1&&road[i].z<z)i++;
            Vector3 p=Vector3.Lerp(road[i-1],road[i],InverseLerp(road[i-1].z,road[i].z,z))+X*dx;
            // Follow the 49 mm crossfall from the route crown to the Edo verge.
            p.y-=.049f*Clamp01(Abs(dx)/2.97f);
            lengths.Add(points.Count==0?0:Length+Vector3.Distance(points[points.Count-1],p));points.Add(p);
        }
        public Course(Vector3[] input){
            road=input;float low=input[0].z+3.73f,high=input[input.Length-1].z-3.73f;
            const float r=1.062f;
            for(int dir=1;dir>=-1;dir-=2){
                int n=CeilToInt((high-low)/.25f);
                float start=dir==1?low:high,end=dir==1?high:low;
                for(int i=0;i<n;i++){
                    float z=Lerp(start,end,(float)i/n);
                    float edge=SmoothStep(0,1,Clamp01(Min(z-low,high-z)/5));
                    Add(z,-dir*Lerp(r,.351f,edge));
                }
                for(int i=0;i<36;i++){
                    float a=i*PI/36;Add(end+dir*r*Sin(a),-dir*r*Cos(a));
                }
            }
            Add(low,-r);
        }
        public Vector3 At(float s) {
            s=Repeat(s,Length);int k=lengths.BinarySearch(s);
            if(k>=0)return points[k];int i=~k;
            return Vector3.Lerp(points[i-1],points[i],InverseLerp(lengths[i-1],lengths[i],s));
        }
        public Quaternion Facing(float s)=>Quaternion.LookRotation(At(s+.141f)-At(s-.141f),U);
    }

    static AnimationClip PathClip(Transform root,Transform h,Transform g,Course path,int strides){
        var b=new Bake{root=root};
        // Chord tolerance < 1 cm on the bends. Long straight sections need few samples.
        int n=CeilToInt(path.Length/.145f);
        for(int i=0;i<=n;i++){
            b.time=Cycle*strides*i/n;
            float s=path.Length*(.155f+(i==n?0f:(float)i/n));
            Quaternion q=path.Facing(s),r=path.Facing(s+2.041f);
            Vector3 hp=path.At(s)-root.position-q*(.237f*Z);
            Vector3 gp=path.At(s+2.041f)-root.position;
            b.Pose(h,hp,q);b.Pose(g,gp,r);
            Vector3 a=hp+q*P(.126f,1.444f,1.202f),end=gp+r*P(.256f,.921f,-.326f);
            Vector3 mid=(a+end)*.5f-U*.205f;
            b.Between(root.Find("Halter"),a,mid);
            b.Between(root.Find("Lead"),mid,end);
        }
        return b.SaveClip("EdoRoad");
    }
    static AnimatorController Controller(AnimationClip path,AnimationClip stride) {
        string file=Dir+"Road.controller";
        var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
        if(!ctrl)ctrl=AnimatorController.CreateAnimatorControllerAtPath(file);
        if(ctrl.layers.Length<2)ctrl.AddLayer("Stride");
        var layers=ctrl.layers;
        for(int i=0;i<2;i++){
            var layer=layers[i];layer.defaultWeight=1;var machine=layer.stateMachine;
            AnimatorState state=machine.defaultState;
            if(!state)state=machine.AddState(i==0?"Travelling":"Footfall");
            state.motion=i==0?path:stride;state.writeDefaultValues=false;
            machine.defaultState=state;EditorUtility.SetDirty(state);EditorUtility.SetDirty(machine);
        }
        ctrl.layers=layers;EditorUtility.SetDirty(ctrl);return ctrl;
    }
    public static void Place(Transform parent,Vector3[] edo){
        if(edo==null||edo.Length<6||edo[edo.Length-1].z-edo[0].z<14) {
            Debug.LogWarning("Edo pack train needs a south-to-north road centreline.");return;
        }
        if(!AssetDatabase.IsValidFolder("Assets/Hida"))AssetDatabase.CreateFolder("Assets","Hida");
        if(!AssetDatabase.IsValidFolder("Assets/Hida/Horse"))AssetDatabase.CreateFolder("Assets/Hida","Horse");
        const string label="Kaido - packhorse and groom";
        var previous=parent?parent.Find(label):null;
        if(previous)UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root=Node(parent,label);
        Bounds bounds=new Bounds(edo[0],Vector3.zero);foreach(var p in edo)bounds.Encapsulate(p);
        root.position=bounds.center;root.rotation=Quaternion.identity;
        var m=new Model{root=root};
        Transform h=Node(root,"Uma"),g=Node(root,"Mago");
        Horse(m,h);Groom(m,g);
        foreach(string name in new[]{"Halter","Lead"}){
            m.Bone(root,name);m.Rod(7,Vector3.zero,-U*.43f,.011f,.011f,5);
        }
        var close=new Model{root=root,reuse=true};
        HorseNear(close,h);GroomNear(close,g);
        close.Bone(root,"Halter");close.Tether(true);
        close.Bone(root,"Lead");close.Tether(false);
        if(!close.bones.SequenceEqual(m.bones))throw new System.InvalidOperationException("Caravan rig mismatch");
        var dyes=Cloth();
        var bound=new Bounds(P(0,1,0),bounds.size+P(8,6,8));
        var near=close.Bind(Node(h,"Near"),"MagoNear.asset",dyes,bound);
        var far=m.Bind(Node(h,"Road"),"Mago.asset",dyes,bound);
        // Uma follows the path. The stationary route centre would switch
        // detail according to distance from the road midpoint, not the horse.
        var lod=h.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.172f,new Renderer[]{near}),new LOD(0f,new Renderer[]{far})});
        lod.localReferencePoint=P(0,1,.91f);lod.size=3.9f;
        var path=new Course(edo);
        int count=RoundToInt(path.Length/1.249f);
        var stride=Walk(root,h,g,path.Length/count);
        var travel=PathClip(root,h,g,path,count);
        var animator=root.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController=Controller(travel,stride);
        animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
        AssetDatabase.SaveAssets();
        Debug.Log($"Edo horse and groom: {near.sharedMesh.triangles.Length/3} / {far.sharedMesh.triangles.Length/3} tris, {m.bones.Count} joints, one active LOD, {count} strides in {travel.length:F1}s.");
    }
}

