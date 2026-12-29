using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using VRC.SDKBase.Editor;
using VRC.SDK3.Components;
using Object=UnityEngine.Object;
using Watch=System.Diagnostics.Stopwatch;

// Everything in this file runs in the Editor only. No online publish API.
public static class HidaReview{
 static string Output=>Path.Combine(Mizunose.Root,"Reports");
 static string Media=>Path.Combine(Mizunose.Root,"Shots","Packed02");
 static void Load(){
  if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())throw new OperationCanceledException();
  EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  Directory.CreateDirectory(Output);Directory.CreateDirectory(Media);
  Physics.SyncTransforms();
  var desc=Object.FindObjectOfType<VRCSceneDescriptor>();
  if(!desc||desc.spawns==null||desc.spawns.Length==0||!desc.spawns[0])throw new Exception("Spawn missing");
  foreach(var f in AssetDatabase.FindAssets("t:Shader",new[]{"Assets/Hida"})){
   var sh=AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(f));
   if(sh&&ShaderUtil.ShaderHasError(sh))throw new Exception("Shader import failed: "+sh.name);
  }
  if(UdonSharp.UdonSharpProgramAsset.AnyUdonSharpScriptHasError())throw new Exception("Compile all Udon scripts first");
 }
 static void Check(Mizunose.Plan plan){
  var log=new StringBuilder("path,samples,unsupported,obstructed,maxRise_m,firstIssue\n");
  int issues=0;
  foreach(var road in plan.route){
   int hits=0,miss=0,blocked=0;float rise=0;float lastY=float.NaN;string first="";
   var points=road.Path();var list=new Collider[32];
   for(int i=1;i<points.Length;i++){
    int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(points[i-1],points[i])/.08f));
    for(int j=(i==1?0:1);j<=n;j++){
     var p=Vector3.Lerp(points[i-1],points[i],(float)j/n);hits++;
     if(!Physics.Raycast(p+Vector3.up*.23f,Vector3.down,out RaycastHit ground,.72f,~0,QueryTriggerInteraction.Ignore)){
      miss++;if(first=="")first="gap at "+p.ToString("F2").Replace(","," ");continue;
     }
     if(!float.IsNaN(lastY))rise=Mathf.Max(rise,Mathf.Abs(lastY-ground.point.y));lastY=ground.point.y;
     int c=Physics.OverlapCapsuleNonAlloc(ground.point+Vector3.up*.55f,ground.point+Vector3.up*1.45f,.30f,list,~0,QueryTriggerInteraction.Ignore);
     for(int k=0;k<c;k++)if(list[k]!=ground.collider){
      blocked++;if(first=="")first=list[k].name+" at "+p.ToString("F2").Replace(","," ");break;
     }
    }
   }
   log.AppendLine(FormattableString.Invariant($"{road.name},{hits},{miss},{blocked},{rise:F4},{first}"));
   issues+=miss+blocked;
  }
  File.WriteAllText(Path.Combine(Output,"Unity-physics.csv"),log.ToString());
  Debug.Log("MIZUNOSE Physics.Simulated continuous routes (stationary world). Issues: "+issues);
 }
 static long Stat(string name){
  var property=typeof(Editor).Assembly.GetType("UnityEditor.UnityStats")?.GetProperty(name,System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
  if(property==null)return -1;return Convert.ToInt64(property.GetValue(null));
 }
 static void Capture(Camera c,RenderTexture rt,Texture2D image,string basename,StringBuilder log){
  var elapsed=new List<double>();
  var prev=RenderTexture.active;
  for(int i=0;i<6;i++){
   var watch=Watch.StartNew();c.Render();RenderTexture.active=rt;
   image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
   watch.Stop();if(i>0)elapsed.Add(watch.Elapsed.TotalMilliseconds);
  }
  RenderTexture.active=prev;
  image.Apply(false,false);
  elapsed.Sort();
  File.WriteAllBytes(Path.Combine(Media,"Packed02_"+basename+".png"),image.EncodeToPNG());
  log.AppendLine(FormattableString.Invariant($"{basename},{rt.width},{rt.height},{elapsed[2]:F3},{Stat("batches")},{Stat("triangles")},{Stat("setPassCalls")}"));
 }
 [MenuItem("Mizunose/3. Inspect and render locally")]
 public static void Verify(){
  Load();var plan=Mizunose.Read();Check(plan);
  var sw=Object.FindObjectOfType<HidaLight>();
  var road=AssetDatabase.LoadAssetAtPath<Material>(Mizunose.gen+"Kaido.mat");
  var g=new GameObject("QA camera");var c=g.AddComponent<Camera>();c.enabled=false;
  c.nearClipPlane=.015f;c.farClipPlane=3600;c.allowHDR=true;c.clearFlags=CameraClearFlags.Skybox;
  var rt=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
  c.targetTexture=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
  var log=new StringBuilder("view,width,height,median_synchronous_render_readback_ms,editor_batches,editor_tris,editor_setpass\n");
  try{
   foreach(var shot in plan.shots){
    if(shot.night!=sw.festival.activeSelf)sw.Interact();
    c.transform.position=Mizunose.V(shot.eye);c.transform.LookAt(Mizunose.V(shot.target));c.fieldOfView=shot.fov;
    if(shot.name.StartsWith("Road_")){
     road.SetFloat("_MicroRelief",0);Capture(c,rt,image,shot.name+"_Base",log);
     road.SetFloat("_MicroRelief",1);
    }
    Capture(c,rt,image,shot.name,log);
   }
  }finally{
   if(road)road.SetFloat("_MicroRelief",1);if(sw&&sw.festival.activeSelf)sw.Interact();
   c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(g);
   File.WriteAllText(Path.Combine(Output,"Unity-views.csv"),log.ToString());
  }
  var notes=new StringBuilder();
  notes.AppendLine("Editor synchronous render + CPU texture readback. Excludes first warmup. Not headset or client FPS. Editor counters can be unavailable (-1) or report the most recently rendered editor view.");
  notes.AppendLine(SystemInfo.graphicsDeviceName+" "+SystemInfo.graphicsDeviceVersion+" Unity "+Application.unityVersion);
  notes.AppendLine("Renderers "+Object.FindObjectsOfType<Renderer>().Length+" LOD groups "+Object.FindObjectsOfType<LODGroup>().Length+" colliders "+Object.FindObjectsOfType<Collider>().Length);
  notes.AppendLine("Assets bytes "+Directory.GetFiles(Application.dataPath,"*",SearchOption.AllDirectories).Sum(f=>new FileInfo(f).Length));
  File.WriteAllText(Path.Combine(Output,"Unity-system.txt"),notes.ToString());
 }
 [MenuItem("Mizunose/4. Build local VRChat world file")]
 public static void BuildLocal(){
  Load();var start=DateTime.UtcNow.AddSeconds(-3);
  if(VRC_SdkBuilder.RunExportSceneResource==null)throw new Exception("No active VRChat SDK world exporter");
  if(!VRC_SdkBuilder.RunExportSceneResource())throw new Exception("World export returned false. See the SDK log.");
  string path=SessionState.GetString("VRC.SDK3.Editor_patToLastBuild","");
  if(!File.Exists(path))path=Uri.UnescapeDataString(EditorPrefs.GetString("lastVRCPath",""));
  if(!File.Exists(path)||File.GetLastWriteTimeUtc(path)<start||!path.EndsWith(".vrcw",StringComparison.OrdinalIgnoreCase))throw new Exception("A fresh SDK world file could not be verified");
  string dst=Path.Combine(Output,"Mizunose-Packed02-PC-Local.vrcw");File.Copy(path,dst,true);
  Debug.Log("VRCHAT_LOCAL_BUILD "+dst+" bytes "+new FileInfo(dst).Length);
 }
}
