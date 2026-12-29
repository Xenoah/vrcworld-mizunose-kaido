using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using VRC.Core;
using VRC.Editor;
using VRC.SDKBase;
using VRC.SDKBase.Editor;
#if UDON
using VRC.SDK3.Editor;
#endif
using VRC.SDK3.Components;
using Process=System.Diagnostics.Process;

// Use only the SDK panel's public, local builder API. Never start a second client or reload one.
public static class HidaSdkPanel {
 public static void Prepare(){
  if(!Application.isBatchMode)throw new Exception("Batch only");
  VRC.Editor.EnvConfig.SetActiveSDKDefines();
  AssetDatabase.SaveAssets();
  Debug.Log("MIZUNOSE active SDK defines configured for "+EditorUserBuildSettings.activeBuildTarget);
 }
#if UDON
 const string State="Mizunose.PanelLocal.Active";
 static bool done,invoked,allowClient;
 [InitializeOnLoadMethod]
 static void AfterReload(){
  if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("HidaSdkPanel.Run"))return;
  if(!SessionState.GetBool(State,false))return;
  report=Path.Combine(Mizunose.Root,"Reports","Unity-SDK-panel.txt");
  invoked=SessionState.GetBool(State+".build",false);
  until=SessionState.GetFloat(State+".limit",(float)EditorApplication.timeSinceStartup+40f);
  allowClient=Environment.GetCommandLineArgs().Contains("-mizunoseAllowNewDesktopClient");
  EditorApplication.update-=Tick;
  EditorApplication.update+=Tick;
  Log("Resuming public SDK panel checks after domain reload");
 }
 static double until;
 static string report;
 static void Log(string line){
  Debug.Log("MIZUNOSE_SDK "+line);
  File.AppendAllText(report,DateTime.UtcNow.ToString("o")+" "+line+Environment.NewLine);
 }
 static void End(int code,string line){
  if(done)return;done=true;SessionState.SetBool(State,false);EditorApplication.update-=Tick;
  Log(line);EditorApplication.Exit(code);
 }
 public static void Run(){
  if(!Application.isBatchMode)throw new Exception("Isolated batch only");
  report=Path.Combine(Mizunose.Root,"Reports","Unity-SDK-panel.txt");
  EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  var manager=UnityEngine.Object.FindObjectOfType<PipelineManager>();
  if(!manager||!string.IsNullOrWhiteSpace(manager.blueprintId))throw new Exception("Not an unlinked test scene");
  if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)throw new Exception("Only standalone PC");
  Log("Unity "+Application.unityVersion+" active scene "+Mizunose.scenePath);
  allowClient=Environment.GetCommandLineArgs().Contains("-mizunoseAllowNewDesktopClient");
  Log("SDK client count "+VRCSettings.NumClients+" forceNonVR "+VRCSettings.ForceNoVR+" watch "+VRCSettings.WatchWorlds);
  until=EditorApplication.timeSinceStartup+55;
  SessionState.SetBool(State,true);SessionState.SetBool(State+".build",false);
  SessionState.SetFloat(State+".limit",(float)until);
  EditorApplication.update+=Tick;
  if(!EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel"))End(2,"SDK menu unavailable in batch mode");
 }
 static bool MayTest()=>allowClient && VRCSettings.NumClients==1 && VRCSettings.ForceNoVR && !VRCSettings.WatchWorlds &&
  Process.GetProcessesByName("VRChat").Length==0 && Process.GetProcessesByName("Unity").Length==1;
 static async void Tick(){
  if(done)return;
  if(EditorApplication.timeSinceStartup>=until){
   End(2,invoked?"Build timed out":!VRCSdkControlPanel.window?"SDK window unavailable":!APIUser.IsLoggedIn?"No authenticated SDK session in batch":"No ready SDK builder in batch");return;
  }
  if(invoked||EditorApplication.isCompiling||EditorApplication.isUpdating||!VRCSdkControlPanel.window||!APIUser.IsLoggedIn)return;
  try{
   if(!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder)||builder==null)return;
   invoked=true;until=EditorApplication.timeSinceStartup+1100;SessionState.SetBool(State+".build",true);SessionState.SetFloat(State+".limit",(float)until);
   if(MayTest()){
    Log("Invoking public SDK BuildAndTest with one non-VR client");
    await builder.BuildAndTest();
    End(0,"SDK build and test call completed. Confirm client scene load separately.");
   }else{
    Log("Local build only. Automatic new desktop client requirements not met");
    string path=await builder.Build();
    if(!File.Exists(path)||Path.GetExtension(path).ToLowerInvariant()!=".vrcw")throw new Exception("Output path unavailable");
    End(0,"SDK panel local build succeeded, bytes "+new FileInfo(path).Length);
   }
  }catch(Exception e){End(2,"SDK panel operation stopped, "+e.GetType().Name);}
 }
#endif
}