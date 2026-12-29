"""Build a minimal, fail-on-mismatch patch against the actual V05 Editor and shader."""
from pathlib import Path
import difflib,hashlib
folder=Path(__file__).resolve().parent
root=folder.parents[1]
out=[]
def revise(name,pairs):
 old=(root/name).read_text(encoding='utf-8-sig')
 text=old
 for a,b in pairs:
  assert text.count(a)==1,(name,a)
  text=text.replace(a,b)
 assert text.count('{')==text.count('}')
 out.extend(difflib.unified_diff(old.splitlines(keepends=True),text.splitlines(keepends=True),fromfile='a/'+name,tofile='b/'+name,n=2))
revise('World/Assets/Editor/Mizunose.cs',[
 ('return plank&&key=="board";','return plank;'),
 ('Material floorMat=Mat("wood");','Material floorMat=HidaFloorContact.Surface(Mat("wood"));'),
 ('    HidaOcclusion.Bake(name,mesh);','''    HidaOcclusion.Bake(name,mesh);
    if(region=="Interior")HidaFloorContact.Assign(label,tier,mesh,plan);''')])
revise('World/Assets/Editor/HidaSetup.cs',[
 ('   if(f.Contains("Tree")||f.Contains("reed")){','''   if(f.EndsWith("roomContact.png")){
    t.textureType=TextureImporterType.SingleChannel;
    t.singleChannelComponent=TextureImporterSingleChannelComponent.Red;
    t.sRGBTexture=false;t.wrapMode=TextureWrapMode.Clamp;
    t.anisoLevel=4;t.alphaSource=TextureImporterAlphaSource.None;
   }
   if(f.Contains("Tree")||f.Contains("reed")){''')])
revise('World/Assets/Hida/HidaSurface.shader',[
 ('        _NormalStrength ("Detail strength", Range(0,1.5)) = .75','''        [NoScaleOffset] _ShopContact ("Furniture footprint", 2D) = "white" {}
        _FloorWeight ("Floor contact", Range(0,1)) = 1
        _NormalStrength ("Detail strength", Range(0,1.5)) = .75'''),
 ('        #pragma shader_feature_local _ HIDA_PBR HIDA_SIGN','''        #pragma shader_feature_local _ HIDA_PBR HIDA_SIGN
        #pragma shader_feature_local _ HIDA_FLOOR'''),
 ('        float4 _MainTex_TexelSize;','''        float4 _MainTex_TexelSize;
        #if defined(HIDA_FLOOR)
        sampler2D _ShopContact;
        half _FloorWeight;
        #endif'''),
 ('            o.shelterTone=half2(v.texcoord3.x,.5h);','''            o.shelterTone=half2(v.texcoord3.x,.5h);
            #if defined(HIDA_FLOOR)
            o.shelterTone=v.texcoord3.xy;
            #else'''),
 ('            #endif\n        }\n        void surf','''            #endif
            #endif
        }
        void surf'''),
 ('                half wave=IN.shelterTone.y;','''                #if defined(HIDA_FLOOR)
                half wave=.5h;
                #else
                half wave=IN.shelterTone.y;
                #endif'''),
 ('            o.Occlusion *= 1.0h - saturate(IN.shelterTone.x);','''            #if defined(HIDA_FLOOR)
                // Projected static furniture only. The Standard direct pass
                // uses an unshadowed wash light, so attenuate it gently as well.
                half lost=(1.0h-tex2D(_ShopContact,IN.shelterTone.xy).r)*_FloorWeight;
                o.Occlusion *= (1.0h-.76h*lost)*(1.0h-.134h*frac(2*IN.shelterTone.y));
                o.Albedo *= 1.0h-.445h*lost;
                o.Smoothness *= 1.0h-.21h*lost;
            #else
                o.Occlusion *= 1.0h - saturate(IN.shelterTone.x);
            #endif''')])
revise('World/Assets/Editor/HidaLens.cs',[
 ('    if(id=="soba60"||id=="inn88")Shot(','''    if(id=="soba60"||id=="cafe68"||id=="craft64"||id=="cafe92"){
     var floor=HidaFloorContact.Bound();
     var eye=home+U*1.31f+f*2.45f;
     var aim=home+U*.17f+f*4.17f+side*1.93f;
     float original=floor.GetFloat("_FloorWeight");
     try{
      floor.SetFloat("_FloorWeight",0);Shot("FootBare_"+id,eye,aim,60);
      floor.SetFloat("_FloorWeight",1);Shot("Foot_"+id,eye,aim,60);
     }finally{floor.SetFloat("_FloorWeight",original);}
    }
    if(id=="soba60"||id=="inn88")Shot(''')])
content=''.join(out)
dst=folder/'contact.patch'
if dst.exists():assert dst.read_text()==content
else:dst.write_text(content,encoding='utf-8',newline='\n')
print('Prepared',len(out),'diff lines')
