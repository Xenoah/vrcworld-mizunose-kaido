// Hida / portrait gallery, edition 06C. Unity 2022.3 Editor only.
// -batchmode -quit -force-d3d11 -executeMethod HidaPortrait06C.Run
// Only the final camera's photographs and the measurements leave memory.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class HidaPortrait06C
{
    static readonly Vector3 Up=Vector3.up;
    static readonly CultureInfo CI=CultureInfo.InvariantCulture;
    static void Require(bool ok,string issue) {
        if (!ok) throw new InvalidOperationException("People06: "+issue);
    }
    static string F(float v) { return v.ToString("F6",CI); }
    static string V(Vector3 p) { return F(p.x)+","+F(p.y)+","+F(p.z); }
    static string Q(string text) { return "\""+text.Replace("\"","\"\"").Replace('\r',' ').Replace('\n',' ')+"\""; }
    static Transform Need(Transform t,string path) {
        var item=t.Find(path);
        Require(item!=null,"missing "+t.name+"/"+path);
        return item;
    }

    // Signed distance from the real posed outsole to the physical road. Sampling
    // the perimeter matters on grades, where contact occurs at the heel or toe.
    sealed class Sole {
        public int count,hits;
        public float gap=float.PositiveInfinity;
        public Vector3 point;
        public string surface="";
        public void Test(Vector3 p) {
            count++;
            RaycastHit hit;
            if(!Physics.Raycast(p+Up*.28f,Vector3.down,out hit,1.25f,~0,QueryTriggerInteraction.Ignore))return;
            hits++;
            float d=p.y-hit.point.y;
            if(d>=gap)return;
            gap=d; point=p; surface=hit.collider.name;
        }
        public string Columns() {
            return count+","+hits+","+(hits==0?",,,,,":V(point)+","+F(point.y-gap)+","+F(gap)+","+Q(surface));
        }
    }
    sealed class Walker {
        public string name,clipName,status;
        public float cycle,seconds,hz,length,routeError;
        public int vertices;
        public float uniformScale,scaledError,rigidError,lidMismatch;
        public Transform road,head,lids;
        public Vector3[] world,portrait;
        public int[] indices;
        public Mesh baked;
        public Sole left=new Sole(),right=new Sole();

        public Walker(Transform actor,Mesh posed) {
            name=actor.name;
            road=Need(actor,"Road");
            head=Need(road,"Pelvis/Spine/Head");
            lids=Need(head,"Lids");
            var ankleL=Need(road,"Pelvis/ThighL/Knee/Ankle");
            var ankleR=Need(road,"Pelvis/ThighR/Knee/Ankle");
            var skin=road.GetComponent<SkinnedMeshRenderer>();
            Require(skin&&skin.enabled&&skin.sharedMesh&&skin.sharedMesh.subMeshCount==1,name+" skin");
            // HidaWalkers.Populate samples defaultState.cycleOffset once at generation.
            // No Animator.Update, resampling, motion override or edited transforms.
            try{
                var anim=actor.GetComponent<Animator>();
                var controller=anim ? anim.runtimeAnimatorController as AnimatorController : null;
                Require(controller&&controller.layers.Length>0,name+" controller");
                var state=controller.layers[0].stateMachine.defaultState;
                var clip=state ? state.motion as AnimationClip : null;
                Require(clip&&clip.frameRate>0&&clip.length>0,name+" walk clip");
                clipName=clip.name; cycle=state.cycleOffset; length=clip.length;
                seconds=cycle*length; hz=clip.frameRate;
                Vector3 stored=Vector3.zero;
                for(int axis=0;axis<3;axis++){
                    var key=EditorCurveBinding.FloatCurve("Road",typeof(Transform),"m_LocalPosition."+"xyz"[axis]);
                    var curve=AnimationUtility.GetEditorCurve(clip,key);
                    Require(curve!=null,name+" missing preview translation curve");
                    stored[axis]=curve.Evaluate(seconds);
                }
                routeError=Vector3.Distance(stored,road.localPosition);
                if(routeError>=.025f)Debug.LogWarning("People06_PHASE "+name+" road residual m "+F(routeError));
            }catch(Exception phaseError){
                clipName="";cycle=seconds=hz=length=routeError=-1;
                Debug.LogWarning("People06_PHASE "+name+" unavailable "+phaseError.GetType().Name);
            }

            baked=posed;
            // Compare both scale interpretations of Unity's baked diagnostic
            // snapshot to the exact single-weight skin equation. The renderer
            // displayed in the photograph is never touched.
            skin.BakeMesh(baked,false);
            Vector3[] snapshot=baked.vertices,source=skin.sharedMesh.vertices;
            world=new Vector3[source.Length];indices=baked.triangles;vertices=world.Length;
            var bones=skin.bones;
            var weights=skin.sharedMesh.boneWeights;
            var bind=skin.sharedMesh.bindposes;
            Require(snapshot.Length==world.Length&&weights.Length==world.Length&&indices.Length>0,name+" weights");
            var top=new List<Vector3>();
            var local=road.localToWorldMatrix;
            var inverse=road.worldToLocalMatrix;
            var rigid=Matrix4x4.TRS(road.position,road.rotation,Vector3.one);
            var map=new Matrix4x4[bones.Length];
            for(int i=0;i<map.Length;i++)map[i]=bones[i].localToWorldMatrix*bind[i];
            float sumScaled=0,sumRigid=0;
            uniformScale=road.lossyScale.x;
            for(int i=0;i<world.Length;i++){
                int j=weights[i].boneIndex0;
                Require(weights[i].weight0>.99999f,name+" expected single weight");
                var bone=bones[j];
                Vector3 p=world[i]=map[j].MultiplyPoint3x4(source[i]);
                var a=local.MultiplyPoint3x4(snapshot[i]);
                var b=rigid.MultiplyPoint3x4(snapshot[i]);
                sumScaled+=(p-a).sqrMagnitude;
                sumRigid+=(p-b).sqrMagnitude;
                if(bone==lids)lidMismatch=Mathf.Max(lidMismatch,Mathf.Abs(a.y-p.y));
                snapshot[i]=inverse.MultiplyPoint3x4(p);
                if(bone==head||bone==lids)top.Add(p);
                if(bone==ankleL||bone==ankleR){
                    // Select actual outsole vertices in unscaled ankle bind space.
                    float heel=bind[j].MultiplyPoint3x4(source[i]).y;
                    if(Mathf.Abs(heel+.075f)<.0015f)(bone==ankleL?left:right).Test(p);
                }
            }
            scaledError=Mathf.Sqrt(sumScaled/world.Length);
            rigidError=Mathf.Sqrt(sumRigid/world.Length);
            baked.vertices=snapshot;
            baked.RecalculateBounds();
            Debug.Log("People06C_SCALE "+name+" road="+F(uniformScale)+" rmsScaled_m="+F(scaledError)+
                " rmsRigid_m="+F(rigidError)+" lidMaxDelta_m="+F(lidMismatch));
            portrait=top.ToArray();
            Require(top.Count>100,name+" missing head geometry");
            float d=Mathf.Min(left.gap,right.gap);
            status=(left.count<3||right.count<3||left.hits<left.count||right.hits<right.count)?"incomplete":
                d<-.035f?"below":d>.035f?"above":"contact";
        }
        public Vector3 Eye(int s) { return lids.TransformPoint(new Vector3(s*.032f,0,0)); }

        // Test the baked triangle soup, including the actor's own cap or kasa.
        // Ignore the last 35 mm for glasses, eyelids and the nose.
        public bool CoversEye(Vector3 origin,int s) {
            Vector3 ray=Eye(s)-origin;
            float last=1-.035f/ray.magnitude;
            for(int k=0;k<indices.Length;k+=3){
                Vector3 a=world[indices[k]],b=world[indices[k+1]]-a,c=world[indices[k+2]]-a;
                var p=Vector3.Cross(ray,c);
                float det=Vector3.Dot(b,p);
                if(Mathf.Abs(det)<1e-10f)continue;
                Vector3 d=origin-a;
                float u=Vector3.Dot(d,p)/det;
                if(u<0||u>1)continue;
                var q=Vector3.Cross(d,b);
                float v=Vector3.Dot(ray,q)/det;
                if(v<0||u+v>1)continue;
                float t=Vector3.Dot(c,q)/det;
                if(t>0&&t<last)return true;
            }
            return false;
        }
        public string Log() {
            float frame=seconds>=0?seconds*hz:-1;
            return name+","+vertices+","+Q(clipName)+","+F(cycle)+","+F(length)+","+F(seconds)+","+F(hz)+","+
                F(frame)+","+Mathf.RoundToInt(frame)+","+F(routeError)+","+V(road.position)+","+
                V(road.forward)+","+V(lids.position)+","+F(lids.localScale.y)+","+
                left.Columns()+","+right.Columns()+","+status;
        }
    }

    sealed class View {
        public int width,height,tries;
        public float fov,yaw,seen,eyes;
        public Vector3 eye,target;
        public string kind;
        public int rows,clear,lens,blockedEyes,ownEyes;
        public int reference,live,overlap;
        public readonly int[] refEye=new int[2],seenEye=new int[2];
        public string blocker="",probe="not_tested";
        public float geometric,score;
        public int feasible,measured;
        public string Reason(){
            var reasons=new List<string>();
            if(lens>0&&(seen<.98f||eyes<.98f))reasons.Add("lens");
            if(blockedEyes!=0)reasons.Add("eye_ray");
            if(ownEyes!=0)reasons.Add("headwear");
            if(rows>0&&clear<rows*.8f&&seen<.98f)reasons.Add("rays");
            if(eyes>=0&&eyes<.91f)reasons.Add("eye_pixels");
            if(seen>=0&&seen<(kind=="Face" ? .94f:.90f))reasons.Add("outline");
            return string.Join("+",reasons.ToArray());
        }
        public string State(){
            if(Reason().Length>0)return "REVIEW";
            return probe=="ok"?"clear":"geometry_only";
        }
        public string Evidence(){
            return State()+","+Reason()+","+probe+","+clear+","+rows+","+blockedEyes+","+ownEyes+","+
                lens+","+Q(blocker)+","+reference+","+live+","+overlap+","+seenEye[0]+","+refEye[0]+","+
                seenEye[1]+","+refEye[1]+","+F(geometric)+","+F(score)+","+feasible+","+measured;
        }
        public void Apply(Camera c){
            c.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Up));
            c.aspect=width/(float)height;
            c.fieldOfView=fov;
        }
        public string Log(){
            return kind+","+width+","+height+","+V(eye)+","+V(target)+","+F(fov)+","+F(yaw)+","+
                tries+","+F(seen)+","+F(eyes)+",day";
        }
    }

    // Project every posed vertex. Keep hat, hair and shoe tips within the frame.
    // The face is slightly high in the frame to retain the collar and shoulders.
    static View Fit(Walker w,bool face,int attempt,int side){
        float[] turn={15,-18,0,26,-28,8,-9,34,-34,0,19,-19};
        float yaw=turn[attempt]*side;
        var v=new View {width=face?1600:1080,height=face?900:1440,
                         kind=face?"Face":"Full",yaw=yaw,tries=attempt+1};
        Vector3[] points=face?w.portrait:w.world;
        var bounds=new Bounds(points[0],Vector3.zero);
        foreach(var p in points)bounds.Encapsulate(p);
        Quaternion swivel=Quaternion.AngleAxis(yaw,Up);
        float scale=w.road.lossyScale.x;
        if(face){
            float range=attempt<5?1.05f:attempt<9 ? .91f:1.24f;
            float level=attempt<3 ? .004f:attempt<7?-.061f:-.104f;
            v.eye=w.lids.position+scale*(range*(swivel*w.head.forward)+level*Up);
        }else{
            Vector3 dir=Vector3.Lerp(w.road.forward,w.head.forward,.35f);
            dir.y=0;
            float range=attempt<4?2.78f:attempt<9?2.29f:1.96f;
            float level=attempt<3?1.37f:attempt<7?1.17f:1.035f;
            v.eye=w.road.position+scale*(range*(swivel*dir.normalized)+level*Up);
        }
        v.target=bounds.center;
        float aspect=(float)v.width/v.height;
        for(int pass=0;pass<4;pass++){
            var f=(v.target-v.eye).normalized;
            var right=Vector3.Cross(Up,f).normalized;
            var up=Vector3.Cross(f,right);
            float xmin=float.MaxValue,xmax=float.MinValue,ymin=xmin,ymax=xmax;
            foreach(Vector3 p in points){
                var rel=p-v.eye;
                float z=Vector3.Dot(f,rel);
                if(z<=.07f)return null;
                float x=Vector3.Dot(rel,right)/z,y=Vector3.Dot(rel,up)/z;
                xmin=Mathf.Min(xmin,x);xmax=Mathf.Max(xmax,x);
                ymin=Mathf.Min(ymin,y);ymax=Mathf.Max(ymax,y);
            }
            float half=.5f*Mathf.Max((xmax-xmin)/(aspect*.88f),(ymax-ymin)/(face ? .728f:.864f));
            if(pass==3){
                v.fov=2*Mathf.Atan(half)*Mathf.Rad2Deg;
                if(v.fov<8||v.fov>70||Mathf.Max(xmax,-xmin)>half*aspect*.967f||
                   Mathf.Max(ymax,-ymin)>half*.967f)return null;
            }else{
                float dz=Vector3.Distance(v.target,v.eye);
                v.target+=dz*(right*((xmin+xmax)*.5f)+up*((ymin+ymax)*.5f-(face ? .125f:.008f)*half));
            }
        }
        return v;
    }
    // Geometry and rendered evidence are independent. A miss or a blocked ray
    // lowers a candidate's score. It never suppresses that character's output.
    static bool RayTo(View v,Vector3 point) {
        RaycastHit hit;
        v.rows++;
        if(Physics.Linecast(v.eye,point,out hit,~0,QueryTriggerInteraction.Ignore)){
            if(v.blocker=="")v.blocker=hit.collider.name;
            return false;
        }
        v.clear++;
        return true;
    }
    static void Geometry(Walker w,View v){
        v.seen=v.eyes=-1;
        var contacts=Physics.OverlapSphere(v.eye,.045f,~0,QueryTriggerInteraction.Ignore);
        v.lens=contacts.Length;
        if(v.lens>0)v.blocker=contacts[0].name;
        for(int j=0;j<2;j++){
            int s=2*j-1;
            if(!RayTo(v,w.Eye(s)))v.blockedEyes|=1<<j;
            if(w.CoversEye(v.eye,s))v.ownEyes|=1<<j;
            RayTo(v,w.head.TransformPoint(new Vector3(s*.058f,.063f,.063f)));
            if(v.kind=="Full"){
                RayTo(v,w.road.TransformPoint(new Vector3(s*.16f,1.27f,0)));
                var foot=j==0?w.left:w.right;
                if(foot.hits>0)RayTo(v,foot.point+Up*.087f);
            }
        }
        RayTo(v,w.head.TransformPoint(new Vector3(0,.031f,.095f)));
        if(v.kind=="Full"){
            RayTo(v,w.road.TransformPoint(Up*1.06f));
            RayTo(v,w.road.TransformPoint(Up*.66f));
        }
        float eyeCost=v.blockedEyes==0?0:v.blockedEyes==3 ? .31f:.175f;
        float capCost=v.ownEyes==0?0:v.ownEyes==3 ? .31f:.145f;
        float rays=v.clear/(float)v.rows;
        v.geometric=Mathf.Clamp01(.55f+.45f*rays-eyeCost-capCost-(v.lens>0 ? .26f:0));
        v.score=v.geometric-.001f*v.tries;
    }
    static View Fallback(Walker w,bool face) {
        var v=new View{width=face?1600:1080,height=face?900:1440,
                       kind=face?"Face":"Full",tries=0,yaw=0,fov=face?26:47};
        v.target=face?w.lids.position:w.road.position+Up*.92f;
        v.eye=face?v.target+w.head.forward*1.08f:w.road.position+w.road.forward*2.82f+Up*1.34f;
        return v;
    }

    // A depth-tested tag is drawn ONLY through an ephemeral low resolution
    // camera command buffer. It catches non-collider occluders such as awnings,
    // carts and other residents. No renderer, layer or shared material is edited.
    static bool Tag(Color32 p) { return p.r<38&&p.g>230&&p.b>63&&p.b<214; }
    static void Read(Camera c,RenderTexture rt,Texture2D data,bool warmup) {
        var old=RenderTexture.active;
        try {
            if(warmup)c.Render();
            c.Render();
            RenderTexture.active=rt;
            data.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            data.Apply(false,false);
        }finally{RenderTexture.active=old;}
    }
    static void Around(View v,int side,Color32[] refMask,Color32[] live,int width,int height,Vector3 uv,int radius) {
        int x=(int)(uv.x*width),y=(int)(uv.y*height);
        for(int j=Mathf.Max(y-radius,0);j<=Mathf.Min(height-1,y+radius);j++)
        for(int i=Mathf.Max(x-radius,0);i<=Mathf.Min(width-1,x+radius);i++){
            int k=j*width+i;
            if(!Tag(refMask[k]))continue;
            v.refEye[side]++;
            if(Tag(live[k]))v.seenEye[side]++;
        }
    }
    static void Measure(Camera c,Material tag,Walker w,View v){
        bool face=v.kind=="Face";
        int width=face?320:216,height=face?180:288;
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,1);
        var data=new Texture2D(width,height,TextureFormat.RGB24,false);
        var cmd=new CommandBuffer {name="Hida visibility test"};
        const CameraEvent phase=CameraEvent.BeforeForwardAlpha;
        try{
            c.renderingPath=RenderingPath.Forward;
            c.allowHDR=false;c.allowMSAA=false;
            c.targetTexture=rt;v.Apply(c);
            // Move the diagnostic copy 8 mm toward the lens, preserving projection.
            // This prevents the original surface from fighting the tag's depth.
            float k=1f-.008f/Vector3.Distance(v.target,v.eye);
            var matrix=Matrix4x4.TRS(v.eye*(1-k),Quaternion.identity,Vector3.one*k)*w.road.localToWorldMatrix;
            cmd.DrawMesh(w.baked,matrix,tag,0,0);
            c.AddCommandBuffer(phase,cmd);
            c.cullingMask=0;
            Read(c,rt,data,false);
            var isolated=data.GetPixels32();
            c.cullingMask=~0;
            // Some render configurations skip an empty culling mask.
            if(!Array.Exists(isolated,Tag)){
                c.RemoveCommandBuffer(phase,cmd);
                cmd.Clear();
                cmd.ClearRenderTarget(true,true,Color.black);
                cmd.DrawMesh(w.baked,matrix,tag,0,0);
                c.AddCommandBuffer(phase,cmd);
                Read(c,rt,data,false);
                isolated=data.GetPixels32();
                c.RemoveCommandBuffer(phase,cmd);
                cmd.Clear();cmd.DrawMesh(w.baked,matrix,tag,0,0);
                c.AddCommandBuffer(phase,cmd);
            }
            Read(c,rt,data,false);
            var live=data.GetPixels32();
            for(int j=0;j<isolated.Length;j++){
                bool refTag=Tag(isolated[j]),worldTag=Tag(live[j]);
                if(refTag)v.reference++;
                if(worldTag)v.live++;
                if(refTag&&worldTag)v.overlap++;
            }
            if(v.reference<=width*height/50){v.probe="empty_reference";return;}
            v.seen=v.overlap/(float)v.reference;
            for(int s=0;s<2;s++){
                var uv=c.WorldToViewportPoint(w.Eye(s*2-1));
                Around(v,s,isolated,live,width,height,uv,face?7:2);
            }
            if(v.refEye[0]<4||v.refEye[1]<4){v.probe="no_eye_samples";return;}
            v.eyes=Mathf.Min(v.seenEye[0]/(float)v.refEye[0],v.seenEye[1]/(float)v.refEye[1]);
            v.probe=v.live==0?"empty_world_tag":"ok";
        } finally {
            c.RemoveCommandBuffer(phase,cmd);
            cmd.Release();
            c.cullingMask=~0;c.targetTexture=null;
            c.allowHDR=true;c.allowMSAA=true;
            c.renderingPath=RenderingPath.UsePlayerSettings;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(data);
        }
    }
    static View Choose(Camera probe,Material tag,Walker w,bool face,int side) {
        var candidates=new List<View>();
        for(int i=0;i<12;i++){
            var v=Fit(w,face,i,side);
            if(v==null){
                Debug.Log("People06_FIT "+w.name+","+(face?"Face":"Full")+","+(i+1)+",outside_framing");
                continue;
            }
            Geometry(w,v);
            candidates.Add(v);
        }
        int fitted=candidates.Count;
        if(fitted==0){
            var fallback=Fallback(w,face);
            Geometry(w,fallback);
            candidates.Add(fallback);
        }
        candidates.Sort((a,b)=>b.score.CompareTo(a.score));
        View best=null;
        int measured=0;
        for(int i=0;i<candidates.Count;i++){
            var v=candidates[i];
            if(tag){
                measured++;
                try {Measure(probe,tag,w,v);}
                catch(Exception e){
                    v.probe="probe_error_"+e.GetType().Name;
                    v.seen=v.eyes=-1;
                }
            }else v.probe="no_shader";

            // Weigh both eye windows and the silhouette. A perfect depth pass
            // cannot hide the actor's own brim, which was tested in Geometry.
            float g=v.geometric;
            float visible=v.seen>=0?v.seen:g*.75f;
            float eyes=v.eyes>=0?v.eyes:g*.75f;
            v.score=.51f*g+.27f*visible+.22f*eyes-.001f*v.tries;
            if(v.State()=="REVIEW")v.score-=.15f;
            if(best==null||v.score>best.score)best=v;
            if(!tag||(g>.999f&&v.seen>=.995f&&v.eyes>=.995f))break;
            if(measured>=3&&best.State()=="clear")break;
            if(measured>=6)break;
        }
        // Other candidates retain the CPU tests and the explicit not_tested
        // tag. Unknown mask/eye ratios are -1, never silently treated as 1.
        foreach(var v in candidates){
            v.feasible=fitted;v.measured=measured;
            if(v.probe=="not_tested")v.score=-1;
            Debug.Log("People06_CANDIDATE "+w.name+","+(v==best?"chosen":"alternate")+","+v.Log()+","+v.Evidence());
        }
        return best;
    }

    static byte[] Render(Camera c,View v) {
        var rt=RenderTexture.GetTemporary(v.width,v.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var image=new Texture2D(v.width,v.height,TextureFormat.RGB24,false);
        try{
            c.targetTexture=rt;v.Apply(c);
            // The final camera has never received a visibility command buffer.
            // Same native sky, shadow rig, fog, lights, HDR and 2x MSAA as HidaLens.
            Read(c,rt,image,true);
            byte[] bytes=image.EncodeToPNG();
            Require(bytes!=null&&bytes.Length>256,"empty render");
            return bytes;
        }finally{
            c.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(image);
        }
    }

    const string ViewHeader="view,width,height,camX,camY,camZ,aimX,aimY,aimZ,verticalFov_deg,yaw_deg,candidate,visibleRatio,eyesRatio,light";
    const string EvidenceHeader="visibility,reason,probe,clearRays,totalRays,blockedEyeBits,selfEyeBits,lensHits,firstCollider,refPixels,worldPixels,overlapPixels,leftEyeSeen,leftEyeRef,rightEyeSeen,rightEyeRef,geometryScore,score,fitted,probes";
    const string Header=
      "actor,vertices,clip,cycleOffset,clipLength_s,sample_s,fps,frameFloat,nearestFrame,routeResidual_m,"+
      "roadX,roadY,roadZ,forwardX,forwardY,forwardZ,lidX,lidY,lidZ,lidScaleY,"+
      "leftSamples,leftHits,leftX,leftY,leftZ,leftFloorY,leftGap_m,leftSurface,"+
      "rightSamples,rightHits,rightX,rightY,rightZ,rightFloorY,rightGap_m,rightSurface,support,"+
      ViewHeader+",file,"+EvidenceHeader+",roadScale,previousRms_m,rigidRms_m,previousLidMaxDelta_m";
    static void WriteNew(string file,byte[] bytes){
        using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            f.Write(bytes,0,bytes.Length);
    }
    static string Filename(string id,bool face){
        return "People06C_"+id+(face?"_Face.png":"_Full.png");
    }

    public static void Run() {
        Require(Application.isBatchMode&&!EditorApplication.isPlayingOrWillChangePlaymode,
                "run in a dedicated batch editor with -quit");
        Require(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"graphics device required");
        string root=Mizunose.Root;
        string directory=Path.Combine(root,"Shots","People06C");
        string report=Path.Combine(root,"Reports","Unity-people06c.csv");
        string[] names={"Market_01","Market_02","Market_03","Market_04","Market_05",
                        "Pass_01","Pass_02","Pass_03","Pass_04"};
        Require(!File.Exists(report)&&!Directory.Exists(report),"existing report "+report);
        foreach(string id in names)for(int j=0;j<2;j++){
            string file=Path.Combine(directory,Filename(id,j==0));
            Require(!File.Exists(file)&&!Directory.Exists(file),"existing image "+file);
        }
        var scene=EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
        Require(scene.IsValid()&&scene.isLoaded,"authored scene not loaded");
        var sw=Object.FindObjectOfType<HidaLight>();
        Require(sw&&sw.morning&&sw.festival&&sw.morning.activeInHierarchy&&!sw.festival.activeSelf&&
                sw.skyAM&&RenderSettings.skybox==sw.skyAM,"scene must be saved in daylight");
        var group=GameObject.Find("Hida Walkers");
        Require(group&&group.scene==scene&&group.transform.childCount==names.Length,"missing walking group");
        Physics.SyncTransforms();
        var shader=Shader.Find("Unlit/Color");
        var rows=new StringBuilder();
        rows.AppendLine(Header);
        Debug.Log("People06_COLUMNS actor,result,"+ViewHeader+","+EvidenceHeader);
        var shots=new Dictionary<string,byte[]>();
        var cameraObject=new GameObject("Hida gallery lens"){hideFlags=HideFlags.HideAndDontSave};
        var probeObject=new GameObject("Hida gallery visibility"){hideFlags=HideFlags.HideAndDontSave};
        Material tag=null;
        int review=0,failed=0;
        try {
            var c=cameraObject.AddComponent<Camera>();
            c.enabled=false;c.clearFlags=CameraClearFlags.Skybox;
            c.allowHDR=true;c.allowMSAA=true;c.nearClipPlane=.012f;c.farClipPlane=3400;
            var probe=probeObject.AddComponent<Camera>();
            probe.CopyFrom(c);
            probe.enabled=false;
            if(shader&&shader.isSupported)
                tag=new Material(shader){hideFlags=HideFlags.HideAndDontSave,color=new Color(0,1,.5f,1)};
            for(int k=0;k<names.Length;k++){
                var baked=new Mesh {hideFlags=HideFlags.HideAndDontSave};
                try{
                    var w=new Walker(Need(group.transform,names[k]),baked);
                    for(int j=0;j<2;j++){
                        bool face=j==0;
                        string file=Filename(w.name,face);
                        try{
                            View view;
                            try { view=Choose(probe,tag,w,face,(k+j)%2==0?1:-1); }
                            catch(Exception selection){
                                // A diagnostic failure must not suppress an actual photograph.
                                view=Fallback(w,face);
                                view.probe="selection_error_"+selection.GetType().Name;
                                Debug.LogWarning("People06_DIAGNOSTIC "+file+" "+view.probe);
                                view.seen=view.eyes=-1;
                            }
                            byte[] photo=Render(c,view);
                            string row=w.Log()+","+view.Log()+","+file+","+view.Evidence()+","+
                                F(w.uniformScale)+","+F(w.scaledError)+","+F(w.rigidError)+","+F(w.lidMismatch);
                            shots.Add(file,photo);
                            rows.AppendLine(row);
                            if(view.State()=="REVIEW")review++;
                            Debug.Log("People06_CAPTURE "+file+" "+view.State()+" reasons="+view.Reason()+
                                      " probe="+view.probe+" visible="+F(view.seen)+" eyes="+F(view.eyes)+
                                      " candidate="+view.tries+" support="+w.status+" phase="+F(w.cycle));
                        }catch(Exception shotError){
                            failed++;
                            Debug.LogWarning("People06_RENDER_FAILED "+file+" "+shotError.GetType().Name);
                        }
                    }
                }catch(Exception actorError){
                    failed+=2;
                    Debug.LogWarning("People06_ACTOR_FAILED "+names[k]+" "+actorError.GetType().Name);
                }finally{Object.DestroyImmediate(baked);}
            }
        }finally{
            if(tag)Object.DestroyImmediate(tag);
            Object.DestroyImmediate(probeObject);
            Object.DestroyImmediate(cameraObject);
        }
        // Retain every successful image, including low-visibility and uncertain
        // captures. Only true acquisition failures affect the final exit status.
        Directory.CreateDirectory(directory);
        Directory.CreateDirectory(Path.GetDirectoryName(report));
        foreach(var shot in shots)WriteNew(Path.Combine(directory,shot.Key),shot.Value);
        WriteNew(report,new UTF8Encoding(false).GetBytes(rows.ToString()));
        Debug.Log("People06_COMPLETE images="+shots.Count+" low_visibility="+review+" failed="+failed);
        Require(failed==0&&shots.Count==18,"some captures failed; other images were preserved");
    }
}
#endif
