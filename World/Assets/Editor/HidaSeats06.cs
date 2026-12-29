// Editor only. No auto-install, settings, scene save, network call or upload.
#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UdonSharp;
using UdonSharpEditor;
using VRC.Udon;
using Seat = VRC.SDK3.Components.VRCStation;
using BaseSeat = VRC.SDKBase.VRCStation;

public static class HidaSeats06
{
    const string Script = "Assets/Hida/HidaRestSeat";
    public const string Group = "Quiet seats 06";
    public const float Range = 2.45f;
    public static string Folder => Path.Combine(Mizunose.Root,"Tools","Stations06");

    [Serializable] public sealed class Item
    {
        public string key, room, kind;
        public float x, z, ex, ez, height, forward, enterOffset, aimOffset, aimRise, width, depth;
    }
    [Serializable] sealed class Layout { public int version; public Item[] seats; }

    public static void Check(bool condition,string message)
    {
        if (!condition) throw new InvalidDataException("Seats06 " + message);
    }
    public static Item[] Read()
    {
        var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Path.Combine(Folder,"seats.json")));
        Check(layout!=null && layout.version==1 && layout.seats!=null && layout.seats.Length>0,"layout missing");
        var seen=new HashSet<string>();
        foreach (Item p in layout.seats)
        {
            Check(!string.IsNullOrWhiteSpace(p.key) && !p.key.Contains("/") && seen.Add(p.key),"duplicate key");
            Check(p.room.Length>2 && p.width>.25f && p.width<.55f && p.depth>.11f && p.depth<.4f &&
                Mathf.Abs(p.ex)<=1 && p.ez>.9f && p.ez<11 && Mathf.Abs(p.x)>1.2f && p.height>.48f &&
                p.height<.75f,"invalid chair record " + p.key);
        }
        return layout.seats;
    }

    // Explicit setup only, after owners import their own HidaRestSeat.cs.
    // No shipped graph, chair prefab, extracted package program or SDK script.
    public static void Prepare()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode,"prepare outside Play Mode");
        var src=AssetDatabase.LoadAssetAtPath<MonoScript>(Script+".cs");
        Check(src && src.GetClass()==typeof(HidaRestSeat),"install HidaRestSeat.cs first");
        var asset=AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(Script+".asset");
        if (!asset)
        {
            Check(!File.Exists(Script+".asset") && !File.Exists(Script+".asset.meta"),"unknown program at target path");
            asset=ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            asset.sourceCsScript=src;
            AssetDatabase.CreateAsset(asset,Script+".asset");
            AssetDatabase.SaveAssetIfDirty(asset);
        }
        Check(asset.sourceCsScript==src,"another source already owns this program asset");
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
        Check(!UdonSharpProgramAsset.AnyUdonSharpScriptHasError(),"UdonSharp failed");
        Debug.Log("SEATS06 program ready");
    }
    static Transform Child(Transform owner,string label,Vector3 pos,Quaternion rot)
    {
        var t=new GameObject(label).transform;
        t.SetParent(owner,false);
        t.SetPositionAndRotation(pos,rot);
        return t;
    }
    static BoxCollider Floor(Transform root, Item p)
    {
        string name="Town_"+p.room.Insert(p.room.Length-2,"_");
        var slabs=root.Find("Colliders").GetComponentsInChildren<BoxCollider>()
            .Where(c=>c.name==name && !c.isTrigger && c.enabled &&
                  Vector3.Distance(c.size,new Vector3(9,.2f,12))<.001f).OrderBy(c=>c.transform.position.y).ToArray();
        Check(slabs.Length==2 && Mathf.Abs(slabs[1].transform.position.y-slabs[0].transform.position.y-3.3f)<.002f,
              "expected paired ground and upper storey in "+p.room);
        var b=slabs[0];
        Check((b.transform.lossyScale-Vector3.one).sqrMagnitude<1e-6f && b.center.sqrMagnitude<1e-6f &&
              b.transform.up.y>.99999f,"unexpected room datum " + p.room);
        return b;
    }
    static Vector3 Point(BoxCollider floor,float x,float y,float z)
        => floor.transform.TransformPoint(new Vector3(x,y,z-6));

    static void CheckFixture(BoxCollider floor,Item p)
    {
        // Existing coarse furniture collider is kept intact. In particular the
        // sofa includes the back in one box: aim just outside its front edge.
        float fw,fd,fx=p.x,fz=p.z,top;
        switch (p.kind)
        {
            case "stool": fw=.391f; fd=.409f; top=.722f; break;
            case "bench": fw=1.529f; fd=.4f; fx-=.376f; top=.531f; break;
            case "sofa": fw=2.156f; fd=.649f; fz+=.056f; top=1.07f; break;
            default: throw new InvalidDataException("Unknown seat type "+p.kind);
        }
        int count=0;
        foreach (var c in floor.transform.parent.GetComponentsInChildren<BoxCollider>())
        {
            if (!c.enabled || c.isTrigger || c.name!="Interior_"+p.room) continue;
            if (Mathf.Abs(c.size.x-fw)>.001f || Mathf.Abs(c.size.z-fd)>.001f) continue;
            Vector3 v=floor.transform.InverseTransformPoint(c.transform.TransformPoint(c.center));
            if (Mathf.Abs(v.x-fx)<.002f && Mathf.Abs(v.z+6-fz)<.002f &&
                Mathf.Abs(v.y+c.size.y/2-top)<.002f && Quaternion.Angle(floor.transform.rotation,c.transform.rotation)<.05f) count++;
        }
        Check(count==1,p.key+" requires the surveyed seat and orientation");
    }

    // Call once on the generated world root, after Collision(), before saving.
    // The caller owns the scene. Remove only our new group on a failed check.
    public static Transform Place(Transform root)
    {
        Check(!EditorApplication.isPlaying && root && root.Find("Colliders") && !root.Find(Group),
              "expected one bare generated Mizunose root in Edit Mode");
        Check((root.lossyScale-Vector3.one).sqrMagnitude<1e-6f,"scaled world");
        var program=AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(Script+".asset");
        Check(program && program.sourceCsScript && program.sourceCsScript.GetClass()==typeof(HidaRestSeat) &&
              !UdonSharpProgramAsset.AnyUdonSharpScriptHasError(),"run HidaSeats06.Prepare first");
        var list=Read();
        foreach (var p in list) CheckFixture(Floor(root,p),p);
        var group=Child(root,Group,root.position,root.rotation);
        try
        {
            foreach (var p in list)
            {
                var floor=Floor(root,p);
                var basis=floor.transform.rotation;
                var rot=basis*Quaternion.Euler(0,p.forward,0);
                var seat=Point(floor,p.x,p.height,p.z);
                var t=Child(group,p.key,seat,rot);
                var g=t.gameObject;
                var trigger=g.AddComponent<BoxCollider>();
                trigger.isTrigger=true;
                trigger.center=new Vector3(0,p.aimRise,p.aimOffset);
                trigger.size=new Vector3(p.width,.126f,p.depth);
                var st=g.AddComponent<Seat>();
                st.PlayerMobility=BaseSeat.Mobility.Immobilize;
                st.canUseStationFromStation=false;
                st.disableStationExit=false;
                st.seated=true;
                st.stationEnterPlayerLocation=Child(t,"Sit",seat+t.forward*p.enterOffset,rot);
                st.stationExitPlayerLocation=Child(t,"Return",Point(floor,p.ex,.134f,p.ez),
                    basis*Quaternion.Euler(0,p.ex<0?90:-90,0));
                var proxy=g.AddUdonSharpComponent<HidaRestSeat>();
                UdonSharpEditorUtility.CopyProxyToUdon(proxy);
                var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
                Check(backing && backing.programSource==program,p.key+" wrong Udon program");
                backing.interactText="座る";
                backing.proximity=Range;
                EditorUtility.SetDirty(backing);
                EditorUtility.SetDirty(st);
            }
            Validate(root);
            return group;
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(group.gameObject);
            throw;
        }
    }

    public static void Validate(Transform root)
    {
        Physics.SyncTransforms();
        var list=Read();
        var group=root.Find(Group);
        Check(group && group.childCount==list.Length,"missing or extra stations");
        foreach (var p in list)
        {
            var floor=Floor(root,p);
            CheckFixture(floor,p);
            var t=group.Find(p.key);
            Check(t && t.gameObject.activeInHierarchy && t.gameObject.layer==0,p.key+" inactive");
            var trigger=t.GetComponent<BoxCollider>();
            var st=t.GetComponent<Seat>();
            var u=t.GetComponent<UdonBehaviour>();
            Check(trigger && trigger.isTrigger && trigger.enabled && t.GetComponents<Collider>().Length==1 &&
                  Vector3.Distance(trigger.center,new Vector3(0,p.aimRise,p.aimOffset))<.001f &&
                  Vector3.Distance(trigger.size,new Vector3(p.width,.126f,p.depth))<.001f &&
                  u && u.enabled && u.programSource && u.programSource==AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(Script+".asset") &&
                  !u.DisableInteractive && u.proximity>=Range-.001f && st && st.enabled && st.seated &&
                  !st.disableStationExit && !st.canUseStationFromStation && st.PlayerMobility==BaseSeat.Mobility.Immobilize &&
                  st.stationEnterPlayerLocation && st.stationExitPlayerLocation &&
                  st.stationEnterPlayerLocation==t.Find("Sit") && st.stationExitPlayerLocation==t.Find("Return"),
                  p.key+" incomplete components");
            var exit=st.stationExitPlayerLocation;
            var foot=Point(floor,p.ex,.10f,p.ez);
            var face=floor.transform.rotation*Quaternion.Euler(0,p.forward,0);
            var origin=Point(floor,p.x,p.height,p.z);
            Vector3 expected=origin+face*Vector3.forward*p.enterOffset;
            Check(Vector3.Distance(t.position,origin)<.002f && Quaternion.Angle(t.rotation,face)<.05f &&
                  Vector3.Distance(st.stationEnterPlayerLocation.position,expected)<.002f &&
                  Quaternion.Angle(st.stationEnterPlayerLocation.rotation,face)<.05f &&
                  Vector3.Distance(exit.position,foot+Vector3.up*.034f)<.002f &&
                  Vector3.Dot(exit.forward,floor.transform.right*Mathf.Sign(-p.ex))>.9999f,p.key+" anchors drifted");
            // A 2.04 m standing envelope, 36 cm radius, with a 2 cm floor gap.
            for (int i=0;i<=24;i++)
            {
                var v=foot+exit.forward*(Mathf.Max(Mathf.Abs(p.ex),.55f)*i/24);
                Check(Physics.Raycast(v+.19f*Vector3.up,Vector3.down,out RaycastHit h,.28f,~0,QueryTriggerInteraction.Ignore)
                      && h.collider==floor && Mathf.Abs(h.point.y-v.y)<.004f,p.key+" floor discontinuity");
                Check(!Physics.CheckCapsule(v+.38f*Vector3.up,v+1.68f*Vector3.up,.36f,~0,QueryTriggerInteraction.Ignore),
                      p.key+" blocked approach");
            }
            foreach (float height in new[]{.95f,1.55f,1.95f})
            {
                var eye=foot+Vector3.up*height;
                var aim=trigger.bounds.center-eye;
                Check(aim.magnitude<Range && Physics.Raycast(eye,aim.normalized,out RaycastHit hit,Range,~0,QueryTriggerInteraction.Collide)
                      && hit.collider==trigger,p.key+" interaction hidden at eye height "+height);
            }
        }
        Debug.Log("SEATS06 geometry and trigger checks passed: "+list.Length);
    }
}
#endif
