// Editor-only, additive transform replicas. No Animator.Update, BakeMesh or scene save.
// -batchmode -quit -executeMethod HidaGaitCheck.Run [-hidaGaitHz 16]
#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class HidaGaitCheck
{
    const float Band=.035f, Window=.015f;
    static readonly CultureInfo CI=CultureInfo.InvariantCulture;
    static readonly Vector3 Up=Vector3.up;
    static readonly string[] Walkers={"Market_01","Market_02","Market_03","Market_04","Market_05",
                                    "Pass_01","Pass_02","Pass_03","Pass_04"};
    static void Check(bool ok,string text){if(!ok)throw new InvalidOperationException("Gait06 "+text);}
    static string Q(string v)=>"\""+v.Replace("\"","\"\"").Replace("\r"," ").Replace("\n"," ")+"\"";
    static string F(float v)=>float.IsNaN(v)||float.IsInfinity(v)?"":v.ToString("F6",CI);
    static string V(Vector3 v)=>F(v.x)+","+F(v.y)+","+F(v.z);
    static float XZ(Vector3 v)=>Mathf.Sqrt(v.x*v.x+v.z*v.z);
    static Transform At(Transform t,string p){var v=t.Find(p);Check(v,"missing "+t.name+"/"+p);return v;}
    static StreamWriter New(string folder,string file,string first){
        var w=new StreamWriter(new FileStream(Path.Combine(folder,file),FileMode.CreateNew,FileAccess.Write,
            FileShare.Read),new UTF8Encoding(false),65536);
        w.WriteLine(first);return w;
    }
    sealed class Tables:IDisposable {
        public StreamWriter poses,feet,rims,layers,summary,audit;
        public int actors,totalPoses,totalFeet,missing,flagged;
        public Tables(string dir){
            const string prefix="actor,sample,elapsed_s,route_clip_s,stride_clip_s,dt_s,phase,";
            try{
                poses=New(dir,"poses.csv",prefix+"root_x,root_y,root_z,root_xz_mps,yaw_dps,limbs,"+
                    "complete_limbs,feet_in_35mm,feet_below_35mm,feet_raised_35mm,support_gap_m,"+
                    "lowest_limb,road,road_y,support_status");
                feet=New(dir,"feet.csv",prefix+"limb,rim_vertices,road_hits,obstructed_rays,"+
                    "centre_x,centre_y,centre_z,centre_xz_mps,centre_vy_mps,lowest_vertex_id,"+
                    "vertex_x,vertex_y,vertex_z,road,road_y,min_gap_m,max_gap_m,status,"+
                    "same_vertex_xz_mps,same_vertex_vy_mps,stable_15mm_window,highest_obstruction,obstruction_height_m");
                rims=New(dir,"rims.csv","actor,limb,mesh,bone,vertex_id,bind_x,bind_y,bind_z");
                layers=New(dir,"clips.csv","rig,layer,clip,asset,frame_rate,length_s,cycle_offset,rate,"+
                    "loop_s,sample_count,dt_s,bindings,max_translation_residual_m,stored_t0_rim_residual_m");
                summary=New(dir,"summary.csv","actor,limb_or_support,phase,samples,complete,incomplete,"+
                    "below_35mm,in_35mm,above_35mm,obstructed_samples,min_gap_m,p05_gap_m,p50_gap_m,p95_gap_m,"+
                    "max_gap_m,min_elapsed_s,max_elapsed_s,p50_xz_mps,p95_xz_mps,max_xz_mps,"+
                    "stable_15mm_count,stable_p50_xz_mps,stable_p95_xz_mps,stable_max_xz_mps");
                audit=New(dir,"audit.txt","Gait06 / isolated Transform replicas / Unity "+Application.unityVersion);
                audit.WriteLine("One full base loop per rig. Phase offsets and positive default state speeds included.");
                audit.WriteLine("Signed vertical sole minus road in metres. Positive is above. Source scene colliders only.");
                audit.WriteLine("Support = minimum across all rims. Raised individual feet include normal swing.");
                audit.WriteLine("35 mm band is a review threshold. A 15 mm three-sample window is a sliding proxy, not IK.");
                audit.WriteLine("Stable speeds use the same rim vertex for both adjacent displacements; obstructed rims excluded.");
                audit.WriteLine("Turn if abs(yaw_dps)>=30, else travel if root_xz_mps>=0.1, else pause.");
                audit.WriteLine("Position-derived velocities. No live Animator graph, culling, physics stepping, HMD or VRChat.");
            }catch{Dispose();throw;}
        }
        public void Dispose(){
            foreach(var w in new[]{poses,feet,rims,layers,summary,audit})if(w!=null)w.Dispose();
        }
    }

    // Sample Transform tracks only on a script-free copy in an empty additive scene.
    static Transform Copy(Transform source,Transform parent,bool children){
        var t=new GameObject(source.name).transform;
        if(parent)t.SetParent(parent,false);
        t.localPosition=source.localPosition;t.localRotation=source.localRotation;t.localScale=source.localScale;
        if(children)foreach(Transform c in source)Copy(c,t,true);
        return t;
    }
    static Transform Ancestors(Transform source,Transform into){
        if(!source)return into;
        return Copy(source,Ancestors(source.parent,into),false);
    }
    sealed class Probe {
        readonly Transform tr;
        readonly AnimationCurve[] xyz=new AnimationCurve[3];
        public Probe(Transform clone,string path,AnimationClip clip){
            tr=At(clone,path);
            for(int i=0;i<3;i++){
                xyz[i]=AnimationUtility.GetEditorCurve(clip,EditorCurveBinding.FloatCurve(
                    path,typeof(Transform),"m_LocalPosition."+"xyz"[i]));
                Check(xyz[i]!=null,"missing translation "+path);
            }
        }
        public float Error(float t){
            var expected=new Vector3(xyz[0].Evaluate(t),xyz[1].Evaluate(t),xyz[2].Evaluate(t));
            return Vector3.Distance(tr.localPosition,expected);
        }
    }
    sealed class Track {
        public AnimationClip clip;
        public int bindings;
        public float offset,rate,residual,last;
        readonly Probe[] probes;
        public float Duration=>clip.length/rate;
        public Track(AnimatorControllerLayer layer,int index,float speed,Transform clone,
                     HashSet<string> used,string[] checkPaths){
            var state=layer.stateMachine.defaultState;
            Check(state&&!state.speedParameterActive&&!state.cycleOffsetParameterActive&&!state.timeParameterActive&&
                state.transitions.Length==0&&!layer.avatarMask&&
                (index==0||(layer.syncedLayerIndex<0&&layer.defaultWeight>.999f&&layer.blendingMode==AnimatorLayerBlendingMode.Override)),
                "unsupported animated state or blend");
            clip=state.motion as AnimationClip;
            rate=speed*state.speed;offset=state.cycleOffset;
            Check(clip&&clip.length>0&&clip.isLooping&&rate>0,"expected a forward loop");
            foreach(var b in AnimationUtility.GetCurveBindings(clip)){
                Check(b.type==typeof(Transform)&&clone.Find(b.path)&&used.Add(b.path+"|"+b.propertyName),
                    "overlapping, missing or non-transform curve "+b.path+" "+b.propertyName);
                bindings++;
            }
            probes=Array.ConvertAll(checkPaths,p=>new Probe(clone,p,clip));
        }
        public void Apply(GameObject replica,float elapsed){
            last=Mathf.Repeat(elapsed*rate+offset*clip.length,clip.length);
            clip.SampleAnimation(replica,last);
        }
        public void Verify(){
            foreach(var p in probes)residual=Mathf.Max(residual,p.Error(last));
            Check(residual<.005f,"sample differs from stored translation curve by "+F(residual)+" m");
        }
    }

    // HidaWalkers and HidaHorse use one weight per vertex. Keep the authored
    // vertex index and use the original bindpose; renderer scale is never applied twice.
    sealed class Skin {
        public Transform[] bones;
        public Matrix4x4[] bind;
        public BoneWeight[] weights;
        public Vector3[] vertices;
        public string name;
        public Skin(Transform owner){
            var sm=owner.GetComponent<SkinnedMeshRenderer>();
            Check(sm&&sm.enabled&&sm.sharedMesh,"missing LOD0 skin "+owner.name);
            var mesh=sm.sharedMesh;
            bones=sm.bones;bind=mesh.bindposes;vertices=mesh.vertices;weights=mesh.boneWeights;
            name=AssetDatabase.GetAssetPath(mesh);
            Check(bones.Length==bind.Length&&vertices.Length==weights.Length,"incomplete skin");
        }
    }
    sealed class Sole {
        public string name;
        public Transform joint;
        public Vector3[] vertices;
        public int[] ids;
        public Matrix4x4 bind,stored;
        public Vector3 start;
        public float motion;
        public Stats stats=new Stats();
        public Sole(string actor,string key,string path,float y,Skin skin,Transform src,Transform dst,Tables log){
            name=key;joint=At(dst,path);
            var real=At(src,path);
            int k=Array.IndexOf(skin.bones,real);
            Check(k>=0,"unbound "+path);
            bind=skin.bind[k];stored=real.localToWorldMatrix*bind;
            var points=new List<Vector3>();var indices=new List<int>();
            for(int i=0;i<skin.vertices.Length;i++){
                var weight=skin.weights[i];
                if(weight.boneIndex0!=k)continue;
                Check(weight.weight0>.99999f,"multiple weights "+path);
                Vector3 v=skin.vertices[i],p=bind.MultiplyPoint3x4(v);
                if(Mathf.Abs(p.y-y)>.0015f)continue;
                bool duplicate=false;
                foreach(var old in points)if((v-old).sqrMagnitude<1e-10f){duplicate=true;break;}
                if(duplicate)continue;
                points.Add(v);indices.Add(i);
                log.rims.WriteLine(actor+","+name+","+Q(skin.name)+","+Q(path)+","+i+","+V(p));
            }
            Check(points.Count>=4,"no sole ring "+path);
            vertices=points.ToArray();ids=indices.ToArray();
        }
    }

    sealed class Roads {
        readonly Dictionary<Collider,string> names=new Dictionary<Collider,string>();
        readonly RaycastHit[] hits=new RaycastHit[32];
        public int count;
        public Roads(Scene saved){
            foreach(var c in Object.FindObjectsOfType<MeshCollider>()){
                var name=c.name;
                if(c.enabled&&!c.isTrigger&&c.gameObject.scene==saved&&name.EndsWith("_L0",StringComparison.Ordinal)&&
                    (name.StartsWith("Kaido",StringComparison.Ordinal)||name.StartsWith("PostRoad",StringComparison.Ordinal)||
                     name=="Crossing_L0"))names.Add(c,name);
            }
            Check(names.Count>0,"no road MeshColliders");
        }
        public float Cast(Vector3 p,out string tile,out string obstruction,out float above){
            count++;tile="";obstruction="";above=0;
            int n=Physics.RaycastNonAlloc(p+.45f*Up,Vector3.down,hits,1.4f,~0,QueryTriggerInteraction.Ignore);
            Check(n<hits.Length,"ray buffer filled");
            float ground=float.NegativeInfinity,top=float.NegativeInfinity;
            Collider other=null;
            for(int i=0;i<n;i++){
                var h=hits[i];var c=h.collider;
                if(h.normal.y<.45f)continue;
                if(names.TryGetValue(c,out var name)){
                    if(h.point.y>ground){ground=h.point.y;tile=name;}
                }else if(h.point.y>top){other=c;top=h.point.y;}
            }
            if(tile=="")return float.NaN;
            if(other&&top-ground>.002f){obstruction=other.name;above=top-ground;}
            return p.y-ground;
        }
    }
    sealed class Rim {
        public Vector3[] p;
        public float[] gaps;
        public Vector3 centre;
        public string tile,obstruction;
        public int hits,low,blocked;
        public float gap,max,above;
        public bool Complete=>hits==p.Length;
        public Rim(Sole s){p=new Vector3[s.vertices.Length];gaps=new float[p.Length];}
        public void Read(Sole s,Roads roads){
            var mat=s.joint.localToWorldMatrix*s.bind;
            centre=Vector3.zero;tile=obstruction="";hits=blocked=0;low=-1;
            gap=float.PositiveInfinity;max=float.NegativeInfinity;above=0;
            for(int j=0;j<p.Length;j++){
                p[j]=mat.MultiplyPoint3x4(s.vertices[j]);centre+=p[j];
                float v=gaps[j]=roads.Cast(p[j],out var road,out var other,out var extra);
                if(float.IsNaN(v))continue;
                hits++;if(extra>0)blocked++;
                if(extra>above){above=extra;obstruction=other;}
                if(v<gap){low=j;gap=v;tile=road;}
                max=Mathf.Max(max,v);
            }
            centre/=p.Length;
        }
    }
    sealed class Frame {
        public float elapsed,path,gait;
        public Vector3 pos,forward;
        public Rim[] rims;
        public Frame(Sole[] feet){rims=Array.ConvertAll(feet,s=>new Rim(s));}
    }
    sealed class Stats {
        readonly List<float> gaps=new List<float>(),velocity=new List<float>(),sliding=new List<float>();
        float lo=float.PositiveInfinity,hi=float.NegativeInfinity,atLo=float.NaN,atHi=float.NaN;
        int below,raised,count,blocked;
        public int Complete=>gaps.Count;
        public void Add(float time,float gap,float speed,float stable,bool obstructed){
            count++;velocity.Add(speed);
            if(obstructed)blocked++;
            if(float.IsNaN(gap))return;
            gaps.Add(gap);
            if(gap<lo){lo=gap;atLo=time;}
            if(gap>hi){hi=gap;atHi=time;}
            if(gap<-Band)below++;
            if(gap>Band)raised++;
            if(!float.IsNaN(stable))sliding.Add(stable);
        }
        static string P(List<float> data,float q){
            if(data.Count==0)return "";
            float k=(data.Count-1)*q;
            return F(Mathf.Lerp(data[(int)k],data[Mathf.CeilToInt(k)],k-(int)k));
        }
        static string Speed(List<float> x)=>P(x,.5f)+","+P(x,.95f)+","+P(x,1);
        public void Write(StreamWriter w,string id,string name,string group){
            if(count==0)return;
            gaps.Sort();velocity.Sort();sliding.Sort();
            w.WriteLine(id+","+name+","+group+","+count+","+gaps.Count+","+(count-gaps.Count)+","+
                below+","+(gaps.Count-below-raised)+","+raised+","+blocked+","+P(gaps,0)+","+P(gaps,.05f)+","+
                P(gaps,.5f)+","+P(gaps,.95f)+","+P(gaps,1)+","+F(atLo)+","+F(atHi)+","+Speed(velocity)+","+
                sliding.Count+","+Speed(sliding));
        }
    }
    static string Status(float gap,bool foot){
        if(float.IsNaN(gap))return "incomplete";
        return gap<-Band?"below":gap>Band?(foot?"raised":"above"):"in_band";
    }
    sealed class Actor {
        readonly string id;
        readonly Transform origin;
        readonly Sole[] feet;
        readonly Stats[] groups={new Stats(),new Stats(),new Stats(),new Stats()};
        static readonly string[] phases={"all","travel","turn","pause"};
        readonly Frame[] ring;
        public float baseError;
        public Actor(string name,Transform source,Transform clone,Skin skin,Tables log){
            id=name;
            bool horse=id=="Uma",groom=id=="Mago";
            origin=At(clone,horse||groom?id:"Road");
            feet=new Sole[horse?4:2];
            for(int j=0;j<feet.Length;j++){
                string side=(j%2)==0?"L":"R";
                string path=horse?"Uma/Hoof"+j:groom?"Mago/Waraji"+j:"Road/Pelvis/Thigh"+side+"/Knee/Ankle";
                string label=horse?(j<2?"hind_":"fore_")+side:side;
                feet[j]=new Sole(id,label,path,horse?-.085f:-.075f,skin,source,clone,log);
            }
            ring=new[]{new Frame(feet),new Frame(feet),new Frame(feet)};
        }
        public void Read(int i,float elapsed,Track[] layers,Roads roads,Tables log,float dt){
            var f=ring[(i+3)%3];
            f.pos=origin.position;f.forward=origin.forward;
            f.elapsed=elapsed;f.path=layers[0].last;f.gait=layers.Length==2?layers[1].last:float.NaN;
            for(int k=0;k<feet.Length;k++){
                var s=feet[k];var rim=f.rims[k];rim.Read(s,roads);
                Vector3 relative=origin.InverseTransformPoint(rim.centre);
                if(i==0){
                    s.start=relative;
                    for(int j=0;j<rim.p.Length;j++)
                        baseError=Mathf.Max(baseError,Vector3.Distance(rim.p[j],s.stored.MultiplyPoint3x4(s.vertices[j])));
                }else if(i>0)s.motion=Mathf.Max(s.motion,Vector3.Distance(relative,s.start));
            }
            if(i>0)Emit(i-1,ring[(i+1)%3],ring[(i+2)%3],f,dt,log);
        }
        void Emit(int index,Frame a,Frame b,Frame c,float dt,Tables log){
            float mul=.5f/dt,speed=XZ(c.pos-a.pos)*mul;
            float yaw=Vector3.SignedAngle(Vector3.ProjectOnPlane(a.forward,Up),
                Vector3.ProjectOnPlane(c.forward,Up),Up)*mul;
            int phase=Mathf.Abs(yaw)>=30?2:speed>=.10f?1:3;
            string line=id+","+index+","+F(b.elapsed)+","+F(b.path)+","+F(b.gait)+","+F(dt)+","+phases[phase]+",";
            int valid=0,contact=0,below=0,raised=0;
            float support=float.PositiveInfinity,ground=float.NaN,drift=float.NaN;
            bool blocked=false;
            string key="",road="";
            for(int k=0;k<feet.Length;k++){
                var s=feet[k];var prev=a.rims[k];var rim=b.rims[k];var next=c.rims[k];
                var velocity=(next.centre-prev.centre)*mul;
                float gap=rim.Complete?rim.gap:float.NaN;
                float stable=float.NaN;
                int j=rim.low;
                string info;
                if(j>=0){
                    Vector3 p=rim.p[j];
                    float horiz=(XZ(next.p[j]-p)+XZ(p-prev.p[j]))*mul,vy=(next.p[j].y-prev.p[j].y)*mul;
                    bool near=rim.Complete&&prev.Complete&&next.Complete&&
                        rim.blocked+prev.blocked+next.blocked==0&&Mathf.Abs(gap)<=Window&&
                        Mathf.Abs(prev.gaps[j])<=Window&&Mathf.Abs(next.gaps[j])<=Window;
                    if(near)stable=horiz;
                    info=s.ids[j]+","+V(p)+","+Q(rim.tile)+","+F(p.y-rim.gap)+","+F(rim.gap)+","+F(rim.max)+","+
                         Status(gap,true)+","+F(horiz)+","+F(vy)+","+(near?1:0);
                    if(rim.Complete){
                        valid++;
                        if(gap<-Band)below++;else if(gap>Band)raised++;else contact++;
                        if(gap<support){support=gap;key=s.name;ground=p.y-gap;road=rim.tile;drift=stable;}
                    }
                }else info=",,,,,,,,incomplete,,,0";
                blocked|=rim.blocked>0;
                s.stats.Add(b.elapsed,gap,XZ(velocity),stable,rim.blocked>0);
                log.feet.WriteLine(line+s.name+","+rim.p.Length+","+rim.hits+","+rim.blocked+","+V(rim.centre)+","+
                    F(XZ(velocity))+","+F(velocity.y)+","+info+","+Q(rim.obstruction)+","+F(rim.above));
                log.totalFeet++;
            }
            if(valid<feet.Length){
                support=ground=float.NaN;key=road="";log.missing++;
            }else if(Mathf.Abs(support)>Band)log.flagged++;
            groups[0].Add(b.elapsed,support,speed,drift,blocked);
            groups[phase].Add(b.elapsed,support,speed,drift,blocked);
            log.poses.WriteLine(line+V(b.pos)+","+F(speed)+","+F(yaw)+","+feet.Length+","+valid+","+contact+","+
                below+","+raised+","+F(support)+","+key+","+Q(road)+","+F(ground)+","+Status(support,false));
            log.totalPoses++;
        }
        public void Finish(Tables log){
            for(int j=0;j<groups.Length;j++)groups[j].Write(log.summary,id,"support",phases[j]);
            foreach(var s in feet){
                s.stats.Write(log.summary,id,s.name,"all");
                log.audit.WriteLine(id+" "+s.name+" relative_rim_displacement_max_m "+F(s.motion));
                Check(s.motion>.035f,"limb did not animate "+id+" "+s.name);
            }
            Check(groups[0].Complete>0,"no complete ground probes for "+id);
            log.actors++;
        }
    }

    static void Sweep(Transform source,bool caravan,Scene scratch,Roads roads,int hz,Tables log){
        Check(SceneManager.GetActiveScene()==scratch,"isolation lost");
        var temp=new GameObject("Gait06 isolated rig");
        try{
            Check(temp.scene==scratch,"wrong destination");
            var clone=Copy(source,Ancestors(source.parent,temp.transform),true);
            var animator=source.GetComponent<Animator>();
            var ctrl=animator?animator.runtimeAnimatorController as AnimatorController:null;
            Check(ctrl&&animator.enabled&&!animator.applyRootMotion,"unsupported rig "+source.name);
            var layers=ctrl.layers;
            Check(layers.Length==(caravan?2:1),"unexpected layer count "+source.name);
            var tracks=new Track[layers.Length];var used=new HashSet<string>();
            for(int i=0;i<tracks.Length;i++){
                string[] probes=!caravan?new[]{"Road","Road/Pelvis"}:
                    i==0?new[]{"Uma","Mago"}:new[]{"Uma/Hoof0","Mago/Waraji0"};
                tracks[i]=new Track(layers[i],i,animator.speed,clone,used,probes);
            }
            var skin=new Skin(At(source,caravan?"Uma/Near":"Road"));
            Actor[] roles=caravan?new[]{new Actor("Uma",source,clone,skin,log),new Actor("Mago",source,clone,skin,log)}:
                new[]{new Actor(source.name,source,clone,skin,log)};
            float duration=tracks[0].Duration;
            int samples=Mathf.CeilToInt(duration*hz);
            Check(samples>=3&&samples<=18000,"unexpected duration "+source.name);
            float dt=duration/samples;
            // Two boundary observations supply neighbours for the first and last
            // samples; neither boundary observation is counted as an extra pose.
            for(int i=-1;i<=samples;i++){
                float elapsed=i*dt;
                foreach(var t in tracks)t.Apply(clone.gameObject,elapsed);
                foreach(var t in tracks)t.Verify();
                foreach(var person in roles)person.Read(i,elapsed,tracks,roads,log,dt);
            }
            float baseError=0;
            foreach(var person in roles){person.Finish(log);baseError=Mathf.Max(baseError,person.baseError);}
            for(int i=0;i<tracks.Length;i++){
                var t=tracks[i];
                log.layers.WriteLine(Q(source.name)+","+i+","+Q(t.clip.name)+","+Q(AssetDatabase.GetAssetPath(t.clip))+","+
                    F(t.clip.frameRate)+","+F(t.clip.length)+","+F(t.offset)+","+F(t.rate)+","+F(t.Duration)+","+
                    samples+","+F(dt)+","+t.bindings+","+F(t.residual)+","+F(baseError));
            }
            string status="Gait06 "+source.name+" samples="+samples+" stored_t0_rim_residual_m="+F(baseError);
            log.audit.WriteLine(status);
            if(baseError>.025f)Debug.LogWarning(status);else Debug.Log(status);
        }finally{Object.DestroyImmediate(temp);}
    }

    public static void Run(){
        Check(Application.isBatchMode&&!EditorApplication.isPlayingOrWillChangePlaymode,"use a fresh batch Editor");
        int hz=16;
        string[] args=Environment.GetCommandLineArgs();int arg=Array.IndexOf(args,"-hidaGaitHz");
        if(arg>=0)Check(arg+1<args.Length&&int.TryParse(args[arg+1],out hz)&&hz>=8&&hz<=30,"-hidaGaitHz 8..30");
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var saved=EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
        Check(saved.IsValid()&&saved.isLoaded,"scene unavailable");
        bool wasDirty=saved.isDirty;
        var market=GameObject.Find("Hida Walkers");
        var train=GameObject.Find("Kaido - packhorse and groom");
        Check(market&&train&&market.scene==saved&&train.scene==saved,"missing actors");
        Physics.SyncTransforms();
        var roads=new Roads(saved);
        var dir=Path.Combine(Mizunose.Root,"Reports","GaitCheck06",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff",CI));
        Check(!Directory.Exists(dir),"existing run");
        Directory.CreateDirectory(dir);
        Debug.Log("Gait06 report "+dir);
        int failed=0;
        using(var tables=new Tables(dir)){
            var scratch=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try{
                Check(scratch.IsValid()&&scratch.isLoaded&&scratch!=saved,"scratch did not load");
                if(SceneManager.GetActiveScene()!=scratch)SceneManager.SetActiveScene(scratch);
                Check(SceneManager.GetActiveScene()==scratch,"could not select the isolated scene");
                for(int n=-1;n<Walkers.Length;n++){
                    try{
                        var who=n<0?train.transform:At(market.transform,Walkers[n]);
                        Sweep(who,n<0,scratch,roads,hz,tables);
                    }catch(Exception e){
                        failed++;
                        var reason="Gait06 failure "+(n<0?"caravan":Walkers[n])+" "+e;
                        tables.audit.WriteLine(reason);Debug.LogWarning(reason);
                    }
                }
            }finally{
                SceneManager.SetActiveScene(saved);
                if(scratch.IsValid()&&scratch!=saved)EditorSceneManager.CloseScene(scratch,true);
            }
            string line="Gait06 complete actors="+tables.actors+" poses="+tables.totalPoses+
                " feet="+tables.totalFeet+" rays="+roads.count+" incomplete="+tables.missing+
                " outside35mm="+tables.flagged+" failed="+failed+" sourceDirtyBefore="+wasDirty+
                " sourceDirtyAfter="+saved.isDirty+" wall_s="+F((float)watch.Elapsed.TotalSeconds);
            tables.audit.WriteLine(line);Debug.Log(line);
            Check(wasDirty==saved.isDirty,"unexpected source scene dirty state");
            Check(failed==0&&tables.actors==11,"incomplete export, see audit.txt");
        }
    }
}
#endif
