using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HidaDrive : UdonSharpBehaviour {
 public Transform[] vehicles, tires, people;
 public Vector3[] road;
 // Local unsynchronised ambience. v is the actual speed after braking,
 // waiting at stops, the turning loop and the pedestrian checks.
 public AudioSource[] engineLoops,tyreLoops;
 private float[] lastAudioSpeed=new float[]{-1f,-1f,-1f};
 private void ApplyMotorSound(int j){
  if(engineLoops==null||tyreLoops==null||j>=engineLoops.Length||j>=tyreLoops.Length)return;
  float speedNow=v[j];
  if(speedNow==lastAudioSpeed[j])return;
  AudioSource engine=engineLoops[j];
  AudioSource tyre=tyreLoops[j];
  if(engine==null||tyre==null)return;
  lastAudioSpeed[j]=speedNow;
  float run=Mathf.Clamp01(speedNow/(j==2?3.2f:4.04f));
  float load=Mathf.Sqrt(run);
  float idlePitch=j==0?.741f:j==1?.73f:.768f;
  float cruisePitch=j==0?1.287f:j==1?1.19f:1.233f;
  engine.pitch=Mathf.Lerp(idlePitch,cruisePitch,load);
  engine.volume=Mathf.Lerp(j==0?.065f:j==1?.055f:.081f,j==0?.162f:j==1?.142f:.184f,load);
  // The same surface is heard through three different vehicle bodies.
  tyre.pitch=Mathf.Lerp(.619f,j==0?1.131f:j==1?1.222f:.957f,run);
  tyre.volume=run*(j==0?.115f:j==1?.117f:.134f);
 }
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
 // The highway path is 9 mm above the asphalt crown. Sample the same
 // transverse profile as valley.land instead of assuming a flat road.
 private float SurfaceY(Vector3 point){
  // The outer axle of the bus runs just past the last navigation
  // sample during the north turn. Continue the final pavement slope.
  float section=(point.z-road[0].z)*.5f;
  int index=(int)Mathf.Clamp(section,0,road.Length-2);
  Vector3 axis=road[index]+(road[index+1]-road[index])*(section-index);
  float run=Mathf.Min(Mathf.Abs(point.x-axis.x),3.23f);
  return axis.y-.009f-run*(.049f/3.23f);
 }
 private void SeatCar(int j,Vector3 p,Vector3 f,float radius){
  // Half track and half wheelbase from the HidaMotors.Create wheel roots.
  float halfTrack=j==2?1.035f-.515f*.215f:j==0?.74f-.515f*.153f:.88f-.515f*.194f;
  float axle=j==2?1.914f:j==0?.967f:1.347f;
  Vector3 fromNose=new Vector3(f.x,0,f.z).normalized;
  Vector3 across=Vector3.Cross(Vector3.up,fromNose);
  Vector3 span=across*halfTrack;
  Vector3 length=fromNose*axle;
  float fl=SurfaceY(p+length-span);
  float fr=SurfaceY(p+length+span);
  float rl=SurfaceY(p-length-span);
  float rr=SurfaceY(p-length+span);
  // HidaMotors has a 60-sided tread. Its radial loss never exceeds
  // 0.54 mm. A small constant preload prevents wheel-phase bobbing.
  float compression=.00135f;
  p.y=(fl+fr+rl+rr)*.25f-compression;
  Vector3 nose=(fromNose+Vector3.up*((fl+fr-rl-rr)*.25f/axle)).normalized;
  Vector3 slope=across+Vector3.up*((fr+rr-fl-rl)*.25f/halfTrack);
  Vector3 normal=Vector3.Cross(nose,slope).normalized;
  Vector3 right=Vector3.Cross(normal,nose).normalized;
  vehicles[j].SetPositionAndRotation(p,Quaternion.LookRotation(nose,normal));
  // At a crown crossing the four contact points need not be coplanar.
  // Change only suspension travel. Roll remains a wheel-local rotation.
  for(int k=0;k<4;k++){
   Transform wheel=tires[j*4+k];
   if(wheel==null)continue;
   Vector3 local=wheel.localPosition;
   Vector3 bottom=p+right*local.x+nose*local.z;
   float target=k==0?fl:k==1?fr:k==2?rl:rr;
   local.y=radius+(target-compression-bottom.y)/normal.y;
   wheel.localPosition=local;
  }
 }
#if UNITY_EDITOR && !COMPILER_UDONSHARP
 // Use the actual first traffic frame for editor saves and pose export.
 // Deliberately leave stop timers, detection and wheel phase untouched.
 public void SeatPreview(){
  for(int j=0;j<3;j++){
   float d=j==0?-139f:j==1?108f:241f;
   float sign=j==2?-1f:1f;
   Vector3 f=(At(d+sign*2f)-At(d-sign*2f)).normalized;
   Vector3 left=Vector3.Cross(f,Vector3.up).normalized;
   Vector3 p=At(d)+left*(j==2?1.61f:1.73f)-Vector3.up*.017f;
   SeatCar(j,p,f,j==2?.392f:j==0?.273f:.312f);
  }
 }
#endif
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
   // Metres at the contact patch, for the actual three wheel radii.
   float radius=j==2 ? .392f : j==0 ? .273f : .312f;
   SeatCar(j,p,f,radius);
   ApplyMotorSound(j);
   float roll=travel*Mathf.Rad2Deg/radius;
   for(int k=0;k<4;k++){
    Transform wheel=tires[4*j+k];
    if(wheel!=null)wheel.Rotate(Vector3.right,roll,Space.Self);
   }
  }
 }
}
