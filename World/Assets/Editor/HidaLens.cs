// Head-height and detail views of the actual authored scene in Unity. Editor only.
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Text;
using Object=UnityEngine.Object;
public static class HidaLens {
 static readonly Vector3 U=Vector3.up;
 static string F(Vector3 v)=>FormattableString.Invariant($"{v.x:F4},{v.y:F4},{v.z:F4}");
 static Vector3 Horizontal(Vector3 v){v.y=0;return v.normalized;}
 public static void Run(){
  if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  var plan=Mizunose.Read();
  var g=new GameObject("Mizunose editorial camera");
  var c=g.AddComponent<Camera>();c.enabled=false;
  c.clearFlags=CameraClearFlags.Skybox;c.allowHDR=true;c.nearClipPlane=.012f;c.farClipPlane=3400;
  var rt=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
  var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
  var before=RenderTexture.active;
  c.targetTexture=rt;
  string path=Path.Combine(Mizunose.Root,"Shots","Close06B");
  Directory.CreateDirectory(path);
  var report=new StringBuilder("name,eyeX,eyeY,eyeZ,targetX,targetY,targetZ,fov,night\n");
  var sw=Object.FindObjectOfType<HidaLight>();
  void Shot(string name,Vector3 p,Vector3 t,float fov=52,bool night=false){
   if(sw.festival.activeSelf!=night)sw.Interact();
   c.transform.position=p;c.transform.LookAt(t);c.fieldOfView=fov;
   c.Render();c.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();
   RenderTexture.active=before;
   File.WriteAllBytes(Path.Combine(path,"Close06B_"+name+".png"),image.EncodeToPNG());
   report.AppendLine(FormattableString.Invariant($"{name},{F(p)},{F(t)},{fov},{night}"));
  }
  try{
   foreach(var route in plan.route.Where(r=>r.name.StartsWith("entry_"))){
    var a=route.Path();var f=Horizontal(a.Last()-a.First());var side=Vector3.Cross(U,f);
    Vector3 home=a[0]+f*5.65f;
    string id=route.name.Substring(6);
    Shot("Front_"+id,a[0]+U*1.53f-side*.8f,home+U*1.80f,55);
    Shot("Porch_"+id,home-f*3.1f+U*1.53f+side*.32f,home+U*1.25f+side*2.35f,47);
    Shot("Room_"+id,home+U*1.54f+f*5.6f,home+U*1.07f+side*2.6f+f*7.5f,62);
    if(id=="soba60"||id=="cafe68"||id=="craft64"||id=="cafe92"){
     var floor=HidaFloorContact.Bound();
     var eye=home+U*1.31f+f*2.45f;
     var aim=home+U*.17f+f*4.17f+side*1.93f;
     float original=floor.GetFloat("_FloorWeight");
     try{
      floor.SetFloat("_FloorWeight",0);Shot("FootBare_"+id,eye,aim,60);
      floor.SetFloat("_FloorWeight",1);Shot("Foot_"+id,eye,aim,60);
     }finally{floor.SetFloat("_FloorWeight",original);}
    }
    if(id=="soba60"||id=="inn88")Shot("Exit_"+id,home+U*1.55f+f*4.1f,home+U*1.35f,68);
   }
   foreach(var name in new[]{"Market_01","Market_02","Market_05","Pass_01","Pass_02","Pass_03","Kaido - packhorse and groom"}){
    var actor=GameObject.Find(name);if(!actor)continue;
    bool horse=name.StartsWith("Kaido");var t=actor.transform.Find(horse?"Uma":"Road");if(!t)continue;
    var p=t.position;var f=Horizontal(t.forward);var right=Vector3.Cross(U,f);
    string id=horse?"Horse":name;
    Shot(id,p+U*1.52f+f*(horse?4.4f:2.65f)-right*(horse?3.35f:1.44f),p+U*(horse ? .94f:1.1f),horse?38:42);
    if(horse)Shot("Carrier",p+U*1.45f+f*1.05f+right*4.8f,p+f*.95f+U*.88f,41);
   }
   foreach(string n in new[]{"ValleyPickup","YamabatoSedan","LakesideBus"}){
    var t=GameObject.Find(n).transform;bool bus=n=="LakesideBus";
    Shot(n,t.position+U*1.6f+t.forward*(bus?6.6f:5.2f)-t.right*3.4f,t.position+t.forward*1.04f+U*(bus?1.48f:1),45);
   }
   foreach(string label in new[]{"Hida Shopkeepers","Hida Morning Sellers"}){
    var merchants=GameObject.Find(label);
    if(!merchants)throw new Exception("No shopkeepers for "+label);
    bool open=label=="Hida Morning Sellers";
    foreach(Transform person in merchants.transform){
      var p=person.position;var f=Horizontal(person.forward);var side=Vector3.Cross(U,f);
      Shot(person.name,p+U*1.52f+f*(open?2.86f:2.04f)+side*(open?.52f:person.name=="Host_inn88"?-.85f:.39f),p+U*(open?1.03f:1.24f),open?44:49);
    }
   }
   var st=plan.Path("modern").OrderBy(a=>Mathf.Abs(a.z+56)).First();
   Shot("LanternStreet",st+U*1.58f,st+new Vector3(2.3f,5.2f,9.35f),69,true);
   Shot("CanalEdge",st+U*.56f+Vector3.right*3.12f,st+new Vector3(3.95f,.17f,2.18f),61,false);
   Shot("CanalMoon",st+U*1.5f+Vector3.right*2.81f,st+new Vector3(3.68f,1.04f,4.07f),60,true);
   Shot("Thatch",new Vector3(-.52f,14.19f,164.30f),new Vector3(5.1f,16.09f,166.07f),45);
   Shot("Gable",new Vector3(-4.92f,14.22f,169.54f),new Vector3(4.62f,17.88f,171.6f),69);
   Shot("ReedEnd",new Vector3(144.46f,15.44f,-10.64f),new Vector3(150.32f,17.06f,-8.61f),40);
   Shot("MarketTable",new Vector3(-9.62f,8.70f,-62f),new Vector3(-12.36f,8.02f,-61.02f),55);
   Shot("SolarPair06",new Vector3(47.853677f,-0.810000f,-250.900000f),new Vector3(101.608870f,-0.810000f,-390.937064f),86);
   var lake=plan.shots.First(v=>v.name=="13_StarLake");
   Shot("ByTheWater",Mizunose.V(lake.eye),Mizunose.V(lake.target),63);
   var f0=plan.Path("crossing");
   foreach(float u in new[]{.03f,.74f,.95f}){
    int k=(int)(u*(f0.Length-1));
    Shot("Join"+Mathf.RoundToInt(100*u),f0[k-2]+U*1.6f,f0[Math.Min(k+7,f0.Length-1)]+U*.5f,62);
   }
   Shot("MoonShore",Mizunose.V(lake.eye)+Vector3.right*1.22f,Mizunose.V(lake.target)+Vector3.left*39,72,true);
  }finally{
   if(sw&&sw.festival.activeSelf)sw.Interact();
   RenderTexture.active=before;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
   Object.DestroyImmediate(image);Object.DestroyImmediate(g);
   File.WriteAllText(Path.Combine(Mizunose.Root,"Reports","Unity-close06b.csv"),report.ToString());
  }
 }
}