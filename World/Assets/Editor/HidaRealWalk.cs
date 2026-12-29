// Unity 2022.3.22f1 / SDK Worlds 3.10.7. Editor assembly only.
// -batchmode -projectPath <World> -executeMethod HidaRealWalk.Run -logFile <log>
// No -quit. Optional -hidaRoutes shops,crossing,pier -hidaSeconds 360
// -hidaTag smoke appends -smoke to both report filenames.
// -hidaRoundTrip also returns from non-shops; -hidaOneWay skips shop returns.
// No global settings, device input, UI interaction, simulated acceptance or scene save.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.ClientSim;
using Obj=UnityEngine.Object;

public static class HidaRealWalk
{
    const string Key="Mizunose.K16.RealWalkV4.";
    const int Enter=1, Live=2, Close=3;
    static int Phase {get=>SessionState.GetInt(Key+"phase",0);set=>SessionState.SetInt(Key+"phase",value);}
    static double Now=>EditorApplication.timeSinceStartup;
    static int Deadline {get=>SessionState.GetInt(Key+"deadline",0);set=>SessionState.SetInt(Key+"deadline",value);}
    static string BasePath=>Path.Combine(Mizunose.Root,"Reports","Unity-realwalk"+SessionState.GetString(Key+"suffix",""));
    static readonly string[] Args=Environment.GetCommandLineArgs();
    static string Option(string flag,string fallback){
        int k=Array.IndexOf(Args,flag);
        if(k<0)return fallback;
        if(k+1==Args.Length||Args[k+1].StartsWith("-"))throw new ArgumentException("Missing "+flag+" value");
        return Args[k+1];
    }
    static Vector3 Flat(Vector3 p)=>new Vector3(p.x,0,p.z);
    static string XYZ(Vector3 p)=>FormattableString.Invariant($"{p.x:F5},{p.y:F5},{p.z:F5}");
    static string Quoted(string s)=>"\""+s.Replace("\"","\"\"").Replace('\r',' ').Replace('\n',' ')+"\"";

    [Serializable] sealed class Report {
        public string scope="Play Mode local ClientSim player and original enabled CharacterController. Physics traversal only. No hardware input, VRChat client, multiplayer or upload.";
        public string drive="VRCPlayerApi.SetVelocity on grounded ticks only, horizontal <= GetWalkSpeed, same -2 m/s ground bias as ClientSim 3.10.7. SDK performs one additional gravity Move on this path. Airborne ticks are left to the SDK.";
        public string sampling="After each WaitForFixedUpdate on the live SDK controller. CollisionFlags refer to its last Move. Surface ray is informational. No artificial teleport for spawn_to_edo. One TeleportTo at the start of each other independent route. Each return is continuous.";
        public string status="waiting", reason="", startupMenu="", utc=DateTime.UtcNow.ToString("O"), unity=Application.unityVersion;
        public string requested, layer;
        public int plannedLegs,teleports,passed,physicsSteps,playerId,controllerId;
        public float maxSampleGapS,speed,dt,timeScale,gravityScale,radius,height,skin,stepLimit,slopeLimit,plannedMetres,wallSeconds;
        public List<Leg> legs=new List<Leg>();
    }
    [Serializable] sealed class Leg {
        public string route,status="incomplete",reason="",nearby="";
        public bool continuous;
        public int steps,airborne,sideContacts,grounded,commands,targetsReached,targets;
        public float nominalM,stationM,travelM,elapsed,maxRise,maxDrop,maxAirS,maxStallS,maxCrossTrackM,
                     maxHeightErrorM,maxFrameXZ,finalXZError,finalYError,depthFromDoorM;
        public Vector3 start,end,goal,largestRiseAt,largestDropAt,slowestAt;
    }
    sealed class PathSpec {
        public string name;
        public bool back;
        public Vector3[] points;
    }

    static List<PathSpec> SelectRoutes(Mizunose.Plan plan){
        bool both=Args.Contains("-hidaRoundTrip"),single=Args.Contains("-hidaOneWay");
        if(both&&single)throw new ArgumentException("Conflicting trip flags");
        var paths=new List<PathSpec>();
        data.requested=Option("-hidaRoutes","shops,crossing,pier");
        foreach(string token in data.requested.Split(',')){
            string key=token.Trim();
            if(key=="guests"){
                foreach(var item in HidaGuestPaths.All){
                    var pts=item.Points(plan);
                    paths.Add(new PathSpec{name=item.name,points=pts,back=both});
                    data.plannedLegs+=both?2:1;
                    for(int j=1;j<pts.Length;j++)data.plannedMetres+=Flat(pts[j]-pts[j-1]).magnitude*(both?2:1);
                }
                continue;
            }
            if(key=="spawn_to_edo"){
                if(paths.Count>0)throw new ArgumentException("The spawn walk must be first.");
                var desc=Obj.FindObjectOfType<VRCSceneDescriptor>();
                if(!desc||desc.spawns==null||desc.spawns.Length<1||!desc.spawns[0])
                    throw new InvalidDataException("Missing player spawn");
                var journey=new List<Vector3>{desc.spawns[0].position};
                journey.AddRange(plan.Path("modern").Skip(16).Take(50));
                journey.AddRange(plan.Path("crossing"));
                journey.AddRange(plan.Path("edo").Skip(27));
                if(journey.Count!=211)throw new InvalidDataException("Check itinerary against HidaTraverse");
                for(int j=1;j<journey.Count;j++){
                    var span=Flat(journey[j]-journey[j-1]).magnitude;
                    if(span<.02f||span>3.5f)throw new InvalidDataException("Gap at waypoint "+j);
                    data.plannedMetres+=span*(both?2:1);
                }
                paths.Add(new PathSpec{name=key,points=journey.ToArray(),back=both});
                data.plannedLegs+=both?2:1;
                continue;
            }
            var routes=plan.route.Where(r=>key=="shops"?r.name.StartsWith("entry_",StringComparison.Ordinal):r.name==key).ToArray();
            if(routes.Length==0||(key=="shops"&&routes.Length!=8))throw new ArgumentException("Unknown or incomplete route "+key);
            foreach(var route in routes){
                if(paths.Any(p=>p.name==route.name))continue;
                var pts=route.Path().ToList();
                if(pts.Count<2)throw new InvalidDataException("Empty path "+route.name);
                bool shop=route.name.StartsWith("entry_",StringComparison.Ordinal);
                if(shop){
                    // Exactly the original HidaTraverse 37 samples + 29 x 0.25 m.
                    // District entry starts 5.65 m outside the door, so the goal
                    // lies 10.60 m inside (7.25 m beyond the authored last point).
                    Vector3 end=pts.Last(), d=Flat(end-pts[0]);
                    if(pts.Count!=37||Mathf.Abs(d.magnitude-9)>.002f)throw new InvalidDataException(route.name+" length");
                    for(int j=1;j<=29;j++)pts.Add(end+d.normalized*(.25f*j));
                }
                bool back=both||(shop&&!single);
                paths.Add(new PathSpec{name=route.name,points=pts.ToArray(),back=back});
                data.plannedLegs+=back?2:1;
                for(int k=1;k<pts.Count;k++){
                    float span=Flat(pts[k]-pts[k-1]).magnitude;
                    if(span<.02f)throw new InvalidDataException("Duplicate point "+route.name);
                    data.plannedMetres+=span*(back?2:1);
                }
            }
        }
        return paths;
    }

    static Report data;
    static StreamWriter trace;
    static List<PathSpec> paths;
    static VRCPlayerApi local;
    static ClientSimPlayerController body;
    static CharacterController capsule;
    static HidaEye06 eye;
    static int index,firstReady=-1;
    static bool started,done;
    static string fatal;
    static double beat,lastFixed;
    static float settled,waiting;
    static PathSpec path;
    static Leg leg;
    static Vector3[] points;
    static float[] chain;
    static Vector3 prev,command;
    static int target;
    static float air,stall,best;
    static readonly RaycastHit[] hits=new RaycastHit[24];

    static void Save(){
        if(data==null)return;
        data.wallSeconds=(float)Now-SessionState.GetFloat(Key+"begin",(float)Now);
        Directory.CreateDirectory(Path.GetDirectoryName(BasePath));
        File.WriteAllText(BasePath+".json",JsonUtility.ToJson(data,true),new UTF8Encoding(false));
        trace?.Flush();
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Dedicated batch Editor only");
        try{
            if(Args.Contains("-quit")||EditorApplication.isPlayingOrWillChangePlaymode||Phase!=0)
                throw new InvalidOperationException("Use a fresh isolated Editor, omit -quit");
            if(!int.TryParse(Option("-hidaSeconds","360"),out int limit)||limit<30||limit>1800)
                throw new ArgumentException("-hidaSeconds must be 30..1800");
            string tag=Option("-hidaTag","");
            if(tag.Length>40||tag.Any(ch=>!char.IsLetterOrDigit(ch)&&ch!='-'&&ch!='_'))
                throw new ArgumentException("Use a short alphanumeric -hidaTag");
            SessionState.SetString(Key+"suffix",tag.Length==0?"":"-"+tag);
            SessionState.SetFloat(Key+"begin",(float)Now);
            SessionState.SetInt(Key+"code",2);
            Deadline=(int)Math.Ceiling(Now)+limit;
            Phase=Enter; Connect();
            data=new Report();
            Save();
            if(!ClientSimSettings.Instance.enableClientSim||!ClientSimSettings.Instance.spawnPlayer)
                throw new InvalidOperationException("Enable ClientSim and local spawning in advance");
            EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
            Debug.Log("HIDA_WALK entering batch Play Mode");
            EditorApplication.EnterPlaymode();
        }catch(Exception e){
            if(Phase==Enter)Finish(false,e.ToString());
            else {Debug.LogError("HIDA_WALK "+e);EditorApplication.Exit(2);}
        }
    }
    [InitializeOnLoadMethod]
    static void Reconnect(){
        if(Application.isBatchMode && Phase!=0)Connect();
    }
    static void Connect(){
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
    }
    static void Log(string msg,string stack,LogType type){
        if((type==LogType.Error||type==LogType.Exception||type==LogType.Assert)&&fatal==null)
            fatal="Runtime error: "+msg.Substring(0,Math.Min(480,msg.Length));
    }
    static void Finish(bool pass,string why){
        if(Phase==Close||Phase==0)return;
        Phase=Close;
        Deadline=(int)Math.Ceiling(Now)+15;
        SessionState.SetInt(Key+"code",2);
        try{
            if(data==null)data=new Report();
            if(eye!=null){
                try{eye.Close(pass);}
                catch(Exception problem){pass=false;why+=" Eye06: "+problem.Message;}
                finally{eye=null;}
            }
            data.status=pass?"passed":"failed";data.reason=why;
            if(leg!=null && leg.status=="incomplete" && leg.reason.Length==0)leg.reason=why;
            Save();
            trace?.Dispose();trace=null;
            Debug.Log("HIDA_WALK "+data.status+" "+data.passed+"/"+data.plannedLegs+" "+why);
            SessionState.SetInt(Key+"code",pass?0:2);
        }catch(Exception e){Debug.LogError("HIDA_WALK report error "+e);}
        try{if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isPlaying)EditorApplication.ExitPlaymode();}
        catch(Exception e){Debug.LogError("HIDA_WALK exit Play Mode "+e);}
    }
    static void Exit(int code){
        Phase=0;EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
        EditorApplication.Exit(code);
    }
    static void Tick(){
        try{
            if(Phase==0)return;
            if(Phase==Close){
                if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isPlaying)Exit(SessionState.GetInt(Key+"code",2));
                else if(Now>Deadline)Exit(3);
                return;
            }
            if(Now>Deadline){Finish(false,"Batch wall-time limit");return;}
            if(fatal!=null){Finish(false,fatal);return;}
            if(Phase==Enter){
                if(!Application.isPlaying||!EditorApplication.isPlaying)return;
                data=new Report();
                paths=SelectRoutes(Mizunose.Read());
                Phase=Live;Save();
            }
            if(!Application.isPlaying||data==null||paths==null){Finish(false,"Interrupted Play Mode or unexpected reload");return;}
            if(done){
                bool pass=data.passed==data.plannedLegs && data.teleports==paths.Count(v=>v.name!="spawn_to_edo");
                Finish(pass,pass?"":"Incomplete legs, see route details");return;
            }
            if(started){
                if(!body||Now-beat>12)Finish(false,"Missing player or stalled physics loop");
                return;
            }
            if(!ClientSimMain.HasInstance()||!Utilities.IsValid(Networking.LocalPlayer)||!Networking.IsNetworkSettled)return;
            if(firstReady<0){firstReady=Time.frameCount;return;}
            if(Time.frameCount-firstReady>=10)Start();
        }catch(Exception e){
            if(Phase==Close||Phase==0)Exit(3);
            else Finish(false,e.ToString());
        }
    }

    static void Start(){
        local=Networking.LocalPlayer;
        body=local.GetPlayerController();
        if(!body||!local.isLocal)throw new InvalidOperationException("No local ClientSim controller");
        capsule=body.GetComponent<CharacterController>();
        if(!capsule)throw new InvalidOperationException("No SDK capsule");
        data.playerId=local.playerId;data.controllerId=capsule.GetInstanceID();
        data.layer=LayerMask.LayerToName(capsule.gameObject.layer);
        data.height=capsule.height;data.radius=capsule.radius;data.stepLimit=capsule.stepOffset;
        data.skin=capsule.skinWidth;data.slopeLimit=capsule.slopeLimit;
        data.speed=local.GetWalkSpeed();data.gravityScale=local.GetGravityStrength();
        data.dt=Time.fixedDeltaTime;data.timeScale=Time.timeScale;
        var menu=Obj.FindObjectOfType<ClientSimMenu>();
        data.startupMenu=menu?menu.GetDisplayedPage().ToString():"unavailable";
        if(!(data.speed>0&&data.dt>0&&data.dt*data.speed<.12f&&data.gravityScale>0))
            throw new InvalidOperationException("Invalid live speed, timestep or gravity");
        if(Physics.GetIgnoreLayerCollision(capsule.gameObject.layer,0))
            throw new InvalidOperationException("Local player does not collide with world Default layer");
        if(Args.Contains("-hidaEye06"))
            eye=HidaEye06.Open(local,capsule,data.requested,Args.Contains("-hidaOneWay"),data.dt,data.speed);
        trace=new StreamWriter(BasePath+".csv",false,new UTF8Encoding(false),65536);
        trace.WriteLine("route,stage,physics_step,fixed_s,render_frame,target,station_xz_m,api_x,api_y,api_z,body_x,body_y,body_z,api_grounded,controller_grounded,last_flags,dxz_m,dy_m,cmd_x,cmd_y,cmd_z,velocity_x,velocity_y,velocity_z,surface_y,surface");
        data.status="walking";Save();
        index=0;started=true;beat=Now;
        body.StartCoroutine(Monitor());
    }

    static IEnumerator Monitor(){
        var after=new WaitForFixedUpdate();
        while(Phase==Live&&!done&&fatal==null){
            yield return after;
            if(Phase!=Live||fatal!=null)yield break;
            try{beat=Now;Advance();}
            catch(Exception ex){fatal=ex.ToString();}
        }
    }
    static void Validate(){
        if(!Networking.IsNetworkSettled||!Utilities.IsValid(local)||Networking.LocalPlayer!=local||
           !local.isLocal||!body||local.GetPlayerController()!=body||!body.isActiveAndEnabled||
           !capsule||!capsule.enabled||!capsule.detectCollisions||!capsule.gameObject.activeInHierarchy)
            throw new InvalidOperationException("Local player lost or collision disabled");
        if(Mathf.Abs(data.dt-Time.fixedDeltaTime)>1e-6f||Mathf.Abs(Time.timeScale-data.timeScale)>.0001f||
           Mathf.Abs(data.speed-local.GetWalkSpeed())>.001f)
            throw new InvalidOperationException("Walk speed or physics timing changed");
        Vector3 p=local.GetPosition();
        if(!((capsule.transform.position-p).sqrMagnitude<.0001f))
            throw new InvalidOperationException("ClientSim and local API positions disagree");
    }
    // A ray is for interpretability only. Ground truth comes from the API and
    // the same CharacterController instance used in ClientSimPlayerController.
    static void Record(string stage,Vector3 p,float dxz,float dy){
        int n=Physics.RaycastNonAlloc(p+Vector3.up*.29f,Vector3.down,hits,.96f,~0,QueryTriggerInteraction.Ignore);
        float nearest=2;
        string label="",surface="";
        for(int k=0;k<n;k++){
            var h=hits[k];
            if(!h.collider||h.collider==capsule||h.transform.IsChildOf(body.transform)||h.distance>=nearest)continue;
            nearest=h.distance;label=h.collider.name;
            surface=FormattableString.Invariant($"{h.point.y:F5}");
        }
        trace.WriteLine(FormattableString.Invariant($"{leg.route},{stage},{data.physicsSteps},{Time.fixedTimeAsDouble:F6},{Time.frameCount},{target},{leg.stationM:F5},{XYZ(p)},{XYZ(capsule.transform.position)},{(local.IsPlayerGrounded()?1:0)},{(capsule.isGrounded?1:0)},{(int)capsule.collisionFlags},{dxz:F5},{dy:F5},{XYZ(command)},{XYZ(local.GetVelocity())},{surface},{Quoted(label)}"));
        if(data.physicsSteps%256==0)trace.Flush();
    }
    static void Begin(bool returning){
        points=returning?Enumerable.Reverse(path.points).ToArray():path.points;
        chain=new float[points.Length];
        for(int i=1;i<points.Length;i++)chain[i]=chain[i-1]+Flat(points[i]-points[i-1]).magnitude;
        leg=new Leg{route=path.name+(returning?"_back":""),continuous=returning,
                    nominalM=chain.Last(),targets=chain.Length-1,goal=points.Last()};
        data.legs.Add(leg);
        command=Vector3.zero;
        air=stall=best=waiting=settled=0;
        target=0;
        if(!returning && path.name!="spawn_to_edo"){
            // The sole teleport site. No resnapping even on a failed start.
            local.TeleportTo(points[0],Quaternion.LookRotation(Flat(points[1]-points[0])));
            data.teleports++;
        }
        prev=local.GetPosition();
        leg.start=leg.end=prev;
        Record(returning?"turn":"start",prev,0,0);
        Save();
    }

    static void Complete(string issue,Vector3 pos){
        leg.end=pos;
        leg.finalXZError=Flat(pos-leg.goal).magnitude;
        leg.finalYError=Mathf.Abs(pos.y-leg.goal.y);
        if(issue.Length==0 && (leg.finalXZError>.025f ||leg.finalYError>.30f ||
                              !capsule.isGrounded||!local.IsPlayerGrounded()||leg.targetsReached!=leg.targets))
            issue="Endpoint, floor or waypoint check";
        leg.reason=issue;
        if(issue.Length==0){leg.status="passed";data.passed++;}
        else{
            leg.status="failed";
            float rad=capsule.radius+.10f;
            var nearby=Physics.OverlapCapsule(pos+Vector3.up*rad,pos+Vector3.up*Mathf.Max(rad,capsule.height-rad),
                                               rad,~0,QueryTriggerInteraction.Ignore);
            leg.nearby=string.Join("|",nearby.Where(h=>h!=capsule).Select(h=>h.name).Distinct().Take(12));
        }
        Debug.Log(FormattableString.Invariant($"HIDA_WALK {leg.route} {leg.status} {leg.stationM:F3}/{leg.nominalM:F3} m {issue}"));
        Save();
        if(issue.Length==0 && path.back && !leg.continuous){
            Begin(true); // starts at the observed endpoint, no position assignment
            return;
        }
        index++;
        path=null;
        if(index>=paths.Count)done=true;
    }

    static void Advance(){
        Validate();
        double now=Time.fixedTimeAsDouble;
        if(data.physicsSteps>0){
            float gap=(float)(now-lastFixed);
            data.maxSampleGapS=Mathf.Max(gap,data.maxSampleGapS);
            if(!(gap>.50f*data.dt&&gap<1.5f*data.dt))
                throw new InvalidOperationException("Missing or duplicate physics sample: "+gap);
        }
        lastFixed=now;
        data.physicsSteps++;
        if(path==null){
            path=paths[index];Begin(false);return;
        }
        float dt=data.dt;
        Vector3 p=local.GetPosition(),delta=p-prev;
        float dxz=Flat(delta).magnitude;
        bool grounded=local.IsPlayerGrounded()&&capsule.isGrounded;
        leg.end=p;
        if(target==0){
            // Let the stock SDK settle on the route origin before taking control.
            waiting+=dt; settled=grounded?settled+dt:0;
            Record("settle",p,dxz,delta.y);
            prev=p;
            if(waiting>3){Complete("No stable ground at start",p);return;}
            if(settled<.10f)return;
            if(Flat(p-points[0]).magnitude>.06f||Mathf.Abs(p.y-points[0].y)>.30f){
                Complete("Wrong start point or floor",p);return;
            }
            leg.start=p;
            target=1;
        }else{
            leg.steps++;leg.elapsed=leg.steps*dt;leg.travelM+=delta.magnitude;
            if(grounded){leg.grounded++;air=0;}
            else{leg.airborne++;air+=dt;leg.maxAirS=Mathf.Max(leg.maxAirS,air);}
            if((capsule.collisionFlags&CollisionFlags.Sides)!=0)leg.sideContacts++;
            if(delta.y>leg.maxRise){leg.maxRise=delta.y;leg.largestRiseAt=p;}
            if(-delta.y>leg.maxDrop){leg.maxDrop=-delta.y;leg.largestDropAt=p;}
            leg.maxFrameXZ=Mathf.Max(leg.maxFrameXZ,dxz);
            Vector3 from=points[target-1],to=points[target],line=Flat(to-from);
            float u=Mathf.Clamp01(Vector3.Dot(p-from,line)/line.sqrMagnitude);
            Vector3 expected=Vector3.Lerp(from,to,u);
            leg.stationM=Mathf.Lerp(chain[target-1],chain[target],u);
            leg.maxCrossTrackM=Mathf.Max(leg.maxCrossTrackM,Flat(expected-p).magnitude);
            leg.maxHeightErrorM=Mathf.Max(leg.maxHeightErrorM,Mathf.Abs(p.y-expected.y));
            if(path.name.StartsWith("entry_",StringComparison.Ordinal)){
                float depth=Vector3.Dot(p-path.points[0],Flat(path.points.Last()-path.points[0]).normalized)-5.65f;
                leg.depthFromDoorM=Mathf.Max(leg.depthFromDoorM,depth);
            }
            if(leg.stationM>best+.035f){best=leg.stationM;stall=0;}
            else stall+=dt;
            if(stall>leg.maxStallS){leg.maxStallS=stall;leg.slowestAt=p;}
            Record("walk",p,dxz,delta.y);
            if(dxz>data.speed*dt*1.8f+.018f || Mathf.Abs(delta.y)>Mathf.Max(.32f,data.stepLimit+.05f))
                throw new InvalidOperationException("Discontinuous player position "+leg.route+" at "+p);
            if(leg.maxHeightErrorM>.60f||leg.maxCrossTrackM>.30f){Complete("Off route",p);return;}
            if(air>.35f){Complete("Unsupported",p);return;}
            if(stall>1.25f){Complete("Blocked",p);return;}
            if(leg.elapsed>leg.nominalM/data.speed*1.6f+7){Complete("Leg time limit",p);return;}
            if(eye!=null)
                eye.Observe(leg.route,index,leg.steps,data.physicsSteps,target,leg.stationM,leg.nominalM,p,line);
            bool last=target==points.Length-1;
            float tol=last? .009f:Mathf.Max(.035f,dt*data.speed*1.1f);
            if(Flat(to-p).magnitude<=tol && (!last||grounded)){
                leg.targetsReached++;
                if(last){Complete("",p);return;}
                target++;
            }
        }
        prev=p;
        command=Vector3.zero;
        // In air preserve retained momentum and fall under ordinary SDK gravity.
        // On the ground use the SDK's own 2 m/s stick-to-ground bias and the
        // unmodified walk speed. In 3.10.7 _velSet also does a tiny gravity Move.
        if(grounded){
            Vector3 horizontal=Flat(points[target]-p);
            if(horizontal.sqrMagnitude<1e-8f)throw new InvalidDataException("Missing heading");
            body.LookTowardsPoint(points[target]);
            float speed=Mathf.Min(data.speed,horizontal.magnitude/dt);
            command=horizontal.normalized*speed+Vector3.down*2;
            local.SetVelocity(command);
            leg.commands++;
        }
    }
}
#endif
