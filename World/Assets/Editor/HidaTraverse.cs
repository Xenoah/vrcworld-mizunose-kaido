// Editor-only. Stage alongside Mizunose.cs and run -executeMethod HidaTraverse.Run.
// Static Unity scene, controller-local 60 Hz steps. Does not advance Udon, animation
// or scene time. The temporary capsule is never saved into the world.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Components;
using Object = UnityEngine.Object;

public static class HidaTraverse
{
    const int Hz=60, Window=30;
    const float Dt=1f/Hz, Speed=2f, Height=1.75f, Radius=.30f, Step=.22f, Skin=.02f;
    const float WaypointTolerance=.055f, EndTolerance=.012f;
    static readonly Vector3 Up=Vector3.up;
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static readonly RaycastHit[] GroundHits=new RaycastHit[16];

    static string Num(float f) => f.ToString("F5",Inv);
    static string XYZ(Vector3 v) => Num(v.x)+","+Num(v.y)+","+Num(v.z);
    static string Text(string s) => "\""+s.Replace("\"","\"\"").Replace("\r"," ").Replace("\n"," ")+"\"";
    static Vector3 Flat(Vector3 v) { v.y=0; return v; }

    static Vector3[] WalkPath(Mizunose.Route route)
    {
        var path=route.Path().ToList();
        if(path.Count<2) throw new InvalidDataException("Empty path "+route.name);
        if(route.name.StartsWith("entry_",StringComparison.Ordinal))
        {
            // PhysicsProbe/walk.gd extends the entrance line 29 x 0.25 m.
            var end=path[path.Count-1];
            var direction=Flat(end-path[0]).normalized;
            if(direction.sqrMagnitude<.99f) throw new InvalidDataException(route.name);
            for(int n=1;n<=29;n++) path.Add(end+direction*(n*.25f));
        }
        return path.ToArray();
    }

    static CharacterController NewPlayer(int layer)
    {
        var g=new GameObject("Temporary QA walker");
        g.SetActive(false);
        g.layer=layer;
        var c=g.AddComponent<CharacterController>();
        c.height=Height;
        c.radius=Radius;
        c.center=Up*(Height*.5f);
        c.slopeLimit=45;
        c.stepOffset=Step;
        c.skinWidth=Skin;
        c.minMoveDistance=0;
        c.detectCollisions=true;
        c.enableOverlapRecovery=true;
        return c;
    }

    static bool Grounded(CharacterController c,CollisionFlags flags)
    {
        return (flags & CollisionFlags.Below)!=0 || c.isGrounded;
    }

    static CollisionFlags StartAt(CharacterController c,Vector3 start,bool spawn)
    {
        // Only independent starts place the controller. A successful return
        // starts on the actual final foot position of the outward journey.
        c.gameObject.SetActive(false);
        c.transform.position=start+(spawn?Vector3.zero:Up*.21f);
        c.gameObject.SetActive(true);
        Physics.SyncTransforms();
        CollisionFlags flags=CollisionFlags.None;
        float vy=0;
        for(int i=0;i<28;i++)
        {
            vy=Grounded(c,flags)?-2f:vy-9.81f*Dt;
            flags=c.Move(Up*(vy*Dt));
        }
        return flags;
    }

    // Additional surface sample for camera attachment and inspection. Grounded
    // and success always come from the controller, never from the ray.
    static string SurfaceY(CharacterController c,Vector3 foot)
    {
        int count=Physics.RaycastNonAlloc(foot+Up*.24f,Vector3.down,GroundHits,.78f,
                                          ~0,QueryTriggerInteraction.Ignore);
        float best=float.PositiveInfinity;
        float y=0;
        for(int i=0;i<count;i++)
        {
            var h=GroundHits[i];
            if(h.collider==c || h.distance>=best) continue;
            best=h.distance;
            y=h.point.y;
        }
        return float.IsInfinity(best)?"":Num(y);
    }

    static string Nearby(CharacterController c,Vector3 foot,Vector3 heading)
    {
        var p=foot+heading*.20f;
        var items=Physics.OverlapCapsule(p+Up*.35f,p+Up*(Height-Radius),Radius+.025f,
                                         ~0,QueryTriggerInteraction.Ignore);
        return string.Join("|",items.Where(x=>x!=c).Select(x=>x.name).Distinct().OrderBy(x=>x));
    }

    static float Station(Vector3 p,Vector3[] points,float[] chain,int k)
    {
        var d=Flat(points[k]-points[k-1]);
        float t=Mathf.Clamp01(Vector3.Dot(d,p-points[k-1])/Mathf.Max(d.sqrMagnitude,1e-8f));
        return Mathf.Lerp(chain[k-1],chain[k],t);
    }

    static void Sample(StreamWriter trace,CharacterController c,string name,int frame,
                       Vector3 p,Vector3 heading,CollisionFlags flags,float station,int target)
    {
        trace.WriteLine(name+","+frame+","+Num(frame*Dt)+","+XYZ(p)+","+XYZ(heading)+","+
                        (Grounded(c,flags)?"1":"0")+","+SurfaceY(c,p)+","+Num(station)+","+
                        target+","+(int)flags);
    }

    static bool Walk(CharacterController c,string name,Vector3[] path,bool resume,bool spawn,
                     StreamWriter results,StreamWriter trace)
    {
        int end=path.Length-1;
        var chain=new float[path.Length];
        for(int i=1;i<=end;i++) chain[i]=chain[i-1]+Flat(path[i]-path[i-1]).magnitude;
        float length=chain[end];
        int timeout=Mathf.CeilToInt((length/Speed*1.7f+15)*Hz);
        CollisionFlags flags=resume?c.collisionFlags:StartAt(c,path[0],spawn);
        int frame=0,k=1,stall=0,peakStall=0,airborne=0,air=0,maxAir=0,sideFrames=0;
        float walked=0,vy=0,peakRise=0,peakDrop=0;
        Vector3 p=c.transform.position;
        Vector3 facing=Flat(path[1]-path[0]).normalized;
        float progress=Station(p,path,chain,k);
        // Minimum net distance gained along the route in any half second.
        // Ring buffer stores the start pose, allowing exact trace lookup.
        var stations=new float[Window];
        var positions=new Vector3[Window];
        var headings=new Vector3[Window];
        float slowest=float.PositiveInfinity;
        int worstFrame=0;
        Vector3 worstPos=p,worstDir=facing;
        string reason="";
        Sample(trace,c,name,0,p,facing,flags,progress,k);
        if(!Grounded(c,flags)) reason="start unsupported";
        while(reason=="")
        {
            while(k<end && Flat(path[k]-p).magnitude<WaypointTolerance) k++;
            Vector3 to=Flat(path[k]-p);
            float remaining=to.magnitude;
            bool atEnd=k==end && remaining<EndTolerance;
            if(atEnd && Grounded(c,flags))
            {
                if(Mathf.Abs(p.y-path[end].y)>.30f) reason="wrong floor at endpoint";
                else progress=length;
                break;
            }
            if(frame>=timeout) { reason="timeout"; break; }
            if(p.y<path[k].y-1.65f) { reason="fall"; break; }
            if(!atEnd) facing=to/remaining;
            int slot=frame%Window;
            stations[slot]=progress;
            positions[slot]=p;
            headings[slot]=facing;
            Vector3 before=p;
            // One real controller move per tick. Built-in stepOffset is the
            // only stair assistance. No manual lifts, snaps or skipped targets.
            vy=Grounded(c,flags)?-2f:Mathf.Max(-30f,vy-9.81f*Dt);
            float stride=atEnd?0:Mathf.Min(Speed*Dt,remaining);
            flags=c.Move(facing*stride+Up*(vy*Dt));
            p=c.transform.position;
            frame++;
            Vector3 travel=p-before;
            walked+=travel.magnitude;
            peakRise=Mathf.Max(peakRise,travel.y);
            peakDrop=Mathf.Max(peakDrop,-travel.y);
            if((flags & CollisionFlags.Sides)!=0) sideFrames++;
            if(Grounded(c,flags)) air=0;
            else { airborne++;air++;maxAir=Mathf.Max(maxAir,air); }
            stall=(!atEnd && Vector3.Dot(travel,facing)<.002f)?stall+1:0;
            peakStall=Mathf.Max(peakStall,stall);
            progress=Station(p,path,chain,k);
            if(frame>=Window)
            {
                int first=frame%Window;
                float advance=progress-stations[first];
                if(advance<slowest)
                {
                    slowest=advance;
                    worstFrame=frame-Window;
                    worstPos=positions[first];
                    worstDir=headings[first];
                }
            }
            Sample(trace,c,name,frame,p,facing,flags,progress,k);
            if(stall>=36) reason="blocked";
            else if(air>28) reason="unsupported";
            else if(Mathf.Abs(p.y-path[k].y)>1.65f) reason="off route height";
        }
        if(float.IsInfinity(slowest)) slowest=progress;
        bool ok=reason=="";
        string origin=resume?"continuous":spawn?"spawn":"independent";
        results.WriteLine(name+","+(ok?"reached":"incomplete")+","+Text(reason)+","+origin+","+
            frame+","+Num(frame*Dt)+","+Num(walked)+","+Num(length)+","+Num(progress)+","+
            Num(100*progress/Mathf.Max(.001f,length))+","+k+","+end+","+XYZ(p)+","+XYZ(path[k])+","+
            XYZ(path[end])+","+Num(Flat(path[end]-p).magnitude)+","+Num(Mathf.Abs(path[end].y-p.y))+","+
            Num(peakRise)+","+Num(peakDrop)+","+airborne+","+maxAir+","+sideFrames+","+peakStall+","+
            worstFrame+","+Num(worstFrame*Dt)+","+Num(slowest)+","+XYZ(worstPos)+","+
            Text(Nearby(c,worstPos,worstDir))+","+Text(ok?"":Nearby(c,p,facing)));
        results.Flush();
        trace.Flush();
        Debug.Log("MIZUNOSE_TRAVERSE "+name+" "+(ok?"reached":reason)+" progress="+Num(progress)+
                  "/"+Num(length)+" worstHalfSecond="+Num(slowest)+" at "+XYZ(worstPos));
        return ok;
    }

    [MenuItem("Mizunose/5. Traverse static routes")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run static traversal in Edit Mode.");
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new OperationCanceledException();
        EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
        Physics.SyncTransforms();
        var plan=Mizunose.Read();
        if(plan.route.Length!=17 || plan.route.Count(r=>r.name.StartsWith("entry_",StringComparison.Ordinal))!=8
           || plan.route.Select(r=>r.name).Distinct().Count()!=17)
            throw new InvalidDataException("Expected 17 unique routes including 8 store entries.");
        var descriptor=Object.FindObjectOfType<VRCSceneDescriptor>();
        if(!descriptor || descriptor.spawns==null || descriptor.spawns.Length==0 || !descriptor.spawns[0])
            throw new InvalidDataException("No scene spawn.");
        int layer=LayerMask.NameToLayer("PlayerLocal");
        if(layer<0) layer=0;
        if(Physics.GetIgnoreLayerCollision(layer,0))
            throw new InvalidDataException("Player layer does not collide with the world Default layer.");
        string root=Path.Combine(Mizunose.Root,"Reports");
        Directory.CreateDirectory(root);
        var c=NewPlayer(layer);
        int failed=0;
        try
        {
            using(var results=new StreamWriter(Path.Combine(root,"Unity-traverse.csv"),false,new UTF8Encoding(false)))
            using(var trace=new StreamWriter(Path.Combine(root,"Unity-trace.csv"),false,new UTF8Encoding(false),65536))
            {
                results.WriteLine("route,result,issue,start_mode,frames,time_s,walked_m,path_xz_m,progress_xz_m,progress_pct,target_index,last_index,final_x,final_y,final_z,target_x,target_y,target_z,goal_x,goal_y,goal_z,goal_xz_error_m,goal_y_error_m,max_rise_m,max_drop_m,airborne_frames,max_airborne_frames,side_frames,max_stall_frames,worst_frame,worst_start_s,worst_0_5s_m,worst_x,worst_y,worst_z,worst_nearby,final_nearby");
                trace.WriteLine("route,frame,time_s,x,y,z,fx,fy,fz,grounded,ground_y,station_xz_m,target_index,collision_flags");
                foreach(var route in plan.route)
                {
                    Vector3[] path=WalkPath(route);
                    bool reached=Walk(c,route.name,path,false,false,results,trace);
                    if(!reached) failed++;
                    Array.Reverse(path);
                    if(!Walk(c,route.name+"_back",path,reached,false,results,trace)) failed++;
                }
                // A separate uninterrupted path beginning at the actual VRC spawn.
                var combined=new List<Vector3>{descriptor.spawns[0].position};
                combined.AddRange(plan.Path("modern").Skip(16).Take(50));
                combined.AddRange(plan.Path("crossing"));
                combined.AddRange(plan.Path("edo").Skip(27));
                if(!Walk(c,"spawn_to_edo",combined.ToArray(),false,true,results,trace)) failed++;
            }
        }
        finally { Object.DestroyImmediate(c.gameObject); }
        Debug.Log("MIZUNOSE_TRAVERSE_SUMMARY reached="+(35-failed)+"/35 layer="+
                  LayerMask.LayerToName(layer)+" rate=60Hz speed=2m/s radius=.30 height=1.75 step=.22 skin=.02 slope=45");
        if(failed>0) throw new InvalidOperationException(failed+" incomplete walks. See Reports/Unity-traverse.csv.");
    }
}
