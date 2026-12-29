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
        0xE9BA39,0x81C4D5,0x292828,0x24505B,0xEBE3BB,0x772E23,0xD6AB8E };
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
        glass.renderQueue=3000; // Transparent queue, including offline geometry export.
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
        // All solids share the original atlas and body submesh. Rings are
        // (height, lateral radius, depth radius, forward shift) in metres.
        void Tri(int a,int b,int c) { opaque.Add(a);opaque.Add(b);opaque.Add(c); }
        public void Profile(int m,Vector3 p,int n,Vector3 right,Vector3 up,params float[] rings) {
            Vector3 forward=Vector3.Cross(right,up);
            Vector2 tex=new Vector2((m+.5f)/32f,.5f);
            int first=pos.Count;
            for(int j=0;j<rings.Length;j+=4) {
                Vector3 c=p+up*rings[j]+forward*rings[j+3];
                int start=pos.Count;
                for(int i=0;i<n;i++) {
                    float a=2*Mathf.PI*i/n;
                    pos.Add(c+right*(rings[j+1]*Mathf.Sin(a))+forward*(rings[j+2]*Mathf.Cos(a)));
                    uv.Add(tex);
                    int u=start+i,v=start+(i+1)%n;
                    if(j>0) { Tri(u-n,v-n,u); Tri(u,v-n,v); }
                }
            }
            int end=pos.Count-n;
            for(int i=1;i<n-1;i++) {
                Tri(first,first+i+1,first+i);
                Tri(end,end+i,end+i+1);
            }
        }
        public void Oval(int m,Vector3 c,float x,float y,float z,int n=8) {
            Profile(m,c,n,R,U,-.96f*y,x*.3f,z*.3f,0,-.58f*y,x*.815f,z*.815f,0,
                    0,x,z,0,.58f*y,x*.815f,z*.815f,0,.96f*y,x*.3f,z*.3f,0);
        }
        public void Taper(int m,Vector3 a,Vector3 b,float ra,float rb,int n=8) {
            Vector3 axis=(b-a).normalized;
            Vector3 side=Vector3.Cross(axis,Mathf.Abs(axis.z)<.9f?F:U).normalized;
            Profile(m,a,n,side,axis,0,ra,ra,0,Vector3.Dot(b-a,axis),rb,rb,0);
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
            // Refine only the rolling rubber. Join the existing straight
            // 20-sided rim edges with collinear inner sidewall vertices.
            Vector3 outer=a,inner=.91f*a;
            for(int seg=1;seg<=3;seg++) {
                float u=seg/3f,angle=t+(t2-t)*u;
                Vector3 next=seg==3?c:P(0,Mathf.Cos(angle),Mathf.Sin(angle))*r;
                Vector3 edge=seg==3?.91f*c:.91f*(a+(c-a)*u);
                b.Q(Tire,outer+next,outer-.72f*f,outer+.72f*f,next+.72f*f,next-.72f*f);
                foreach(int side in Signs) {
                    Vector3 band=f*side;
                    b.Q(Rubber,side*R,outer+.72f*band,inner+band,edge+band,next+.72f*band);
                }
                outer=next;inner=edge;
            }
            foreach(int s in Signs) {
                Vector3 x=f*s;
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
            Plate(b,k,t,P(0,py,pz+t*.024f));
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
        Brightwork(b,k,w,l,y,gy);
    }

    // Hand-drawn lettering. Input coordinates run left to right and down.
    // "right" is the viewer's right, hence -X on forward-facing panels.
    static void Stroke(Part b,int m,Vector3 c,Vector3 right,float unit,float ink,params int[] path) {
        Vector3 norm=Vector3.Cross(U,right);
        for(int i=2;i<path.Length;i+=2) {
            Vector3 a=c+unit*(right*path[i-2]-U*path[i-1]);
            Vector3 d=c+unit*(right*path[i]-U*path[i+1]);
            Vector3 tangent=(d-a).normalized;
            Vector3 half=Vector3.Cross(tangent,norm)*(.5f*ink);
            a-=tangent*(.32f*ink);d+=tangent*(.32f*ink);
            b.Q(m,norm,a-half,a+half,d+half,d-half);
        }
    }
    static void Town(Part b,int m,Vector3 c,Vector3 r,float unit) {
        float pen=1.37f*unit;
        // Mizu
        Vector3 a=c+unit*(U*8-r*30);
        Stroke(b,m,a,r,unit,pen, 8,1, 8,14, 7,15, 5,15);
        Stroke(b,m,a,r,unit,pen, 1,5, 6,5, 4,10, 1,13);
        Stroke(b,m,a,r,unit,pen, 8,3, 10,8, 12,11, 15,13);
        Stroke(b,m,a,r,unit,pen, 14,3, 10,7);
        // Katakana no
        a=c+unit*(U*8-r*10);
        Stroke(b,m,a,r,unit,pen*1.25f, 13,2, 11,7, 8,11, 3,14);
        // Se: water radical, bundle, page
        a=c+unit*(U*8+r*6);
        pen=1.03f*unit;
        Stroke(b,m,a,r,unit,pen, 0,1, 2,3);
        Stroke(b,m,a,r,unit,pen, 0,6, 2,7);
        Stroke(b,m,a,r,unit,pen, 0,14, 2,10);
        Stroke(b,m,a,r,unit,pen, 4,3, 10,3);
        Stroke(b,m,a,r,unit,pen, 4,5, 10,5, 10,9, 4,9, 4,5);
        Stroke(b,m,a,r,unit,pen, 7,1, 7,15);
        Stroke(b,m,a,r,unit,pen, 7,9, 3,14);
        Stroke(b,m,a,r,unit,pen, 7,9, 10,12);
        Stroke(b,m,a,r,unit,pen, 12,1, 20,1);
        Stroke(b,m,a,r,unit,pen, 16,1, 15,4);
        Stroke(b,m,a,r,unit,pen, 13,4, 19,4, 19,12, 13,12, 13,4);
        Stroke(b,m,a,r,unit,pen, 13,7, 19,7);
        Stroke(b,m,a,r,unit,pen, 13,9, 19,9);
        Stroke(b,m,a,r,unit,pen, 15,12, 11,15);
        Stroke(b,m,a,r,unit,pen, 17,12, 20,15);
    }
    static readonly int[] Segments={63,6,91,79,102,109,125,7,127,111};
    static readonly int[] Traces={-3,-5,3,-5, 3,-5,3,0, 3,0,3,5,
        3,5,-3,5, -3,5,-3,0, -3,0,-3,-5, -3,0,3,0};
    static void Number(Part b,int m,Vector3 c,Vector3 r,float unit,int digit) {
        if(digit==1) {
            Stroke(b,m,c,r,unit,unit*1.45f, -2,-3, 1,-5, 1,5);
            return;
        }
        for(int j=0;j<7;j++) if((Segments[digit]&(1<<j))!=0) {
            int i=4*j;
            Stroke(b,m,c,r,unit,unit*1.45f,Traces[i],Traces[i+1],Traces[i+2],Traces[i+3]);
        }
    }
    static void Route12(Part b,int m,Vector3 c,Vector3 r,float unit) {
        Number(b,m,c-r*(unit*5),r,unit,1);
        Number(b,m,c+r*(unit*5),r,unit,2);
    }
    static void Plate(Part b,int k,int t,Vector3 c) {
        int ink=k==2?White:k==0?Tire:Lake;
        Vector3 r=-R*t;
        // Fictional district crest and local registration numbers.
        Town(b,ink,c+U*.048f-r*.036f,r,.00246f);
        Route12(b,ink,c+U*.048f+r*.084f,r,.00316f);
        string digits=k==0?"5218":k==1?"4607":"1234";
        c-=U*.022f;
        for(int i=0;i<4;i++) {
            Vector3 p=c+r*((i-1.5f)*.066f+(i<2?-.009f:.009f));
            Number(b,ink,p,r,.00764f,digits[i]-'0');
        }
        Stroke(b,ink,c,r,.0061f,.009f, -2,0, 2,0);
        foreach(int s in Signs) {
            Vector3 bolt=c+U*.069f+r*(s*.141f);
            b.Taper(Steel,bolt-F*(t*.003f),bolt+F*(t*.004f),.008f,.007f,6);
            b.Rod(Trim,bolt+F*(t*.004f)-r*.004f,bolt+F*(t*.004f)+r*.004f,.0016f);
        }
    }
    static void Transit(Part b,Vector3 c,Vector3 r) {
        Town(b,Cream,c+r*.113f,r,.0108f);
        Route12(b,White,c+r*.694f,r,.0106f);
        Vector3 seal=c-r*.45f;
        Stroke(b,Cream,seal,r,.0093f,.016f, -11,3, -5,-4, 1,2, 6,-5, 11,2);
        Stroke(b,Cream,seal,r,.0093f,.014f, -9,6, -3,4, 4,6, 9,4);
        Stroke(b,Sand,c,r,.01f,.007f, 50,-6, 50,6);
    }

    static void Brightwork(Part b,int k,float w,float l,float y,float gy) {
        // A paired-peaks badge and recessed lamp reflectors.
        b.B(Chrome,0,gy,l+.029f,.132f,.079f,.014f);
        b.B(Trim,0,gy,l+.037f,.121f,.066f,.005f);
        Stroke(b,Chrome,P(0,gy,l+.042f),-R,.006f,.008f,-8,2,-3,-3,1,1,4,-2,8,2);
        foreach(int s in Signs) {
            float hx=s*(w-.19f);
            for(int j=0;j<3;j++) {
                b.B(Chrome,hx-s*(.127f-.021f*j),gy-.021f,l+.034f,.004f,.094f,.005f);
                b.B(Burgundy,hx,gy-.067f+j*.039f,-l-.032f,.081f,.009f,.008f);
            }
            b.B(Trim,s*(w-.17f),y+.026f,l+.051f,.104f,.057f,.012f);
            b.B(Amber,s*(w-.17f),y+.034f,l+.061f,.08f,.026f,.009f);
            b.B(Red,s*(w-.17f),y+.032f,-l-.054f,.113f,.038f,.016f);
            if(k==2) {
                float x=(w+.004f)*s;
                for(int i=-1;i<=1;i++)b.B(Tan,x,.658f,i*1.282f,.01f,.504f,.008f);
                for(int i=0;i<2;i++) {
                    float z=i==0?-.641f:.641f;
                    b.B(Trim,x,.822f,z,.013f,.049f,.18f);
                    b.B(Steel,x+.013f*s,.832f,z,.012f,.025f,.146f);
                    b.B(Chrome,x+.021f*s,.825f,z,.009f,.012f,.098f);
                }
                b.B(Tan,x,.911f,0,.011f,.009f,2.57f);
                b.B(Steel,x,.416f,0,.016f,.021f,2.553f);
                foreach(int t in Signs) {
                    b.B(Trim,x,.891f,t*2.938f,.024f,.064f,.134f);
                    b.B(Amber,x+.014f*s,.892f,t*2.938f,.016f,.039f,.096f);
                    b.B(Chrome,s*.531f,.737f,t*(l+.008f),.131f,.016f,.021f);
                }
                // Convex lower pane and black separator in the truck mirror.
                b.B(Trim,s*(w+.116f),1.825f,2.938f,.141f,.011f,.011f);
                b.B(Steel,s*(w+.116f),1.793f,2.938f,.131f,.048f,.01f);
            } else if(k==0) {
                for(int j=0;j<3;j++) {
                    float z=-1.482f+.739f*j;
                    b.B(Steel,s*.742f,.962f,z,.015f,.258f,.045f);
                    foreach(int t in Signs)
                        b.Taper(Chrome,P(s*.748f,.964f+t*.096f,z),P(s*.756f,.964f+t*.096f,z),.008f,.007f,6);
                }
                b.B(Steel,s*.475f,1.031f,-1.703f,.068f,.189f,.024f);
                b.B(Chrome,s*.479f,1.083f,-1.719f,.117f,.025f,.021f);
                b.B(Amber,s*.745f,.789f,1.416f,.027f,.04f,.087f);
            } else {
                b.B(Chrome,s*.889f,.452f,-.006f,.012f,.016f,1.855f);
                b.B(Amber,s*.885f,.733f,1.296f,.018f,.039f,.109f);
                b.B(Trim,s*.883f,.639f,.783f,.01f,.432f,.009f);
                b.B(Steel,s*.888f,.646f,.807f,.007f,.399f,.006f);
            }
        }
    }

    // +X is the right side of the cabin. The face origin is at eye level,
    // 80 mm behind the cornea. Keep the head and hands off the windshield.
    static void Head(Part b,int k,Vector3 p) {
        int hair=k==0?Trim:Tire;
        float f=k==1? .95f:1;
        b.Profile(Sand,p,14,R,U, -.104f,.028f,.037f,.029f,
                  -.09f,.047f,.055f,.015f, -.066f,.063f*f,.072f,.006f,
                  -.029f,.076f*f,.081f,.003f, .001f,.075f*f,.083f,0,
                  .036f,.076f*f,.086f,-.001f, .078f,.067f,.072f,-.006f,
                  .101f,.041f,.053f,-.009f);
        b.Oval(hair,p+P(0,.042f,-.041f),.081f,.084f,.073f,12);
        b.Oval(hair,p+P(0,.079f,-.004f),.082f,.055f,.094f,12);
        foreach(int s in Signs) {
            b.Oval(Sand,p+P(s*.075f*f,-.018f,-.006f),.013f,.029f,.016f,6);
            b.Oval(Tan,p+P(s*.086f*f,-.017f,-.005f),.003f,.016f,.008f,5);
            b.Oval(hair,p+P(s*.067f*f,.036f,.014f),.013f,.052f,.043f,7);
            b.Rod(hair,p+P(s*.017f,.015f,.082f),p+P(s*.047f,.018f,.069f),.006f,.005f);
            b.Rod(Tan,p+P(s*.015f,0,.083f),p+P(s*.045f,.002f,.068f),.005f,.004f);
            b.Oval(Tire,p+P(s*.029f,0,.077f),.005f,.004f,.003f,5);
            if(k==0) {
                b.Rod(Trim,p+P(s*.008f,.009f,.095f),p+P(s*.057f,.009f,.08f),.003f);
                b.Rod(Trim,p+P(s*.057f,.009f,.08f),p+P(s*.079f,.004f,-.009f),.004f);
                b.Rod(Trim,p+P(s*.057f,.009f,.08f),p+P(s*.053f,-.018f,.08f),.003f);
                b.Rod(Trim,p+P(s*.053f,-.018f,.08f),p+P(s*.016f,-.019f,.094f),.002f);
                b.Rod(Trim,p+P(s*.016f,-.019f,.094f),p+P(s*.008f,.009f,.095f),.002f);
            }
        }
        b.Oval(Sand,p+P(0,-.018f,.082f),.011f,.024f,.016f,7);
        b.Oval(Burgundy,p+P(0,-.057f,.079f),.019f,.0024f,.003f,6);
        if(k==1) {
            b.Oval(Tire,p+P(0,.008f,-.109f),.053f,.055f,.046f);
            b.Oval(Burgundy,p+P(.021f,.028f,-.101f),.048f,.017f,.035f);
            b.Taper(Tire,p+P(.046f,.084f,.035f),p+P(-.059f,.042f,.065f),.033f,.011f);
            foreach(int s in Signs)b.Oval(Light,p+P(s*.079f,-.043f,-.005f),.006f,.007f,.006f,5);
        } else {
            int cap=k==0?Lake:Petrol;
            b.Profile(cap,p,14,R,U, .038f,.085f,.098f,-.006f,
                      .071f,.09f,.104f,-.005f, .116f,.097f,.105f,.003f,
                      .139f,.065f,.069f,.008f);
            b.Oval(k==0?Lake:Tire,p+P(0,.043f,.101f),.078f,.009f,.06f,12);
            if(k==2) {
                b.Profile(Trim,p,14,R,U, .04f,.086f,.099f,-.005f,.066f,.091f,.106f,-.005f);
                b.Profile(Yellow,p,14,R,U, .05f,.089f,.104f,-.005f,.055f,.09f,.105f,-.005f);
                b.Oval(Yellow,p+P(0,.09f,.103f),.014f,.017f,.005f);
            } else b.Rod(Trim,p+P(-.009f,.009f,.094f),p+P(.009f,.009f,.094f),.003f);
        }
    }

    static void Driver(Part b,int k,Vector3 eye,Vector3 wheel) {
        float cushion=k==0? .7055f:k==1? .5645f:1.3985f;
        float seatZ=k==0? .879f:k==1? .101f:2.156f;
        float floor=k==0? .436f:k==1? .366f:.978f;
        int shirt=k==0?Teal:k==1?Burgundy:Ivory;
        int sleeve=k==2?Ivory:shirt;
        Vector3 hip=P(eye.x,cushion+.075f,seatZ+.01f);
        Vector3 chest=P(eye.x,eye.y-.185f,seatZ+.016f);
        b.Oval(Seat,hip,.165f,.088f,.108f,10);
        float h=chest.y-hip.y;
        b.Profile(shirt,chest,14,R,U,-h,.164f,.112f,0,-h*.74f,.153f,.106f,.009f,
                  -.077f,.171f,.119f,.002f,0,.187f,.099f,-.006f,
                  .038f,.14f,.084f,-.004f,.054f,.065f,.065f,0);
        b.Taper(Sand,chest+U*.035f,eye+P(0,-.049f,-.012f),.057f,.049f,10);
        Head(b,k,eye+P(0,0,k==2?-.017f:-.008f));
        foreach(int s in Signs) {
            Vector3 leg=hip+R*(s*.084f);
            Vector3 knee=P(leg.x+s*.018f,cushion+.061f,eye.z+.226f);
            Vector3 ankle=P(knee.x,floor+.082f,eye.z+.309f);
            b.Taper(Seat,leg,knee,.082f,.062f);
            b.Oval(Seat,knee,.064f,.062f,.064f);
            b.Taper(Seat,knee,ankle,.061f,.043f);
            b.Oval(Rubber,ankle+P(0,-.039f,.058f),.047f,.043f,.109f);
            Vector3 shoulder=chest+P(s*.16f,-.011f,0);
            Vector3 elbow=eye+P(s*.19f,-.407f,.147f);
            // Hold two existing rim vertices (20 and 160 degrees). The
            // knuckles wrap the outer side; the thumb rests on the spoke.
            Vector3 rim=wheel+R*(s*.15694f)+(U*.811f+F*.585f)*.05712f;
            Vector3 wrist=rim+P(s*.009f,-.026f,-.058f);
            b.Oval(sleeve,shoulder,.065f,.063f,.077f);
            b.Taper(sleeve,shoulder,elbow,.067f,.049f,10);
            b.Oval(sleeve,elbow,.051f,.052f,.052f);
            b.Taper(sleeve,elbow,wrist,.051f,.038f,10);
            b.Taper(k==2?White:Trim,wrist+.09f*(elbow-wrist),wrist,.041f,.04f);
            int glove=k==2?White:Sand;
            b.Oval(glove,rim+P(s*.016f,-.011f,-.026f),.03f,.047f,.043f);
            b.Taper(glove,rim+P(0,-.023f,-.043f),rim+P(-s*.024f,.019f,-.012f),.016f,.012f,6);
            for(int i=-1;i<=2;i++) {
                Vector3 finger=rim+(U*.811f+F*.585f)*(.017f*i-.01f);
                b.Taper(glove,finger+P(s*.032f,-.007f,-.018f),finger+P(-s*.001f,-.006f,.019f),.012f,.009f,6);
            }
            b.Rod(k==0?Lake:Cream,chest+P(s*.066f,.045f,.062f),chest+P(s*.025f,-.018f,.112f),.035f,.014f);
        }
        if(k==2) {
            b.Oval(Petrol,chest+P(0,-.011f,.101f),.018f,.023f,.021f);
            b.Rod(Petrol,chest+P(0,-.019f,.103f),chest+P(0,-.143f,.125f),.031f,.009f);
            b.Shape(White,chest+P(-.094f,-.041f,.093f),P(.067f,0,.028f),U*.024f,P(-.003f,0,.007f));
            b.Rod(Petrol,chest+P(-.12f,-.044f,.087f),chest+P(-.074f,-.044f,.107f),.004f);
        } else if(k==1) {
            b.Oval(Cream,chest+P(0,.047f,.022f),.096f,.038f,.074f,10);
            b.Rod(Cream,chest+P(-.066f,.055f,.08f),chest+P(.036f,-.119f,.126f),.054f,.015f);
        } else {
            b.Rod(Steel,chest+P(0,-.03f,.116f),hip+P(0,.018f,.12f),.008f);
        }
        Vector3 anchor=chest+P(.198f,k==0?-.015f:.028f,-.186f);
        Vector3 buckle=hip+P(-.17f,.007f,.069f);
        b.Shape(Red,buckle,R*.035f,U*.038f,F*.032f);
        Vector3[] belt={anchor,chest+P(.14f,.047f,0),chest+P(.099f,.017f,.093f),
            chest+P(.046f,-.052f,.127f),hip+P(-.083f,.089f,.123f),buckle};
        for(int i=1;i<belt.Length;i++) {
            Vector3 across=i==1?R*.046f:P(.037f,-.026f,0);
            b.Shape(Rubber,(belt[i-1]+belt[i])*.5f,across,1.03f*(belt[i]-belt[i-1]),i==1?U*.007f:F*.007f);
        }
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
                    float z=i==5 ? (s>0 ? 1.79f:1.744f) : rear+.88f+i*.908f;
                    b.Rod(k,P(w*s,belt,z),P(tw*s,top,z),.087f,.089f);
                }
                b.B(Teal,(w+.006f)*s,1.142f,0,.018f,.212f,6.51f);
                b.B(Burgundy,(w+.006f)*s,.986f,0,.018f,.044f,6.51f);
                Transit(b,P((w+.02f)*s,1.142f,-.086f),s*F);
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
        float depth=Mathf.Max(.12f,front-wheelZ-(k==1 ? .182f:.091f));
        b.B(Seat,0,belt+.046f,front-depth*.5f-.044f,2*w-.143f,.12f,depth);
        float panelZ=wheelZ+(k==1 ? .065f:0);
        b.B(Trim,eyeX,belt+.119f,panelZ+.167f,.39f,.138f,.168f);
        b.B(Dial,eyeX,belt+.134f,panelZ+.078f,.276f,.057f,.013f);
        b.B(Tire,eyeX,wheelY,wheelZ+.081f,.115f,.103f,.181f);
        b.B(Tire,0,belt+.075f,panelZ+.042f,.242f,.097f,.024f);
        for(int i=0;i<3;i++)b.B(Steel,0,belt+.041f+.027f*i,panelZ+.026f,.204f,.006f,.017f);
        b.B(Red,0,belt+.073f,panelZ+.015f,.026f,.035f,.013f);
        foreach(int s in Signs) {
            float dial=eyeX+s*.069f;
            b.B(Trim,dial,belt+.134f,panelZ+.072f,.094f,.04f,.008f);
            b.Rod(White,P(dial,belt+.117f,panelZ+.063f),P(dial+.018f*s,belt+.15f,panelZ+.063f),.005f);
        }
        if(k==1)b.B(Seat,0,belt+.063f,panelZ+.064f,.252f,.11f,.058f);
        b.Rod(Trim,P(eyeX,wheelY,wheelZ+.112f),P(eyeX,belt+.053f,panelZ+.169f),.085f);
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
        Driver(b,k,P(eyeX,eyeY,eyeZ),center);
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
        // A slatted market tote on the ribbed bed, visible from above.
        b.B(Lake,.439f,.921f,-1.283f,.418f,.04f,.491f);
        foreach(int s in Signs) {
            foreach(int t in Signs)b.B(Teal,.439f+.194f*s,1.052f,-1.283f+.229f*t,.032f,.258f,.033f);
            for(int j=0;j<5;j++) {
                b.B(Teal,.439f+.2f*s,.962f+.047f*j,-1.283f,.019f,.032f,.464f);
                b.B(Teal,.439f,.962f+.047f*j,-1.283f+.236f*s,.401f,.032f,.019f);
            }
            b.B(Lake,.439f+.2f*s,1.183f,-1.283f,.028f,.027f,.5f);
            b.B(Lake,.439f,1.183f,-1.283f+.236f*s,.393f,.027f,.028f);
        }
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
        // Route 12 to Mizunose. Lettering is outside the glass and panel.
        Route12(b,Amber,P(.474f,2.448f,3.275f),-R,.016f);
        b.B(Steel,.242f,2.448f,3.275f,.008f,.166f,.006f);
        Town(b,Amber,P(-.228f,2.448f,3.275f),-R,.0136f);
        b.B(Trim,0,2.35f,-3.197f,.976f,.218f,.063f);
        b.B(Tire,0,2.35f,-3.237f,.937f,.182f,.021f);
        Route12(b,Amber,P(-.302f,2.35f,-3.251f),R,.012f);
        Town(b,Amber,P(.143f,2.35f,-3.251f),R,.0106f);
        // Stainless threshold and safety strips on the left boarding doors.
        b.B(Trim,-1.046f,.341f,2.199f,.087f,.058f,.984f);
        b.B(Yellow,-1.082f,.368f,2.199f,.029f,.025f,.917f);
        for(int i=0;i<2;i++) {
            float z=1.975f+.453f*i;
            b.B(Trim,-1.067f,.493f,z,.015f,.029f,.383f);
            b.B(Trim,-1.067f,1.287f,z,.015f,.028f,.383f);
            b.B(Steel,-1.068f,.877f,z,.014f,.023f,.371f);
            b.B(Amber,-1.073f,.714f,z,.013f,.036f,.328f);
        }
        b.B(Steel,-1.041f,.959f,2.677f,.039f,.358f,.048f);
        b.B(Trim,-1.064f,.962f,2.684f,.023f,.196f,.032f);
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
