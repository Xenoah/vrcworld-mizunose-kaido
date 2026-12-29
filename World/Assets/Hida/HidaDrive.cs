using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HidaDrive : UdonSharpBehaviour {
 public Transform[] vehicles, tires, people;
 public Vector3[] road;
 private float[] z=new float[]{-139f,108f,241f};
 private float[] v=new float[]{2.6f,3.3f,1.9f};
 private int[] direction=new int[]{1,1,-1};
 private float[] parked=new float[3], checkAt=new float[3], brake=new float[3];
 private float[] bend=new float[3], heldRange=new float[3];
 private int[] lastStop=new int[]{0,0,0};
 private VRCPlayerApi[] nearby=new VRCPlayerApi[100];
 private float refresh;
 private Vector3 At(float q){
  float index=Mathf.Clamp((q-road[0].z)*.5f,0,road.Length-1.001f);
  int i=(int)index;
  return Vector3.Lerp(road[i],road[i+1],index-i);
 }
 private bool Blocking(Vector3 pos,Vector3 nose,Vector3 f,float margin){
  Vector3 diff=pos-nose;
  if(Mathf.Abs(diff.y)>2.7f)return false;
  float forward=Vector3.Dot(diff,f);
  float lateral=Mathf.Abs(diff.x*f.z-diff.z*f.x);
  return forward>-.45f && forward<margin && lateral<1.43f;
 }
 private void Update(){
  float dt=Mathf.Min(.08f,Time.deltaTime);
  if(Time.time>refresh){VRCPlayerApi.GetPlayers(nearby);refresh=Time.time+.8f;}
  for(int j=0;j<vehicles.Length;j++){
   float sign=direction[j];float d=z[j];
   Vector3 p=At(d);Vector3 f=(At(d+sign*2f)-At(d-sign*2f)).normalized;
   float lane=j==2?1.61f:1.73f;
   Vector3 lateral=Vector3.Cross(f,Vector3.up).normalized;
   float theta=bend[j];
   p+=lateral*(lane*Mathf.Cos(theta))+f*(lane*Mathf.Sin(theta))-Vector3.up*.017f;
   f=(f*Mathf.Cos(theta)-lateral*Mathf.Sin(theta)).normalized;
   Vector3 nose=p+f*(j==2?3.28f:j==0?1.7f:2.29f);
   if(Time.time>=checkAt[j]){
    bool pedestrian=false;
    // Keep the original detection range while braking. A stationary obstacle
    // must not disappear just because speed and stopping distance fell.
    float margin=Mathf.Max(heldRange[j],1.5f+v[j]*.43f+v[j]*v[j]/7.8f);
    for(int k=0;k<nearby.Length;k++){
     VRCPlayerApi player=nearby[k];
     if(Utilities.IsValid(player)&&Blocking(player.GetPosition(),nose,f,margin)){pedestrian=true;break;}
    }
    for(int k=0;k<people.Length;k++){
     if(people[k]!=null && Blocking(people[k].position,nose,f,margin)){pedestrian=true;break;}
    }
    for(int k=0;k<vehicles.Length;k++)if(k!=j&&Blocking(vehicles[k].position,nose,f,margin+3.9f))pedestrian=true;
    heldRange[j]=pedestrian?margin:0f;
    if(pedestrian)brake[j]=Time.time+.35f;
    checkAt[j]=Time.time+.118f;
   }
   int stopIndex=j==0?-112:j==1?137:45;
   if(Mathf.Abs(d-stopIndex)<1.6f&&lastStop[j]!=direction[j]){
    parked[j]=Time.time+(j==2?7:3);lastStop[j]=direction[j];
   }
   // Wait outside the end loop until the vehicle ahead has turned, waited,
   // and left. Only an inbound follower yields, so the departing lane is free.
   bool waitTurn=false;
   if(theta<=0f && ((sign>0f && d>264.5f)||(sign<0f && d< -149.5f))){
    for(int k=0;k<vehicles.Length;k++){
     if(k==j)continue;
     bool ahead=sign*(z[k]-d)>0f || (z[k]==d && k<j);
     if(ahead && ((sign>0f && z[k]>268f)||(sign<0f && z[k]< -153f))){
      waitTurn=true;
      break;
     }
    }
   }
   bool pause=waitTurn||Time.time<brake[j]||Time.time<parked[j];
   float speed=(d>-101&&d<48)?1.72f:(j==2?3.2f:4.04f);
   if(d>269||d< -151)speed=Mathf.Min(speed,1.47f);
   v[j]=Mathf.MoveTowards(v[j],pause?0:speed,dt*(pause?4.6f:1.23f));
   float travel=dt*v[j];
   if(theta>0){
    bend[j]+=travel/lane;
    if(bend[j]>=Mathf.PI){direction[j]*=-1;bend[j]=0;parked[j]=Time.time+2f;v[j]=0;}
   }else{
    z[j]+=sign*travel*Mathf.Abs(f.z);
    if(z[j]>277||z[j]<-162){bend[j]=.0001f;z[j]=Mathf.Clamp(z[j],-162f,277f);}
   }
   vehicles[j].SetPositionAndRotation(p,Quaternion.LookRotation(f,Vector3.up));
   // Metres at the contact patch, for the actual three wheel radii.
   float radius=j==2 ? .392f : j==0 ? .273f : .312f;
   float roll=travel*Mathf.Rad2Deg/radius;
   for(int k=0;k<4;k++){
    Transform wheel=tires[4*j+k];
    if(wheel!=null)wheel.Rotate(Vector3.right,roll,Space.Self);
   }
  }
 }
}
