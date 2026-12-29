// Opt-in observer for HidaRealWalk. Does not drive the player or alter SDK settings.
// Installed alongside World/Assets/Editor/HidaRealWalk.cs for a local batch run.
#if UNITY_EDITOR
using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;
using Obj=UnityEngine.Object;

public sealed class HidaEye06
{
    const int W=1280,H=720,AA=2,Rate=30,Stride=3,Length=210,Total=630;
    const float YawTime=.16f;
    static readonly string[] Routes={"spawn_to_edo","entry_soba60","pier"};
    static readonly string[] Clips={"birds","evening","paddy","rill","river","room","shore","wind",
        "kei_engine","saloon_engine","bus_engine","road_tyre","kaido_hooves"};
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    VRCPlayerApi local;
    CharacterController capsule;
    Camera lens,owner;
    Texture2D rgb;
    RenderTexture target;
    StreamWriter poses,audio;
    AudioSource[] sounds;
    Transform bus,horse;
    Animator gait;
    string folder;
    int playerId,bodyId,cut=-1,nextTick,total,within,lastWalkTick;
    float speed,period,yaw,start;
    double previousTime;
    bool closed;
    static void Need(bool ok,string message){
        if(!ok)throw new InvalidOperationException("HIDA_EYE06 "+message);
    }
    static string V(Vector3 v)=>FormattableString.Invariant($"{v.x:F7},{v.y:F7},{v.z:F7}");
    static string Q(Quaternion q)=>FormattableString.Invariant($"{q.x:F8},{q.y:F8},{q.z:F8},{q.w:F8}");
    static StreamWriter NewCsv(string path)=>new StreamWriter(
        new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read),Utf8,65536);
    static string Report(string name)=>Path.Combine(Mizunose.Root,"Reports","Unity-eye-"+name+".csv");

    public static HidaEye06 Open(VRCPlayerApi player,CharacterController controller,string itinerary,
                                  bool oneWay,float dt,float walkSpeed)
    {
        Need(Application.isBatchMode&&Application.isPlaying&&oneWay&&itinerary==String.Join(",",Routes),
             "Use the three requested routes in order and -hidaOneWay");
        Need(Mathf.Abs(dt-1f/90f)<.000001f&&Mathf.Abs(Time.timeScale-1f)<.0001f,
             "Expected the existing 90 Hz physics clock at normal speed");
        Need(walkSpeed>0&&walkSpeed*7f<15.45f,"Unexpected stride for the 16.25 m entry");
        var run=new HidaEye06{local=player,capsule=controller,speed=walkSpeed,period=dt,
                              playerId=player.playerId,bodyId=controller.GetInstanceID()};
        try{run.Init();return run;}
        catch{run.Close(false);throw;}
    }
    void Init()
    {
        folder=Path.Combine(Mizunose.Root,"RenderCache","Eye06");
        Need(!File.Exists(Report("frames"))&&!File.Exists(Report("audio"))&&
             (!Directory.Exists(folder)||!Directory.EnumerateFiles(folder,"*.jpg").Any()),
             "Existing Eye06 outputs found. Use a fresh capture folder.");
        owner=local.GetClientSimPlayer().GetCameraProvider().GetCamera();
        Need(owner,"Missing ClientSim player camera");
        // New disabled offscreen camera, with no UI stack or audio listener.
        // Keep the live player's scene layers. Never touch the actual camera.
        var go=new GameObject("Eye06 | observed ClientSim head");
        go.SetActive(false);
        lens=go.AddComponent<Camera>();lens.enabled=false;
        lens.cullingMask=owner.cullingMask&~LayerMask.GetMask("UI","UiMenu","InternalUI");
        Need((lens.cullingMask&1)!=0,"ClientSim camera does not see the scene layer");
        lens.clearFlags=CameraClearFlags.Skybox;lens.allowHDR=true;lens.allowMSAA=true;
        lens.nearClipPlane=.035f;lens.farClipPlane=3500f;
        lens.stereoTargetEye=StereoTargetEyeMask.None;
        lens.fieldOfView=64f;lens.aspect=W/(float)H;
        target=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,AA);
        Need(target&&target.antiAliasing==AA&&SystemInfo.GetRenderTextureSupportedMSAASampleCount(target.descriptor)==AA,
             "2x MSAA is unavailable");
        lens.targetTexture=target;go.SetActive(true);
        rgb=new Texture2D(W,H,TextureFormat.RGB24,false);
        var car=GameObject.Find("LakesideBus");bus=car?car.transform:null;
        var mount=GameObject.Find("Kaido - packhorse and groom");
        horse=mount?mount.transform.Find("Uma"):null;
        gait=mount?mount.GetComponent<Animator>():null;
        // Retain stable source indices across all three cuts, including silent sources.
        sounds=Obj.FindObjectsOfType<AudioSource>(true)
            .Where(a=>a.clip&&a.name.StartsWith("Sound | ",StringComparison.Ordinal)&&Array.IndexOf(Clips,a.clip.name)>=0)
            .OrderBy(a=>a.name,StringComparer.Ordinal).ThenBy(a=>a.transform.position.z)
            .ThenBy(a=>a.transform.position.x).ToArray();
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.GetDirectoryName(Report("frames")));
        poses=NewCsv(Report("frames"));
        audio=NewCsv(Report("audio"));
        poses.WriteLine("frame,cut,time,sourceFrame,eyeX,eyeY,eyeZ,targetX,targetY,targetZ,busZ,horseZ,night,routeIndex,"+
            "route,stage,leg_index,leg_step,physics_step,fixed_s,film_s,cut_frame,station_xz_m,nominal_m,"+
            "player_id,controller_id,api_x,api_y,api_z,body_x,body_y,body_z,api_grounded,controller_grounded,flags,"+
            "head_x,head_y,head_z,head_qx,head_qy,head_qz,head_qw,lens_qx,lens_qy,lens_qz,lens_qw,"+
            "head_above_feet_m,view_yaw_adjustment_deg,view_route_dot,velocity_x,velocity_y,velocity_z,"+
            "sdk_camera_id,mask,vertical_fov,fixed_dt,jpg_bytes");
        audio.WriteLine("frame,cut,id,clip,volume,pitch,x,y,z,near,far,pan,distance,gait_cycles");
        Debug.Log("HIDA_EYE06 ready. FixedUpdate stride 3. Scene sound sources "+sounds.Length);
    }

    void Sound(Vector3 eye)
    {
        for(int j=0;j<sounds.Length;j++){
            var source=sounds[j];
            if(!source||!source.isActiveAndEnabled||!source.clip||source.mute)continue;
            Vector3 place=source.transform.position,delta=place-eye;
            float distance=delta.magnitude;
            if(distance>=source.maxDistance)continue;
            float pan=Vector3.Dot(lens.transform.right,delta.normalized);
            float cycles=-1;
            if(source.clip.name=="kaido_hooves"&&gait&&gait.layerCount>1)
                cycles=gait.GetCurrentAnimatorStateInfo(1).normalizedTime;
            audio.WriteLine(FormattableString.Invariant($"{total},{cut},{j},{source.clip.name},{source.volume:F4},{source.pitch:F5},{V(place)},{source.minDistance:F4},{source.maxDistance:F4},{pan:F5},{distance:F5},{cycles:F6}"));
        }
    }

    // Called immediately after the original post-physics trace row, before
    // updating the drive command. Never interpolate the feet or the eye.
    public void Observe(string route,int legIndex,int step,int tick,int waypoint,
                        float station,float nominal,Vector3 feet,Vector3 tangent)
    {
        if(legIndex!=cut){
            Need(legIndex==cut+1&&legIndex<Routes.Length&&route==Routes[legIndex]&&total==legIndex*Length,
                 "Unexpected leg or previous take incomplete at "+route);
            cut=legIndex;within=0;lastWalkTick=nextTick=0;
            start=cut==0?4f:(cut==1?.70f:nominal-7f*speed-.44f);
            Need(start>=0&&start+7f*speed<nominal,"Route too short for "+route);
        }
        if(within>=Length||station<start-2f)return;
        var head=local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 forward=head.rotation*Vector3.forward;
        float raw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
        yaw=lastWalkTick+1==tick?Mathf.LerpAngle(yaw,raw,1f-Mathf.Exp(-period/YawTime)):raw;
        lastWalkTick=tick;
        if(nextTick==0){
            if(station<start)return;
            nextTick=tick;
        }
        if(tick<nextTick)return;
        Need(tick==nextTick,"Missed fixed step "+nextTick);
        double stamp=Time.fixedTimeAsDouble;
        Need(within==0||Math.Abs(stamp-previousTime-1.0/Rate)<.00008,"Physics cadence changed");
        Need(!closed&&owner&&local.playerId==playerId&&capsule.GetInstanceID()==bodyId,
             "Lost original player or camera");
        var eye=head.position;
        float dy=eye.y-feet.y;
        Need(dy>1f&&dy<2.3f&&(eye-feet-Vector3.up*dy).sqrMagnitude<.75f*.75f&&
             forward.sqrMagnitude>.98f&&Mathf.Abs(forward.y)<.98f,"Invalid standing head tracking");
        float adjustment=Mathf.DeltaAngle(raw,yaw);
        Quaternion view=Quaternion.AngleAxis(adjustment,Vector3.up)*head.rotation;
        lens.transform.SetPositionAndRotation(eye,view);
        var aim=eye+lens.transform.forward*6f;
        float dot=Vector3.Dot(Vector3.ProjectOnPlane(lens.transform.forward,Vector3.up).normalized,tangent.normalized);
        var sky=RenderSettings.skybox;
        bool night=sky&&sky.HasProperty("_Night")&&sky.GetFloat("_Night")>.5f;
        string busZ=bus?bus.position.z.ToString("F5",Inv):"";
        string horseZ=horse?horse.position.z.ToString("F5",Inv):"";
        var body=capsule.transform.position;
        var speedNow=local.GetVelocity();
        int apiGrounded=local.IsPlayerGrounded()?1:0,bodyGrounded=capsule.isGrounded?1:0;
        int flags=(int)capsule.collisionFlags;
        var before=RenderTexture.active;
        try{
            lens.Render();RenderTexture.active=target;
            rgb.ReadPixels(new Rect(0,0,W,H),0,0,false);
        }finally{RenderTexture.active=before;}
        byte[] jpg=rgb.EncodeToJPG(95);
        Need(jpg!=null&&jpg.Length>4,"Could not encode frame "+total);
        string name=Path.Combine(folder,total.ToString("D4",Inv)+".jpg");
        using(var file=new FileStream(name,FileMode.CreateNew,FileAccess.Write,FileShare.Read))
            file.Write(jpg,0,jpg.Length);
        Sound(eye);
        poses.WriteLine(
            FormattableString.Invariant($"{total},{cut},{stamp:F8},{Time.frameCount},{V(eye)},{V(aim)},{busZ},{horseZ},{night},{waypoint},")+
            FormattableString.Invariant($"{route},walk,{legIndex},{step},{tick},{stamp:F8},{total/(double)Rate:F8},{within},{station:F6},{nominal:F6},")+
            FormattableString.Invariant($"{playerId},{bodyId},{V(feet)},{V(body)},{apiGrounded},{bodyGrounded},{flags},")+
            FormattableString.Invariant($"{V(head.position)},{Q(head.rotation)},{Q(view)},{dy:F6},{adjustment:F5},{dot:F6},{V(speedNow)},")+
            FormattableString.Invariant($"{owner.GetInstanceID()},{lens.cullingMask},{lens.fieldOfView:F2},{period:F9},{jpg.Length}"));
        previousTime=stamp;nextTick=tick+Stride;within++;total++;
        if(total%Rate==0){
            audio.Flush();poses.Flush();
            Debug.Log("HIDA_EYE06 "+route+" frame "+total+"/"+Total+" step "+tick);
        }
    }
    public void Close(bool success)
    {
        if(closed)return;
        closed=true;
        try{
            if(success)Need(total==Total&&within==Length&&cut==Routes.Length-1,
                            "Incomplete capture "+total+"/"+Total);
        }finally{
            try{try{poses?.Dispose();}finally{audio?.Dispose();}}
            finally{
                if(lens){lens.targetTexture=null;Obj.Destroy(lens.gameObject);}
                if(target)RenderTexture.ReleaseTemporary(target);
                if(rgb)Obj.Destroy(rgb);
                Debug.Log("HIDA_EYE06 closed at "+total+" of "+Total+" frames");
            }
        }
    }
}
#endif
