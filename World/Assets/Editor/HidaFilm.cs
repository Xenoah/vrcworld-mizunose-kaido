// Render the measured physical path. Only camera orientation and eye height are editorial.
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using Object=UnityEngine.Object;
public static class HidaFilm {
 struct Pose {public Vector3 p,f;}
 static int index;
 static float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
 public static void Run(){
  if(!Application.isBatchMode)throw new InvalidOperationException("Run as an isolated batch");
  string root=Mizunose.Root,output=Path.Combine(root,"RenderCache","Walk01");
  Directory.CreateDirectory(output);
  var routes=new Dictionary<string,List<Pose>>();
  foreach(var line in File.ReadLines(Path.Combine(root,"Reports","Unity-trace.csv")).Skip(1)){
   if(!line.StartsWith("modern,")&&!line.StartsWith("entry_soba60,"))continue;
   var s=line.Split(',');
   if(!routes.ContainsKey(s[0]))routes[s[0]]=new List<Pose>();
   var path=routes[s[0]];
   if(s[9]!="1"||int.Parse(s[1])!=path.Count)throw new Exception("Check trajectory");
   path.Add(new Pose{p=new Vector3(F(s[3]),F(s[4]),F(s[5])),f=new Vector3(F(s[6]),F(s[7]),F(s[8]))});
  }
  EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  var actions=new List<Action<float>>();
  foreach(var a in Object.FindObjectsOfType<Animator>()){
   if(!a.transform.parent||a.transform.parent.name!="Hida Walkers")continue;
   var ctrl=a.runtimeAnimatorController as AnimatorController;
   if(!ctrl)continue;
   var state=ctrl.layers[0].stateMachine.defaultState;
   var clip=state.motion as AnimationClip;
   if(!clip)continue;
   var go=a.gameObject;float offset=state.cycleOffset*clip.length;
   actions.Add(t=>clip.SampleAnimation(go,Mathf.Repeat(offset+t,clip.length)));
  }
  var camera=new GameObject("Mizunose pedestrian eye").AddComponent<Camera>();
  camera.enabled=false;camera.allowHDR=true;camera.clearFlags=CameraClearFlags.Skybox;
  camera.nearClipPlane=.028f;camera.farClipPlane=3500f;camera.fieldOfView=65;
  int w=1280,h=720;
  var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
  camera.targetTexture=rt;
  var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
  index=0;
  var previous=RenderTexture.active;
  try{
   for(int cut=0;cut<2;cut++){
    var path=routes[cut==0?"modern":"entry_soba60"];
    int length=cut==0?150:225;
    for(int frame=0;frame<length;frame++){
     int i=frame*2+(cut==0?850:0);
     var pose=path[i];
     Vector3 facing=Vector3.zero;
     for(int j=-18;j<=18;j++)facing+=path[Mathf.Clamp(i+j,0,path.Count-1)].f*(19-Math.Abs(j));
     float u=frame/(float)(length-1);
     float yaw=cut==0?Mathf.SmoothStep(-25,-6,u):Mathf.SmoothStep(0,22,(u-.5f)*2);
     float pitch=cut==0?6:4+5*Mathf.SmoothStep(0,1,u);
     camera.transform.SetPositionAndRotation(pose.p+Vector3.up*1.62f,Quaternion.LookRotation(facing.normalized,Vector3.up)*Quaternion.Euler(pitch,yaw,0));
     foreach(var a in actions)a(index/30f);
     camera.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,w,h),0,0,false);
     RenderTexture.active=previous;
     File.WriteAllBytes(Path.Combine(output,index.ToString("D4")+".jpg"),pixels.EncodeToJPG(97));
     index++;
    }
   }
  }finally{
   RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
   Object.DestroyImmediate(pixels);Object.DestroyImmediate(camera.gameObject);
  }
  Debug.Log("MIZUNOSE walk frames "+index+" walkers "+actions.Count);
 }
}