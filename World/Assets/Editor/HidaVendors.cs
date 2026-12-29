// HidaWalkers partial, Editor only. Requires HidaShopkeepers.cs.
// After HidaWalkers.Place call HidaWalkers.PlaceVendors(parent, plan).
using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class HidaWalkers
{
    const string Vendors = "Hida Morning Sellers";
    sealed class Seller
    {
        public int number;
        public string stall;
        public Shop info;
        public Seller(int number,float x,float z,float yaw,Job pose,int id,float height,float period,
                      float reach,float glance,int cloth,int apron,int skin,int hair)
        {
            this.number=number;
            stall="Stall_"+number.ToString("D2");
            info=new Shop(stall,x,z,yaw,pose,id,height,period,reach,glance,cloth,apron,skin,hair);
        }
    }
    // Names follow the collider keys, not walker indices. Pose selects the IK
    // timing, tilt and gaze only. Products are selected by actual stall number.
    static readonly Seller[] Sellers={
        new Seller(4, .052f,1.444f,-2f, Job.Lacquer,4,1.028f, 8.24f,.112f, 26f,0x716244,0x323c45,0xab7553,0x8d8375),
        new Seller(6,  .096f,1.443f, 3f, Job.Coffee, 6,.951f,  7.38f,.139f,-31f,0x7e4140,0x425360,0xd2a37d,0x4a3026),
        new Seller(16, .079f,1.437f,-3f, Job.Towels, 1,.933f,  9.75f,.144f, 24f,0x586254,0xc19a60,0xc18b68,0xb3a397),
        new Seller(11,.078f,1.447f, 4f, Job.Zaru,   2,.978f,  6.89f,.127f,-20f,0x4d5b73,0x8e4638,0xd99b75,0x251e19),
        new Seller(21,.068f,1.429f,-2f, Job.Parcel, 7,1.038f, 7.83f,.128f, 35f,0xb99167,0x525e44,0xc68861,0x302724),
        new Seller(10,.042f,1.442f,3f, Job.Soba,   5,.992f,  7.14f,.144f,-26f,0xbfb595,0x48516a,0xc7986e,0x463127)
    };

    partial class Rig
    {
        void VendorCap(Shop s,bool near)
        {
            int hat=index==5?0xb88d53:index==7?0xe6d8b6:index==4?0x415160:s.coat;
            int n=near?12:7;
            void Hat(int color,params Ring[] rings)=>Loft(head,color,Vector3.zero,Quaternion.identity,n,rings);
            if(index==5){
                // Sun-faded straw hat and narrow cotton hat band.
                Hat(hat,R(.139f,.203f,.196f),R(.153f,.202f,.195f),R(.18f,.116f,.126f),
                    R(.254f,.095f,.102f),R(.265f,.079f,.086f));
                if(near){
                    Hat(s.dye,R(.183f,.116f,.128f),R(.203f,.112f,.123f));
                    Hat(0x725530,R(.14f,.205f,.198f),R(.146f,.205f,.198f));
                }
            }else if(index==4){
                // Grey hair above an indigo hachimaki.
                Hat(hat,R(.141f,.098f,.115f),R(.168f,.098f,.114f));
                if(near)for(int j=-1;j<=1;j+=2)
                    Band(head,hat,P(0,.155f,-.108f),P(.064f*j,.05f,-.126f),.013f,.008f,5);
            }else if(index==7){
                Hat(hat,R(.157f,.102f,.114f),R(.214f,.111f,.126f,.015f),R(.258f,.082f,.095f));
                if(near){
                    Hat(s.dye,R(.149f,.103f,.116f),R(.166f,.103f,.116f));
                    Loft(head,hat,P(0,.154f,.11f),Quaternion.Euler(8,0,0),8,
                         R(-.005f,.099f,.077f),R(.006f,.099f,.077f));
                }
            }else{
                // Tied kerchief or a swept-back bun with a printed headband.
                int kerchief=index==2?0x354664:index==6?0x974c43:s.hair;
                Hat(kerchief,R(.145f,.1f,.116f),R(.21f,.098f,.107f,-.014f),R(.259f,.058f,.072f,-.018f));
                Hat(index==1?0x8c5047:0xdbbd94,R(.147f,.103f,.119f),R(.158f,.103f,.119f));
                if(near){
                    O(head,kerchief,0,.132f,-.117f,.068f,.061f,.057f,7);
                    for(int j=-1;j<=1;j+=2){
                        Band(head,kerchief,P(0,.134f,-.166f),P(j*.068f,.075f,-.142f),.019f,.008f,5);
                        if(index==6)Band(head,s.dye,P(j*.095f,.15f,.043f),P(j*.095f,.016f,-.031f),.012f,.022f,6);
                    }
                }
            }
        }

        void VendorPortrait(Shop s,bool near)
        {
            bool senior=index==1||index==4;
            int skinTone=s.skin;
            int hair=s.hair,brow=Mix(hair,0x4a362e,senior?54:19);
            float jaw=.062f+.003f*((index+2)%5);
            float cheek=.081f+.002f*(index%4);
            float eye=.0295f+.00125f*(index%5);
            float nose=.012f+.0012f*(index%3);
            // Low-cost face at 3-8 m, using the same animated lids as walkers.
            if(near){
                Loft(head,skinTone,Vector3.zero,Quaternion.identity,14,
                    R(-.01f,.032f,.054f,.036f),R(.018f,jaw,.079f,.023f),R(.042f,jaw+.006f,.089f,.016f),
                    R(.064f,cheek,.097f,.012f),R(.093f,.086f,.099f,.007f),
                    R(.13f,.089f,.103f,.005f),R(.187f,.084f,.095f),R(.231f,.058f,.07f));
                Loft(head,skinTone,P(0,.074f,.106f),Quaternion.identity,7,
                     R(-.021f,nose,.009f),R(-.012f,nose,.016f),R(.029f,.006f,.003f,-.003f));
                int mouth=Mix(0x813b33,skinTone,index==6?25:39);
                for(int j=-1;j<=1;j+=2){
                    int dark=0x392721;
                    float x=eye*j;
                    O(head,skinTone,j*.084f,.078f,.004f,.014f,.029f,.016f,6);
                    O(head,hair,j*.074f,.128f,-.009f,.02f,.052f,.049f,6);
                    Band(head,brow,P(j*.017f,.111f,.107f),P(j*.052f,.112f+.002f*(index%4),.088f),.003f,.003f,5);
                    Band(head,mouth,P(0,.034f,.106f),P(.021f*j,.034f+.0015f*(index%4),.1f),.0024f,.002f,5);
                    Loft(eyes,0xe6d4ba,P(x,0,.001f),Quaternion.Euler(0,j*20,0),6,
                         R(-.003f,.011f,.002f),R(.001f,.015f,.003f),R(.005f,.009f,.002f));
                    Band(eyes,dark,P(x,-.003f,.003f),P(x,.005f,.003f),.0045f,.003f,6);
                    Band(eyes,dark,P(x-j*.012f,.003f,.006f),P(x+j*.015f,.005f,-.003f),.0015f,.0014f,5);
                    if(senior){
                        int line=Mix(skinTone,0x5f3930,33);
                        Band(head,line,P(j*.018f,.051f,.106f),P(j*.029f,.032f,.096f),.0014f,.0014f,4);
                        Band(head,line,P(j*.025f,.082f,.104f),P(j*.047f,.08f,.093f),.001f,.001f,4);
                    }
                    if(index==4){
                        Vector3 Rim(float a)=>P(j*(.033f+.025f*Mathf.Cos(a)),.091f+.017f*Mathf.Sin(a),.115f);
                        for(int k=0;k<8;k++)Band(head,0x493f36,Rim(k*.7854f),Rim((k+1)*.7854f),.002f,.002f,4);
                        Band(head,brow,P(.058f*j,.096f,.115f),P(.089f*j,.087f,.006f),.002f,.002f,4);
                        Band(head,brow,P(.008f*j,.097f,.115f),P(0,.099f,.119f),.002f,.002f,4);
                    }
                    if(index==5)Band(head,hair,P(0,.046f,.107f),P(.02f*j,.042f,.103f),.004f,.004f,5);
                }
            } else {
                Loft(head,skinTone,Vector3.zero,Quaternion.identity,7,
                    R(0,.049f,.062f,.025f),R(.075f,cheek,.1f,.013f),R(.158f,.09f,.099f),R(.211f,.063f,.073f));
                for(int j=-1;j<=1;j+=2)
                    Band(head,brow,P(.016f*j,.097f,.106f),P(.05f*j,.095f,.092f),.005f,.005f,4);
            }
            Loft(head,hair,Vector3.zero,Quaternion.identity,near?10:6,
                 R(.047f,.073f,.045f,-.065f),R(.142f,.092f,.089f,-.032f),R(.164f,.097f,.114f),R(.232f,.069f,.085f));
            VendorCap(s,near);
        }

        void VendorGoods(Shop s,bool near)
        {
            // The wood-turner rotates his own lacquer bowl under the canopy.
            if(index==4){Goods(s,near);return;}
            int n=near?9:6;
            float r=s.reach;
            int timber=index==7?0x906243:0xaf824c;
            if(index==2){
                Loft(work,timber,Vector3.zero,Quaternion.identity,n,
                     R(-.024f,r-.031f,.076f),R(.018f,r,.099f));
                if(near)Band(work,0x6a4837,P(0,.016f,0),P(0,.024f,0),r+.002f,.101f,n);
            }else{
                Stock(timber,0,-.018f,0,2*r,.019f,.169f);
                for(int j=-1;j<=1;j+=2){
                    Stock(0x966035,0,.002f,j*.081f,2*r,.034f,.009f);
                    if(near)Stock(timber,j*(r-.005f),0,0,.01f,.042f,.155f);
                }
            }
            if(index==7){
                for(int j=-1;j<=1;j+=2){
                    float x=j*.06f;
                    Band(work,j>0?0x822c25:0xa16f34,P(x,-.01f,0),P(x,.111f,0),.049f,.049f,n);
                    Band(work,0xa7864b,P(x,.111f,0),P(x,.127f,0),.051f,.051f,n);
                    if(near){
                        Band(work,0xe3d3b1,P(x,.021f,0),P(x,.079f,0),.05f,.05f,n);
                        Stock(0x8d372f,x,.051f,.049f,.021f,.033f,.003f);
                    }
                }
            }else if(index==6){
                for(int j=0;j<(near?5:3);j++){
                    float x=(j%3-1)*.064f+(j>=3? .03f:0),y=j>=3? .066f:.019f;
                    Band(work,0xc86d29,P(x,y,-.063f),P(x,y+.008f,.061f),.032f,.032f,near?7:4);
                    Band(work,0x526134,P(x,y+.004f,-.058f),P(x-.012f,y+.06f,-.092f),.016f,.016f,5);
                }
            }else{
                for(int j=0;j<(near?5:3);j++){
                    float x=(j%3-1)*.081f+(j>=3? .039f:0),z=j>=3?-.037f:.027f;
                    if(index==2){
                        Band(work,0xd9c59f,P(x,.022f,z),P(x,.069f,z),.016f,.016f,5);
                        Loft(work,0x72503d,P(x,.069f,z),Quaternion.identity,near?7:4,
                             R(-.005f,.041f,.041f),R(.014f,.037f,.037f),R(.026f,.017f,.017f));
                    }else{
                        int fruit=index==1?(j==1?0x5c773f:0xb4392a):(j==2?0xc19e3f:0x8e3029);
                        Loft(work,fruit,P(x,.031f,z),Quaternion.identity,near?7:4,
                             R(-.04f,.019f,.021f),R(.005f,.041f,.04f),R(.041f,.022f,.02f));
                        if(near)Band(work,0x4c6030,P(x,.068f,z),P(x+.018f,.083f,z+.012f),.008f,.006f,4);
                    }
                }
            }
        }

        public Mesh SellerMesh(Shop s,bool near)
        {
            coords.Clear();uv.Clear();skin.Clear();tris.Clear();
            int n=near?8:5;
            void Body(Transform t,int color,params Ring[] rings)=>
                Loft(t,color,Vector3.zero,Quaternion.identity,n,rings);
            // Fixed slat board spans the 49-88 mm drop from the authored
            // trestle datum to the graded earth. No additional collision.
            void Board(float x,float y,float z,float w,float h,float d,int col){
                float scale=s.height;
                Loft(hip,col,P(x/scale,y/scale-.865f,z/scale),Quaternion.identity,4,
                    R(-h*.5f/scale,w*.707107f/scale,d*.707107f/scale),
                    R(h*.5f/scale,w*.707107f/scale,d*.707107f/scale));
            }
            if(near){
                for(int j=-2;j<=2;j++)
                    Board(0,-.011f,.05f+j*.096f,.60f,.022f,.093f,j%2==0?0x735339:0x815e42);
                for(int j=-1;j<=1;j++)Board(.204f*j,-.075f,.05f,.051f,.106f,.473f,0x59402e);
            }else Board(0,-.06f,.05f,.60f,.12f,.48f,0x75563b);
            int trousers=Mix(s.dye,0x212126,61);
            int border=Mix(s.dye,0xf5dfb7,46);
            int apron=s.dye;
            float drop=index==1? .324f:index==4? .188f:.258f;
            Body(hip,apron,R(-drop,.205f,.174f),R(.02f,.178f,.133f),R(.149f,.166f,.136f));
            Body(chest,s.coat,R(-.076f,.157f,.115f),R(.181f,.173f,.117f),
                 R(.341f,.208f,.095f),R(.402f,.085f,.075f));
            Body(chest,s.skin,R(.397f,.056f,.052f),R(.499f,.05f,.052f));
            Body(chest,border,R(.386f,.088f,.082f),R(.417f,.073f,.066f));
            Body(hip,border,R(.098f,.18f,.146f),R(.128f,.179f,.145f));
            if(index!=4&&index!=6){
                Loft(chest,apron,P(0,0,.12f),Quaternion.identity,4,
                     R(-.032f,.176f,.019f),R(.226f,.144f,.014f));
                for(int j=-1;j<=1;j+=2)
                    Band(chest,apron,P(j*.08f,.22f,.12f),P(j*.086f,.398f,.063f),.016f,.012f,5);
            }else{
                Band(chest,border,P(-.074f,.401f,.055f),P(.051f,.229f,.114f),.016f,.01f,5);
                Band(chest,border,P(.074f,.401f,.055f),P(-.092f,.156f,.112f),.016f,.01f,5);
            }
            if(near){
                Body(hip,border,R(-drop,.209f,.177f),R(-drop+.012f,.208f,.177f));
                for(int j=-1;j<=1;j+=2){
                    Band(hip,border,P(0,.12f,-.137f),P(j*.058f,.018f,-.146f),.014f,.009f,5);
                    Band(hip,border,P(.035f*j,.078f,.146f),P(.014f*j,.046f,.149f),.008f,.007f,5);
                }
                if(index==6||index==7)for(int k=0;k<5;k++){
                    float y=.14f+k*.037f;
                    Band(chest,border,P(.096f,y,.108f),P(.127f,y,.088f),.004f,.004f,4);
                }
                if(index==1||index==4)for(int j=-1;j<=1;j+=2)
                    Band(hip,0xcfb997,P(j*.096f,-drop+.043f,.145f),P(0,-drop+.043f,.171f),.005f,.005f,4);
            }
            for(int i=0;i<2;i++){
                int j=i*2-1;
                Body(leg[i],trousers,R(-.426f,.066f,.068f),R(.025f,.091f,.097f));
                Body(shin[i],trousers,R(-.37f,.058f,.063f),R(.032f,.071f,.078f));
                Body(foot[i],0x443935,R(-.075f,.064f,.137f,.056f),R(-.022f,.062f,.134f,.055f),R(.032f,.052f,.075f));
                Body(arm[i],s.coat,R(-.344f,.061f,.069f),R(-.025f,.073f,.071f),R(.043f,.046f,.043f));
                Body(forearm[i],s.coat,R(-.23f,.044f,.05f),R(.031f,.063f,.07f));
                Body(forearm[i],border,R(-.253f,.049f,.052f),R(-.207f,.052f,.057f));
                Body(forearm[i],s.skin,R(-.352f,.017f,.033f),R(-.31f,.026f,.041f),R(-.24f,.021f,.025f));
                if(near){
                    for(int k=-1;k<=1;k++){
                        float z=.019f*k;
                        Band(forearm[i],s.skin,P(.003f*j,-.322f,z),P(-.019f*j,-.379f+Mathf.Abs(k)*.012f,z),.009f,.01f,5);
                    }
                    Band(forearm[i],s.skin,P(0,-.276f,.021f),P(-.034f*j,-.329f,.034f),.012f,.014f,5);
                    if(index==6||index==1)for(int k=0;k<3;k++){
                        float y=-.095f-.051f*k;
                        Body(arm[i],border,R(y,.073f,.074f),R(y+.007f,.073f,.074f));
                    }
                }
            }
            VendorPortrait(s,near);
            VendorGoods(s,near);
            string name=s.File+(near?"_L0":"_L1");
            var mesh=new Mesh{name=name};
            mesh.SetVertices(coords);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
            mesh.boneWeights=skin.ToArray();
            var bind=new Matrix4x4[bones.Count];
            for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*walk.localToWorldMatrix;
            mesh.bindposes=bind;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return Store(mesh,name+".asset");
        }
    }

    static void CheckSeller(Rig r,Shop s,Mesh mesh,AnimationClip clip)
    {
        // Same volumes as check_vendors.py, including the underfoot slats.
        var source=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes;
        var skin=new Matrix4x4[bind.Length];
        int count=Mathf.CeilToInt(clip.length*16);
        for(int k=0;k<=count;k++){
            clip.SampleAnimation(r.root.gameObject,clip.length*k/count);
            for(int i=0;i<bind.Length;i++)
                skin[i]=r.walk.worldToLocalMatrix*r.bones[i].localToWorldMatrix*bind[i];
            for(int i=0;i<source.Length;i++){
                Vector3 p=s.height*skin[weights[i].boneIndex0].MultiplyPoint3x4(source[i]);
                if(Mathf.Abs(p.x)>.40f || p.y<-.14f || p.y>1.93f || p.z<-.224f ||
                   p.z>(p.y<1.04f? .37f:.61f)){
                    Debug.LogWarning(s.key+" check seller clearance at "+k+" : "+p.ToString("F4"));
                    return;
                }
            }
        }
    }

    static void PutSeller(Transform group,Seller seller,Mizunose.Hit box,Material mat,bool check)
    {
        var s=seller.info;
        var r=new Rig(group,s.File,s.id,false);
        r.pack=r.bag=false;
        r.work=Child(r.walk,"Offer");
        for(int i=0;i<2;i++){
            int side=2*i-1;
            r.leg[i].localPosition+=P(side*(.008f+.003f*(s.id%4)),0,side*.015f*(s.id%5-2));
            r.foot[i].localRotation=Quaternion.Euler(0,side*(5+(s.id+i*4)%10),0);
        }
        var a=r.SellerMesh(s,true);
        var b=r.SellerMesh(s,false);
        var clip=Service(r,s);
        if(check){
            CheckSeller(r,s,a,clip);
            CheckSeller(r,s,b,clip);
        }
        var baseQ=Quaternion.Euler(0,box.yaw,0);
        Vector3 stand=Mizunose.V(box.pos)+baseQ*P(s.x,-.54f,s.z-.96f);
        r.root.SetPositionAndRotation(stand,baseQ*Quaternion.Euler(0,180+s.yaw,0));
        r.walk.localScale=Vector3.one*s.height;
        SkinnedMeshRenderer Draw(string tag,Mesh mesh){
            var skin=Child(r.walk,tag).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.bones=r.bones.ToArray();skin.rootBone=r.hip;
            skin.localBounds=new Bounds(P(0,.036f,.18f),P(1,2.24f,1.08f));
            skin.quality=SkinQuality.Bone1;skin.sharedMaterial=mat;
            skin.updateWhenOffscreen=false;
            return skin;
        }
        var lod=r.walk.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.179f,new Renderer[]{Draw("Near",a)}),
                          new LOD(.043f,new Renderer[]{Draw("Aisle",b)})});
        lod.localReferencePoint=P(0,.87f,.125f);lod.size=1.83f;
        string path=Folder+"/"+s.File+".controller";
        var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(!ctrl)ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
        var graph=ctrl.layers[0].stateMachine;
        var state=graph.defaultState;
        if(!state)state=graph.AddState("Morning trade");
        graph.defaultState=state;
        state.motion=clip;
        state.cycleOffset=Mathf.Repeat(.07f+.237f*seller.number,1);
        EditorUtility.SetDirty(state);EditorUtility.SetDirty(graph);EditorUtility.SetDirty(ctrl);
        var animator=r.root.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController=ctrl;animator.applyRootMotion=false;
        animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
        clip.SampleAnimation(r.root.gameObject,state.cycleOffset*clip.length);
        Debug.Log("MIZUNOSE vendor "+seller.stall+" triangles "+a.GetIndexCount(0)/3+" / "+b.GetIndexCount(0)/3);
    }

    public static void PlaceVendors(Transform parent,Mizunose.Plan plan,bool check=true)
    {
        if(!parent || plan==null)throw new ArgumentException("Missing resident parent or layout");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Cloth.mat");
        if(!mat)throw new InvalidOperationException("Build the HidaWalkers palette first.");
        var old=parent.Find(Vendors);
        var group=Child(parent,Vendors+" building");
        try{
            foreach(var seller in Sellers){
                var b=Array.Find(plan.hits,h=>h.group==seller.stall);
                if(b==null || (Mizunose.V(b.size)-P(2.96f,1.06f,2.03f)).sqrMagnitude>.00001f)
                    throw new InvalidOperationException("Review vendor counter "+seller.stall);
                PutSeller(group,seller,b,mat,check);
            }
            AssetDatabase.SaveAssets();
        }catch{
            UnityEngine.Object.DestroyImmediate(group.gameObject);
            throw;
        }
        if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        group.name=Vendors;
    }
}
