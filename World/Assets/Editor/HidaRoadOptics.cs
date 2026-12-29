// Measure the same real road patch in the authored scene, with no mesh changes.
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Text;
using System.Linq;
using Object=UnityEngine.Object;
public static class HidaRoadOptics {
 const int Width=1600,Height=900;
 static Color32[] Frame(Camera c,RenderTexture rt,Texture2D tex,string dst){
  var active=RenderTexture.active;
  try{
   c.Render();RenderTexture.active=rt;
   tex.ReadPixels(new Rect(0,0,Width,Height),0,0,false);tex.Apply(false,false);
   if(File.Exists(dst))throw new IOException("Use a new output directory");
   File.WriteAllBytes(dst,tex.EncodeToPNG());
   return tex.GetPixels32();
  }finally{RenderTexture.active=active;}
 }
 static string Difference(Color32[] orig,Color32[] sample){
  int rowCount=0,changed=0,diff=0,max=0;
  double sq=0;
  for(int y=Height/2-96;y<Height/2+96;y++)for(int x=Width/2-96;x<Width/2+96;x++){
   var a=orig[y*Width+x];var b=sample[y*Width+x];
   int r=Math.Abs(a.r-b.r),g=Math.Abs(a.g-b.g),bl=Math.Abs(a.b-b.b);
   diff+=r+g+bl;max=Math.Max(max,Math.Max(Math.Max(r,g),bl));
   sq+=r*r+g*g+bl*bl;
   if(r+g+bl>0)changed++;
   rowCount++;
  }
  return FormattableString.Invariant($"{rowCount},{changed},{diff/(3d*rowCount):F6},{Math.Sqrt(sq/(3*rowCount)):F6},{max}");
 }
 public static void Run(){
  EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  Physics.SyncTransforms();
  var asphalt=AssetDatabase.LoadAssetAtPath<Material>(Mizunose.gen+"Kaido.mat");
  if(!asphalt||asphalt.shader.name!="Hida/Kaido Asphalt"||ShaderUtil.ShaderHasError(asphalt.shader))throw new Exception("Unexpected road shader");
  var grain=Mizunose.Read().shots.First(x=>x.name=="Road_grain");
  Vector3 target=Mizunose.V(grain.target);
  if(!Physics.Raycast(target+Vector3.up*.51f,Vector3.down,out var floor,.99f,~0,QueryTriggerInteraction.Ignore))throw new Exception("Missing surface");
  if(!floor.collider.name.Contains("Kaido"))throw new Exception("Expected asphalt, found "+floor.collider.name);
  target=floor.point;
  var folder=Path.Combine(Mizunose.Root,"Shots","Road06",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
  Directory.CreateDirectory(folder);
  var log=new StringBuilder("slant_m,height_m,projected_mm_per_pixel,dry_or_wet,collider,samples,changed,MAE_RGB8,RMSE_RGB8,maxChannel\n");
  File.WriteAllText(Path.Combine(folder,"method.txt"),
    FormattableString.Invariant($"Surface {target.x:F6},{target.y:F6},{target.z:F6} m. D3D11 Editor, 1600x900 2x MSAA, 47 degree vertical. Optical axis pitched 49 degrees down. Footprint perpendicular to optical axis at centre. Central 192 x 192 px, display RGB 0..255, baseline at wetness 0.12, relief off. Grain uses the same wetness, Wet uses 0.85. Grain is compared to Flat. Wet is compared to Grain. Camera and scene unchanged within each triplet. Centre height is vertical over the target point.\n"));
  var c=new GameObject("Optics probe").AddComponent<Camera>();
  c.enabled=false;c.nearClipPlane=.009f;c.farClipPlane=3600;c.allowHDR=true;c.clearFlags=CameraClearFlags.Skybox;
  c.fieldOfView=47;c.transform.rotation=Quaternion.Euler(49,0,0);
  var tex=new Texture2D(Width,Height,TextureFormat.RGB24,false);
  var rt=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
  c.targetTexture=rt;
  float wet=asphalt.GetFloat("_Wet"),micro=asphalt.GetFloat("_MicroRelief");
  try{
   int n=0;
   foreach(float distance in new[]{.11f,.42f,1.95f,5.8f,12.5f,27f}){
    c.transform.position=target-distance*c.transform.forward;
    float scale=2000f*distance*Mathf.Tan(c.fieldOfView*Mathf.Deg2Rad*.5f)/Height;
    Color32[] baseline=null,relief=null;
    foreach(string label in new[]{"Flat","Grain","Wet"}){
     asphalt.SetFloat("_MicroRelief",label=="Flat"?0:1);
     asphalt.SetFloat("_Wet",label=="Wet"?.85f:.12f);
     string name=FormattableString.Invariant($"Pavement06_{n:00}_{label}.png");
     c.Render();
     var sample=Frame(c,rt,tex,Path.Combine(folder,name));
     if(label=="Flat")baseline=sample;
     else{
      var reference=label=="Grain"?baseline:relief;
      if(label=="Grain")relief=sample;
      log.AppendLine(FormattableString.Invariant($"{distance:F3},{c.transform.position.y-target.y:F5},{scale:F5},{label},{floor.collider.name},")+Difference(reference,sample));
     }
    }
    n++;
   }
   File.WriteAllText(Path.Combine(folder,"comparison.csv"),log.ToString(),new UTF8Encoding(false));
   Vector3 patch=new Vector3(-10.728468f,6.864275f,-67.25f);
   if(!Physics.Raycast(patch+Vector3.up*.50f,Vector3.down,out var pad,1f,~0,QueryTriggerInteraction.Ignore)||!pad.collider.name.Contains("Kaido"))
    throw new Exception("Missing asphalt near repair strip");
   patch=pad.point;
   var tests=new[]{
     new Vector4(.26f,51f,-15f,0f),new Vector4(.75f,14f,23f,0f),new Vector4(1.48f,52f,-19f,0f),new Vector4(.63f,9f,12f,1f)
   };
   var evidence=new StringBuilder("number,distance_m,pitch_deg,yaw_deg,target_x,target_y,target_z,collider,mode,samples,changed,MAE_RGB8,RMSE_RGB8,maxChannel\n");
   int j=0;
   foreach(var test in tests){
    var aim=test.w==0?patch:target;
    c.transform.rotation=Quaternion.Euler(test.y,test.z,0);
    c.transform.position=aim-c.transform.forward*test.x;
    Color32[] relief=null;
    foreach (var label in new[]{"Dry","Wet"}){
     asphalt.SetFloat("_MicroRelief",1);
     asphalt.SetFloat("_Wet",label=="Wet"?.85f:.12f);
     string name=FormattableString.Invariant($"Detail06_{j:00}_{label}.png");
     c.Render();var sample=Frame(c,rt,tex,Path.Combine(folder,name));
     if(label=="Dry")relief=sample;
     else evidence.AppendLine(FormattableString.Invariant($"{j},{test.x:F3},{test.y:F1},{test.z:F1},{aim.x:F4},{aim.y:F4},{aim.z:F4},{(test.w==0?pad:floor).collider.name},{label},")+Difference(relief,sample));
    }
    j++;
   }
   File.WriteAllText(Path.Combine(folder,"repair.csv"),evidence.ToString(),new UTF8Encoding(false));
   Debug.Log("MIZUNOSE optics "+folder);
  }finally{
   asphalt.SetFloat("_Wet",wet);asphalt.SetFloat("_MicroRelief",micro);
   c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(c.gameObject);
  }
 }
}
