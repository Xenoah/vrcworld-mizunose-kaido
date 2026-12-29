// Original compact road vehicles, one mesh for the body and one shared mesh
// per set of wheels. Positive Z is forward, Y zero is the contact plane.
// No physics, networking, scripts or colliders are attached here.
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class HidaMotors
{
    const string Root = "Assets/Hida/Motors/";
    const int Ivory=0, Petrol=1, Cream=2, Tire=3, Trim=4, Chrome=5, Steel=6,
        White=7, Red=8, Amber=9, Teal=10, Tan=11, Seat=12, Yellow=13,
        Dial=14, Rubber=15, Lake=16, Light=17, Burgundy=18, Sand=19, Pane=-1;
    static readonly int[] Palette = { 0xD9DED9,0x1D415A,0xEBE2C5,0x18191A,0x2E3435,
        0xCDD3D4,0x868F94,0xF2F2E2,0xBD331D,0xF29F26,0x146A6B,0x77685B,0x374648,
        0xE9BA39,0x81C4D5,0x292828,0x24505B,0xEBE3BB,0x772E23,0xBAA78A };
    static readonly Vector3 R=Vector3.right, U=Vector3.up, F=Vector3.forward;
    static readonly int[] Signs = { -1,1 };
    static Vector3 P(float x,float y,float z) { return new Vector3(x,y,z); }

    static T Store<T>(T item,string file) where T:UnityEngine.Object {
        string path=Root+file;
        var saved=AssetDatabase.LoadAssetAtPath<T>(path);
        if(saved==null) {
            AssetDatabase.CreateAsset(item,path);
            return item;
        }
        EditorUtility.CopySerialized(item,saved);
        EditorUtility.SetDirty(saved);
        UnityEngine.Object.DestroyImmediate(item);
        return saved;
    }
    static Material[] Cached;
    static Material[] Paint() {
        if(Cached!=null && Cached[0] && Cached[1] && AssetDatabase.Contains(Cached[0]) && AssetDatabase.Contains(Cached[1])) return Cached;
        if(!AssetDatabase.IsValidFolder("Assets/Hida")) AssetDatabase.CreateFolder("Assets","Hida");
        if(!AssetDatabase.IsValidFolder("Assets/Hida/Motors")) AssetDatabase.CreateFolder("Assets/Hida","Motors");
        var rgb=new Texture2D(32,1,TextureFormat.RGBA32,false,false);
        var metal=new Texture2D(32,1,TextureFormat.RGBA32,false,true);
        rgb.name="Enamel";metal.name="MetalSmoothness";
        rgb.filterMode=metal.filterMode=FilterMode.Point;
        rgb.wrapMode=metal.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<32;i++) {
            int c=Palette[i%Palette.Length];
            rgb.SetPixel(i,0,new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
            bool p=i<=2||i==Teal||i==Lake||i==Burgundy;
            bool m=i==Chrome||i==Steel;
            bool l=i==White||i==Red||i==Amber||i==Dial;
            metal.SetPixel(i,0,new Color(m ? .82f : p ? .27f : 0,0,0,m ? .76f : p ? .65f : l ? .8f : .19f));
        }
        rgb.Apply();metal.Apply();
        Material body=new Material(Shader.Find("Standard"));
        body.name="MotorEnamel";
        body.mainTexture=Store(rgb,"Enamel.asset");
        body.SetTexture("_MetallicGlossMap",Store(metal,"MetalSmoothness.asset"));
        body.EnableKeyword("_METALLICGLOSSMAP");
        body.SetFloat("_GlossMapScale",1);
        body.enableInstancing=true;
        var glass=new Material(Shader.Find("Standard"));
        glass.name="Windshield";
        glass.SetFloat("_Mode",2);
        glass.SetOverrideTag("RenderType","Transparent");
        glass.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
        glass.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
        glass.SetInt("_ZWrite",0);
        glass.EnableKeyword("_ALPHABLEND_ON");
        glass.SetFloat("_Glossiness",.88f);
        glass.color=new Color(.34f,.52f,.59f,.197f);
        glass.renderQueue=(int)RenderQueue.Transparent;
        return Cached=new[]{Store(body,"MotorEnamel.mat"),Store(glass,"Windshield.mat")};
    }

    sealed class Part {
        readonly List<Vector3> pos=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> opaque=new List<int>(),glass=new List<int>();
        public void Q(int m, Vector3 n,Vector3 a,Vector3 b,Vector3 c,Vector3 d) {
            int k=pos.Count;
            var t=m==Pane?glass:opaque;
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0) {var tmp=b;b=d;d=tmp;}
            pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
            var tex=new Vector2((Mathf.Max(m,0)+.5f)/32f,.5f);
            for(int i=0;i<4;i++)uv.Add(tex);
            t.Add(k);t.Add(k+1);t.Add(k+2);
            t.Add(k);t.Add(k+2);t.Add(k+3);
            if(m==Pane) {
                // Duplicate vertices keep opposite normals from cancelling.
                k=pos.Count;
                pos.Add(a);pos.Add(d);pos.Add(c);pos.Add(b);
                for(int i=0;i<4;i++)uv.Add(tex);
                t.Add(k);t.Add(k+1);t.Add(k+2);
                t.Add(k);t.Add(k+2);t.Add(k+3);
            }
        }
        public void Shape(int m,Vector3 p,Vector3 a,Vector3 b,Vector3 c) {
            a*=.5f;b*=.5f;c*=.5f;
            foreach(int s in Signs) {
                Vector3 x=p+s*a,y=p+s*b,z=p+s*c;
                Q(m,s*a,x-b-c,x+b-c,x+b+c,x-b+c);
                Q(m,s*b,y-a-c,y+a-c,y+a+c,y-a+c);
                Q(m,s*c,z-a-b,z+a-b,z+a+b,z-a+b);
            }
        }
        public void B(int m,float x,float y,float z,float w,float h,float d) {
            Shape(m,P(x,y,z),R*w,U*h,F*d);
        }
        public void Rod(int m,Vector3 a,Vector3 b,float w,float d=0) {
            var v=(b-a).normalized;
            var x=Vector3.Cross(v,Mathf.Abs(v.z)<.9f?F:U).normalized;
            Shape(m,.5f*(a+b),x*w,b-a,Vector3.Cross(x,v)*(d>0?d:w));
        }
        public Mesh Save(string name) {
            var mesh=new Mesh();
            mesh.name=name;
            mesh.SetVertices(pos);mesh.SetUVs(0,uv);
            mesh.subMeshCount=glass.Count>0?2:1;
            mesh.SetTriangles(opaque,0);
            if(glass.Count>0)mesh.SetTriangles(glass,1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Store(mesh,name+".asset");
        }
    }

    static Mesh BuildWheel(string name,float r,float w) {
        var b=new Part();
        const int n=20;
        // Stamped steel wheel faces with a rolled rim, vents and five studs.
        for(int i=0;i<n;i++) {
            float t=i*2*Mathf.PI/n,t2=(i+1)*2*Mathf.PI/n;
            var a=P(0,Mathf.Cos(t),Mathf.Sin(t))*r;
            var c=P(0,Mathf.Cos(t2),Mathf.Sin(t2))*r;
            Vector3 f=R*(w*.5f);
            b.Q(Tire,a+c,a-.72f*f,a+.72f*f,c+.72f*f,c-.72f*f);
            foreach(int s in Signs) {
                Vector3 x=f*s;
                b.Q(Rubber,s*R,a+.72f*x,.91f*a+x,.91f*c+x,c+.72f*x);
                b.Q(Tire,s*R,.91f*a+x,.624f*a+x,.624f*c+x,.91f*c+x);
                b.Q(Chrome,s*R,.624f*a+x,.54f*a+1.043f*x,.54f*c+1.043f*x,.624f*c+x);
                b.Q(Steel,s*R,.54f*a+1.043f*x,.142f*a+x,.142f*c+x,.54f*c+1.043f*x);
                if(i%2==0) b.Q(Trim,s*R,.481f*a+1.05f*x,.323f*a+1.05f*x,.323f*c+1.05f*x,.481f*c+1.05f*x);
                if(i%4==0) b.B(Chrome,s*.547f*w,.222f*a.y,.222f*a.z,.021f,.021f,.021f);
            }
        }
        b.B(Steel,0,0,0,1.12f*w,.271f*r,.271f*r);
        return b.Save(name+"Wheel");
    }

    static void Base(Part b,int k,float w,float l,float r,float axle,float tire,float belt) {
        float y=r*.92f, over=l-axle;
        float floor=k==2 ? .978f:k==0 ? .436f:.366f;
        b.B(Trim,0,(floor+y)/2,0,2*(w-tire-.03f),floor-y,2*l-.08f);
        b.B(Rubber,0,floor-.026f,0,2*w-2*tire,.052f,2*l-.09f);
        if(k==0)b.B(Ivory,0,belt-.079f,-.68f,1.48f,.158f,2.03f);
        if(k==1) {
            b.B(Petrol,0,belt-.079f,-1.99f,1.76f,.158f,.56f);
            b.B(Petrol,0,belt-.079f,1.693f,1.76f,.158f,1.142f);
        }
        foreach(int s in Signs) {
            b.B(k,s*(w-.041f),belt-.078f,0,.082f,.156f,2*l);
            b.B(k,0,belt-.078f,s*(l-.026f),2*w-.163f,.156f,.052f);
            foreach(int t in Signs) {
                b.B(Trim,s*(w-tire-.009f),r+.117f,t*axle,.031f,.529f,2*r+.093f);
            }
        }
        float cut=r+.047f;
        foreach(int s in Signs) {
            float x=(w-tire*.53f)*s;
            b.B(k,x,(belt+y-.156f)*.5f,0,tire*1.06f,belt-y-.156f,2*(axle-cut));
            b.B(Trim,x,y,0,tire,.067f,2*(axle-cut));
            foreach(int j in Signs) {
                float z=j*(l+axle+cut)/2;
                b.B(k,x,(belt+y-.156f)*.5f,z,tire*1.06f,belt-y-.156f,over-cut);
                for(int i=0;i<12;i++) {
                    float a=i*Mathf.PI/12, d=(i+1)*Mathf.PI/12;
                    var p=P(s*w,r+cut*Mathf.Sin(a),j*axle+cut*Mathf.Cos(a));
                    var q=P(s*w,r+cut*Mathf.Sin(d),j*axle+cut*Mathf.Cos(d));
                    b.Q(k,s*R,p,q,P(s*w,belt-.156f,q.z),P(s*w,belt-.156f,p.z));
                    b.Q(Trim,-U,p,q,q-s*R*tire,p-s*R*tire);
                    b.Rod(Trim,p,q,.019f);
                }
                b.B(Rubber,x,y*.79f,j*axle-cut,tire*.93f,y*.738f,.032f);
            }
        }
        foreach(int t in Signs) {
            b.B(k,0,(belt+y-.16f)/2,t*(l-.052f),2*w-.05f,belt-y-.16f,.101f);
            b.B(Trim,0,y+.041f,l*t,2*w+.012f,.148f,.095f);
            b.B(Steel,0,y+.103f,t*(l+.051f),2*w-.08f,.021f,.013f);
            float py=y+.222f,pz=(l+.042f)*t;
            b.B(Trim,0,py,pz,.354f,.177f,.025f);
            b.B(k==0?Yellow:k==1?White:Teal,0,py,pz+.014f*t,.333f,.16f,.013f);
            // Stamped abstract local fleet markings.
            for(int i=0;i<4;i++) {
                float px=(i-1.5f)*.062f;
                b.B(k==2?White:Lake,px,py-.017f,pz+.022f*t,.013f,.065f,.006f);
                b.B(k==2?White:Lake,px-.011f,py+.012f,pz+.022f*t,.033f,.011f,.006f);
            }
        }
        foreach(int s in Signs) {
            float hx=s*(w-.19f),hy=k==2 ? .877f:belt-.183f;
            b.B(Trim,hx,hy,l,.323f,.184f,.027f);
            b.B(White,hx-.037f*s,hy,l+.019f,.219f,.128f,.025f);
            b.B(Amber,hx+.113f*s,hy,l+.021f,.052f,.135f,.022f);
            b.B(Chrome,hx,hy-.077f,l+.024f,.293f,.014f,.018f);
            b.B(Trim,hx,hy,-l,.329f,.191f,.029f);
            b.B(Red,hx,hy,-l-.017f,.302f,.158f,.027f);
            b.B(Amber,hx+.087f*s,hy+.045f,-l-.033f,.097f,.047f,.007f);
            b.B(White,hx-.094f*s,hy-.038f,-l-.033f,.085f,.043f,.009f);
        }
        float gy=k==2 ? .869f:belt-.161f;
        b.B(Tire,0,gy,l,.83f*w,.183f,.028f);
        for(int i=-2;i<=2;i++)b.B(Steel,0,gy+i*.035f,l+.016f,.786f*w,.011f,.014f);
    }

    static void SeatPair(Part b,float x,float y,float z,float width,int m) {
        b.B(Trim,x,y-.134f,z,width*.69f,.25f,.28f);
        b.B(m,x,y,z,width,.125f,.413f);
        b.B(m,x,y+.249f,z-.204f,width,.537f,.105f);
        b.B(Trim,x,y+.54f,z-.207f,width*.341f,.162f,.046f);
        b.B(m,x,y+.614f,z-.21f,width*.623f,.162f,.117f);
    }
    static void Cabin(Part b,int k,float w,float belt,float top,float rear,float front,
                      float rearTop,float frontTop,float eyeX,float eyeY,float eyeZ) {
        float narrow=k==1 ? .131f:k==0 ? .057f:.034f;
        float tw=w-narrow;
        b.B(k,0,top+.037f,(frontTop+rearTop)*.5f,2*tw+.048f,.078f,frontTop-rearTop+.111f);
        b.B(Tan,0,top-.004f,(frontTop+rearTop)*.5f,2*tw-.052f,.018f,frontTop-rearTop-.038f);
        // Offset, raked front and rear glass with dark rubber perimeter.
        foreach(int sign in Signs) {
            float z=sign>0?front:rear;
            float tz=sign>0?frontTop:rearTop;
            b.Q(Pane,F*sign,P(-w,belt,z),P(w,belt,z),P(tw,top,tz),P(-tw,top,tz));
            b.B(Trim,0,belt+.018f,z,2*w,.047f,.05f);
            b.B(Trim,0,top-.023f,tz,2*tw,.059f,.059f);
            foreach(int s in Signs) {
                b.Rod(k,P(s*w,belt,z),P(s*tw,top,tz),.082f,.082f);
                b.Rod(Trim,P(s*(w-.041f),belt,z),P(s*(tw-.041f),top,tz),.024f,.072f);
            }
        }
        foreach(int s in Signs) {
            b.Q(Pane,s*R,P(w*s,belt,rear),P(w*s,belt,front),P(tw*s,top,frontTop),P(tw*s,top,rearTop));
            b.B(Trim,w*s,belt+.008f,(front+rear)/2,.041f,.039f,front-rear);
            b.B(Steel,tw*s,top+.022f,(frontTop+rearTop)/2,.061f,.017f,frontTop-rearTop+.099f);
            float my=belt+(k==2 ? .542f:.156f);
            float mz=front-(k==2 ? .212f:.273f);
            b.Rod(Trim,P(s*(w-.032f),my-.038f,mz),P(s*(w+.128f),my,mz-.039f),.041f);
            b.B(k==2?Trim:k,(w+.116f)*s,my,mz-.056f,.162f,k==2 ? .281f:.105f,.092f);
            b.B(Chrome,(w+.116f)*s,my,mz-.104f,.14f,k==2 ? .261f:.082f,.011f);
            if(k==2) {
                for(int i=0;i<6;i++) {
                    float z=rear+.88f+i*.908f;
                    b.Rod(k,P(w*s,belt,z),P(tw*s,top,z),.087f,.089f);
                }
                b.B(Teal,(w+.006f)*s,1.142f,0,.018f,.212f,6.51f);
                b.B(Burgundy,(w+.006f)*s,.986f,0,.018f,.044f,6.51f);
                for(int i=0;i<6;i++) {
                    float x=(w+.014f)*s;
                    b.Rod(Cream,P(x,1.05f,-.929f+i*.301f),P(x,1.213f,-.761f+i*.301f),.027f);
                }
                if(s<0) {
                    for(int i=0;i<3;i++) {
                        b.B(Trim,-w-.01f,.836f,1.744f+.456f*i,.026f,1.016f,.039f);
                    }
                    for(int i=0;i<2;i++) {
                        b.B(Lake,-w-.023f,.89f,1.975f+.453f*i,.021f,.819f,.364f);
                    }
                }
                for(int i=0;i<5;i++) {
                    b.B(Trim,s*(w+.009f),.567f+i*.061f,-2.772f,.037f,.026f,.531f);
                }
            } else {
                if(k==1) {
                    b.Rod(Trim,P(w*s,belt,-.181f),P(tw*s,top,-.181f),.086f,.09f);
                    b.Rod(Trim,P(w*s,belt,-1.19f),P(tw*s,top,-.933f),.054f,.067f);
                }
                int n=k==1?2:1;
                for(int j=0;j<n;j++) {
                    float dz=k==0 ? .416f:-.183f-j*.983f;
                    b.B(Trim,s*(w+.002f),belt-.231f,dz,.014f,.46f,.011f);
                    b.B(Trim,s*(w+.017f),belt-.119f,dz+.172f,.034f,.055f,.181f);
                    b.B(Chrome,s*(w+.036f),belt-.107f,dz+.172f,.016f,.022f,.156f);
                }
            }
        }
        // Sliding-window runners, rain guards and interior sun visors.
        foreach(int s in Signs) {
            float run=frontTop-rearTop;
            float middle=.5f*(frontTop+rearTop);
            b.B(Trim,(tw+.019f)*s,top-.039f,middle,.057f,.058f,run);
            b.B(Steel,(tw+.035f)*s,top-.022f,middle,.086f,.014f,run+.026f);
            if(k==2) {
                float x=s*Mathf.Lerp(w,tw,.784f);
                b.B(Trim,x,Mathf.Lerp(belt,top,.784f),middle,.039f,.035f,run-.069f);
                for(int j=0;j<5;j++) {
                    float z=rear+.425f+j*.908f;
                    b.B(Steel,s*(tw+.004f),top-.133f,z,.037f,.222f,.024f);
                    b.B(Trim,s*(tw+.009f),top-.228f,z,.04f,.018f,.116f);
                }
            } else {
                b.B(Tan,s*tw*.511f,top-.069f,frontTop-.091f,.451f,.086f,.027f);
                b.B(Trim,s*tw*.368f,top-.037f,frontTop-.094f,.061f,.055f,.034f);
                b.B(Seat,s*(w-.102f),belt-.123f,eyeZ,.071f,.209f,k==0 ? .762f : .963f);
                b.B(Steel,s*(w-.145f),belt-.093f,eyeZ+.132f,.022f,.027f,.132f);
                if(k==0)b.Rod(Trim,P(s*w,belt,.631f),P(s*tw,top,.629f),.043f,.036f);
            }
        }
        // A dark dashboard and three-spoke wheel. Keep above-belt bulkheads
        // clear of the right-hand driving eye and the passenger sightlines.
        float wheelZ=eyeZ+.368f;
        float wheelY=eyeY-.34f;
        float depth=Mathf.Max(.12f,front-wheelZ-.091f);
        b.B(Seat,0,belt+.046f,front-depth*.5f-.044f,2*w-.143f,.12f,depth);
        b.B(Trim,eyeX,belt+.119f,wheelZ+.167f,.39f,.138f,.168f);
        b.B(Dial,eyeX,belt+.134f,wheelZ+.078f,.276f,.057f,.013f);
        b.B(Tire,eyeX,wheelY,wheelZ+.081f,.115f,.103f,.181f);
        b.B(Tire,0,belt+.075f,wheelZ+.042f,.242f,.097f,.024f);
        for(int i=0;i<3;i++)b.B(Steel,0,belt+.041f+.027f*i,wheelZ+.026f,.204f,.006f,.017f);
        b.B(Red,0,belt+.073f,wheelZ+.015f,.026f,.035f,.013f);
        foreach(int s in Signs) {
            float dial=eyeX+s*.069f;
            b.B(Trim,dial,belt+.134f,wheelZ+.072f,.094f,.04f,.008f);
            b.Rod(White,P(dial,belt+.117f,wheelZ+.063f),P(dial+.018f*s,belt+.15f,wheelZ+.063f),.005f);
        }
        Vector3 center=P(eyeX,wheelY,wheelZ);
        for(int i=0;i<18;i++) {
            float a=i*Mathf.PI/9,beta=(i+1)*Mathf.PI/9;
            Vector3 v=(U*.811f+F*.585f)*.167f;
            Vector3 q=center+R*(Mathf.Cos(a)*.167f)+v*Mathf.Sin(a);
            Vector3 t=center+R*(Mathf.Cos(beta)*.167f)+v*Mathf.Sin(beta);
            b.Rod(Tire,q,t,.027f);
            if(i%6==0)b.Rod(Trim,q,center,.031f);
        }
        b.B(Trim,0,top-.109f,frontTop-.134f,.027f,.213f,.027f);
        b.B(Trim,0,top-.157f,frontTop-.138f,.223f,.084f,.04f);
        b.B(Steel,0,top-.157f,frontTop-.162f,.197f,.064f,.013f);
        foreach(int s in Signs) {
            float q=Mathf.Lerp(front,frontTop,.085f);
            b.Rod(Tire,P(s*w*.019f,belt+.035f,front+.018f),P(s*w*.63f,belt+(top-belt)*.085f,q+.019f),.014f);
        }
    }
    static void Pickup(Part b) {
        Cabin(b,0,.74f,.877f,1.718f,.322f,1.679f,.368f,1.397f,.355f,1.35f,.95f);
        foreach(int s in Signs) {
            SeatPair(b,s*.355f,.643f,.879f,.549f,Seat);
            b.B(Ivory,s*.71f,.969f,-.694f,.06f,.312f,1.985f);
            b.B(Steel,s*.707f,1.124f,-.695f,.068f,.027f,1.992f);
            b.B(Ivory,s*.531f,1.282f,.228f,.049f,.853f,.054f);
            for(int i=0;i<5;i++) {
                b.B(Trim,s*.747f,.791f,-1.551f+i*.42f,.034f,.069f,.047f);
                b.B(Chrome,s*.756f,.811f,-1.534f+i*.42f,.038f,.033f,.072f);
            }
            b.B(Chrome,s*.431f,.829f,-1.698f,.161f,.033f,.033f);
        }
        for(int i=-4;i<=4;i++)b.B(Steel,i*.135f,.89f,-.673f,.038f,.023f,1.756f);
        b.B(Ivory,0,.976f,-1.669f,1.434f,.288f,.05f);
        b.B(Ivory,0,1.11f,.276f,1.427f,.543f,.041f);
        b.B(Ivory,0,1.672f,.227f,1.141f,.046f,.057f);
        for(int i=-1;i<=1;i++)b.B(Steel,0,1.449f+i*.085f,.226f,1.045f,.014f,.023f);
        // Produce crates under a canvas cover, held by two diagonal straps.
        b.B(Teal,-.201f,1.056f,-.299f,.781f,.301f,.649f);
        b.B(Teal,-.202f,1.119f,-.876f,.782f,.431f,.468f);
        b.B(Lake,-.2f,1.281f,-.525f,.807f,.194f,1.161f);
        foreach(int s in Signs)b.Rod(Sand,P(.736f*s,.81f,-.723f),P(.397f*s-.2f,1.389f,-.623f),.026f);
        b.B(Sand,-.199f,1.389f,-.623f,.807f,.024f,.027f);
    }
    static void Sedan(Part b) {
        Cabin(b,1,.88f,.903f,1.408f,-1.726f,1.13f,-.957f,.403f,.382f,1.16f,.15f);
        foreach(int s in Signs) {
            SeatPair(b,s*.382f,.502f,.101f,.583f,Seat);
            SeatPair(b,s*.382f,.528f,-.842f,.64f,Tan);
            b.B(Chrome,s*.882f,.78f,-.164f,.017f,.019f,3.001f);
            b.B(Trim,s*.877f,.403f,0,.029f,.053f,1.939f);
            b.Rod(Petrol,P(s*.682f,.907f,1.132f),P(s*.583f,.908f,2.214f),.024f,.017f);
            b.Rod(Petrol,P(s*.88f,.903f,-1.717f),P(s*.741f,1.392f,-.951f),.127f,.158f);
        }
        b.B(Chrome,0,.891f,-2.279f,1.55f,.027f,.022f);
        b.B(Red,0,.925f,-1.772f,.324f,.038f,.053f);
    }

    static void Bus(Part b) {
        Cabin(b,2,1.035f,1.343f,2.578f,-3.246f,3.264f,-3.186f,3.136f,.482f,1.92f,2.22f);
        SeatPair(b,.482f,1.336f,2.156f,.558f,Seat);
        for(int i=0;i<5;i++) {
            foreach(int s in Signs) {
                float z=1.353f-i*.901f;
                SeatPair(b,s*.599f,1.342f,z,.561f,Lake);
                b.B(Sand,s*.599f,1.86f,z-.139f,.502f,.177f,.022f);
                b.B(Amber,s*.29f,1.765f,z-.228f,.026f,1.593f,.026f);
            }
        }
        foreach(int s in Signs) {
            b.B(Steel,s*.281f,2.413f,-.442f,.029f,.029f,4.99f);
            for(int i=0;i<4;i++) {
                float z=1.509f-i*.901f;
                float x=s*.281f;
                b.B(Trim,x,2.316f,z,.023f,.204f,.033f);
                b.Rod(White,P(x,2.232f,z),P(x,2.117f,z-.061f),.017f);
                b.Rod(White,P(x,2.232f,z),P(x,2.117f,z+.061f),.017f);
                b.B(White,x,2.112f,z,.019f,.022f,.131f);
            }
            b.B(Amber,s*.879f,2.541f,3.203f,.189f,.048f,.046f);
            b.B(Red,s*.926f,2.542f,-3.244f,.129f,.051f,.036f);
            b.B(Teal,0,1.133f,s*3.278f,2.031f,.212f,.021f);
            b.B(Burgundy,0,.986f,s*3.278f,2.031f,.046f,.023f);
        }
        // Entrance stanchion and fare box at the near-side front door.
        b.B(Teal,-.288f,1.297f,2.679f,.291f,.653f,.312f);
        b.B(Trim,-.288f,1.649f,2.679f,.307f,.058f,.326f);
        b.B(Dial,-.288f,1.678f,2.716f,.215f,.019f,.131f);
        b.B(Amber,-.303f,1.744f,1.965f,.031f,1.546f,.031f);
        b.B(Cream,0,2.731f,-.711f,1.503f,.157f,2.077f);
        for(int i=0;i<9;i++)b.B(Steel,0,2.807f,-1.323f+.106f*i,1.131f,.027f,.038f);
        b.B(Trim,0,2.447f,3.174f,1.429f,.281f,.162f);
        b.B(Tire,0,2.448f,3.26f,1.367f,.236f,.023f);
        // Original LED glyphs for the fictional local route 12, 湖畔.
        string[][] letters={
            new[]{"010","110","010","010","010","010","111"},
            new[]{"111","001","001","111","100","100","111"},
            new[]{"100100111","000100101","011110111","100100101","000100111","001110101","011010111","011011001","101111011"},
            new[]{"000000100","111010101","101001110","101000100","111011111","101000100","101011111","111000100","000000100"}
        };
        float start=.48f;
        foreach(string[] glyph in letters) {
            for(int y=0;y<glyph.Length;y++)
                for(int x=0;x<glyph[y].Length;x++) if(glyph[y][x]=='1') {
                    float px=start-x*.023f,py=2.448f+((glyph.Length-1)*.5f-y)*.022f;
                    Vector3 c=P(px,py,3.273f);
                    b.Q(Amber,F,c-.009f*R-.009f*U,c+.009f*R-.009f*U,
                        c+.009f*R+.009f*U,c-.009f*R+.009f*U);
                }
            start-=glyph[0].Length*.023f+.095f;
        }
    }

    static Transform Attach(Transform parent,string name,Mesh mesh,Material[] materials) {
        var obj=new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterials=materials;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.Object;
        return obj.transform;
    }

    public static Transform Create(Transform parent,int index) {
        if(index<0||index>2)throw new System.ArgumentOutOfRangeException(nameof(index));
        var materials=Paint();
        string name=new[]{"ValleyPickup","YamabatoSedan","LakesideBus"}[index];
        var chassis=new GameObject(name).transform;
        chassis.SetParent(parent,false);
        float w=new[]{.74f,.88f,1.035f}[index];
        float l=new[]{1.698f,2.275f,3.275f}[index];
        float r=new[]{.273f,.312f,.392f}[index];
        float tire=new[]{.153f,.194f,.215f}[index];
        float axle=new[]{.967f,1.347f,1.914f}[index];
        float belt=new[]{.877f,.903f,1.343f}[index];
        var body=new Part();
        Base(body,index,w,l,r,axle,tire,belt);
        if(index==0)Pickup(body);
        else if(index==1)Sedan(body);
        else Bus(body);
        Mesh exterior=body.Save(name+"Body");
        Mesh wheel=BuildWheel(name,r,tire);
        var single=new[]{materials[0]};
        for(int i=0;i<4;i++) {
            var t=Attach(chassis,"Tire"+i,wheel,single);
            t.localPosition=P((i%2==0?-1:1)*(w-.515f*tire),r,(i<2?1:-1)*axle);
        }
        Attach(chassis,"Coachwork",exterior,materials);
        Debug.Log(name+" total triangles "+(exterior.triangles.Length+4*wheel.triangles.Length)/3);
        return chassis;
    }
}
