// Close pass for HidaHorse. Same one-bone rigid segments and palette as Mago.
// Each local profile is a closed series of elliptical cross sections.
// All distances in metres; +Z forward, +Y up. No runtime scripts.
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class HidaHorse {
    // x = longitudinal station, y = local sweep offset, z/w = section radii
    static Vector4 R(float station,float shift,float width,float depth) =>
        new Vector4(station,shift,width,depth);
    sealed partial class Model {
        public bool reuse;
        // Direction is forward for the barrel and muzzle, upward elsewhere.
        public void Shell(int col,int n,Vector3 center,bool forward,params Vector4[] rows){
            int first=v.Count;
            for(int j=0;j<rows.Length;j++){
                Vector4 s=rows[j];
                for(int i=0;i<n;i++){
                    float phi=i*Tau/n,x=Cos(phi)*s.z,b=Sin(phi)*s.w;
                    Vert(col,center+(forward?P(x,s.y+b,s.x):P(x,s.x,s.y-b)));
                }
                if(j>0)Link(n);
            }
            int top=v.Count-n;
            for(int i=1;i<n-1;i++){
                tri.Add(first);tri.Add(first+i+1);tri.Add(first+i);
                tri.Add(top);tri.Add(top+i);tri.Add(top+i+1);
            }
        }
        public void Chain(int col,float radius,params Vector3[] path){
            for(int i=1;i<path.Length;i++)Rod(col,path[i-1],path[i],radius,radius,5);
        }
        // Round straps and bindings seen edge-on; oval rather than flat discs.
        public void Loop(int col,Vector3 center,Vector3 side,Vector3 vert,float w,int n=10){
            Vector3 axis=Vector3.Cross(side,vert).normalized;
            int start=v.Count;
            for(int j=0;j<n;j++){
                float a=Tau*j/n;
                Vector3 dir=side*Cos(a)+vert*Sin(a);
                Vector3 outDir=Vector3.Cross(vert*Cos(a)-side*Sin(a),axis).normalized;
                for(int i=0;i<4;i++){
                    float phi=Tau*i*.25f;
                    Vert(col,center+dir+w*(axis*Cos(phi)+outDir*Sin(phi)));
                }
                if(j>0)Link(4);
            }
            for(int i=0;i<4;i++){
                int a=start+i,b=start+(i+1)%4,c=v.Count-4+i,d=v.Count-4+(i+1)%4;
                tri.Add(c);tri.Add(d);tri.Add(a);tri.Add(a);tri.Add(d);tri.Add(b);
            }
        }
    }

    static void HorseNear(Model m,Transform h) {
        var zero=Vector3.zero;
        m.Bone(h,"Withers");
        // Croup, flank, barrel and shoulders share one continuous hide.
        m.Shell(0,18,zero,true,
            R(-.807f,1.154f,.051f,.081f),R(-.778f,1.15f,.149f,.181f),
            R(-.68f,1.134f,.264f,.303f),R(-.536f,1.12f,.324f,.369f),
            R(-.409f,1.11f,.327f,.371f),R(-.257f,1.11f,.310f,.354f),
            R(-.107f,1.101f,.324f,.36f),R(.074f,1.098f,.332f,.366f),
            R(.244f,1.11f,.315f,.372f),R(.414f,1.121f,.311f,.389f),
            R(.536f,1.124f,.297f,.366f),R(.671f,1.129f,.234f,.29f),
            R(.765f,1.145f,.131f,.186f),R(.787f,1.153f,.048f,.085f));
        m.Shell(0,14,zero,false,
            R(1.111f,.465f,.251f,.246f),R(1.26f,.519f,.261f,.257f),
            R(1.363f,.569f,.244f,.26f),R(1.45f,.613f,.211f,.253f),
            R(1.569f,.674f,.176f,.227f),R(1.69f,.754f,.146f,.185f),
            R(1.791f,.794f,.124f,.14f),R(1.846f,.83f,.078f,.091f));
        // Layer a short uneven crest over the dorsal line.
        for(int i=0;i<14;i++){
            float t=i/13f,y=1.418f+.428f*t,z=.348f+.425f*t*t;
            var a=P(.005f,y,z);
            var b=P(-.079f,y-.021f,z-.009f);
            var c=P(-.152f+.055f*t,y-.142f+.031f*Sin(2.4f*i),z+.056f);
            m.Rod(i%4==2?4:3,a,b,.054f,.041f,6);
            m.Rod(i%4==2?4:3,b,c,.042f,.005f,5);
        }
        m.Bone(h,"Bridle");
        // Rounded jowl and inclined bridge of nose, with a softer dark muzzle.
        m.Shell(0,16,zero,true,
            R(-.154f,.039f,.077f,.093f),R(-.095f,.033f,.126f,.161f),
            R(-.006f,.012f,.153f,.206f),R(.078f,.003f,.168f,.221f),
            R(.143f,-.011f,.164f,.213f),R(.20f,-.034f,.15f,.206f),
            R(.256f,-.083f,.137f,.188f),R(.31f,-.133f,.126f,.167f),
            R(.367f,-.189f,.115f,.136f),R(.411f,-.227f,.091f,.083f));
        m.Shell(1,14,zero,true,
            R(.267f,-.25f,.084f,.056f),R(.307f,-.272f,.109f,.092f),
            R(.378f,-.282f,.126f,.117f),R(.438f,-.286f,.115f,.099f),
            R(.489f,-.294f,.091f,.067f),R(.509f,-.301f,.052f,.041f));
        m.Ball(3,0,-.353f,.391f,.097f,.051f,.103f,10,5);
        m.Chain(2,.012f,P(0,.175f,.196f),P(0,.102f,.259f),P(0,-.055f,.372f),P(0,-.152f,.412f));
        for(int d=-1;d<=1;d+=2){
            m.Ball(1,d*.134f,.051f,.205f,.023f,.03f,.036f,8,5);
            m.Ball(4,d*.147f,.05f,.218f,.016f,.017f,.026f,9,5);
            m.Ball(8,d*.16f,.056f,.227f,.0038f,.0036f,.004f,5,3);
            m.Chain(0,.008f,P(d*.157f,.054f,.193f),P(d*.155f,.071f,.211f),P(d*.139f,.069f,.241f));
            m.Ball(3,d*.083f,-.267f,.468f,.026f,.026f,.022f,8,4);
            m.Ball(4,d*.088f,-.268f,.481f,.019f,.019f,.011f,7,4);
            m.Chain(4,.004f,P(d*.094f,-.334f,.413f),P(d*.085f,-.342f,.462f),P(d*.053f,-.345f,.491f));
            // Bridle follows the cheek and projects just past the muzzle.
            m.Chain(17,.012f,P(d*.086f,.187f,.024f),P(d*.164f,.094f,.071f),
                    P(d*.169f,.005f,.147f),P(d*.145f,-.105f,.237f),P(d*.134f,-.243f,.321f));
            m.Chain(17,.012f,P(d*.134f,-.243f,.321f),P(d*.123f,-.229f,.404f),
                    P(d*.082f,-.205f,.442f),P(0,-.201f,.458f));
            m.Loop(18,P(d*.139f,-.243f,.324f),Z*.033f,U*.03f,.006f);
            m.Ball(18,d*.17f,.004f,.147f,.009f,.014f,.014f,6,4);
            m.Rod(3,P(.004f,.207f,.115f),P(d*.063f,.111f,.258f),.047f,.006f,6);
        }
        for(int d=-1;d<=1;d+=2){
            m.Bone(h,d<0?"EarL":"EarR");
            m.Shell(0,8,zero,false,R(0,0,.046f,.043f),R(.072f,.016f,.055f,.04f),
                    R(.145f,.036f,.039f,.022f),R(.201f,.052f,.013f,.012f),R(.209f,.055f,.004f,.004f));
            m.Shell(1,7,zero,false,R(.041f,.048f,.018f,.01f),R(.099f,.059f,.031f,.012f),R(.18f,.067f,.006f,.005f));
        }
        m.Bone(h,"Tail");
        m.Shell(3,10,zero,false,R(-.28f,-.122f,.101f,.09f),R(-.178f,-.104f,.102f,.084f),
                R(-.064f,-.058f,.081f,.076f),R(.032f,.006f,.064f,.066f));
        m.Bone(h,"TailFringe");
        m.Shell(3,9,zero,false,R(-.705f,-.013f,.029f,.026f),R(-.44f,-.014f,.076f,.063f),
                R(-.125f,-.006f,.096f,.082f),R(.036f,0,.097f,.084f));
        for(int i=-3;i<=3;i++){
            float x=.025f*i;
            var bend=P(x*1.13f,-.376f,-.072f+.018f*Abs(i));
            m.Rod(i%2==0?4:3,P(x,.031f,-.07f+.011f*Abs(i)),bend,.032f,.026f,5);
            m.Rod(i%2==0?4:3,bend,P(.031f*i,-.71f+.048f*Sin(i*2.4f),-.054f),.026f,.005f,5);
        }
        m.Bone(h,"Panniers");
        m.Ball(12,0,-.074f,-.052f,.38f,.17f,.502f,12,7);
        m.Box(19,P(0,.031f,-.049f),.74f,.081f,.693f);
        for(int d=-1;d<=1;d+=2){
            float x=d*.384f;
            // Bent lid, bulged indigo liner and split bamboo with leather ties.
            m.Shell(10,12,P(x,0,-.048f),false,R(-.333f,0,.094f,.307f),
                R(-.309f,0,.111f,.353f),R(-.22f,0,.118f,.365f),
                R(-.091f,0,.12f,.369f),R(.039f,0,.114f,.358f));
            m.Shell(6,12,P(x,0,-.048f),false,R(.032f,0,.121f,.373f),
                R(.056f,0,.129f,.382f),R(.079f,0,.123f,.372f),R(.091f,0,.105f,.341f));
            for(int i=0;i<5;i++){
                float y=-.288f+i*.066f;
                m.Loop(i%2==0?5:21,P(x,y,-.048f),X*.119f,Z*.364f,.009f,12);
            }
            for(int k=-1;k<=1;k+=2){
                float z=-.048f+k*.218f;
                m.Rod(19,P(d*.325f,-.36f,z),P(d*.268f,.208f,z),.029f);
                m.Chain(7,.013f,P(d*.315f,-.293f,z),P(d*.447f,-.328f,z),
                    P(d*.486f,-.286f,z),P(d*.495f,.06f,z),P(d*.336f,.154f,z),P(d*.18f,.293f,z));
                m.Loop(18,P(d*.503f,-.101f,z),Z*.025f,U*.032f,.0045f,8);
                m.Chain(3,.022f,P(d*.319f,-.114f,z),P(d*.278f,-.478f,z),
                    P(d*.20f,-.607f,z),P(0,-.668f,z));
            }
            // Rice-straw roll with a bound, concentric cut end.
            m.Shell(6,12,P(d*.151f,.191f,0),true,R(-.413f,0,.110f,.108f),
                    R(-.396f,0,.136f,.133f),R(-.211f,-.003f,.14f,.137f),
                    R(.13f,.005f,.14f,.133f),R(.303f,0,.136f,.13f),R(.323f,0,.108f,.104f));
            for(int j=0;j<2;j++){
                float z=j==0?-.413f:.323f;
                m.Loop(21,P(d*.151f,.191f,z),X*.077f,U*.071f,.006f,10);
                m.Loop(5,P(d*.151f,.191f,z),X*.037f,U*.034f,.006f,8);
                z=j==0?-.266f:.167f;
                m.Loop(19,P(d*.151f,.191f,z),X*.141f,U*.136f,.015f,12);
            }
        }
        for(int j=0;j<4;j++){
            bool front=j>=2;
            m.Bone(h,"Thigh"+j);
            // Blend into the chest above the joint; retain the full rest
            // lengths used by Between, including the moving knee and hock.
            m.Shell(0,10,zero,false,R(-.445f,0,.048f,.05f),R(-.395f,0,.059f,.064f),
                R(-.321f,front? .003f:-.012f,.062f,.081f),R(-.235f,0,.084f,.111f),
                R(-.126f,.016f,.113f,.149f),R(-.028f,.012f,front? .129f:.14f,.164f),
                R(.062f,.009f,.139f,.169f),R(.148f,0,.093f,.122f),R(.188f,0,.05f,.064f));
            m.Ball(1,0,-.431f,0,.061f,.069f,.071f,8,5);
            m.Bone(h,"Cannon"+j);
            m.Shell(1,8,zero,false,R(-.422f,0,.037f,.038f),R(-.366f,-.004f,.044f,.05f),
                R(-.282f,-.004f,.036f,.043f),R(-.119f,-.003f,.039f,.043f),
                R(-.057f,0,.048f,.057f),R(.008f,0,.054f,.058f));
            m.Ball(3,0,-.389f,-.006f,.05f,.066f,.052f,8,4);
            m.Bone(h,"Pastern"+j);
            m.Shell(1,8,zero,false,R(-.128f,.003f,.045f,.049f),R(-.089f,0,.043f,.047f),
                R(-.042f,-.001f,.037f,.042f),R(.003f,0,.043f,.045f));
            m.Ball(3,0,-.011f,-.003f,.048f,.044f,.049f,7,4);
            m.Bone(h,"Hoof"+j);
            // Bevel and coronet. Sole plane and maximum toe reach unchanged.
            m.Shell(3,12,zero,false,R(-.072f,.018f,.077f,.077f),
                R(-.053f,.011f,.073f,.073f),R(-.008f,-.006f,.059f,.059f),
                R(.013f,-.012f,.053f,.053f),R(.026f,-.012f,.045f,.046f));
            m.Shell(16,12,zero,false,R(-.085f,.019f,.076f,.076f),R(-.08f,.019f,.078f,.078f),
                R(-.071f,.019f,.078f,.078f),R(-.067f,.018f,.075f,.076f));
        }
    }

    static void GroomNear(Model m,Transform g) {
        var zero=Vector3.zero;
        m.Bone(g,"Hanten");
        // Padded cotton coat on a flatter ribcage. The shoulder seam crosses
        // both animated arm pivots; the collar runs down the cloth surface.
        m.Shell(10,14,zero,false,
            R(-.151f,0,.174f,.135f),R(-.077f,0,.172f,.138f),
            R(.016f,.011f,.161f,.129f),R(.119f,.018f,.166f,.134f),
            R(.252f,.024f,.183f,.135f),R(.307f,.027f,.208f,.121f),
            R(.342f,.025f,.222f,.106f),R(.364f,.024f,.204f,.091f),
            R(.383f,.024f,.145f,.081f),R(.407f,.022f,.071f,.063f));
        m.Shell(23,12,zero,false,R(-.259f,-.015f,.208f,.174f),R(-.228f,-.013f,.204f,.168f),
            R(-.128f,.002f,.184f,.149f),R(-.05f,.006f,.17f,.14f));
        m.Shell(19,14,zero,false,R(-.056f,.007f,.179f,.146f),R(-.04f,.008f,.182f,.15f),
            R(.011f,.01f,.173f,.143f),R(.024f,.01f,.166f,.141f));
        m.Chain(20,.011f,P(-.066f,.396f,.078f),P(-.045f,.319f,.139f),P(.016f,.218f,.157f));
        m.Chain(20,.013f,P(.065f,.396f,.074f),P(.049f,.325f,.134f),
            P(-.015f,.197f,.156f),P(-.098f,.084f,.118f));
        m.Chain(11,.011f,P(.081f,.391f,.083f),P(.072f,.323f,.13f),
            P(.011f,.196f,.156f),P(-.116f,.015f,.108f));
        m.Ball(19,-.069f,-.011f,.141f,.035f,.025f,.021f,7,4);
        m.Chain(19,.012f,P(-.069f,-.01f,.141f),P(-.096f,-.047f,.132f),P(-.103f,-.129f,.126f));
        m.Rod(14,P(0,.371f,.023f),P(0,.504f,.032f),.052f,.05f,9);
        m.Shell(14,16,zero,false,
            R(.433f,.086f,.027f,.043f),R(.445f,.071f,.049f,.061f),
            R(.468f,.056f,.065f,.083f),R(.487f,.05f,.073f,.093f),
            R(.516f,.048f,.081f,.099f),R(.543f,.047f,.086f,.101f),
            R(.575f,.043f,.088f,.104f),R(.61f,.041f,.084f,.099f),R(.649f,.04f,.057f,.071f));
        m.Ball(4,0,.578f,0,.101f,.103f,.093f,12,6);
        m.Shell(14,9,zero,false,R(.502f,.149f,.008f,.007f),R(.512f,.15f,.014f,.013f),
            R(.522f,.148f,.012f,.015f),R(.556f,.144f,.006f,.004f));
        for(int d=-1;d<=1;d+=2){
            m.Ball(14,d*.084f,.53f,.045f,.014f,.026f,.017f,7,4);
            m.Ball(13,d*.091f,.532f,.05f,.007f,.015f,.011f,6,4);
            m.Ball(4,d*.079f,.575f,.045f,.015f,.035f,.032f,6,4);
            m.Rod(3,P(.016f*d,.567f,.148f),P(.037f*d,.569f,.139f),.003f,.0035f,5);
            m.Rod(3,P(.036f*d,.569f,.139f),P(.056f*d,.565f,.124f),.0035f,.0018f,5);
            m.Rod(8,P(.02f*d,.545f,.146f),P(.045f*d,.546f,.133f),.003f,.002f,6);
            m.Ball(4,d*.032f,.546f,.141f,.0053f,.0047f,.0038f,7,4);
            m.Rod(3,P(.018f*d,.547f,.146f),P(.045f*d,.549f,.134f),.0018f,.0012f,5);
            m.Rod(9,P(0,.485f,.145f),P(d*.019f,.486f,.14f),.0026f,.0015f,5);
            m.Rod(3,P(.003f*d,.497f,.147f),P(.028f*d,.489f,.136f),.0042f,.0021f,5);
            m.Chain(7,.0037f,P(d*.107f,.618f,.069f),P(d*.084f,.531f,.082f),
                    P(d*.05f,.455f,.111f),P(0,.433f,.117f));
        }
        m.Chain(7,.0038f,P(0,.433f,.117f),P(.009f,.401f,.113f),P(.021f,.364f,.117f));
        // Bound rim and radial split-cane ribs follow the slope of the kasa.
        m.Shell(6,24,zero,false,R(.608f,.082f,.328f,.328f),R(.621f,.082f,.336f,.336f),
            R(.659f,.071f,.264f,.264f),R(.751f,.051f,.107f,.107f),R(.781f,.045f,.048f,.048f));
        m.Loop(5,P(0,.615f,.082f),X*.334f,Z*.334f,.006f,24);
        for(int i=0;i<12;i++){
            float a=i*Tau/12;
            m.Rod(21,P(.334f*Cos(a),.622f,.082f+.334f*Sin(a)),
                P(.045f*Cos(a),.782f,.045f+.045f*Sin(a)),.0028f,.002f,4);
        }
        m.Shell(5,10,P(0,0,-.185f),false,R(.036f,0,.115f,.062f),
            R(.058f,0,.137f,.078f),R(.324f,0,.137f,.077f),R(.348f,0,.121f,.07f));
        for(int j=0;j<5;j++)m.Loop(21,P(0,.083f+j*.055f,-.185f),X*.139f,Z*.078f,.005f);
        for(int d=-1;d<=1;d+=2){
            m.Chain(7,.009f,P(d*.079f,.048f,-.248f),P(d*.079f,.349f,-.25f),P(d*.079f,.352f,-.116f));
            m.Chain(19,.013f,P(d*.079f,.352f,-.116f),P(d*.122f,.384f,.006f),
                P(d*.135f,.319f,.12f),P(d*.159f,.183f,.067f),P(d*.116f,.074f,-.128f));
        }
        for(int j=0;j<2;j++){
            int d=2*j-1;
            m.Bone(g,"Haunch"+j);
            m.Shell(22,9,zero,false,R(-.462f,0,.048f,.052f),R(-.431f,0,.07f,.077f),
                R(-.377f,0,.075f,.079f),R(-.263f,.005f,.078f,.086f),R(-.043f,0,.102f,.11f),R(.024f,0,.086f,.099f));
            m.Bone(g,"Shin"+j);
            m.Shell(23,9,zero,false,R(-.437f,0,.044f,.045f),R(-.336f,0,.05f,.053f),
                R(-.145f,-.009f,.065f,.074f),R(-.036f,0,.067f,.073f),R(.021f,0,.06f,.063f));
            for(int k=0;k<3;k++)m.Rod(20,-U*(.346f+.032f*k),-U*(.364f+.032f*k),.054f,.051f,8);
            m.Bone(g,"Waraji"+j);
            m.Ball(16,0,-.022f,.049f,.061f,.049f,.131f);
            m.Shell(6,14,zero,false,R(-.075f,.049f,.059f,.121f),R(-.067f,.049f,.065f,.128f),R(-.052f,.049f,.063f,.127f));
            for(int k=-1;k<=1;k+=2)
                m.Chain(7,.006f,P(.052f*k,-.055f,.05f),P(.055f*k,-.014f,.064f),
                    P(.021f*k,.018f,.103f),P(0,.011f,.136f));
            m.Bone(g,"Sleeve"+j);
            m.Shell(10,11,zero,false,R(-.465f,.001f,.045f,.047f),R(-.427f,0,.063f,.068f),
                R(-.367f,.003f,.068f,.074f),R(-.288f,.002f,.071f,.076f),R(-.116f,0,.074f,.076f),
                R(-.052f,0,.073f,.076f),R(-.011f,0,.067f,.067f),R(.027f,0,.048f,.052f),R(.046f,0,.029f,.027f));
            m.Rod(11,-U*.357f,-U*.371f,.074f,.073f,10);
            m.Bone(g,"Cuff"+j);
            m.Shell(11,10,zero,false,R(-.272f,0,.036f,.038f),R(-.234f,0,.042f,.044f),
                R(-.17f,0,.047f,.052f),R(-.063f,0,.058f,.059f),R(.023f,0,.061f,.063f));
            m.Rod(10,-U*.22f,-U*.25f,.047f,.043f,9);
            m.Rod(14,-U*.221f,-U*.426f,.027f,.023f,8);
            float scale=j==1?1.65f:1;
            m.Ball(14,0,-.426f,.003f,.034f,.046f*scale,.035f,8,5);
            for(int k=0;k<4;k++){
                float z=(k-1.5f)*.014f;
                var root=P(d*.019f,-.433f,z);
                var bend=P(d*.024f,-.43f-scale*(.04f+.004f*Sin(k)),z);
                var end=P(-d*.009f,-.43f-scale*(j==1? .053f:.072f),z+.002f);
                m.Rod(14,root,bend,.0088f,.0081f,5);
                m.Rod(15,bend,end,.0084f,.0074f,5);
            }
            m.Rod(14,P(-d*.012f,-.393f,.021f),P(-d*.031f,-.446f,.026f),.013f,.011f,6);
            m.Rod(15,P(-d*.03f,-.442f,.025f),P(-d*.02f,-.468f,.002f),.011f,.009f,5);
            if(j==1){
                // Short coiled slack follows the grip, not the horse's bob.
                m.Loop(7,P(.028f,-.458f,-.027f),P(.013f,.03f,.047f),P(.019f,-.134f,.008f),.005f,12);
                m.Rod(7,P(0,-.421f,.003f),P(.036f,-.445f,-.034f),.009f,.008f,6);
            }
        }
    }

    sealed partial class Model {
        // The head bobs independently of the road layer. Connect two rings
        // with *one* native bone per vertex, retaining every existing track.
        // Rest positions use different bone frames, so use local radial normals.
        readonly System.Collections.Generic.Dictionary<int,Vector3> seam =
            new System.Collections.Generic.Dictionary<int,Vector3>();
        public void Tether(bool first){
            const int n=7;
            if(first){
                Shell(7,n,Vector3.zero,false,R(-.43f,0,.009f,.009f),
                    R(-.344f,-.021f,.009f,.009f),R(-.245f,-.031f,.009f,.009f),
                    R(-.139f,-.028f,.009f,.009f));
                int halter=k;
                k=bones.FindIndex(b=>b.name=="Bridle");
                if(k<0)throw new System.InvalidOperationException("Missing horse head");
                for(int i=0;i<n;i++){
                    float a=Tau*i/n;
                    Vector3 u=P(Cos(a),-.639f*Sin(a),-.769f*Sin(a));
                    seam[v.Count-n]=P(Cos(a),0,-Sin(a));
                    seam[v.Count]=u;
                    Vert(7,P(.139f,-.261f,.345f)+.009f*u);
                }
                Link(n);
                Ball(7,.139f,-.261f,.345f,.015f,.015f,.015f,6,4);
                k=halter;
                Rod(5,P(0,-.142f,-.028f),P(0,-.174f,-.029f),.012f,.012f,7);
                Ball(7,0,-.43f,0,.009f,.009f,.009f,6,4);
            }else{
                Shell(7,n,Vector3.zero,false,R(-.43f,0,.009f,.009f),
                    R(-.351f,-.028f,.009f,.009f),R(-.226f,-.048f,.009f,.009f),
                    R(-.109f,-.036f,.009f,.009f),R(0,0,.009f,.009f));
                Rod(5,P(0,-.363f,-.024f),P(0,-.394f,-.013f),.012f,.012f,7);
            }
        }
        public void CorrectSeam(Mesh mesh){
            if(seam.Count==0)return;
            var normals=mesh.normals;
            foreach(var p in seam)normals[p.Key]=p.Value;
            mesh.normals=normals;
        }
    }
}
