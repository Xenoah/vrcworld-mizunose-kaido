using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using VRC.Udon;
using Object=UnityEngine.Object;

// Standalone, editor-only recording of a running ClientSim session. No world scripts or uploads.
public static class HidaFootage {
 static readonly Vector3 U=Vector3.up;
 static readonly string Key="Mizunose.film.active";
 public static bool Active=>SessionState.GetBool(Key,false);
 public static void Run(){
  if(!Application.isBatchMode)throw new Exception("Use an isolated Editor");
  SessionState.SetBool(Key,true);HidaSim.Run();
 }
 static Camera c;
 static Texture2D pixels;static RenderTexture rt;
 static string frames;
 static int i,market,cove,sourceFrame=-1;
 static Vector3 camBus,camHorse;
 static AudioSource[] layers;
 static Transform bus,horse;
 static Animator gait;
 static UdonBehaviour timeSwitch;
 static GameObject festival;
 static Mizunose.Plan plan;
 static readonly Dictionary<string,List<Vector3>> tracks=new Dictionary<string,List<Vector3>>();
 static StreamWriter audio,poses;
 static float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
 static string V(Vector3 v)=>FormattableString.Invariant($"{v.x:F5},{v.y:F5},{v.z:F5}");
 static Vector3 Flat(Vector3 v){v.y=0;return v.normalized;}
 static void Init(){
  frames=Path.Combine(Mizunose.Root,"RenderCache","Film06");
  Directory.CreateDirectory(frames);
  foreach(var line in File.ReadLines(Path.Combine(Mizunose.Root,"Reports","Unity-trace.csv")).Skip(1)){
   if(!line.StartsWith("modern,")&&!line.StartsWith("entry_soba84,")&&!line.StartsWith("pier,"))continue;
   string[] s=line.Split(',');
   if(!tracks.ContainsKey(s[0]))tracks[s[0]]=new List<Vector3>();
   var t=tracks[s[0]];if(int.Parse(s[1])!=t.Count||s[9]!="1")throw new Exception("Invalid measured track");
   t.Add(new Vector3(F(s[3]),F(s[4]),F(s[5])));
  }
  market=tracks["modern"].FindIndex(v=>v.z>= -45f);
  cove=tracks["pier"].Count-253;
  plan=Mizunose.Read();
  c=new GameObject("ClientSim | tracking view").AddComponent<Camera>();c.enabled=false;
  c.clearFlags=CameraClearFlags.Skybox;c.allowHDR=true;c.nearClipPlane=.035f;c.farClipPlane=3500;
  rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
  pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
  c.targetTexture=rt;
  bus=GameObject.Find("LakesideBus").transform;horse=GameObject.Find("Kaido - packhorse and groom").transform.Find("Uma");
  timeSwitch=Object.FindObjectsOfType<UdonBehaviour>().First(x=>x.TryGetProgramVariable<GameObject>("festival",out var n)&&n!=null);
  festival=timeSwitch.GetProgramVariable("festival") as GameObject;
  layers=Object.FindObjectsOfType<AudioSource>(true).Where(s=>s.clip&&s.name.StartsWith("Sound | ")).OrderBy(s=>s.name).ThenBy(s=>s.transform.position.z).ToArray();
  if(layers.Length<58)throw new Exception("Unexpected spatial clip count: "+layers.Length);
  gait=horse.parent.GetComponent<Animator>();
  if(!gait||gait.layerCount<2)throw new InvalidOperationException("Horse gait unavailable");
  foreach(string name in new[]{"kei_engine","saloon_engine","bus_engine","road_tyre","kaido_hooves"})
   if(layers.Count(s=>s.clip.name==name)!=(name=="road_tyre"?3:1))
    throw new InvalidOperationException("Missing or duplicated local sound "+name);
  audio=new StreamWriter(Path.Combine(Mizunose.Root,"Reports","Unity-film-audio.csv"),false,new UTF8Encoding(false));
  poses=new StreamWriter(Path.Combine(Mizunose.Root,"Reports","Unity-film-frames.csv"),false,new UTF8Encoding(false));
  audio.WriteLine("frame,cut,id,clip,volume,pitch,x,y,z,near,far,pan,distance,gait_cycles");
  poses.WriteLine("frame,cut,time,sourceFrame,eyeX,eyeY,eyeZ,targetX,targetY,targetZ,busZ,horseZ,night,routeIndex");
  Debug.Log("MIZUNOSE film audio and cameras initialized");
 }
 static void RecordSound(int cut,Vector3 p){
  for(int k=0;k<layers.Length;k++){
   var a=layers[k];if(!a||!a.isActiveAndEnabled||!a.clip)continue;
   var loc=a.transform.position;Vector3 d=loc-p;float r=d.magnitude;
   if(r>=a.maxDistance)continue;
   float pan=Vector3.Dot(c.transform.right,d.normalized);
   float cycles=a.clip.name=="kaido_hooves"?gait.GetCurrentAnimatorStateInfo(1).normalizedTime:-1f;
   audio.WriteLine(FormattableString.Invariant($"{i},{cut},{k},{a.clip.name},{a.volume:F4},{a.pitch:F5},{V(loc)},{a.minDistance:F4},{a.maxDistance:F4},{pan:F4},{r:F4},{cycles:F6}"));
  }
 }
 public static bool Record(){
  if(c==null)Init();
  if(sourceFrame<0){Time.captureFramerate=30;sourceFrame=Time.frameCount;return false;}
  if(sourceFrame==Time.frameCount)return false;
  sourceFrame=Time.frameCount;
  int cut=i<120?0:i<300?1:i<405?2:i<525?3:i<630?4:i<750?5:6;
  int q=i-new[]{0,120,300,405,525,630,750}[cut];
  bool dark=cut>=4;
  if(dark!=festival.activeSelf){timeSwitch.Interact();if(timeSwitch.HasError||dark!=festival.activeSelf)throw new Exception("Udon light change failed");}
  Vector3 eye,target;float fov;int j=-1;
  if(cut==0||cut==1||cut==4||cut==5){
   var pos=tracks[cut==1?"entry_soba84":cut==5?"pier":"modern"];
   j=(cut==1?39:cut==5?cove:cut==4?market-70:market)+q*2;
   var f=Flat(pos[Math.Min(j+24,pos.Count-1)]-pos[Math.Max(0,j-24)]);
   var right=Vector3.Cross(U,f);
   eye=pos[j]+U*1.62f;
   if(cut==0){
    target=eye+f*9f-right*Mathf.SmoothStep(3.6f,.28f,q/119f)-U*.67f;
    fov=60;
   }else if(cut==1){
    target=eye+f*4.6f+right*Mathf.SmoothStep(-.35f,2.9f,(q-68)/111f)-U*.58f;
    fov=66;
   }else if(cut==4){
    target=eye+f*10f+right*3.35f+U*Mathf.SmoothStep(.28f,4f,q/104f);
    fov=66;
   }else{
    var lake=plan.shots.First(t=>t.name=="13_StarLake");
    target=Mizunose.V(lake.target)+U*Mathf.SmoothStep(-16,30,q/119f);
    fov=58;
   }
  }else if(cut==2){
   if(q==0){
    float z=bus.position.z-10.8f;
    var near=plan.Path("highway").OrderBy(a=>Mathf.Abs(a.z-z)).First();
    camBus=near+Vector3.left*2.68f+U*1.63f;
   }
   eye=camBus;target=bus.position+bus.forward*.78f+U*1.44f;fov=51;
  }else if(cut==3){
   if(q==0){
    var near=plan.Path("edo").OrderBy(a=>Mathf.Abs(a.z-horse.position.z)).First();
    camHorse=near+Vector3.right*2.68f+Flat(horse.forward)*4.95f+U*1.54f;
   }
   eye=camHorse;target=horse.position+Flat(horse.forward)*.85f+U*1.06f;fov=52;
  }else{
   var high=plan.shots.First(t=>t.name=="10_AboveClouds");
   eye=Mizunose.V(high.eye);target=Mizunose.V(high.target)+Vector3.right*Mathf.SmoothStep(-47,57,q/89f);fov=61;
  }
  c.transform.position=eye;c.transform.LookAt(target);c.fieldOfView=fov;
  var old=RenderTexture.active;
  c.Render();RenderTexture.active=rt;
  pixels.ReadPixels(new Rect(0,0,1280,720),0,0,false);RenderTexture.active=old;
  File.WriteAllBytes(Path.Combine(frames,i.ToString("D4")+".jpg"),pixels.EncodeToJPG(96));
  RecordSound(cut,eye);
  poses.WriteLine(FormattableString.Invariant($"{i},{cut},{Time.time:F5},{Time.frameCount},{V(eye)},{V(target)},{bus.position.z:F4},{horse.position.z:F4},{dark},{j}"));
  if((++i)%30==0){audio.Flush();poses.Flush();Debug.Log("MIZUNOSE film "+i+"/840");}
  if(i<840)return false;
  if(festival.activeSelf)timeSwitch.Interact();
  Time.captureFramerate=0;audio.Dispose();poses.Dispose();
  c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(pixels);Object.Destroy(c.gameObject);
  return true;
 }
}