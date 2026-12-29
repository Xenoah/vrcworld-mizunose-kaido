// Editor-only. Default = verify a disposable copy. Explicit -hidaApplySole06 commits.
// Intended for the exact measured Edition 06 scene and nine original clips only.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class HidaSole06
{
    const string SceneFile="Assets/Hida/Mizunose.unity";
    const string SceneHash="9e0a9e445e6a3bff9e292eb71f0d9ee76b28c57b7915a57cdede97f07ff8720e";
    static readonly CultureInfo CI=CultureInfo.InvariantCulture;
    static readonly EditorCurveBinding Y=EditorCurveBinding.FloatCurve("Road",typeof(Transform),"m_LocalPosition.y");
    static void Require(bool ok,string reason){if(!ok)throw new InvalidOperationException("Sole06 "+reason);}
    static string Disk(string asset)=>Path.Combine(Directory.GetParent(Application.dataPath).FullName,asset);
    static string Hash(string path){
        using(var sha=SHA256.Create())
        using(var f=File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();
    }
    static void Original(string asset,string sha){
        Require(Hash(Disk(asset))==sha,"unexpected baseline or already applied: "+asset);
    }
    static void Backup(string folder,string asset,string hash){
        Original(asset,hash);
        string target=Path.Combine(folder,Path.GetFileName(asset));
        File.Copy(Disk(asset),target,false);
        Require(Hash(target)==hash,"backup mismatch "+asset);
    }

    // Constant road-space correction derived from the Edition 06 support survey.
    // Apply only after channel reduction so key times and tangents stay unchanged.
    static float SoleDrop06(string id)
    {
        switch(id)
        {
            case "Market_01": return 0.0080f;
            case "Market_02": return 0.0070f;
            case "Market_03": return 0.0065f;
            case "Market_04": return 0.0055f;
            case "Market_05": return 0.0070f;
            case "Pass_01": return 0.0050f;
            case "Pass_02": return 0.0080f;
            case "Pass_03": return 0.0000f;
            case "Pass_04": return 0.0160f;
            default: return 0f;
        }
    }
    static void ShiftSole06(AnimationClip clip,string id)
    {
        float drop=SoleDrop06(id);
        if(drop==0)return;
        var y=EditorCurveBinding.FloatCurve("Road",typeof(Transform),"m_LocalPosition.y");
        var curve=AnimationUtility.GetEditorCurve(clip,y);
        if(curve==null)throw new System.InvalidOperationException("Missing Road.y for "+id);
        var keys=curve.keys;
        for(int j=0;j<keys.Length;j++)keys[j].value-=drop;
        curve.keys=keys;
        AnimationUtility.SetEditorCurve(clip,y,curve);
    }

    static Job[] Plan()=>new Job[]{
        new Job("Market_01","74b13c04aa6bff83c9bdab1472bf38b78af1360254e1fd180a0fd21e7f0e1e49",new Vector3(-5.440392f,6.589277f,-84.47387f),7.323552f),
        new Job("Market_02","d6dd0ebcd29339ebb78a27985ceecf18e82993ed658bed412a7d55b7be8aef14",new Vector3(-7.126357f,7.978114f,-27.86797f),34.49187f),
        new Job("Market_03","dd474781f2a102d6cf1bffd50533414cd51a7d4ff5737fb5c66c1d56e7b85a50",new Vector3(-4.929808f,8.320331f,-17.60291f),67.70094f),
        new Job("Market_04","5575bdde261420c3d4197237318043458f0cccf350363d32d9350169277bc32d",new Vector3(5.842535f,9.679072f,21.47134f),11.71599f),
        new Job("Market_05","cc0fb80f52847bbfe2d6898ffeb8d63936c368b769e1b29a32b737819f913ce9",new Vector3(8.084799f,10.99705f,69.31789f),37.75067f),
        new Job("Pass_01","d652735121fc8962132c20a81cc433e8cf35572375b638205cc0639667c241e5",new Vector3(140.3245f,14.72437f,-4.920805f),9.84181f),
        new Job("Pass_02","34380d7302b1a2e334758aa70cc386ffd16255087e30237900cac00d96c88c9a",new Vector3(145.6973f,15.94844f,30.76176f),36.82224f),
        new Job("Pass_03","107ca4a616c7cb3d30099aa0e264fc316607b48107c9cde8abf1eb728434968b",new Vector3(141.4376f,16.12598f,36.91624f),55.74619f),
        new Job("Pass_04","720f5cbf20e5cad939f8816dd703b5a7091ce50c52f30a57b83617acac400d30",new Vector3(152.0126f,17.05379f,73.62753f),15.05803f),
    };

    sealed class Channel {
        public EditorCurveBinding binding;
        public AnimationCurve original;
        public bool selected;
        public Channel(AnimationClip source,EditorCurveBinding b){
            binding=b;
            selected=b.type==typeof(Transform)&&b.path==Y.path&&b.propertyName==Y.propertyName;
            original=AnimationUtility.GetEditorCurve(source,b);
            Require(original!=null,"missing baseline curve "+b.path);
        }
        public void Check(AnimationClip target,float drop){
            var c=AnimationUtility.GetEditorCurve(target,binding);
            Require(c!=null&&c.length==original.length&&c.preWrapMode==original.preWrapMode&&
                    c.postWrapMode==original.postWrapMode,"curve shape changed "+binding.path);
            var oldKeys=original.keys;var now=c.keys;
            for(int i=0;i<now.Length;i++){
                var wanted=oldKeys[i];
                if(selected)wanted.value-=drop;
                if(!wanted.Equals(now[i]))
                    throw new InvalidOperationException("Sole06 unexpected key "+target.name+" "+binding.path+" "+
                        binding.propertyName+" #"+i+" want="+wanted.value+" actual="+now[i].value);
            }
        }
    }

    sealed class Job {
        public readonly string id,hash,path;
        public readonly float drop;
        readonly float start;
        readonly Vector3 position;
        public Transform road;
        public AnimationClip clip;
        public Vector3 local;
        Channel[] channels;
        Channel height;
        float length,hz;
        public Job(string name,string expected,Vector3 world,float seconds){
            id=name;hash=expected;position=world;start=seconds;
            path="Assets/Hida/People/"+name+".anim";drop=SoleDrop06(name);
        }
        public void Inspect(Transform group){
            Original(path,hash);
            var actor=group.Find(id);
            Require(actor&&actor.parent==group,id+" missing actor");
            road=actor.Find("Road");
            var anim=actor.GetComponent<Animator>();
            var ctrl=anim?anim.runtimeAnimatorController as AnimatorController:null;
            Require(road&&ctrl&&ctrl.layers.Length==1&&!anim.applyRootMotion,id+" rig");
            var state=ctrl.layers[0].stateMachine.defaultState;
            clip=state?state.motion as AnimationClip:null;
            Require(clip&&AssetDatabase.GetAssetPath(clip)==path&&clip.isLooping&&!EditorUtility.IsDirty(clip)&&
                    clip.name==id+" rounds"&&Mathf.Abs(state.cycleOffset*clip.length-start)<.0005f,id+" state mismatch");
            Require((actor.TransformVector(Vector3.up)-Vector3.up).sqrMagnitude<1e-10f&&
                    Vector3.Distance(road.position,position)<.0003f,id+" changed anchor or vertical axis");
            local=road.localPosition;length=clip.length;hz=clip.frameRate;
            var bindings=AnimationUtility.GetCurveBindings(clip);
            Require(bindings.Length==49&&AnimationUtility.GetObjectReferenceCurveBindings(clip).Length==0&&
                    AnimationUtility.GetAnimationEvents(clip).Length==0,id+" binding layout");
            channels=Array.ConvertAll(bindings,b=>new Channel(clip,b));
            var selected=Array.FindAll(channels,c=>c.selected);
            Require(selected.Length==1&&selected[0].original.length>1,id+" missing Road.y");
            height=selected[0];
            Require(Mathf.Abs(height.original.Evaluate(start)-local.y)<.0001f,id+" initial phase");
            var staged=Object.Instantiate(clip);
            try{
                ShiftSole06(staged,id);
                Verify(staged,drop);
            }finally{Object.DestroyImmediate(staged);}
        }
        public void Verify(AnimationClip candidate,float delta){
            Require(candidate&&candidate.length==length&&candidate.frameRate==hz&&candidate.isLooping&&
                    AnimationUtility.GetCurveBindings(candidate).Length==channels.Length&&
                    AnimationUtility.GetObjectReferenceCurveBindings(candidate).Length==0&&
                    AnimationUtility.GetAnimationEvents(candidate).Length==0,id+" clip metadata");
            foreach(var b in channels)b.Check(candidate,delta);
            var curve=AnimationUtility.GetEditorCurve(candidate,Y);
            for(int i=0;i<=256;i++){
                float t=i*(length/256);
                Require(Mathf.Abs(curve.Evaluate(t)-height.original.Evaluate(t)+delta)<.00001f,id+" nonconstant shift");
            }
            Require(Mathf.Abs(curve.Evaluate(start)-(local.y-delta))<.0001f,id+" pose differs from phase");
        }
        public void Apply(){
            if(drop==0)return;
            ShiftSole06(clip,id);
            road.localPosition=local-Vector3.up*drop;
            Verify(clip,drop);
            Require(road.localPosition.Equals(local-Vector3.up*drop),id+" pose write");
            EditorUtility.SetDirty(clip);
        }
        public void Revert(){
            if(drop==0)return;
            AnimationUtility.SetEditorCurve(clip,Y,height.original);
            road.localPosition=local;
            Verify(clip,0);
            EditorUtility.SetDirty(clip);
        }
        public string Line()=>FormattableString.Invariant($"{id},{drop*1000:F1},{local.y:F8},{local.y-drop:F8},{start:F6},{channels.Length},{height.original.length},{hash}");
    }

    // Record the original hierarchy. No original Transform is sampled or animated.
    sealed class LocalPose {
        readonly Transform t,parent;
        readonly Vector3 p,s;
        readonly Quaternion q;
        readonly float down;
        readonly bool active;
        public LocalPose(Transform source,Job[] jobs){
            t=source;parent=t.parent;p=t.localPosition;q=t.localRotation;s=t.localScale;
            active=t.gameObject.activeSelf;
            foreach(var j in jobs)if(t==j.road)down=j.drop;
        }
        public void Check(bool after){
            Require(t&&t.parent==parent&&t.gameObject.activeSelf==active&&t.localScale.Equals(s)&&
                    t.localRotation.Equals(q)&&t.localPosition.Equals(after?p-Vector3.up*down:p),
                    "unexpected scene transform "+(t?t.name:"deleted"));
        }
    }
    static void Save(Job[] plan,Scene scene){
        foreach(var j in plan)if(j.drop!=0)AssetDatabase.SaveAssetIfDirty(j.clip);
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene,SceneFile)&&!scene.isDirty,"scene save failed");
    }
    public static void Run(){
        Require(Application.isBatchMode&&!EditorApplication.isPlayingOrWillChangePlaymode&&
                Mizunose.scenePath==SceneFile,"dedicated batch Editor only");
        bool commit=Array.IndexOf(Environment.GetCommandLineArgs(),"-hidaApplySole06")>=0;
        Original(SceneFile,SceneHash);
        var scene=EditorSceneManager.OpenScene(SceneFile,OpenSceneMode.Single);
        var group=GameObject.Find("Hida Walkers");
        Require(scene.IsValid()&&!scene.isDirty&&group&&group.scene==scene&&group.transform.childCount==9,
                "expected clean measured scene");
        var jobs=Plan();
        foreach(var j in jobs)j.Inspect(group.transform);
        Require(Array.FindAll(jobs,j=>j.drop>0).Length==8&&SoleDrop06("Pass_03")==0,"control changed");
        var poses=new List<LocalPose>();
        foreach(var root in scene.GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true))poses.Add(new LocalPose(t,jobs));
        string dest=Path.Combine(Mizunose.Root,"Reports","Sole06",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff",CI));
        Require(!Directory.Exists(dest),"existing transaction");
        Directory.CreateDirectory(dest);
        using(var report=new StreamWriter(Path.Combine(dest,"plan.csv"),false,new UTF8Encoding(false))){
            report.WriteLine("actor,lower_mm,local_y_m,target_local_y_m,initial_phase_s,curves,y_keys,original_sha256");
            foreach(var j in jobs)report.WriteLine(j.Line());
        }
        Original(SceneFile,SceneHash);
        foreach(var j in jobs){Original(j.path,j.hash);j.Verify(j.clip,0);}
        Require(!scene.isDirty,"preflight modified scene");
        Debug.Log("Sole06 verified 9 source clips and 9 disposable copies. Plan "+dest);
        if(!commit){Debug.Log("Sole06 DRY RUN. No scene or clip saved.");return;}

        string originals=Path.Combine(dest,"Original");
        Directory.CreateDirectory(originals);
        Backup(originals,SceneFile,SceneHash);
        foreach(var j in jobs)if(j.drop!=0)Backup(originals,j.path,j.hash);
        Debug.Log("Sole06 verified original backups "+originals);
        bool saving=false;
        var touched=new List<Job>();
        try{
            foreach(var j in jobs)if(j.drop!=0){touched.Add(j);j.Apply();}
            foreach(var p in poses)p.Check(true);
            foreach(var j in jobs)j.Verify(j.clip,j.drop);
            saving=true;
            Save(jobs,scene);
            foreach(var p in poses)p.Check(true);
            foreach(var j in jobs){
                j.Verify(j.clip,j.drop);
                Require(!EditorUtility.IsDirty(j.clip)&&(Hash(Disk(j.path))==j.hash)==(j.drop==0),
                        "unexpected persisted clip "+j.id);
            }
            Require(Hash(Disk(SceneFile))!=SceneHash,"scene did not change");
        }catch(Exception error){
            try{
                foreach(var j in touched)j.Revert();
                if(saving)Save(jobs,scene);
                foreach(var p in poses)p.Check(false);
            }catch(Exception restore){
                throw new AggregateException("Sole06: use verified backups after closing Unity "+originals,error,restore);
            }
            throw new InvalidOperationException("Sole06 reverted staged properties. Exact original bytes: "+originals,error);
        }
        Debug.Log("Sole06 APPLIED 8 Road.y curves and 8 local poses, 1 unchanged walker. Re-run HidaGaitCheck.Run.");
    }
}
#endif
