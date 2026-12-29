// Hida Kaido | original pedestrian rigs and baked looping walks.
// Editor only. No scripts on generated actors. Re-run HidaWalkers.Place to rebuild.
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System;
using System.Collections.Generic;

public static partial class HidaWalkers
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
        // Unity's generic object copy can retain an earlier mesh's index or
        // skin buffer when topology changes. Rebuild the mesh in place instead.
        if(source is Mesh m && target is Mesh dst) {
            dst.Clear(false);
            dst.name=m.name;dst.indexFormat=m.indexFormat;
            dst.vertices=m.vertices;dst.uv=m.uv;
            dst.normals=m.normals;dst.tangents=m.tangents;
            dst.bindposes=m.bindposes;dst.boneWeights=m.boneWeights;
            dst.triangles=m.triangles;dst.bounds=m.bounds;
        } else EditorUtility.CopySerialized(source,target);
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
    partial class Rig {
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
        // Additional relief shares the same 14 bones, lookup texture and draw.
        // Derive colours before RGB555 quantisation to retain warm highlights.
        static int Mix(int a,int b,int p){
            int m=0;
            for(int k=0;k<24;k+=8)m|=((((a>>k)&255)*(100-p)+((b>>k)&255)*p+50)/100)<<k;
            return m;
        }
        public int Identity => (edo?5:0)+index;
        static float Fall(float x,float d){
            float t=Mathf.Clamp01(1-x*x/(d*d));return t*t;
        }
        // Dot the surface with connected strips, using separate UV islands at
        // colour changes. All draw points below are in their stated bone frame.
        void Strip(Transform t,int col,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int bone=bones.IndexOf(t);
            if(bone<0){bone=bones.Count;bones.Add(t);}
            var wt=new BoneWeight{boneIndex0=bone,weight0=1};
            var mat=walk.worldToLocalMatrix*t.localToWorldMatrix;
            int k=coords.Count;
            foreach(Vector3 p in new[]{a,b,c,d}){
                coords.Add(mat.MultiplyPoint3x4(p));skin.Add(wt);uv.Add(UV(col));
            }
            Tri(k,k+1,k+2);Tri(k,k+2,k+3);
        }
        static float Depth(float x,float y,float f,float ridge){
            float cheek=Fall(Mathf.Abs(x)-.042f,.036f)*Fall(y-.065f,.032f);
            float orbit=Fall(Mathf.Abs(x)-.033f,.027f)*Fall(y-.093f,.021f);
            float tip=Fall(x,.022f)*Fall(y-.064f,.018f);
            float bridge=Fall(x,.017f)*Fall(y-.079f,.042f);
            float lip=Fall(x,.026f)*Fall(y-.033f,.012f);
            return f+.0043f*cheek-.0048f*orbit+.015f*tip*ridge+.008f*bridge+.0029f*lip;
        }
        void Portrait(int complexion,int hair,int cloth){
            float jaw=new[]{1.06f,.915f,.96f,1.12f,1.017f,1.088f,.914f,1.096f,.952f}[Identity];
            float ridge=.96f+.066f*((Identity*7)%4);
            float cant=.0009f*((Identity*5)%4-1);
            float smile=(Identity%3-1)*.0012f+.0012f;
            int shadow=Mix(complexion,0x643b30,39), blush=Mix(complexion,0xb15942,26);
            int brow=Mix(hair,complexion,19),ink=0x372824;
            int lip=Mix(complexion,skirt?0x9e3638:0x813b2f,59);
            // Dense rings concentrate topology at the mouth, bridge and orbit.
            // The nose, philtrum, cheek and brow are continuous with the face.
            Ring[] sections={
                R(-.014f,.03f*jaw,.042f,.046f),R(.002f,.049f*jaw,.058f,.036f),
                R(.019f,.066f*jaw,.075f,.025f),R(.03f,.071f*jaw,.083f,.02f),
                R(.037f,.074f*jaw,.086f,.017f),R(.05f,.078f,.091f,.014f),
                R(.056f,.08f,.093f,.012f),R(.063f,.082f,.095f,.011f),
                R(.069f,.083f,.096f,.01f),R(.079f,.085f,.098f,.008f),
                R(.091f,.086f,.099f,.007f),R(.101f,.087f,.1f,.006f),
                R(.115f,.088f,.101f,.006f),R(.144f,.088f,.1f,.004f),
                R(.186f,.082f,.094f,.001f),R(.212f,.063f,.071f),R(.228f,.033f,.043f)
            };
            int bi=bones.IndexOf(head);
            if(bi<0){bi=bones.Count;bones.Add(head);}
            var mat=walk.worldToLocalMatrix*head.localToWorldMatrix;
            int k0=coords.Count;
            const int sides=40;
            for(int j=0;j<sections.Length;j++){
                var r=sections[j];
                for(int k=0;k<sides;k++){
                    float a=2*Mathf.PI*k/sides;
                    float x=Mathf.Sin(a)*r.x,z=Mathf.Cos(a)*r.z+r.d;
                    if(z>.024f)z=Depth(x,r.y,z,ridge);
                    coords.Add(mat.MultiplyPoint3x4(P(x,r.y,z)));
                    uv.Add(UV(complexion));
                    skin.Add(new BoneWeight{boneIndex0=bi,weight0=1});
                    if(j==0)continue;
                    int h=k0+(j-1)*sides+k,l=k0+(j-1)*sides+(k+1)%sides;
                    Tri(h,l,h+sides);Tri(h+sides,l,l+sides);
                }
            }
            int last=coords.Count-sides;
            for(int k=1;k<sides-1;k++){Tri(k0,k0+k+1,k0+k);Tri(last,last+k,last+k+1);}
            for(int s=-1;s<=1;s+=2){
                // Monolid / double-lid variation. The iris and glints are
                // animated with the existing blink so no eye parts stay open.
                float eye=.0322f*s;
                int sclera=Mix(0xe9d9c8,complexion,15);
                for(int k=0;k<10;k++){
                    float a=k*.2f-1,b=a+.2f;
                    float x1=eye+.014f*a,x2=eye+.014f*b;
                    float z1=-.0003f-.0064f*s*a-.0018f*a*a;
                    float z2=-.0003f-.0064f*s*b-.0018f*b*b;
                    float hi1=.0048f*(1-a*a)+s*cant*a,hi2=.0048f*(1-b*b)+s*cant*b;
                    float lo1=-.0034f*(1-a*a)+s*cant*a,lo2=-.0034f*(1-b*b)+s*cant*b;
                    Strip(eyes,sclera,P(x1,lo1-.0003f,z1),P(x2,lo2-.0003f,z2),P(x2,hi2+.0003f,z2),P(x1,hi1+.0003f,z1));
                    // Close the orbital rim into the face, including side views.
                    Strip(eyes,complexion,P(x1,hi1+.0014f,z1),P(x2,hi2+.0014f,z2),
                        P(x2,hi2+.0058f,z2-.0048f),P(x1,hi1+.0058f,z1-.0048f));
                    Strip(eyes,complexion,P(x1,lo1-.0047f,z1-.0048f),P(x2,lo2-.0047f,z2-.0048f),
                        P(x2,lo2-.0011f,z2),P(x1,lo1-.0011f,z1));
                    Strip(eyes,ink,P(x1,hi1,z1+.0006f),P(x2,hi2,z2+.0006f),
                        P(x2,hi2+.0016f,z2+.0008f),P(x1,hi1+.0016f,z1+.0008f));
                    Strip(eyes,shadow,P(x1,lo1-.0014f,z1-.0002f),P(x2,lo2-.0014f,z2-.0002f),
                        P(x2,lo2,z2+.0003f),P(x1,lo1,z1+.0003f));
                }
                Loft(eyes,0x493328,P(eye,.00035f,.0011f),Quaternion.Euler(0,s*23,0),9,
                    R(-.0042f,.0021f,.001f),R(-.001f,.0047f,.0015f),R(.0039f,.0042f,.001f));
                O(eyes,0x241d19,eye,.0008f,.0027f,.0029f,.0031f,.0013f,6);
                O(eyes,0xf9e7cc,eye-.0013f,.0021f,.00397f,.001f,.00086f,.00072f,5);
                Band(head,shadow,P(s*.022f,.084f,.101f),P(s*.046f,.084f,.093f),.0015f,.0014f,5);
                Band(head,brow,P(s*.017f,.112f,.106f),P(s*.036f,.115f+cant,.098f),.0032f,.0039f,6);
                Band(head,brow,P(s*.036f,.115f+cant,.098f),P(s*.058f,.11f,.082f),.0021f,.003f,6);
                O(head,blush,s*.011f,.057f,.111f,.006f,.0049f,.0054f,7);
                O(head,0x83483a,s*.0088f,.053f,.1139f,.0036f,.00125f,.002f,6);
                Band(head,lip,P(0,.0348f,.1069f),P(s*.007f,.0357f,.1061f),.0019f,.0019f,6);
                Band(head,lip,P(s*.007f,.0357f,.1061f),P(s*.02f,.0331f+smile,.1009f),.0015f,.0016f,6);
                Band(head,0x79413a,P(0,.033f,.1081f),P(s*.019f,.0326f+smile,.1016f),.00082f,.0012f,5);
                O(head,shadow,s*.091f,.081f,.013f,.0064f,.0168f,.0091f,6);
                O(head,complexion,s*.091f,.065f,.017f,.0068f,.0088f,.0077f,6);
            }
            O(head,Mix(lip,complexion,46),0,.0306f,.1056f,.0147f,.0028f,.0029f,8);
            int strand=Mix(hair,0xb79670,index==4?26:14);
            for(int j=0;j<9;j++){
                float x=(j-4)*.0163f;
                float reach=Mathf.Abs(x)/.07f;
                float z=.104f-.033f*reach*reach;
                float drop=.025f+.0031f*((j*3+Identity)%5);
                float sweep=(skirt||index==1?-.012f:.008f);
                Loft(head,j%3==0?strand:hair,P(x,.176f,z-.004f),
                    Quaternion.Euler(-14f,0,Mathf.Atan2(sweep,drop)*Mathf.Rad2Deg),6,
                    R(-drop,.0018f,.0026f),R(-drop*.49f,.011f,.0075f),R(.008f,.012f,.007f));
            }
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<4;j++){
                    float f=j/3f;
                    float x=s*(.069f+.021f*f);
                    Band(head,j==1?strand:hair,P(x,.165f,.061f-.055f*f),
                        P(x+s*.004f,.105f-.015f*f,.043f-.037f*f),.009f,.007f,6);
                    Band(head,j%2==1?hair:strand,P(s*(.029f+.015f*j),.174f,-.086f+.006f*j),
                        P(s*(.012f+.019f*j),.055f-.018f*f,-.101f+.011f*j),.012f,.009f,6);
                }
            }
            if(edo && !skirt){
                // Radial ribs follow the pitch of the wide travel hat.
                for(int j=0;j<14;j++){
                    float a=(j+.5f)*Mathf.PI/7;
                    float x=Mathf.Sin(a),z=Mathf.Cos(a);
                    Band(head,0x99703e,P(x*.057f,.277f,z*.057f),P(x*.252f,.185f,z*.252f),.0026f,.0028f,5);
                }
                Loft(head,cloth,Vector3.zero,Quaternion.identity,14,R(.253f,.112f,.112f),R(.265f,.085f,.085f));
            } else if(!edo&&(index==0 || index==3)){
                O(head,cloth,0,.249f,.016f,.012f,.007f,.013f,7);
                for(int j=-1;j<=1;j+=2){
                    Band(head,strand,P(.044f*j,.236f,.055f),P(.068f*j,.171f,.079f),.0038f,.0034f,6);
                    Band(head,cloth,P(.094f*j,.159f,.092f),P(.051f*j,.157f,.165f),.0045f,.004f,6);
                }
            }
            if(skirt || index==1){
                int knot=edo?0xa33c33:Mix(cloth,0xb24c34,40);
                for(int s=-1;s<=1;s+=2){
                    Band(head,knot,P(0,.146f,-.171f),P(s*.049f,.155f,-.154f),.014f,.009f,6);
                    Band(head,knot,P(0,.142f,-.167f),P(s*.019f,.088f,-.173f),.008f,.005f,6);
                }
                O(head,0xbf955e,0,.146f,-.179f,.012f,.012f,.008f,7);
                if(edo){
                    for(int k=0;k<5;k++){
                        float a=1.25664f*k;
                        O(head,knot,-.071f+.012f*Mathf.Cos(a),.226f+.012f*Mathf.Sin(a),-.074f,.009f,.009f,.008f,6);
                    }
                    O(head,0xe3c581,-.071f,.226f,-.082f,.006f,.006f,.006f,5);
                }
            }
        }
        void HandsAndShoes(int side,int skinTone,int cloth,int shoes,int trim,int cream){
            Transform hand=forearm[side],shoe=foot[side];
            int s=2*side-1;
            int welt=Mix(shoes,cream,34),seam=Mix(cloth,cream,32);
            bool occupied=side==1&&(bag||Identity==2||Identity==8);
            float grip=occupied? .031f:.012f+.002f*((Identity+side)%3);
            Loft(hand,skinTone,Vector3.zero,Quaternion.identity,9,
                R(-.328f,.016f,.036f,.006f),R(-.311f,.023f,.039f,.006f),
                R(-.281f,.022f,.034f,.004f),R(-.25f,.025f,.027f));
            for(int k=0;k<4;k++){
                float z=.033f-.0175f*k;
                float reach=k==1? .063f:k==3? .043f:.056f;
                Vector3 baseJoint=P(s*.004f,-.318f,z);
                Vector3 joint=P(-s*grip*.37f,-.322f-reach*.57f,z-.002f);
                Vector3 tip=P(-s*(grip+.002f*k),-.323f-reach*(occupied? .71f:1),z-.003f);
                Band(hand,skinTone,baseJoint,joint,.0096f,.0087f,6);
                Band(hand,Mix(skinTone,0xb16a54,13),joint,tip,.0083f,.0079f,6);
            }
            Band(hand,skinTone,P(-s*.01f,-.278f,.023f),P(-s*.028f,-.308f,.043f),.014f,.014f,7);
            Band(hand,skinTone,P(-s*.025f,-.305f,.043f),P(-s*.033f,-.338f,.032f),.0114f,.01f,7);
            // Rolled cuff, seam across the elbow and fine welt at the sole.
            Loft(hand,seam,Vector3.zero,Quaternion.identity,10,R(-.25f,.048f,.053f),R(-.244f,.048f,.054f));
            Band(arm[side],seam,P(s*.062f,-.095f,.023f),P(s*.059f,-.239f,.016f),.0024f,.003f,5);
            Loft(shoe,welt,Vector3.zero,Quaternion.identity,14,
                R(-.061f,.061f,.137f,.055f),R(-.055f,.063f,.138f,.055f));
            if(edo){
                for(int j=-1;j<=1;j+=2){
                    Band(shoe,0x98703d,P(j*.048f,-.033f,.048f),P(j*.006f,-.012f,.149f),.007f,.007f,6);
                    Band(shoe,trim,P(j*.044f,-.016f,.027f),P(j*.024f,.032f,-.033f),.005f,.005f,6);
                }
                Band(shin[side],0xbdaa7e,P(s*.07f,-.28f,.008f),P(s*.051f,-.317f,.056f),.004f,.005f,5);
            } else {
                for(int k=0;k<3;k++){
                    float z=.074f+k*.021f;
                    for(int j=-1;j<=1;j+=2)
                        Band(shoe,k==0?welt:cream,P(-j*.029f,.029f-.010f*k,z),P(j*.029f,.017f-.011f*k,z+.026f),.0033f,.0033f,5);
                }
                Band(shoe,trim,P(s*.024f,-.039f,-.063f),P(s*.016f,.03f,-.056f),.009f,.006f,5);
            }
        }
        void Trade(int cloth,int trim,int belt,int cream){
            int stitch=Mix(cloth,cream,38);
            int accent=new[]{0xb98643,0x485340,0x996956,0x8d4438,0x6e322c,0x854431,0xdfc18a,0x8c733a,0x94516d}[Identity];
            for(int s=-1;s<=1;s+=2){
                // Turned lapel, inset piping, a raised fold and cuff piping.
                Band(chest,stitch,P(s*.099f,.363f,.079f),P(s*.122f,.292f,.086f),.0041f,.0048f,6);
                Band(chest,Mix(cloth,0x1b1110,18),P(s*.119f,.25f,.084f),P(s*.102f,.131f,.088f),.0045f,.0041f,6);
                Band(chest,cloth,P(s*.136f,.109f,.045f),P(s*.119f,.045f,.072f),.009f,.006f,6);
                if(edo){
                    Transform sleeve=forearm[s<0?0:1];
                    for(int k=0;k<5;k++){
                        float t=k*.039f;
                        Band(sleeve,k%2==0?stitch:accent,P(s*.082f,-.187f+t,-.046f),P(s*.082f,-.169f+t,-.024f),.003f,.003f,5);
                    }
                    Band(chest,stitch,P(s*.058f,.021f,-.119f),P(s*.119f,.016f,-.089f),.006f,.004f,5);
                } else {
                    Band(chest,stitch,P(s*.055f,-.119f,.122f),P(s*.128f,-.096f,.071f),.0042f,.005f,5);
                    for(int j=0;j<3;j++){
                        float x=.041f+.015f*j;
                        Band(chest,stitch,P(x*s,.312f,.107f-.002f*j),P((x+.009f)*s,.312f,.106f-.002f*j),.0016f,.002f,4);
                    }
                }
            }
            // Woven back seam and triangular folds slope into the waistband.
            if(!pack){
                for(int j=-1;j<=1;j+=2){
                    for(int k=0;k<4;k++){
                        float dx=(.021f+.027f*k)*j;
                        float z=-.118f+.004f*k*k;
                        Band(chest,k%2==0?Mix(cloth,0x080606,18):cloth,
                            P(dx,.014f,z),P(dx*1.17f,.141f+.032f*(k%2),z+.009f),.0051f,.005f,6);
                    }
                }
                Band(chest,stitch,P(0,.109f,-.114f),P(0,.334f,-.103f),.0022f,.0022f,5);
            }
            if(edo){
                // Hand-stitched diamonds across the sash front and side panels.
                for(int j=-5;j<=5;j++){
                    float a=.20f*j;
                    float x=.162f*Mathf.Sin(a),z=.13f*Mathf.Cos(a);
                    for(int side=-1;side<=1;side+=2){
                        Band(chest,accent,P(x,-.029f,z),P(x+side*.008f,-.041f,z-side*.008f*Mathf.Sin(a)),.0022f,.0023f,4);
                        Band(chest,stitch,P(x,-.053f,z),P(x+side*.008f,-.041f,z-side*.008f*Mathf.Sin(a)),.0022f,.0023f,4);
                    }
                }
            } else {
                int cuff=Mix(trim,cloth,43);
                for(int k=0;k<3;k++){
                    float y=-.237f+.011f*k;
                    for(int j=0;j<2;j++)Loft(forearm[j],k==1?stitch:cuff,Vector3.zero,Quaternion.identity,9,
                        R(y,.049f,.055f),R(y+.004f,.049f,.055f));
                }
            }
            if(skirt){
                for(int k=0;k<18;k++){
                    float t=k*Mathf.PI/9;
                    float a=.207f*Mathf.Sin(t),b=.18f*Mathf.Cos(t);
                    Band(hip,k%3==0?accent:stitch,P(a,-.249f,b),P(.91f*a,-.142f,.865f*b),.0038f,.0038f,5);
                }
            }
            if(bag){
                // Flap seam and small buckle on the moving leather satchel.
                Band(hip,0x593d2b,P(.145f,.081f,.142f),P(.145f,-.029f,.153f),.017f,.009f,6);
                Band(hip,0xd2a15b,P(.125f,.016f,.164f),P(.166f,.016f,.164f),.006f,.007f,6);
            }
            if(Identity==0){
                // Compact rangefinder held against the pack straps.
                for(int s=-1;s<=1;s+=2)
                    Band(chest,0x4c3327,P(.071f*s,.391f,.072f),P(.067f*s,.192f,.144f),.007f,.005f,6);
                Loft(chest,0x38352f,P(0,.159f,.136f),Quaternion.identity,4,
                    R(-.043f,.108f,.039f),R(.043f,.108f,.039f));
                Band(chest,0x938776,P(-.076f,.193f,.165f),P(.076f,.193f,.165f),.009f,.008f,6);
                Band(chest,0x201f21,P(-.007f,.157f,.155f),P(-.007f,.157f,.196f),.036f,.036f,12);
                Band(chest,0x595862,P(-.007f,.157f,.197f),P(-.007f,.157f,.201f),.027f,.027f,12);
                O(chest,0x829a97,-.012f,.168f,.202f,.007f,.004f,.002f,5);
            } else if(Identity==1){
                // Cloth shopping pouch with folded greens, tied at the stem.
                O(hip,accent,-.131f,-.026f,.101f,.084f,.115f,.069f,9);
                Band(hip,0x96704b,P(-.121f,.042f,.131f),P(-.127f,.135f,.076f),.011f,.008f,6);
                for(int j=0;j<5;j++){
                    float dx=.019f*(j-2);
                    Band(hip,0xb1b278,P(-.128f,.034f,.128f),P(-.138f+dx,.11f,.147f),.009f,.008f,5);
                    Band(hip,j%2==0?0x506132:0x748344,P(-.137f+dx,.085f,.145f),P(-.13f+dx*1.6f,.136f+.025f*(j%3),.163f),.019f,.014f,7);
                }
            } else if(Identity==2||Identity==8){
                // Tied furoshiki. The right hand bends inward over the knot.
                int fabric=edo?0x794753:0x545f74;
                O(chest,fabric,.036f,.034f,.176f,.147f,.102f,.105f,11);
                for(int s=-1;s<=1;s+=2){
                    Band(chest,accent,P(.036f+s*.092f,-.013f,.234f),P(.036f,.117f,.22f),.013f,.012f,6);
                    Band(chest,fabric,P(.036f,.119f,.206f),P(.039f+s*.051f,.152f,.202f),.023f,.015f,7);
                }
                O(chest,stitch,.036f,.123f,.213f,.026f,.024f,.028f,6);
            } else if(Identity==3||Identity==7){
                // Bamboo map tube and canvas roll lashed to the pack.
                float h=edo? .298f:.323f;
                int roll=edo?0xc39a5e:0x687653;
                Band(chest,roll,P(-.162f,h,-.239f),P(.162f,h,-.239f),.061f,.061f,11);
                for(int s=-1;s<=1;s+=2){
                    Band(chest,belt,P(s*.088f,h,-.239f),P(s*.114f,h,-.239f),.065f,.065f,10);
                    Band(chest,cream,P(s*.162f,h,-.239f),P(s*.166f,h,-.239f),.037f,.037f,9);
                }
                Band(chest,0x976e3a,P(.137f,.029f,-.169f),P(.147f,.371f,-.178f),.033f,.032f,8);
                Band(chest,0x5a4837,P(.146f,.344f,-.178f),P(.148f,.377f,-.178f),.036f,.036f,8);
            } else if(Identity==4){
                // Bound purchase ledger, page edges, and a pencil.
                Loft(hip,accent,P(.14f,.064f,.101f),Quaternion.Euler(0,9,-11),4,
                    R(-.078f,.102f,.028f),R(.096f,.102f,.028f));
                Band(hip,cream,P(.077f,.155f,.099f),P(.212f,.132f,.086f),.012f,.01f,5);
                Band(hip,0xb89961,P(.173f,.082f,.115f),P(.192f,.173f,.098f),.005f,.005f,6);
            } else if(Identity==5){
                // Merchant's stacked inro and silk cord.
                Band(hip,0x765535,P(-.099f,.128f,.093f),P(-.135f,.006f,.136f),.005f,.005f,6);
                for(int k=0;k<4;k++){
                    float y=.012f-k*.024f;
                    Loft(hip,k%2==0?0x562c20:0x7f4230,P(-.134f,y,.143f),Quaternion.identity,8,
                        R(-.011f,.043f,.023f),R(.011f,.043f,.023f));
                }
                O(hip,0xc29853,-.126f,.047f,.12f,.013f,.014f,.013f,6);
            } else {
                // Folding fan tucked into the obi.
                for(int k=0;k<8;k++){
                    float a=-.49f+k*.046f;
                    Band(chest,k%2==0?accent:0x8e653a,P(-.051f,.019f,.127f),
                        P(-.051f+.171f*Mathf.Sin(a),.019f+.171f*Mathf.Cos(a),.122f),.005f,.006f,5);
                }
                O(chest,0x9b4339,-.052f,.024f,.133f,.009f,.009f,.008f,6);
            }
        }

        public Mesh Model(string label,bool persist=true)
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
                if(!edo){
                    Band(chest,0x8c7660,P(-.093f,.163f,-.271f),P(.093f,.163f,-.271f),.005f,.005f);
                    Band(chest,0xc1a983,P(.047f,.166f,-.281f),P(.061f,.127f,-.283f),.005f,.005f);
                } else {
                    for(int j=-1;j<=1;j+=2)Band(chest,0x93653d,P(j*.083f,.071f,-.266f),P(j*.082f,.227f,-.253f),.013f,.009f,7);
                }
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
                HandsAndShoes(i,skinColor,cloth,shoes,trim,cream);
            }
            Trade(cloth,trim,belt,cream);
            Portrait(skinColor,hair,cloth);
            Form(head,hair,R(.153f,.094f,.108f,.001f),R(.201f,.086f,.099f),R(.229f,.065f,.075f),R(.246f,.022f,.027f));
            O(head,hair,0,.112f,-.055f,.089f,.10f,.065f);
            for(int s=-1;s<=1;s+=2) {
                O(head,skinColor,s*.082f,.082f,.006f,.014f,.031f,.019f,7);
                O(head,hair,s*.075f,.136f,.003f,.018f,.05f,.056f);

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
            return persist?Store(mesh,label+".asset"):mesh;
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
            // Individual head tilt and gaze anticipation. Envelope vanishes
            // at both ends so the periodic clip returns to the same pose.
            float envelope=Mathf.Clamp01(Mathf.Min(t,durationAll-t)*2.4f);
            float breath=envelope*Mathf.Sin(t*(1.47f+.043f*r.Identity)+.847f*r.Identity);
            float survey=envelope*Mathf.Sin(t*(.72f+.029f*r.Identity)+1.618f*r.Identity);
            bool bundle=r.Identity==2||r.Identity==8;
            float pitch=(bundle?4.5f:r.index==4?2:0)+.88f*breath+.47f*speed*bob;
            tracks.Pose(r.head,false,t,P(pitch+Mathf.Abs(glance)*9,
                -4.3f*wave*speed+glance*26+3.2f*survey,glance*3.3f+.68f*breath));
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
                float amp=(r.bag&&i==1)?5:r.edo?11:15;
                float swingArm=wave*.96f+sway*(.09f+.036f*r.index);
                float upper=4-s*amp*swingArm*speed+.68f*breath;
                float elbow=(r.bag&&i==1?-50:-17)-5.5f*speed*(1+s*wave)-Mathf.Abs(glance)*6;
                float cross=r.bag&&i==1?-18f:-s*(3.4f+.9f*survey);
                float spread=s*(r.edo?6.5f:5.9f);
                if(bundle){
                    // Right hand over the knot, left palm below the parcel.
                    upper=i==1?9:8;
                    elbow=(i==1?-117:-80)+.69f*breath;
                    cross=i==1?-33:24;
                    spread=i==1?1:-3;
                }
                tracks.Pose(r.arm[i],false,t,P(upper,0,spread));
                tracks.Pose(r.forearm[i],false,t,P(elbow,0,cross));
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
