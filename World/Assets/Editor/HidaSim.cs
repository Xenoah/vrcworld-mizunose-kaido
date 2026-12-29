// Editor-only local smoke test for Mizunose. Copy to World/Assets/Editor.
// -batchmode -projectPath <World> -executeMethod HidaSim.Run -logFile <log>
// Omit -quit. Keep a graphics device for render counters. No SDK login or publishing.
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Profiling;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.ClientSim;
using VRC.Udon;
using Obj = UnityEngine.Object;

public static class HidaSim
{
    const string Key = "Mizunose.K16.HidaSim.";
    const int Entering=1, Sampling=2, Closing=3;
    const int Timeout=360;
    static int Phase { get=>SessionState.GetInt(Key+"phase",0); set=>SessionState.SetInt(Key+"phase",value); }
    static double Now=>EditorApplication.timeSinceStartup;
    static string Output=>Path.Combine(Mizunose.Root,"Reports",HidaFootage.Active?"Unity-live-film.json":"Unity-ClientSim.json");
    [Serializable] sealed class Result {
        public string scope="Batch ClientSim in Unity Play Mode. No headset, VRChat client, networking, upload or hardware input test.";
        public string sampling="Play mode with auxiliary 800x450 Edo view rendered every other frame. Render counters are maxima of last completed frame samples, -1 if unavailable. Culled rigs may not advance.";
        public string unity=Application.unityVersion, gpu=SystemInfo.graphicsDeviceName, utc=DateTime.UtcNow.ToString("O");
        public string status="starting", reason="", firstRuntimeError="";
        public int frames, observations, groundedObservations, errors, switchesFound, switchesRoundTrip, waterMaterials;
        public int batchSamples, triangleSamples, setPassSamples;
        public long maxBatches=-1,maxTriangles=-1,maxSetPass=-1;
        public float wallSeconds,gameSeconds,meanEditorFrameMs,spawnDeltaM;
        public bool clientSim,localPlayer,grounded,trafficInitialized,trafficError;
        public Vector3 spawn,playerStart,playerEnd;
        public List<Motion> motion=new List<Motion>();
    }
    [Serializable] sealed class Motion {
        public string actor;
        public Vector3 start;
        public float maxDisplacementM;
        [NonSerialized] public Transform node;
        public Motion(string label,Transform t){actor=label;node=t;start=t.position;}
    }
    static Result data;
    static double sampleAt;
    static int readyFrame=-1,firstFrame,lastFrame;
    static float gameStart;
    static UdonBehaviour traffic;
    static UdonBehaviour[] switches;
    static ProfilerRecorder batches,tris,passes;
    static int Deadline=>SessionState.GetInt(Key+"until",0);
    static void Save() {
        Directory.CreateDirectory(Path.GetDirectoryName(Output));
        File.WriteAllText(Output,JsonUtility.ToJson(data,true));
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("HidaSim.Run requires a dedicated batch Editor");
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Start in edit mode");
        data=new Result();
        SessionState.SetInt(Key+"until",(int)Now+Timeout);
        Phase=Entering;
        Connect();
        try {
            Save();
            if(!ClientSimSettings.Instance.enableClientSim || !ClientSimSettings.Instance.spawnPlayer)
                throw new InvalidOperationException("ClientSim disabled or player spawning disabled in current Editor preferences");
            EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
            Debug.Log("HIDASIM requesting Play Mode");
            EditorApplication.EnterPlaymode();
        } catch(Exception e){Finish(false,e.ToString());}
    }
    [InitializeOnLoadMethod]
    static void Reconnect(){
        if(Application.isBatchMode && Phase!=0)Connect();
    }
    static void Connect(){
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        Application.logMessageReceived-=Observe;
        Application.logMessageReceived+=Observe;
    }
    static void Observe(string message,string stack,LogType type){
        if(data==null||Phase!=Sampling)return;
        if(type!=LogType.Error && type!=LogType.Exception && type!=LogType.Assert)return;
        data.errors++;
        if(data.errors==1)data.firstRuntimeError=message.Substring(0,Math.Min(480,message.Length));
    }
    static ProfilerRecorder Counter(string name){
        try{return ProfilerRecorder.StartNew(ProfilerCategory.Render,name,4);}
        catch(Exception){return default;}
    }
    static void Release(ref ProfilerRecorder r){
        try{if(r.Valid)r.Dispose();}catch(Exception){}
        r=default;
    }
    static void Sample(ProfilerRecorder r,ref long max,ref int count){
        try{
            if(!r.Valid||r.Count==0||r.LastValue<=0)return;
            max=Math.Max(max,r.LastValue);count++;
        } catch(Exception){}
    }
    static void Finish(bool ok,string reason){
        if(Phase==Closing||Phase==0)return;
        Phase=Closing;
        SessionState.SetInt(Key+"until",(int)Now+15);
        SessionState.SetInt(Key+"code",2);
        Release(ref batches);Release(ref tris);Release(ref passes);
        try{
            if(data==null)data=new Result();
            data.status=ok?"passed":"failed";data.reason=reason;
            Save();
            SessionState.SetInt(Key+"code",ok?0:2);
            Debug.Log("HIDASIM "+data.status+" "+reason+" | "+Output);
        } catch(Exception e){Debug.LogError("HIDASIM cannot save report "+e);}
        try{if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();}
        catch(Exception e){Debug.LogError("HIDASIM exit Play Mode "+e);}
    }
    static void Quit(bool forced){
        int code=forced?3:SessionState.GetInt(Key+"code",2);
        EditorApplication.update-=Tick;
        Application.logMessageReceived-=Observe;
        Phase=0;
        Debug.Log("HIDASIM exit "+code);
        EditorApplication.Exit(code);
    }
    static Camera edoView;
    static void Tick(){
        try{
            int phase=Phase;
            if(phase==0)return;
            if(phase==Closing){
                if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isPlaying)Quit(false);
                else if(Now>Deadline)Quit(true);
                return;
            }
            if(Now>Deadline){Finish(false,"Timeout entering or sampling ClientSim after 360 seconds");return;}
            if(phase==Entering){
                if(!EditorApplication.isPlaying||!Application.isPlaying)return;
                data=new Result{status="waiting for ClientSim"};
                Phase=Sampling;Save();
            }
            if(data==null||!Application.isPlaying){Finish(false,"Interrupted Play Mode or unexpected domain reload");return;}
            data.clientSim=ClientSimMain.HasInstance();
            if(!data.clientSim)return;
            var player=Networking.LocalPlayer;
            data.localPlayer=Utilities.IsValid(player);
            if(!data.localPlayer||!Networking.IsNetworkSettled){if(data.errors>60)Finish(false,"Early errors. "+data.firstRuntimeError);return;}
            int frame=Time.frameCount;
            if(readyFrame<0){readyFrame=frame;return;}
            if(frame-readyFrame<10)return;
            if(sampleAt==0)StartSample(player);
            if(frame==lastFrame)return;
            lastFrame=frame;
            data.frames=frame-firstFrame;data.observations++;
            if(edoView && frame%2==0 && (!HidaFootage.Active||frame%8==0))edoView.Render();
            data.playerEnd=player.GetPosition();
            data.grounded=player.IsPlayerGrounded();
            if(data.grounded)data.groundedObservations++;
            foreach(var m in data.motion)if(m.node)m.maxDisplacementM=Mathf.Max(m.maxDisplacementM,Vector3.Distance(m.start,m.node.position));
            Sample(batches,ref data.maxBatches,ref data.batchSamples);
            Sample(tris,ref data.maxTriangles,ref data.triangleSamples);
            Sample(passes,ref data.maxSetPass,ref data.setPassSamples);
            data.gameSeconds=Time.time-gameStart;
            data.wallSeconds=(float)(Now-sampleAt);
            if(HidaFootage.Active){
                if(HidaFootage.Record()){
                    data.scope="ClientSim live capture, independent camera. Source of animation and illumination only. Refer to Unity-ClientSim.json for gameplay tests.";
                    Finish(data.errors==0,data.errors>0?data.firstRuntimeError:"");
                }
                return;
            }
            if(data.frames<45 || data.gameSeconds<3.2f)return;
            if(!HidaStopProbe.Tick(player))return;
            data.meanEditorFrameMs=1000f*data.wallSeconds/data.frames;
            data.trafficError=traffic.HasError;
            foreach(var sw in switches)if(RoundTrip(sw))data.switchesRoundTrip++;
            var fail=new List<string>();
            if(data.spawnDeltaM>2.2f||!data.grounded||data.groundedObservations<2)fail.Add("spawn/grounding");
            if(data.trafficError||!data.trafficInitialized||data.motion.Take(3).Any(m=>m.maxDisplacementM<.05f))fail.Add("vehicle movement");
            if(!data.motion.Any(m=>m.actor.StartsWith("Market_")&&m.maxDisplacementM>.05f))fail.Add("market pedestrian motion");
            if(!data.motion.Any(m=>m.actor.StartsWith("Pass_")&&m.maxDisplacementM>.05f))fail.Add("post town movement");
            if(!data.motion.Any(m=>m.actor.StartsWith("Kaido - packhorse")&&m.maxDisplacementM>.05f))fail.Add("horse movement");
            if(data.switchesRoundTrip!=3)fail.Add("night/day Udon round trips");
            if(data.errors>0)fail.Add("Play Mode errors");
            if(HidaStopProbe.Result!=null)fail.Add(HidaStopProbe.Result);
            Finish(fail.Count==0,string.Join(", ",fail));
        } catch(Exception e){Finish(false,e.ToString());}
    }
    static void StartSample(VRCPlayerApi player){
        var desc=Obj.FindObjectOfType<VRCSceneDescriptor>();
        if(!desc||desc.spawns==null||desc.spawns.Length==0||!desc.spawns[0])throw new Exception("No spawn");
        data.spawn=desc.spawns[0].position;
        data.playerStart=player.GetPosition();
        data.spawnDeltaM=Vector3.Distance(data.spawn,data.playerStart);
        var all=Obj.FindObjectsOfType<UdonBehaviour>();
        traffic=all.FirstOrDefault(x=>x.name=="Local service");
        if(!traffic)throw new Exception("No Udon traffic behaviour");
        data.trafficInitialized=traffic.IsInitialized;
        switches=all.Where(x=>x.IsInitialized&&x.TryGetProgramVariable<GameObject>("festival",out var night)&&night!=null).ToArray();
        data.switchesFound=switches.Length;
        foreach(string name in new[]{"ValleyPickup","YamabatoSedan","LakesideBus"}){
            var g=GameObject.Find(name);
            if(!g)throw new Exception("No "+name);
            data.motion.Add(new Motion(name,g.transform));
        }
        foreach(var animator in Obj.FindObjectsOfType<Animator>()){
            string name=animator.name;
            string path=name.StartsWith("Market_")||name.StartsWith("Pass_")?"Road":name.StartsWith("Kaido - packhorse")?"Uma":null;
            if(path==null)continue;
            var t=animator.transform.Find(path);
            if(t)data.motion.Add(new Motion(name,t));
        }
        var shot=Mizunose.Read().shots.First(a=>a.name=="08_Edo");
        edoView=new GameObject("QA Edo view").AddComponent<Camera>();
        edoView.enabled=false;edoView.fieldOfView=76;edoView.farClipPlane=1800;
        edoView.transform.position=Mizunose.V(shot.eye);
        edoView.transform.LookAt(Mizunose.V(shot.target));
        edoView.targetTexture=new RenderTexture(800,450,24);
        batches=Counter("Batches Count");tris=Counter("Triangles Count");passes=Counter("SetPass Calls Count");
        firstFrame=lastFrame=Time.frameCount;gameStart=Time.time;sampleAt=Now;
        data.status="sampling";
        Debug.Log("HIDASIM spawned at "+data.playerStart+" switches="+switches.Length);
    }
    static bool RoundTrip(UdonBehaviour sw){
        if(!sw||sw.HasError)return false;
        var day=sw.GetProgramVariable("morning") as GameObject;
        var night=sw.GetProgramVariable("festival") as GameObject;
        var am=sw.GetProgramVariable("skyAM") as Material;
        var pm=sw.GetProgramVariable("skyPM") as Material;
        var water=sw.GetProgramVariable("waters") as Material[];
        if(!day||!night||!am||!pm||!day.activeSelf||night.activeSelf||water==null||water.Length==0||
           water.Any(m=>!m||!m.HasProperty("_Night")))return false;
        data.waterMaterials=water.Length;
        var old=water.Select(m=>m.GetFloat("_Night")).ToArray();
        try{
            sw.Interact();
            bool dark=!day.activeSelf&&night.activeSelf&&RenderSettings.skybox==pm&&water.All(m=>m.GetFloat("_Night")>.99f);
            sw.Interact();
            return dark&&!sw.HasError&&day.activeSelf&&!night.activeSelf&&RenderSettings.skybox==am&&water.All(m=>m.GetFloat("_Night")<.01f);
        } finally{
            for(int i=0;i<water.Length;i++)if(water[i]&&water[i].GetFloat("_Night")!=old[i])water[i].SetFloat("_Night",old[i]);
        }
    }
}
#endif