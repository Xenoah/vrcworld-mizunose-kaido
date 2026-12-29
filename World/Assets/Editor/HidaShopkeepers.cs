// Editor-only extension. See LifeV4/HidaWalkers.patch. No new runtime components.
// Call HidaWalkers.PlaceShops(parent,plan) after HidaWalkers.Place in Mizunose.Life.
using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class HidaWalkers
{
    const string ShopGroup = "Hida Shopkeepers";
    const float FinishedFloor = .1049f;
    enum Job { Soba, Parcel, Coffee, Ledger, Lacquer, Zaru, Towels, Tea }
    sealed class Shop
    {
        public readonly string key;
        public readonly float x,z,yaw,height,period,reach,glance;
        public readonly int id,coat,dye,skin,hair;
        public readonly Job task;
        public Shop(string key,float x,float z,float yaw,Job task,int id,
                    float height,float period,float reach,float glance,
                    int coat,int dye,int skin,int hair)
        {
            this.key=key; this.x=x; this.z=z; this.yaw=yaw; this.task=task;
            this.id=id; this.height=height; this.period=period; this.reach=reach;
            this.glance=glance; this.coat=coat; this.dye=dye; this.skin=skin; this.hair=hair;
        }
        public string File => "Host_"+key;
    }
    // The shop's +Z axis is the visitor's direction of travel, not the street.
    // Keep these coordinates in sync with the separate read-only check_space.py.
    static readonly Shop[] Shops={
        new Shop("soba60",  2.859f,3.290f,-90f, Job.Soba,   0,1.027f, 8.8f,.154f,-29f,0xe4dac1,0x334050,0xc58b65,0x322923),
        new Shop("craft64", 2.230f,10.320f,180f,Job.Parcel, 1,.953f,10.4f,.132f, 16f,0x975649,0x473632,0xe5b08e,0x36241c),
        new Shop("cafe68", -2.864f,4.937f, 90f, Job.Coffee, 2,.978f, 9.6f,.142f, 22f,0xd9c7ab,0x523f33,0xd9a680,0x211d19),
        new Shop("inn72",  -2.059f,3.860f,180f, Job.Ledger, 4,1.012f,11.3f,.152f,-20f,0x596358,0x373931,0xc49271,0x796e60),
        new Shop("craft76", 2.872f,10.365f,180f,Job.Lacquer,5,1.052f, 9.1f,.112f, 19f,0x55584a,0x905533,0xb67756,0x43372e),
        new Shop("soba84",  2.858f,5.206f,-90f, Job.Zaru,   3,.988f, 7.8f,.137f,-23f,0x3c4656,0xd1bb91,0xcc9c71,0x26211f),
        new Shop("inn88",  -3.410f,3.954f,180f, Job.Towels, 6,.938f,10.9f,.147f,-24f,0x674555,0xb79660,0xdfb590,0x201b1a),
        new Shop("cafe92", -2.861f,6.937f, 90f, Job.Tea,    8,.998f, 8.4f,.142f, 31f,0x42605a,0x463942,0xd2a278,0x543828)
    };

    partial class Rig
    {
        public Transform work;
        // Ring with four sides at 45 degrees gives square, mitred tray corners.
        void Stock(int color,float x,float y,float z,float w,float h,float d)
        {
            Loft(work,color,P(x,y,z),Quaternion.identity,4,
                R(-h*.5f,w*.707107f,d*.707107f),R(h*.5f,w*.707107f,d*.707107f));
        }
        void Goods(Shop s,bool near)
        {
            int n=near?12:7;
            const int paper=0xe5d9be, black=0x2d2422, rim=0x8a3524, straw=0xc5995e;
            switch(s.task){
                case Job.Soba:
                case Job.Coffee:
                case Job.Tea:
                    Stock(black,0,0,0,2*s.reach,.021f,.192f);
                    if(near)foreach(int side in new[]{-1,1}){
                        Stock(rim,0,.012f,side*.092f,2*s.reach,.012f,.008f);
                        Stock(rim,side*(s.reach-.004f),.012f,0,.008f,.012f,.176f);
                    }
                    if(s.task==Job.Soba){
                        Loft(work,black,P(-.026f,0,0),Quaternion.identity,n,
                            R(.01f,.048f,.048f),R(.033f,.068f,.068f),R(.102f,.094f,.094f));
                        if(near){
                            Band(work,rim,P(-.026f,.094f,0),P(-.026f,.104f,0),.096f,.096f,n);
                            Band(work,0x744629,P(-.026f,.104f,0),P(-.026f,.105f,0),.09f,.09f,n);
                            for(int j=0;j<6;j++){
                                float x=.035f*Mathf.Sin(j*2.4f)-.025f;
                                O(work,j%2==1?0x66783b:0xbfab79,x,.105f,.013f*j-.036f,.017f,.005f,.009f,6);
                            }
                            for(int j=0;j<2;j++) Stock(straw,.104f+j*.008f,.022f,0,.006f,.006f,.211f);
                        }
                    } else {
                        bool pot=s.task==Job.Tea;
                        for(int j=-1;j<=1;j+=2){
                            float x=.067f*j;
                            if(pot && j<0){
                                Loft(work,0x495351,P(x,0,0),Quaternion.identity,n,R(.01f,.04f,.04f),
                                     R(.061f,.064f,.062f),R(.109f,.043f,.041f));
                                O(work,0x635243,x,.115f,0,.044f,.011f,.044f,n);
                                Band(work,0x495351,P(x+.04f,.051f,0),P(x+.09f,.103f,0),.014f,.014f,7);
                                if(near)for(int k=0;k<7;k++){
                                    Vector3 Loop(float a)=>P(x+.055f*Mathf.Cos(a),.087f+.086f*Mathf.Sin(a),0);
                                    Band(work,straw,Loop(k*Mathf.PI/7),Loop((k+1)*Mathf.PI/7),.006f,.006f,6);
                                }
                            } else {
                                Band(work,paper,P(x,.01f,0),P(x,.018f,0),.057f,.057f,n);
                                Loft(work,pot?0x68726e:paper,P(x,0,0),Quaternion.identity,n,
                                     R(.018f,.031f,.031f),R(.085f,.042f,.042f));
                                Band(work,pot?0x6e6731:0x4f2e1a,P(x,.085f,0),P(x,.086f,0),.037f,.037f,n);
                                if(near&&!pot)for(int k=0;k<6;k++){
                                    Vector3 Handle(float a)=>P(x+j*(.033f+.024f*Mathf.Sin(a)),.053f+.021f*Mathf.Cos(a),0);
                                    Band(work,paper,Handle(k*Mathf.PI/6),Handle((k+1)*Mathf.PI/6),.004f,.004f,5);
                                }
                            }
                        }
                    }
                    break;
                case Job.Parcel:
                    Stock(0xad8156,0,.021f,0,2*s.reach,.097f,.161f);
                    Stock(0x743e30,0,.021f,0,.016f,.1f,.164f);
                    Stock(0x743e30,0,.021f,0,2*s.reach+.003f,.1f,.015f);
                    if(near){
                        Stock(paper,.072f,.071f,-.033f,.079f,.002f,.037f);
                        for(int j=-1;j<=1;j+=2)
                            O(work,rim,j*.022f,.078f,-.003f,.026f,.011f,.014f,6);
                        for(int j=0;j<4;j++) Stock(black,.05f+j*.011f,.0724f,-.034f,.005f,.001f,.019f-.002f*j);
                    }
                    break;
                case Job.Ledger:
                    Stock(0x553534,0,-.007f,0,.304f,.033f,.183f);
                    for(int j=-1;j<=1;j+=2){
                        Stock(paper,.074f*j,.017f,0,.143f,.019f,.175f);
                        if(near)for(int k=-5;k<=5;k++){
                            float x=.074f*j+.011f*k;
                            Stock(0xa39680,x,.027f,0,.001f,.001f,.163f);
                            if((j+k)%3!=0)for(int t=0;t<5;t++)
                                Stock(t==4?rim:black,x-.004f,.0272f,.049f-.016f*t,.004f,.001f,.007f);
                        }
                    }
                    if(near)Band(work,0xaf7333,P(.031f,.031f,.037f),P(.131f,.032f,.069f),.004f,.004f,6);
                    break;
                case Job.Lacquer:
                    Loft(work,0x5f251e,Vector3.zero,Quaternion.identity,n,R(-.052f,.042f,.042f),
                         R(-.032f,.081f,.081f),R(.005f,.108f,.108f),R(.049f,.114f,.114f));
                    Band(work,0x271d1b,P(0,.047f,0),P(0,.051f,0),.114f,.114f,n);
                    if(near){
                        Band(work,rim,P(0,.051f,0),P(0,.052f,0),.109f,.109f,n);
                        Band(work,straw,P(0,.019f,0),P(0,.023f,0),.112f,.112f,n);
                        for(int k=0;k<5;k++)
                            O(work,straw,.014f*Mathf.Sin(k*1.257f),.001f+.014f*Mathf.Cos(k*1.257f),.108f,.008f,.008f,.003f,6);
                    }
                    break;
                case Job.Zaru:
                    Loft(work,straw,Vector3.zero,Quaternion.identity,n,R(-.012f,.119f,.119f),R(.033f,.137f,.137f));
                    Band(work,0x795032,P(0,.032f,0),P(0,.04f,0),.139f,.139f,n);
                    if(near)for(int j=-6;j<=6;j++){
                        float w=.128f*Mathf.Sqrt(1-j*j/42f);
                        Stock(j%2==0?0xab7947:straw,0,.042f,j*.019f,2*w,.006f,.013f);
                        Stock(0x986939,j*.019f,.045f,0,.003f,.003f,2*w);
                    }
                    break;
                default:
                    for(int j=0;j<3;j++){
                        Stock(j==1?0xc4bbad:paper,0,.031f*j,0,2*s.reach,.03f,.165f);
                        if(near)for(int k=0;k<2;k++)
                            Stock(0x6f4942,.095f+.009f*k,.031f*j+.001f,0,.004f,.031f,.166f);
                    }
                    break;
            }
        }

        public Mesh Keeper(Shop s,bool near)
        {
            coords.Clear();skin.Clear();tris.Clear();uv.Clear();
            int n=near?12:7;
            void Body(Transform t,int col,params Ring[] rings)=>
                Loft(t,col,Vector3.zero,Quaternion.identity,n,rings);
            const int hem=0xd9c9a3, sole=0x39332f;
            bool inn=s.task==Job.Ledger||s.task==Job.Towels;
            bool chef=index==0||index==3;
            int trousers=inn?s.coat:Mix(0x353439,s.dye,30);
            int edge=Mix(s.dye,hem,44);
            Body(hip,trousers,R(-.092f,.158f,.117f),R(.075f,.166f,.122f),R(.144f,.146f,.105f));
            if(near)Yoke(s,false);
            else Body(chest,s.coat,R(-.145f,.17f,.129f),R(.034f,.147f,.11f),R(.203f,.173f,.121f),
                 R(.342f,.2f,.097f),R(.386f,.137f,.085f),R(.408f,.072f,.067f));
            Body(chest,s.skin,R(.388f,.057f,.052f),R(.502f,.052f,.052f,.011f));
            Body(chest,hem,R(.393f,.083f,.088f),R(.421f,.073f,.071f));
            // Tied waist, cross-front collar and an apron cut to each trade.
            if(inn){
                Body(hip,s.coat,R(-.374f,.195f,.16f),R(-.087f,.185f,.153f),R(.162f,.169f,.134f));
                Body(chest,s.dye,R(-.07f,.18f,.141f),R(.052f,.163f,.136f));
                Band(chest,hem,P(-.06f,.411f,.058f),P(.068f,.227f,.115f),.019f,.012f,7);
                Band(chest,hem,P(.065f,.416f,.054f),P(-.098f,.166f,.111f),.019f,.012f,7);
                if(near){
                    Band(chest,s.dye,P(.086f,.396f,.061f),P(-.091f,.106f,.109f),.022f,.012f,7);
                    Body(chest,edge,R(-.025f,.181f,.143f),R(-.017f,.18f,.143f));
                    O(chest,edge,0,-.019f,.145f,.027f,.013f,.01f,6);
                }
            } else {
                float length=chef? .28f:s.task==Job.Lacquer? .176f:.33f;
                Body(hip,s.dye,R(-length,.204f,.162f),R(-.017f,.184f,.149f),R(.153f,.175f,.143f));
                Body(hip,edge,R(.105f,.181f,.146f),R(.135f,.179f,.145f));
                Loft(chest,s.dye,P(0,0,.122f),Quaternion.identity,4,
                    R(-.046f,.185f,.026f),R(.224f,.143f,.016f));
                for(int j=-1;j<=1;j+=2)
                    Band(chest,s.dye,P(j*.075f,.22f,.123f),P(j*.09f,.399f,.062f),.016f,.011f,6);
                if(near){
                    Body(hip,edge,R(-length,.207f,.165f),R(-length+.009f,.206f,.165f));
                    Body(hip,edge,R(-length+.018f,.206f,.165f),R(-length+.022f,.206f,.165f));
                    Band(chest,edge,P(-.1f,.217f,.136f),P(.1f,.217f,.136f),.002f,.002f,5);
                    for(int j=-1;j<=1;j+=2){
                        Band(hip,s.dye,P(0,.128f,-.142f),P(j*.094f,.062f,-.146f),.018f,.01f,6);
                        O(chest,0xad8457,j*.078f,.202f,.137f,.006f,.006f,.004f,5);
                    }
                    // Pen in the joiner's canvas pocket and a woven name strip.
                    if(index==5)Band(chest,0xc19357,P(.046f,.096f,.142f),P(.058f,.246f,.134f),.005f,.005f,6);
                    Loft(chest,edge,P(-.044f,.15f,.139f),Quaternion.identity,4,
                        R(-.014f,.047f,.003f),R(.014f,.047f,.003f));
                    for(int j=0;j<4;j++)
                        Band(chest,s.dye,P(-.064f+.011f*j,.145f,.142f),P(-.064f+.011f*j,.155f,.142f),.0022f,.002f,4);
                }
            }
            for(int i=0;i<2;i++){
                int d=2*i-1;
                Body(leg[i],trousers,R(-.425f,.061f,.069f),R(-.29f,.069f,.082f),R(-.035f,.087f,.095f),R(.026f,.082f,.084f));
                Body(shin[i],trousers,R(-.367f,.059f,.07f),R(-.192f,.071f,.079f),R(.024f,.063f,.071f));
                Body(foot[i],sole,R(-.075f,.062f,.138f,.055f),R(-.051f,.064f,.14f,.05f));
                Body(foot[i],inn?hem:0x534037,R(-.054f,.061f,.133f,.054f),R(.007f,.059f,.11f,.034f),R(.045f,.053f,.064f));
                if(near){
                    ServerSleeve(s,i,s.dye);
                    ServerShoes(i,sole,hem,s.dye);
                }else{
                    Body(arm[i],s.coat,R(-.339f,.059f,.064f),R(-.158f,.066f,.071f),R(.015f,.068f,.069f),R(.049f,.035f,.035f));
                    Body(forearm[i],s.coat,R(-.241f,.046f,.05f),R(-.114f,.053f,.061f),R(.029f,.061f,.068f));
                    Body(forearm[i],s.dye,R(-.254f,.048f,.055f),R(-.213f,.051f,.057f));
                    Body(forearm[i],s.skin,R(-.375f,.016f,.029f),R(-.306f,.025f,.038f),R(-.238f,.021f,.025f));
                }
                if(near && index==4){
                    for(int k=0;k<10;k++){
                        Vector3 Rim(float a)=>P(d*(.033f+.026f*Mathf.Cos(a)),.092f+.018f*Mathf.Sin(a),.114f);
                        Band(head,0x58493b,Rim(k*.62832f),Rim((k+1)*.62832f),.0017f,.0018f,4);
                    }
                    Band(head,0x58493b,P(d*.059f,.097f,.114f),P(d*.089f,.092f,.003f),.002f,.002f,5);
                    Band(head,0x58493b,P(d*.01f,.097f,.114f),P(0,.099f,.117f),.002f,.002f,5);
                }
            }
            if(near)ServerFace(s,false);
            else {
                Body(head,s.skin,R(-.01f,.044f,.063f,.028f),R(.054f,.08f,.095f,.012f),
                    R(.139f,.089f,.103f,.008f),R(.211f,.064f,.073f));
                for(int j=-1;j<=1;j+=2)
                    Band(head,s.hair,P(j*.018f,.097f,.106f),P(j*.048f,.096f,.092f),.005f,.005f,4);
            }
            Body(head,s.hair,R(.153f,.094f,.108f),R(.205f,.087f,.099f),R(.245f,.035f,.042f));
            O(head,s.hair,0,.119f,-.056f,.09f,.107f,.064f,near?10:6);
            if(near)for(int j=-1;j<=1;j+=2){
                O(head,s.skin,j*.083f,.083f,.007f,.014f,.03f,.02f,7);
                O(head,s.hair,j*.08f,.132f,.003f,.017f,.048f,.057f,7);
                if(index==5)Band(head,s.hair,P(0,.045f,.107f),P(j*.022f,.039f,.101f),.006f,.005f,6);
            }
            if(chef){
                Body(head,s.coat,R(.151f,.099f,.114f),R(.213f,.093f,.108f),R(.253f,.083f,.092f));
                Body(head,s.dye,R(.149f,.101f,.116f),R(.168f,.101f,.116f));
                O(head,s.dye,0,.155f,.101f,.097f,.011f,.077f,near?10:6);
            } else if(skirt||index==1){
                O(head,s.hair,0,.147f,-.118f,.065f,.073f,.06f,near?10:6);
                if(index==6) Band(head,edge,P(-.081f,.16f,-.128f),P(.086f,.197f,-.132f),.005f,.005f,6);
            } else if(index==5)Body(head,s.dye,R(.139f,.101f,.113f),R(.166f,.098f,.111f));
            Goods(s,near);
            if(near)ServeHands(s,false);
            string name=s.File+(near?"_L0":"_L1");
            var mesh=new Mesh{name=name};
            mesh.SetVertices(coords); mesh.SetUVs(0,uv); mesh.SetTriangles(tris,0);
            mesh.boneWeights=skin.ToArray();
            var bind=new Matrix4x4[bones.Count];
            for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*walk.localToWorldMatrix;
            mesh.bindposes=bind;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return Store(mesh,name+".asset");
        }
    }

    // Solve each upper/lower arm from a pair of grips on a common moving prop.
    // Use quaternion tracks here because a sleeve crosses the Euler pole.
    static Quaternion Sleeve(Vector3 up) =>
        Quaternion.LookRotation(Vector3.Cross(Vector3.right,up.normalized),up.normalized);
    static float Pulse(float phase,float at,float width)
    {
        float t=Mathf.Clamp01(1-Mathf.Abs(phase-at)/width);
        return t*t*(3-2*t);
    }
    static AnimationClip Service(Rig r,Shop s)
    {
        var body=new Tracks(r.root);
        int frames=Mathf.CeilToInt(s.period*16);
        var arms=new Transform[]{r.arm[0],r.forearm[0],r.arm[1],r.forearm[1]};
        var poses=new Quaternion[4,frames+1];
        for(int k=0;k<=frames;k++){
            float t=s.period*k/frames;
            float u=k==frames?0:k/(float)frames, a=u*Mathf.PI*2;
            float offer=Pulse(u,.43f+.014f*(s.id%4),.205f);
            float greet=Pulse(u,.35f,.184f), nod=Pulse(u,.397f,.082f);
            float back=Pulse(u,.785f,.145f);
            float breath=Mathf.Sin(2*a+.57f*s.id);
            float shift=Mathf.Sin(a+.74f*s.id);
            float lift=.004f*breath,forward=.354f,across=.011f*shift;
            float roll=0,yaw=0,pitch=0,bow=4+breath*.7f,look=21;
            switch(s.task){
                case Job.Soba: // Offer the bowl, wait for acknowledgement.
                    forward+=.085f*offer; lift+=.033f*offer; bow+=6*offer; look=16;
                    break;
                case Job.Parcel: // Inspect the crossing of two cords, then present.
                    yaw=13*shift;pitch=-9*back;across+=.024f*shift;
                    forward+=.081f*offer; lift+=.021f*back; bow+=4*offer; look=25;
                    break;
                case Job.Coffee:
                    across+=.047f*shift;lift+=.039f*back;
                    forward+=.061f*offer;bow+=5*nod;look=14;
                    break;
                case Job.Ledger: // Read the two pages, glance up at the entrance.
                    pitch=-24+8*greet;lift+=.063f-.025f*greet; yaw=6*shift;
                    forward-=.013f; bow+=5*(1-greet); look=27;
                    break;
                case Job.Lacquer: // Turn the bowl to inspect the lacquer in reflected light.
                    roll=11*breath; pitch=8*shift-5; yaw=21*shift;
                    lift+=.088f*back+.031f*offer;forward+=.057f*offer; look=23;
                    break;
                case Job.Zaru:
                    pitch=4*breath;roll=4*Mathf.Cos(3*a);
                    lift+=.021f*breath;forward+=.047f*back;bow+=3*back;look=19;
                    break;
                case Job.Towels:
                    bow+=12*nod;lift+=.027f-.036f*nod;forward+=.044f*nod;
                    yaw=-5*shift;look=10;
                    break;
                case Job.Tea:
                    across+=.032f*shift;forward+=.071f*offer;
                    lift+=.028f*offer;bow+=3*offer;look=18;
                    break;
            }
            // Actor coordinates are relative to the top of the actual floorboards.
            // Keep tray bottoms clear of the 1.093 m counter even for short hosts.
            var center=P(across,1.158f/s.height+lift,forward);
            var prop=P(pitch,yaw,roll);
            var chest=P(bow,4*shift+.16f*s.glance*greet,-1.6f*shift);
            float scan=s.task==Job.Ledger?6*breath:2.7f*shift;
            var face=P(look*(1-greet)+5*nod+.79f*breath,scan+s.glance*greet,1.86f*breath);
            body.Pose(r.chest,false,t,chest);
            body.Pose(r.head,false,t,face);
            body.Pose(r.work,true,t,center);
            body.Pose(r.work,false,t,prop);
            float blink=Mathf.Max(Pulse(u,.218f+s.id*.006f,.14f/s.period),
                                  Pulse(u,.682f-.008f*s.id,.132f/s.period));
            body.Blink(r.eyes,t,1-.945f*blink);
            Quaternion spine=Quaternion.Euler(chest), objectQ=Quaternion.Euler(prop);
            for(int i=0;i<2;i++){
                int side=2*i-1;
                Vector3 shoulder=P(0,1.025f,0)+spine*r.arm[i].localPosition;
                Vector3 target=center+objectQ*P(side*(s.reach+.015f),.004f,.005f);
                Vector3 d=target-shoulder;
                const float b=.311f,c=.306f;
                float len=d.magnitude;
                if(len>b+c-.001f || len<.08f)throw new InvalidOperationException(s.key+" unreachable grip");
                Vector3 pole=Vector3.ProjectOnPlane(P(.35f*side,-1,-.32f),d).normalized;
                float along=(b*b-c*c+len*len)/(2*len);
                Vector3 elbow=shoulder+d.normalized*along+pole*Mathf.Sqrt(Mathf.Max(0,b*b-along*along));
                Quaternion top=Sleeve(shoulder-elbow);
                poses[i*2,k]=Quaternion.Inverse(spine)*top;
                poses[i*2+1,k]=Quaternion.Inverse(top)*Sleeve(elbow-target);
            }
        }
        var clip=new AnimationClip{name=s.File+" service",frameRate=30};
        body.Bake(clip);
        var ids=new EditorCurveBinding[16];
        var curves=new AnimationCurve[16];
        for(int arm=0;arm<arms.Length;arm++){
            string path=AnimationUtility.CalculateTransformPath(arms[arm],r.root);
            for(int k=1;k<=frames;k++){
                Quaternion q=poses[arm,k];
                if(Quaternion.Dot(q,poses[arm,k-1])<0)poses[arm,k]=new Quaternion(-q.x,-q.y,-q.z,-q.w);
            }
            for(int c=0;c<4;c++){
                int j=4*arm+c;
                ids[j]=EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[c]);
                var keys=new Keyframe[frames+1];
                for(int k=0;k<=frames;k++){
                    int a=k>0?k-1:frames-1, b=k<frames?k+1:1;
                    float slope=(poses[arm,b][c]-poses[arm,a][c])*.5f*frames/s.period;
                    keys[k]=new Keyframe(s.period*k/frames,poses[arm,k][c],slope,slope);
                }
                curves[j]=new AnimationCurve(keys);
            }
        }
        AnimationUtility.SetEditorCurves(clip,ids,curves);
        clip.EnsureQuaternionContinuity();
        return Store(clip,s.File+".anim");
    }

    // Check the actual sampled skin against the same free volumes as check_space.py.
    // Editor validation only. No script, recording mesh or collider enters the world.
    static void CheckService(Rig r,Shop s,Mesh mesh,AnimationClip clip)
    {
        var source=mesh.vertices;
        var weight=mesh.boneWeights;
        var bind=mesh.bindposes;
        var m=new Matrix4x4[bind.Length];
        int count=Mathf.CeilToInt(clip.length*16);
        for(int k=0;k<=count;k++){
            clip.SampleAnimation(r.root.gameObject,clip.length*k/count);
            for(int i=0;i<bind.Length;i++)
                m[i]=r.walk.worldToLocalMatrix*r.bones[i].localToWorldMatrix*bind[i];
            for(int i=0;i<source.Length;i++){
                Vector3 v=s.height*m[weight[i].boneIndex0].MultiplyPoint3x4(source[i]);
                v.y+=FinishedFloor;
                if(v.y<FinishedFloor-.001f || v.y>1.997f || Mathf.Abs(v.x)>.39f ||
                   v.z<-.224f || v.z>(v.y<=1.114f? .335f:.608f)){
                    Debug.LogWarning(s.key+" check service clearance at "+k+" : "+v.ToString("F4"));
                    return;
                }
            }
        }
    }

    static void Staff(Transform group,Shop s,Vector3[] route,Material mat,bool check)
    {
        var frame=Quaternion.LookRotation(route[route.Length-1]-route[0]);
        var stand=route[0]+frame*P(s.x,FinishedFloor-.124f,5.65f+s.z);
        var r=new Rig(group,s.File,s.id,false);
        r.pack=r.bag=false;
        r.skirt=s.id==1||s.id==2||s.id==6||s.id==8;
        r.work=Child(r.walk,"Service");
        for(int i=0;i<2;i++){
            int d=2*i-1;
            r.leg[i].localPosition+=P(d*(.005f+.004f*(s.id%4)),0,d*(.014f*(s.id%5-2)));
            r.foot[i].localRotation=Quaternion.Euler(0,d*(4+((s.id+i*3)%9)),0);
        }
        // Bind both LODs before sampling a single pose. Both renderers use the
        // same bones, clothing palette and controller. One submesh per LOD.
        Mesh detail=r.Keeper(s,true), simple=r.Keeper(s,false);
        r.head.localScale=P(.959f+.022f*(s.id%5),.97f+.02f*((s.id*3)%4),1);
        var clip=Service(r,s);
        if(check){
            CheckService(r,s,detail,clip);
            CheckService(r,s,simple,clip);
        }
        r.root.SetPositionAndRotation(stand,frame*Quaternion.Euler(0,s.yaw,0));
        r.walk.localScale=Vector3.one*s.height;
        SkinnedMeshRenderer Draw(string tag,Mesh mesh){
            var skin=Child(r.walk,tag).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.bones=r.bones.ToArray();skin.rootBone=r.hip;
            skin.quality=SkinQuality.Bone1;skin.sharedMaterial=mat;
            skin.updateWhenOffscreen=false;
            skin.localBounds=new Bounds(P(0,.08f,.155f),P(1.02f,2.04f,1.14f));
            return skin;
        }
        var lod=r.walk.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.132f,new Renderer[]{Draw("Near",detail)}),
                          new LOD(.038f,new Renderer[]{Draw("Counter",simple)})});
        lod.localReferencePoint=P(0,.87f,.127f);
        lod.size=1.83f;
        string path=Folder+"/"+s.File+".controller";
        var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(!ctrl)ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
        var graph=ctrl.layers[0].stateMachine;
        var state=graph.defaultState;
        if(!state)state=graph.AddState("Serve at counter");
        graph.defaultState=state;
        state.motion=clip;
        state.cycleOffset=Mathf.Repeat(.31f+.357f*s.id,1);
        EditorUtility.SetDirty(state);EditorUtility.SetDirty(graph);EditorUtility.SetDirty(ctrl);
        var animator=r.root.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController=ctrl;animator.applyRootMotion=false;
        animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
        clip.SampleAnimation(r.root.gameObject,state.cycleOffset*clip.length);
    }

    public static void PlaceShops(Transform parent,Mizunose.Plan plan,bool check=true)
    {
        if(!parent || plan==null)throw new ArgumentException("Missing shop parent or layout");
        var cloth=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Cloth.mat");
        if(!cloth)throw new InvalidOperationException("Run HidaWalkers.Place before PlaceShops.");
        var routes=new Vector3[Shops.Length][];
        for(int i=0;i<routes.Length;i++){
            var a=routes[i]=plan.Path("entry_"+Shops[i].key);
            if(a.Length!=37 || Mathf.Abs(Vector3.Distance(a[0],a[36])-9)>.002f ||
               Mathf.Abs(a[0].y-a[36].y)>.001f)
                throw new InvalidOperationException("Review shop route "+Shops[i].key);
        }
        var old=parent.Find(ShopGroup);
        var group=Child(parent,ShopGroup+" building");
        try{
            for(int i=0;i<Shops.Length;i++)Staff(group,Shops[i],routes[i],cloth,check);
            AssetDatabase.SaveAssets();
        }catch{
            UnityEngine.Object.DestroyImmediate(group.gameObject);
            throw;
        }
        if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        group.name=ShopGroup;
        Debug.Log("MIZUNOSE shopkeepers: "+group.childCount+" counter rigs");
    }

    [MenuItem("Mizunose/Life V4/Rebuild shopkeepers in current scene")]
    static void ShopPreview()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=Mizunose.scenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open Mizunose in edit mode.");
        foreach(var root in scene.GetRootGameObjects()){
            var parent=root.transform.Find("Residents and traffic");
            if(!parent || !parent.Find(Crowd))continue;
            PlaceShops(parent,Mizunose.Read());
            EditorSceneManager.MarkSceneDirty(scene);
            return;
        }
        throw new InvalidOperationException("Generate residents first.");
    }
}
