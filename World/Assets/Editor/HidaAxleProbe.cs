// Editor-only instrument for the in-world ClientSim stop and release test.
// Read actual rotating vertices and physical support in the running scene.
using System;
using System.IO;
using System.Text;
using System.Linq;
using UnityEngine;
public static class HidaAxleProbe {
 static string[] ids={"ValleyPickup","YamabatoSedan","LakesideBus"};
 static Transform[] cars=new Transform[3],wheels=new Transform[12];
 static Vector3[][] treads=new Vector3[12][];
 static AudioSource[] motors=new AudioSource[3],tyres=new AudioSource[3];
 static AudioSource steps;
 static float last=-1;
 static StringBuilder csv=new StringBuilder("time,car,wheel,worldX,worldZ,gap_mm,normalY,motorGain,motorPitch,tyreGain,tyrePitch,motorPlaying,tyrePlaying,hoofPlaying,horseX,horseZ,collider\n");
 static void Init(){
  for(int j=0;j<3;j++){
   var g=GameObject.Find(ids[j]);
   cars[j]=g.transform;
   for(int i=0;i<4;i++){
    int k=4*j+i;
    wheels[k]=g.transform.Find("Tire"+i);
    var m=wheels[k].GetComponent<MeshFilter>().sharedMesh;
    treads[k]=m.vertices.Distinct().ToArray();
   }
   var sources=g.GetComponentsInChildren<AudioSource>(true);
   motors[j]=sources.Single(a=>a.clip&&a.clip.name.EndsWith("_engine"));
   tyres[j]=sources.Single(a=>a.clip&&a.clip.name=="road_tyre");
  }
  steps=UnityEngine.Object.FindObjectsOfType<AudioSource>(true).Single(x=>x.clip&&x.clip.name=="kaido_hooves");
  foreach(var a in motors.Concat(tyres).Append(steps)){
   if(!a.loop||a.spatialBlend<.99f||!a.playOnAwake||!a.enabled||a.clip.channels!=1||a.clip.frequency!=24000)throw new Exception("Unexpected moving audio "+a);
  }
 }
 public static void Record(){
  if(last<0)Init();
  float t=Time.time;if(t-last<.045f)return;last=t;
  var h=steps.transform.position;
  for(int j=0;j<3;j++){
   var a=motors[j];var b=tyres[j];
   for(int i=0;i<4;i++){
    int k=4*j+i;
    var m=wheels[k].localToWorldMatrix;
    var c=wheels[k].position;
    float gap=float.NaN,normalY=0;string label="none";
    if(Physics.Raycast(c+Vector3.up*.13f,Vector3.down,out var foot,1.2f,~0,QueryTriggerInteraction.Ignore)){
     float low=999f;Vector3 extremum=c;
     foreach(var v in treads[k]){
      var w=m.MultiplyPoint3x4(v);
      float height=Vector3.Dot(w-foot.point,foot.normal);
      if(height<low){low=height;extremum=w;}
     }
     if(Physics.Raycast(extremum+Vector3.up*.32f,Vector3.down,out var ground,.82f,~0,QueryTriggerInteraction.Ignore)){
      gap=(extremum.y-ground.point.y)*1000f;normalY=ground.normal.y;
      label=ground.collider.name.Replace(',','_');
     }
    }
    csv.AppendLine(FormattableString.Invariant($"{t:F5},{ids[j]},{i},{c.x:F5},{c.z:F5},{gap:F5},{normalY:F5},{a.volume:F6},{a.pitch:F6},{b.volume:F6},{b.pitch:F6},{(a.isPlaying?1:0)},{(b.isPlaying?1:0)},{(steps.isPlaying?1:0)},{h.x:F4},{h.z:F4},{label}"));
   }
  }
 }
 public static void Save(){
  File.WriteAllText(Path.Combine(Mizunose.Root,"Reports","Unity-axles06.csv"),csv.ToString(),new UTF8Encoding(false));
 }
}
