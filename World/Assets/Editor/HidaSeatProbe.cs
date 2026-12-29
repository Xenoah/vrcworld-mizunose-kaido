// Optional Editor-only local Play Mode verification for a dedicated batch job.
// No scene save, ClientSim setting change, UI, input injection or network call.
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;
using VRC.SDK3.Components;
using Seat=VRC.SDK3.Components.VRCStation;

public static class HidaSeatProbe
{
    const string Key="Mizunose.Station06.";
    const int Opening=1, Active=2, Closing=3;
    static int Phase { get=>SessionState.GetInt(Key+"p",0); set=>SessionState.SetInt(Key+"p",value); }
    static int Limit { get=>SessionState.GetInt(Key+"t",0); set=>SessionState.SetInt(Key+"t",value); }
    static double Now=>EditorApplication.timeSinceStartup;
    static bool Preview=>Environment.GetCommandLineArgs().Contains("-hidaSeatsPreview");
    [Serializable] sealed class Result
    {
        public string method="Local ClientSim, one setup teleport per chair. Head-to-trigger ray, SDK Interact, then CanPlayerMove(0.25) and a short grounded walk. No HMD, device input, avatar IK, multiplayer or VRChat app.";
        public string utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,reason="";
        public bool preview,passed;
        public int planned,completed;
        public float radius,height,skin,step,fixedDelta;
        public List<Row> checks=new List<Row>();
    }
    [Serializable] sealed class Row
    {
        public string key;
        public Vector3 enter,leave,eye,actualEnter,actualExit,afterWalk;
        public float hitDistance,seatError,exitXZ,groundOffset,walked,sideDrift;
        public int stableTicks,commands;
        public bool acquired,locked,released,grounded,passed;
    }
    static Result data;
    static Row row;
    static string error;
    static VRCPlayerApi local;
    static IClientSimPlayerStationManager stations;
    static ClientSimPlayerController controller;
    static CharacterController capsule;
    static Seat[] chairs;
    static Seat seat;
    static Transform exit;
    static int ready=-1,stage,idx,hits;
    static double lastStep;
    static Vector3 Flat(Vector3 p)=>new Vector3(p.x,0,p.z);
    static void Require(bool ok,string msg)
    {
        if(!ok) throw new InvalidOperationException((row!=null?row.key+" ":"")+msg);
    }
    static Transform SceneRoot()
    {
        var d=UnityEngine.Object.FindObjectOfType<VRCSceneDescriptor>();
        Require(d && d.transform.parent && d.transform.parent.Find("Colliders"),"Mizunose root not found");
        return d.transform.parent;
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Dedicated batch job only");
        try
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && Phase==0 &&
                !Environment.GetCommandLineArgs().Contains("-quit"),"start a clean batch Editor without -quit");
            data=new Result{preview=Preview};Phase=Opening;Limit=(int)Math.Ceiling(Now)+180;
            SessionState.SetInt(Key+"code",2);
            Connect();
            Require(ClientSimSettings.Instance.enableClientSim && ClientSimSettings.Instance.spawnPlayer,
                    "ClientSim or local spawning disabled; leaving settings unchanged");
            EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
            var root=SceneRoot();
            if(Preview) HidaSeats06.Place(root);
            else HidaSeats06.Validate(root);
            Require(string.IsNullOrEmpty(error),error);
            EditorApplication.EnterPlaymode();
        }
        catch(Exception e)
        {
            if(Phase==Opening) Finish(false,e.ToString());
            else {Debug.LogError(e);EditorApplication.Exit(2);}
        }
    }
    [InitializeOnLoadMethod]
    static void Reconnect()
    {
        if(Application.isBatchMode && Phase!=0) Connect();
    }
    static void Connect()
    {
        EditorApplication.update-=Tick; EditorApplication.update+=Tick;
        Application.logMessageReceived-=Capture;Application.logMessageReceived+=Capture;
    }
    static void Capture(string message,string stack,LogType type)
    {
        if(Phase!=Closing && string.IsNullOrEmpty(error) &&
           (type==LogType.Error || type==LogType.Exception || type==LogType.Assert))error=message;
    }
    static void Finish(bool success,string message)
    {
        if(Phase==Closing)return;
        Phase=Closing;Limit=(int)Math.Ceiling(Now)+15;
        SessionState.SetInt(Key+"code",success?0:2);
        if(data==null)data=new Result{preview=Preview};
        data.passed=success;data.reason=message;
        try
        {
            string path=Path.Combine(HidaSeats06.Folder,"probe-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+
                             "-"+Guid.NewGuid().ToString("N").Substring(0,6)+".json");
            using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
            using(var writer=new StreamWriter(stream,new UTF8Encoding(false))) writer.Write(JsonUtility.ToJson(data,true));
            Debug.Log("SEATS06 "+(success?"PASS ":"FAIL ")+path+" "+message);
        }
        catch(Exception e){SessionState.SetInt(Key+"code",3);Debug.LogError(e);}
        try
        {
            if(Application.isPlaying && stations!=null && stations.InStation() && seat && Utilities.IsValid(local))
                seat.ExitStation(local); // Failure cleanup only. Never an exit success path.
        }
        catch(Exception e){Debug.LogWarning(e.Message);}
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            EditorApplication.ExitPlaymode();
    }
    static void Quit(int status)
    {
        Phase=0;EditorApplication.update-=Tick;Application.logMessageReceived-=Capture;
        EditorApplication.Exit(status);
    }
    static void Tick()
    {
        try
        {
            if(Phase==0)return;
            if(Phase==Closing)
            {
                if(!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                    Quit(SessionState.GetInt(Key+"code",2));
                else if(Now>Limit)Quit(3);
                return;
            }
            if(Now>Limit){Finish(false,"180 s wall deadline");return;}
            if(!string.IsNullOrEmpty(error)){Finish(false,error);return;}
            if(Phase==Opening)
            {
                if(!Application.isPlaying || !EditorApplication.isPlaying)return;
                data=new Result{preview=Preview};
                Phase=Active;
            }
            Require(Application.isPlaying && data!=null,"Play Mode interrupted or unexpected script reload");
            if(chairs==null)
            {
                if(!ClientSimMain.HasInstance() || !Utilities.IsValid(Networking.LocalPlayer) ||
                   !Networking.IsNetworkSettled)return;
                if(ready<0){ready=Time.frameCount;return;}
                if(Time.frameCount<ready+12)return;
                Start();
                return;
            }
            if(idx==chairs.Length)
            {
                Require(data.completed==data.planned && data.planned>0,"incomplete run");
                Finish(true,"");
                return;
            }
            Require(Now-lastStep<12,"no physics progress");
            Require(controller && controller.isActiveAndEnabled,"controller lost");
        }
        catch(Exception ex)
        {
            if(Phase==Closing)Quit(3);
            else Finish(false,ex.ToString());
        }
    }
    static void Start()
    {
        var root=SceneRoot();
        var g=root.Find(HidaSeats06.Group);
        Require(g,"station group missing after Play Mode reload");
        chairs=HidaSeats06.Read().Select(p=>g.Find(p.key).GetComponent<Seat>()).ToArray();
        data.planned=chairs.Length;
        Require(chairs.Length>0 && chairs.All(x=>x && x.isActiveAndEnabled),"inactive seating");
        local=Networking.LocalPlayer;
        controller=local.GetPlayerController();
        capsule=controller.GetComponent<CharacterController>();
        stations=local.GetClientSimPlayer().GetStationHandler();
        Require(local.isLocal && capsule && stations!=null && !stations.InStation(),"local player unavailable");
        data.radius=capsule.radius;data.height=capsule.height;data.skin=capsule.skinWidth;
        data.step=capsule.stepOffset;data.fixedDelta=Time.fixedDeltaTime;
        Require(data.fixedDelta>0 && data.fixedDelta<=.05f && local.GetWalkSpeed()>0 &&
                !Physics.GetIgnoreLayerCollision(capsule.gameObject.layer,0),"grounding disabled");
        lastStep=Now;
        controller.StartCoroutine(ObservePhysics());
    }
    static IEnumerator ObservePhysics()
    {
        var post=new WaitForFixedUpdate();
        while(Phase==Active && idx<chairs.Length && string.IsNullOrEmpty(error))
        {
            yield return post;
            if(Phase!=Active || !string.IsNullOrEmpty(error))yield break;
            try {lastStep=Now;Step();}
            catch(Exception e){error=e.ToString();}
        }
    }
    static bool Landed()=>capsule.enabled && capsule.detectCollisions && capsule.isGrounded && local.IsPlayerGrounded();
    static bool Owned()
    {
        if(!stations.InStation())return false;
        var active=stations.GetCurrentStation();
        return active!=null && active.GetStation()==seat && active.IsOccupied() &&
               active.GetCurrentSittingPlayer()==local && active.IsSeated() && !active.DisableStationExit();
    }
    static void Step()
    {
        Require(Utilities.IsValid(local) && Networking.LocalPlayer==local && controller &&
                capsule && local.GetPlayerController()==controller && Networking.IsNetworkSettled,
                "lost local SDK player");
        Require(++hits<360,"stage "+stage+" timed out");
        if(stage==0)
        {
            Require(!stations.InStation() && capsule.enabled && capsule.detectCollisions,"blocked before setup");
            seat=chairs[idx];exit=seat.stationExitPlayerLocation;
            row=new Row{key=seat.name,enter=seat.stationEnterPlayerLocation.position,leave=exit.position};
            data.checks.Add(row);
            // Start on the safe side of the chair, facing its trigger.
            var facing=Flat(seat.GetComponent<BoxCollider>().bounds.center-row.leave);
            local.TeleportTo(row.leave,Quaternion.LookRotation(facing));
            stage=1;hits=0;return;
        }
        var at=local.GetPosition();
        Require((capsule.transform.position-at).sqrMagnitude<.0004f,"position mismatch");
        if(stage==1)
        {
            if(hits<5 || !Landed())return;
            Require(!stations.InStation() && Flat(at-row.leave).magnitude<.05f,"approach displaced");
            var helper=seat.GetComponent<ClientSimUdonHelper>();
            var trigger=seat.GetComponent<BoxCollider>();
            Require(helper && helper.CanInteract() && trigger && trigger.isTrigger &&
                    !string.IsNullOrWhiteSpace(helper.GetInteractText()),"unavailable interaction");
            row.eye=local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            Vector3 direction=trigger.bounds.center-row.eye;
            Require(direction.magnitude<=helper.GetProximity(),"outside interaction range");
            Physics.SyncTransforms();
            var ray=Physics.RaycastAll(row.eye,direction.normalized,helper.GetProximity(),~0,QueryTriggerInteraction.Collide)
                    .Where(h=>h.collider && h.collider!=capsule && !h.collider.transform.IsChildOf(controller.transform))
                    .OrderBy(h=>h.distance).ToArray();
            Require(ray.Length>0 && ray[0].collider==trigger,"head ray obstructed");
            row.hitDistance=ray[0].distance;
            helper.Interact();
            stage=2;hits=0;return;
        }
        if(stage==2)
        {
            if(!stations.InStation() && hits<5)return;
            row.acquired=Owned();
            row.locked=stations.IsLockedInStation() && !capsule.enabled;
            Require(row.acquired && row.locked,"SDK entry failed");
            row.actualEnter=at;
            row.seatError=Mathf.Max(row.seatError,Vector3.Distance(at,row.enter));
            Require(row.seatError<.03f && !stations.CanPlayerMove(0f),"seating drift");
            if(++row.stableTicks<8)return;
            // This is the public SDK gate used by the player controller when
            // the requested movement exceeds the normal unseat threshold.
            row.released=stations.CanPlayerMove(.25f) && !stations.InStation() && capsule.enabled;
            Require(row.released,"normal movement exit denied");
            stage=3;hits=0;return;
        }
        Require(!stations.InStation() && capsule.enabled && capsule.detectCollisions,"lost movement after exit");
        if(stage==3)
        {
            if(hits<5 || !Landed())return;
            row.actualExit=at;
            row.exitXZ=Flat(at-row.leave).magnitude;
            row.groundOffset=at.y-(row.leave.y-.034f);
            Require(row.exitXZ<.06f && Mathf.Abs(row.groundOffset)<.075f,"wrong exit pose");
            Require(Physics.Raycast(at+.18f*Vector3.up,Vector3.down,out RaycastHit support,.35f,~0,QueryTriggerInteraction.Ignore)
                  && support.collider is BoxCollider && support.collider.name.StartsWith("Town_"),"exit missed shop floor");
            stage=4;hits=0;return;
        }
        Require((capsule.collisionFlags&CollisionFlags.Sides)==0,"side contact on exit walk");
        var delta=Flat(at-row.actualExit);
        row.walked=Vector3.Dot(delta,exit.forward);
        row.sideDrift=Mathf.Max(row.sideDrift,(delta-row.walked*exit.forward).magnitude);
        Require(row.sideDrift<.065f && row.walked>-.03f && Mathf.Abs(at.y-row.actualExit.y)<.07f,"walk obstruction");
        if(stage==4)
        {
            if(!Landed())return;
            if(row.walked>=.36f)
            {
                local.SetVelocity(Vector3.down*2);
                stage=5;hits=0;return;
            }
            local.SetVelocity(exit.forward*Mathf.Min(local.GetWalkSpeed(),.82f)+Vector3.down*2);
            row.commands++;return;
        }
        if(hits<5 || !Landed())return;
        row.grounded=true;row.afterWalk=at;
        Require(row.walked>=.34f && row.walked<.57f && row.commands>0,"unexpected post-exit movement");
        row.passed=true;idx++;data.completed++;
        stage=0;hits=0;
    }
}
#endif
