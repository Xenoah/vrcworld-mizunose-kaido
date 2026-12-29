using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Text;
using VRC.SDKBase;
// Auxiliary test for ClientSim. No test components or teleports are added to the scene on disk.
public static class HidaStopProbe {
 static Transform car;static Vector3 start,obstacle,stopped;static Quaternion home;
 static float t0,prevTime,release;static int state;static Vector3 prev;static float best=999,slow=0,stoppedAt=-1;
 static readonly StringBuilder rows=new StringBuilder("elapsed_s,x,y,z,player_x,player_y,player_z,speed_mps,noseClearance_m,state\n");
 static int captures;
 static float Range(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
 static string CSV(Vector3 a)=>FormattableString.Invariant($"{a.x:F4},{a.y:F4},{a.z:F4}");
 public static string Result {get;private set;}
 static void Snapshot(string name,Vector3 cam,Vector3 target){
  var c=new GameObject("Yield test viewpoint").AddComponent<Camera>();c.enabled=false;
  c.gameObject.hideFlags=HideFlags.HideAndDontSave;
  c.transform.position=cam;c.transform.LookAt(target);
  c.clearFlags=CameraClearFlags.Skybox;c.fieldOfView=62;c.farClipPlane=2700;c.nearClipPlane=.03f;
  var prevRT=RenderTexture.active;
  var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
  var t=new Texture2D(1280,720,TextureFormat.RGB24,false);
  try{
   c.targetTexture=rt;c.Render();RenderTexture.active=rt;
   t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();
   var outDir=Path.Combine(Mizunose.Root,"Shots","Play05");Directory.CreateDirectory(outDir);
   File.WriteAllBytes(Path.Combine(outDir,"ClientSim_"+name+".png"),t.EncodeToPNG());
  }finally{c.targetTexture=null;RenderTexture.active=prevRT;RenderTexture.ReleaseTemporary(rt);
   UnityEngine.Object.Destroy(t);UnityEngine.Object.Destroy(c.gameObject);}
 }
 static void Place(VRCPlayerApi p){
  // Use a straight section of the active bus's route after release from the scheduled stop.
  car=GameObject.Find("LakesideBus").transform;
  var road=Mizunose.Read().Path("highway");
  float q=car.position.z-11f;int k=Mathf.Clamp(Mathf.FloorToInt((q-road[0].z)*.5f),0,road.Length-2);
  var a=road[k];var b=road[k+1];var along=(a-b).normalized;
  obstacle=Vector3.Lerp(a,b,(q-a.z)/(b.z-a.z))+Vector3.Cross(along,Vector3.up).normalized*1.61f;
  if(!Physics.Raycast(obstacle+Vector3.up*.8f,Vector3.down,out RaycastHit hit,2f,~0,QueryTriggerInteraction.Ignore))throw new Exception("No bus lane under test point");
  obstacle.y=hit.point.y+.045f;
  start=p.GetPosition();home=p.GetRotation();
  p.TeleportTo(obstacle,Quaternion.LookRotation(-along,Vector3.up));
  prev=car.position;prevTime=t0=Time.time;state=1;
 }
 static bool End(VRCPlayerApi p,string reason){
  p.TeleportTo(start,home);state=3;
  HidaAxleProbe.Save();Result=reason;
  File.WriteAllText(Path.Combine(Mizunose.Root,"Reports","Unity-bus.csv"),rows.ToString());
  Debug.Log("MIZUNOSE ClientSim yield test "+(reason??"passed")+" min clearance m "+best+" stationary seconds "+slow);
  return true;
 }
 public static bool Tick(VRCPlayerApi p){
  HidaAxleProbe.Record();if(state==0){Place(p);return false;}
  if(state==3)return true;
  float now=Time.time,delta=now-prevTime;
  if(delta<.001f)return false;
  var pos=car.position;float speed=Range(prev,pos)/delta;
  prev=pos;prevTime=now;
  Vector3 nose=pos+car.forward*3.28f,player=p.GetPosition();
  float clearance=Vector3.Dot(obstacle-nose,car.forward);
  rows.AppendLine(FormattableString.Invariant($"{now-t0:F4},{CSV(pos)},{CSV(player)},{speed:F4},{clearance:F4},{state}"));
  if(now-t0>15)return End(p,"Timeout waiting for bus");
  if(state==1){
   if(now-t0>.5f&&Range(player,obstacle)>.4f)return End(p,"Player left the road");
   best=Math.Min(best,clearance);
   if(clearance<.35f)return End(p,"Bus crossed the observer");
   if(speed<.04f&&clearance<6){
    if(stoppedAt<0)stoppedAt=now;
    slow=now-stoppedAt;
    if(slow>.26f&&captures==0){
     Snapshot("yield",player+Vector3.up*1.6f,nose+Vector3.up*1.25f);captures++;
    }
    if(slow>=1.25f){
     stopped=pos;release=now;state=2;p.TeleportTo(start,home);
    }
   }else {stoppedAt=-1;slow=0;}
  }else if(state==2&&now-release>.75f&&Range(pos,stopped)>3f){
   Snapshot("resume",obstacle+car.right*3.55f+Vector3.up*1.60f,pos+Vector3.up*1.25f);
   return End(p,null);
  }
  return false;
 }
}