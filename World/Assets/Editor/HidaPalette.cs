// Editor-only, shared by the offline scene importer. No runtime lookup.
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class HidaPalette
{
    const string Folder="Assets/Hida/Palette/";
    const string SurfacePath="Assets/Hida/HidaSurface.shader";
    const string FoliagePath="Assets/Hida/HidaFoliage.shader";
    static readonly Dictionary<string,Material> Cache=new Dictionary<string,Material>();
    static int cachedScene=int.MinValue;
    static readonly Color32 White=new Color32(255,255,255,255);
    static readonly Color32 Unknown=new Color32(167,151,126,255);
    // Source/colors.json in sRGB. Preserve the alpha channel for optical response.
    static readonly Dictionary<string,Color32> Colors=new Dictionary<string,Color32>
    {
        {"wood", new Color32(0xac,0x73,0x3d,255)},
        {"cedar", new Color32(0xef,0xc1,0x9d,255)},
        {"dark", new Color32(0x89,0x72,0x6c,255)},
        {"board", new Color32(0x77,0x3b,0x21,255)},
        {"plaster", new Color32(0xdd,0xd2,0xb0,255)},
        {"stone", new Color32(0x77,0x6e,0x65,255)},
        {"concrete", new Color32(0x90,0x8c,0x7d,255)},
        {"tin", new Color32(0x7c,0x87,0x8e,86)},
        {"rust", new Color32(0x86,0x52,0x3a,255)},
        {"glass", new Color32(0x35,0x50,0x59,32)},
        {"black", new Color32(0x26,0x23,0x22,255)},
        {"red", new Color32(0x8e,0x30,0x21,255)},
        {"cloth", new Color32(0xe7,0xd3,0xb8,255)},
        {"indigo", new Color32(0x25,0x3b,0x5c,255)},
        {"green", new Color32(0x46,0x5e,0x35,255)},
        {"blue", new Color32(0x4c,0x73,0x95,255)},
        {"brass", new Color32(0xa7,0x7c,0x45,143)},
        {"paper", new Color32(0xee,0xe1,0xc8,255)},
        {"bamboo", new Color32(0x97,0x80,0x46,255)},
        {"amber", new Color32(0xff,0x9f,0x42,202)},
        {"carrot", new Color32(0xdf,0x64,0x21,255)},
        {"lemon", new Color32(0xe6,0xba,0x44,255)},
        {"radish", new Color32(0xf3,0xed,0xd4,255)},
        {"tomato", new Color32(0xca,0x3b,0x27,255)},
        {"leaves", new Color32(0x49,0x72,0x20,255)},
        {"eggplant", new Color32(0x3b,0x23,0x41,255)},
        {"cabbage", new Color32(0x90,0xae,0x58,255)},
        {"brown", new Color32(0x74,0x44,0x26,255)},
        {"white", new Color32(0xec,0xe9,0xdb,255)},
        {"straw", new Color32(0xff,0xc6,0x86,224)},
        {"moss", new Color32(0xb8,0xbb,0x77,255)},
        {"brook", new Color32(0x33,0x74,0x77,255)},
        {"lake", new Color32(0x28,0x61,0x6d,255)},
        {"flow", new Color32(0x34,0x74,0x76,255)},
        {"field", new Color32(0x99,0x7d,0x61,255)},
        {"hill", new Color32(0x75,0x92,0x7e,255)},
    };
    static readonly HashSet<string> Pbr=new HashSet<string>{
        "grass","earth","bark","board","wood","moss","plaster","rock","rust",
        "stone","thatch","tile","asphalt"
    };
    static readonly HashSet<string> Sign=new HashSet<string>{
        "soba","craft","cafe","ryokan","soba2","craft2","cafe2","ryokan2",
        "directions","price","shop","inn","market","switch","banner","guide","way05"
    };
    static readonly HashSet<string> Foliage=new HashSet<string>{"cedarTree","oakTree","reed","leafTree"};
    static string Source(string key){
        switch(key){
            case "cedar":case "dark":return "wood";
            case "hill":return "grass";
            case "field":return "earth";
            case "straw":return "thatch";
            case "banner":return "market";
            default:return key;
        }
    }
    public static Color32 VertexTint(string key){
        if(string.IsNullOrEmpty(key))return Unknown;
        if(Pbr.Contains(key)||Sign.Contains(key)||Foliage.Contains(key))return White;
        Color32 c;
        return Colors.TryGetValue(key,out c)?c:Unknown;
    }
    static void Prepare(){
        if(!AssetDatabase.IsValidFolder("Assets/Hida"))AssetDatabase.CreateFolder("Assets","Hida");
        if(!AssetDatabase.IsValidFolder("Assets/Hida/Palette"))AssetDatabase.CreateFolder("Assets/Hida","Palette");
    }
    static Texture2D Map(string stem){
        return HidaMapFiles.Load(stem);
    }
    static void Flag(Material m,string key,bool on){
        if(on)m.EnableKeyword(key);else m.DisableKeyword(key);
    }
    public static Material Get(string key)
    {
        // Scene generation can run repeatedly without a domain reload.
        // Refresh bindings once per new scene, including maps imported since the last pass.
        int scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        if(cachedScene!=scene){Cache.Clear();cachedScene=scene;}
        string source=Source(key??"");
        bool pbr=Pbr.Contains(source),sign=Sign.Contains(source),leaf=Foliage.Contains(source);
        string id=leaf?"Canopy_"+source:sign?"Sign_"+source:pbr?"Surface_"+source:"Solid";
        Material m;
        if(Cache.TryGetValue(id,out m)&&m)return m;
        Prepare();
        string path=Folder+id+".mat";
        var sh=AssetDatabase.LoadAssetAtPath<Shader>(leaf?FoliagePath:SurfacePath);
        // Headless editor import can report every shader unsupported. Bind the
        // actual asset there so the player still receives all local variants.
        bool headless=SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null;
        bool fallback=!sh||(!headless&&!sh.isSupported);
        if(fallback||source=="way05")sh=Shader.Find("Standard");
        if(!sh)throw new System.InvalidOperationException("No Hida or Standard surface shader found.");
        m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(sh){name=id};AssetDatabase.CreateAsset(m,path);}
        if(m.shader!=sh)m.shader=sh;
        var baseMap=pbr||leaf||sign?Map(source):null;
        m.SetTexture("_MainTex",baseMap?baseMap:Texture2D.whiteTexture);
        if(source=="way05"){
            // Only the printed panels get a faint warm fill. Use a stock opaque
            // material, with separate artwork and winding for each visible side.
            if(!baseMap)throw new System.InvalidOperationException("Missing Art/Maps/way05.png");
            m.color=Color.white;
            m.SetFloat("_Glossiness",.12f);
            m.SetTexture("_EmissionMap",baseMap);
            m.SetColor("_EmissionColor",new Color(.080f,.070f,.055f,1));
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        }else if(fallback){
            m.color=baseMap?Color.white:new Color(.58f,.52f,.43f,1);
            m.SetFloat("_Glossiness",.17f);
            if(leaf){
                m.SetFloat("_Mode",1);m.SetFloat("_Cutoff",.42f);
                m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            Debug.LogWarning("Standard fallback active on "+id+"; check Hida shader imports.");
        }else if(leaf){
            // Match HidaSetup's mip coverage reference for every plant.
            m.SetFloat("_Cutoff",.42f);
            m.SetFloat("_LeafCells",source=="leafTree"?4f:1f);
            m.SetFloat("_Wind",source=="leafTree"? .039f:source=="reed"? .037f:source=="oakTree"? .106f:.062f);
            m.SetFloat("_Scatter",source=="reed"? .181f:.248f);
        }else{
            m.SetFloat("_Cull",sign?0:2);
            // Tools/price_cards.py lays out 4 x 4 labels on a single texture.
            m.SetFloat("_SignCells",source=="price"?4f:1f);
            var normal=pbr?Map(source+"_n"):null;
            var channels=pbr?Map(source+"_arh"):null;
            bool detailed=pbr&&baseMap&&normal&&channels;
            Flag(m,"HIDA_PBR",detailed);
            Flag(m,"HIDA_SIGN",sign||(pbr&&baseMap&&!detailed));
            if(pbr&&!detailed)Debug.LogWarning("Incomplete albedo/normal/ARH maps for "+source);
            if(detailed){
                m.SetTexture("_BumpMap",normal);m.SetTexture("_ARH",channels);
                bool ground=source=="grass"||source=="earth"||source=="rock"||source=="moss";
                bool masonry=source=="stone"||source=="rock";
                bool fibre=source=="wood"||source=="board"||source=="thatch"||source=="bark";
                m.SetFloat("_NormalStrength",masonry? .937f:fibre? .744f:.69f);
                // UV generation uses metres / tile width. Specify physical
                // peak-to-trough relief, then convert it once to UV displacement.
                float width=(source=="grass"||source=="earth"||source=="asphalt")?4f:masonry?3f:2f;
                float depth=source=="stone"? .0192f:source=="rock"? .016f:
                            source=="tile"? .015f:source=="thatch"? .011f:
                            source=="plaster"? .0009f:source=="rust"? .0012f:
                            source=="wood"? .0024f:fibre? .0062f:ground? .0064f:.0032f;
                m.SetFloat("_ParallaxDepth",depth/width);
                m.SetFloat("_Variation",ground? .57f:fibre? .224f:.145f);
                m.SetFloat("_GroundMix",ground? .538f:0);
                m.SetFloat("_Metal",source=="rust"? .246f:.0f);
            }
        }
        m.enableInstancing=true;
        EditorUtility.SetDirty(m);Cache[id]=m;return m;
    }
}

