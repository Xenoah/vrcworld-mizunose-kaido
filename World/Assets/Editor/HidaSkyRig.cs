// Editor-only setup. The built world needs no per-frame C# callback.
// Generated textures, meshes and materials remain assets after scene reload.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static class HidaSkyRig
{
    public static GameObject Day,Night;
    public static Material SkyDay,SkyNight;
    const string Folder="Assets/Hida/Atmosphere/";
    static Texture2D weather,stars;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static void Prepare(){
        if(!AssetDatabase.IsValidFolder("Assets/Hida"))AssetDatabase.CreateFolder("Assets","Hida");
        if(!AssetDatabase.IsValidFolder("Assets/Hida/Atmosphere"))AssetDatabase.CreateFolder("Assets/Hida","Atmosphere");
    }
    static T Save<T>(T obj,string file) where T: UnityEngine.Object {
        T asset=AssetDatabase.LoadAssetAtPath<T>(Folder+file);
        if(!asset){AssetDatabase.CreateAsset(obj,Folder+file);return obj;}
        if(obj is Mesh input && asset is Mesh dst){
            dst.Clear(false);dst.name=input.name;dst.indexFormat=input.indexFormat;
            dst.vertices=input.vertices;dst.uv=input.uv;
            if(input.uv2.Length==input.vertexCount)dst.uv2=input.uv2;
            dst.triangles=input.triangles;dst.bounds=input.bounds;
        } else EditorUtility.CopySerialized(obj,asset);
        EditorUtility.SetDirty(asset);
        UnityEngine.Object.DestroyImmediate(obj);return asset;
    }
    static float Fade(float t)=>t*t*t*(t*(t*6-15)+10);
    static byte Byte(float v)=>(byte)RoundToInt(Clamp01(v)*255);
    static float Sample(float[] grid,int side,float u,float v){
        float px=u*side,py=v*side;
        int x=FloorToInt(px),y=FloorToInt(py),xx=(x+1)%side,yy=(y+1)%side;
        float s=Fade(px-x),t=Fade(py-y);
        return Lerp(Lerp(grid[y*side+x],grid[y*side+xx],s),
                    Lerp(grid[yy*side+x],grid[yy*side+xx],s),t);
    }
    static Texture2D WindField(){
        if(weather)return weather;
        const string file="WindField.asset";
        weather=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+file);
        if(weather)return weather;
        // Periodic multiscale value noise. Red encodes cloud thickness;
        // GB encodes the slope of the water, A carries fine turbulence.
        const int N=512;
        var rng=new System.Random(652891);
        float[] raw=new float[N*N],detail=new float[N*N];
        for(int side=8;side<=256;side*=2){
            float[] grid=new float[side*side];
            for(int i=0;i<grid.Length;i++)grid[i]=(float)rng.NextDouble()-.5f;
            float amp=.574f*Pow(8f/side,.772f);
            for(int y=0;y<N;y++)for(int x=0;x<N;x++){
                float v=Sample(grid,side,(float)x/N,(float)y/N);
                int k=y*N+x;
                raw[k]+=amp*v;
                if(side>=32)detail[k]+=v*Pow(32f/side,.572f)*.57f;
            }
        }
        var pixels=new Color32[N*N];
        for(int y=0;y<N;y++)for(int x=0;x<N;x++){
            int k=y*N+x;
            float dx=detail[y*N+(x+1)%N]-detail[y*N+(x+N-1)%N];
            float dz=detail[((y+1)%N)*N+x]-detail[((y+N-1)%N)*N+x];
            pixels[k]=new Color32(Byte(raw[k]+.5f),Byte(.5f+2.22f*dx),Byte(.5f+2.22f*dz),Byte(.5f+detail[k]));
        }
        var t=new Texture2D(N,N,TextureFormat.RGBA32,true,true);
        t.name="Periodic cloud depth and wave slope";
        t.wrapMode=TextureWrapMode.Repeat;t.filterMode=FilterMode.Trilinear;t.anisoLevel=2;
        t.SetPixels32(pixels);t.Apply(true,false);
        return weather=Save(t,file);
    }
    static Texture2D StarAtlas(){
        if(stars)return stars;
        const string file="StarAtlas.asset";
        stars=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+file);
        if(stars)return stars;
        const int N=1536;
        var pixels=new byte[N*N];
        var rng=new System.Random(981735);
        // Equal solid angle distribution, with a denser oblique arm. This is
        // an invented night sky rather than a catalogue of real stars.
        Vector3 axis=P(.71f,.19f,-.68f).normalized;
        for(int j=0;j<32000;j++){
            float up=(float)rng.NextDouble();
            float a=(float)rng.NextDouble()*PI*2;
            float x=Cos(a)*Sqrt(1-up*up),z=Sin(a)*Sqrt(1-up*up);
            float off=Vector3.Dot(axis,P(x,up,z));
            if(j>=4790 && Abs(off)>.127f)continue;
            float k=.487f/Sqrt(1+up);
            float px=(.5f+x*k)*N-.5f,py=(.5f+z*k)*N-.5f;
            float bright=Pow((float)rng.NextDouble(),5);
            float intensity=(.106f+.894f*bright)*(j<4790?1:.345f);
            float width=.393f+.46f*bright;
            for(int iy=-3;iy<=3;iy++)for(int ix=-3;ix<=3;ix++){
                int xx=RoundToInt(px)+ix,yy=RoundToInt(py)+iy;
                float d=(px-xx)*(px-xx)+(py-yy)*(py-yy);
                float value=Exp(-d/(2*width*width))+.083f*bright*Exp(-d*.283f);
                int idx=yy*N+xx;
                pixels[idx]=(byte)Max(pixels[idx],Byte(value*intensity));
            }
        }
        var t=new Texture2D(N,N,TextureFormat.R8,true,true);
        t.name="Equal area stars";t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;
        t.SetPixelData(pixels,0);t.Apply(true,false);return stars=Save(t,file);
    }
    static Material Build(string asset,string program,float dark){
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Hida/"+program+".shader");
        if(!shader)throw new System.InvalidOperationException("Missing Hida shader "+program);
        string file=Folder+asset+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(file);
        if(!m){m=new Material(shader){name=asset};AssetDatabase.CreateAsset(m,file);}
        if(m.shader!=shader)m.shader=shader;
        if(m.HasProperty("_Weather"))m.SetTexture("_Weather",WindField());
        if(m.HasProperty("_Stars"))m.SetTexture("_Stars",StarAtlas());
        if(m.HasProperty("_Night"))m.SetFloat("_Night",dark);
        if(m.HasProperty("_SunDir"))m.SetVector("_SunDir",new Vector4(.47f,.62f,-.72f,0));
        if(m.HasProperty("_MoonDir"))m.SetVector("_MoonDir",new Vector4(-.02526f,.48022f,-.87679f,0));
        EditorUtility.SetDirty(m);return m;
    }
    static Texture2D LakeHorizons(){
        const int width=512,height=29*21+384;
        string path=System.IO.Path.Combine(Mizunose.Root,"Source","LakeHorizons.rgba");
        if(!System.IO.File.Exists(path)){
            Debug.LogWarning("Lake horizon bake missing. Using the Edition02 lake fallback.");
            return null;
        }
        var bytes=System.IO.File.ReadAllBytes(path);
        if(bytes.Length!=width*height*4)
            throw new System.IO.InvalidDataException("Incorrect LakeHorizons.rgba dimensions.");
        // Unity pixel order matches the bake: bottom scanline first, no mip
        // filtering between unrelated directional rows. These are linear data.
        var map=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
        map.name="Hida reservoir silhouettes";
        map.wrapModeU=TextureWrapMode.Repeat;
        map.wrapModeV=TextureWrapMode.Clamp;
        map.filterMode=FilterMode.Bilinear;
        map.anisoLevel=0;
        map.LoadRawTextureData(bytes);
        map.Apply(false,false);
        return Save(map,"LakeHorizons.asset");
    }
    public static Material Horizon(){
        Prepare();
        return Build("Horizon","HidaHorizon",0);
    }
    public static Material Water(string key){
        Prepare();
        bool lake=key=="lake",stream=key=="brook";
        var m=Build(lake?"Lake":stream?"Canal":"River","HidaWater",0);
        m.SetFloat("_Lake",lake?1:0);
        var horizons=lake?LakeHorizons():null;
        if(horizons){
            m.SetTexture("_LakeHorizons",horizons);
            m.EnableKeyword("HIDA_LAKE_RIDGES");
        }else{
            m.DisableKeyword("HIDA_LAKE_RIDGES");
            m.SetTexture("_LakeHorizons",null);
        }
        m.SetFloat("_Flow",lake? .037f:stream? .48f:1.29f);
        m.SetFloat("_Wave",lake? .061f:stream? .147f:.133f);
        m.SetFloat("_Scale",lake? .072f:stream? .252f:.112f);
        m.SetFloat("_Turbulence",lake?0:stream? .342f:.51f);
        m.SetFloat("_Opacity",lake? .924f:stream? .63f:.807f);
        return m;
    }
    static GameObject Node(Transform parent,string name,Vector3 at){
        var o=new GameObject(name);
        o.transform.SetParent(parent,false);o.transform.position=at;o.transform.rotation=Quaternion.identity;
        return o;
    }
    static GameObject MeshObject(Transform parent,string name,Mesh mesh,Material mat,Vector3 at){
        var o=Node(parent,name,at);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=o.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return o;
    }
    static Mesh Mist(){
        // Gently billowing terrain-scale sheet. The shader fades its perimeter
        // and suppresses it entirely for a player down in the village.
        const int nx=43,nz=52;
        var pts=new List<Vector3>();var tris=new List<int>();var uv=new List<Vector2>();
        for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
            float a=2f*i/nx-1,b=2f*j/nz-1;
            float y=10*Sin(6*a+2*b)*Cos(8*b-3*a)+1.59f*Cos(17*a+23*b);
            pts.Add(P(a*253,y,b*337));uv.Add(new Vector2(a,b));
            if(i>0&&j>0){
                int u=pts.Count-1,w=nx+1;
                tris.AddRange(new[]{u-w-1,u-1,u,u-w-1,u,u-w});
            }
        }
        var m=new Mesh{name="Low clouds over the basin"};
        m.SetVertices(pts);m.SetUVs(0,uv);m.SetTriangles(tris,0);
        m.bounds=new Bounds(Vector3.zero,P(520,35,690));
        return Save(m,"Mist.asset");
    }

    sealed class Lights {
        List<Vector3> vertex=new List<Vector3>();
        List<Vector2> uv=new List<Vector2>(),style=new List<Vector2>();
        List<int> tris=new List<int>();
        public int Count;
        float phase;
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int kind){
            int n=vertex.Count;
            vertex.Add(a);vertex.Add(b);vertex.Add(c);vertex.Add(d);
            uv.Add(new Vector2(-1,-1));uv.Add(new Vector2(1,-1));
            uv.Add(new Vector2(1,1));uv.Add(new Vector2(-1,1));
            for(int j=0;j<4;j++)style.Add(new Vector2(phase,kind));
            tris.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        void Sleeve(Vector3 p,float radius,float halfHeight,int kind){
            for(int i=0;i<8;i++){
                float a=i*PI/4,b=(i+1)*PI/4;
                var u=p+P(Cos(a)*radius,0,Sin(a)*radius);
                var v=p+P(Cos(b)*radius,0,Sin(b)*radius);
                var y=Vector3.up*halfHeight;Quad(u-y,v-y,v+y,u+y,kind);
            }
        }
        public void Add(Vector3 plane,float seed){
            Count++;phase=seed;
            Vector3 p=plane+Vector3.up*.214f;
            Sleeve(p,.107f,.138f,0);
            for(int s=-1;s<=1;s+=2){
                var rim=p+Vector3.up*(s*.137f);
                Sleeve(rim,.112f,.015f,1);
                var x=Vector3.right*.078f;var z=Vector3.forward*.078f;
                Quad(rim-x-z,rim+x-z,rim+x+z,rim-x+z,1);
            }
            // The billboard is expanded after stereo eye selection in the shader.
            var right=Vector3.right*.001f;var up=Vector3.up*.001f;
            Quad(p-right-up,p+right-up,p+right+up,p-right+up,2);
            var side=Vector3.right*.168f;
            var longAxis=Vector3.forward*.526f+Vector3.up*.014f;
            var surface=plane+Vector3.up*.021f;
            Quad(surface-side-longAxis,surface+side-longAxis,surface+side+longAxis,surface-side+longAxis,3);
        }
        public Mesh Make(){
            Mesh m=new Mesh{name="Floating paper lanterns"};
            m.SetVertices(vertex);m.SetUVs(0,uv);m.SetUVs(1,style);m.SetTriangles(tris,0);
            Bounds b=m.bounds;b.Expand(P(27,68,21));m.bounds=b;
            return Save(m,"Lanterns.asset");
        }
    }
    static void Canal(Vector3[] modern){
        if(modern==null||modern.Length<2)return;
        var road=(Vector3[])modern.Clone();
        System.Array.Sort(road,(a,b)=>a.z.CompareTo(b.z));
        var rng=new System.Random(1691);
        var center=road[road.Length/2];var lights=new Lights();
        // Leave clear spans at every 12 m crossing and at the timber bridge.
        int first=FloorToInt(road[0].z/12);
        int last=CeilToInt(road[road.Length-1].z/12);
        int k=1;
        for(int block=first;block<=last;block++)for(int i=0;i<3;i++){
            float z=12*block+3.4f+2.55f*i+.28f*(float)rng.NextDouble();
            if(z<Max(-151f,road[0].z)||z>Min(266f,road[road.Length-1].z)||Abs(z-36)<5)continue;
            while(k<road.Length-1&&road[k].z<z)k++;
            float u=InverseLerp(road[k-1].z,road[k].z,z);
            float x=Lerp(road[k-1].x,road[k].x,u)+3.626f;
            // Matches valley.py grade and the physical brook mesh height.
            float y=8.8f+.024f*z+.42f*Sin(z/37f)+.072f-.163f;
            lights.Add(P(x,y,z)-center,Repeat(.3248f*i+.198f*block+.1f*(float)rng.NextDouble(),1f));
        }
        if(lights.Count==0)return;
        var m=Build("CanalLights","HidaLights",1);
        MeshObject(Night.transform,"Paper and water reflections",lights.Make(),m,center);
    }
    public static void Place(Transform parent,Vector3[] modern,Vector3 viewpoint){
        Prepare();
        const string label="Mizunose - atmosphere";
        var existing=parent?parent.Find(label):null;
        if(existing)UnityEngine.Object.DestroyImmediate(existing.gameObject);
        var root=Node(parent,label,Vector3.zero).transform;
        Day=Node(root,"Day",Vector3.zero);Night=Node(root,"Night",Vector3.zero);
        SkyDay=Build("SkyDay","HidaSky",0);SkyNight=Build("SkyNight","HidaSky",1);
        SkyDay.SetFloat("_CloudCover",.463f);SkyNight.SetFloat("_CloudCover",.234f);
        Mesh mist=Mist();
        Vector3 at=P(viewpoint.x+277,55,viewpoint.z+21);
        MeshObject(Day.transform,"Cloud sea",mist,Build("BasinDay","HidaClouds",0),at);
        MeshObject(Night.transform,"Moonlit cloud sea",mist,Build("BasinNight","HidaClouds",1),at);
        Canal(modern);
        Day.SetActive(true);Night.SetActive(false);
        RenderSettings.skybox=SkyDay;
        AssetDatabase.SaveAssets();
        Debug.Log("Mizunose sky, cloud sea and canal lights ready.");
    }
}

