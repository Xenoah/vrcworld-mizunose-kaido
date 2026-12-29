// Copy into Assets/Editor for an opt-in, offline Editor batch run.
// Requires the same generated scene and layout as HidaReview.Verify.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Clock = System.Diagnostics.Stopwatch;

public static class HidaPerf
{
  const int W=1280, H=720, AA=2, Warm=5, Trials=40, Full=5;
  static readonly string[] Views={
    "01_MorningMarket","Store_soba60","07_Gassho","05_Crossing","00_Valley",
    "11_Lanterns","13_StarLake","02_Race","09_Lookout","10_AboveClouds"
  };
  static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
  static readonly Encoding Utf8=new UTF8Encoding(false);
  static string F(double ms)=>ms.ToString("F4",Inv);
  struct Sample
  {
    public double render,read;
    public double Total=>render+read;
  }

  // Only the two calls and render-target selection are timed. No
  // encodes, Apply uploads, per-frame logging or scene traversal here.
  static Sample Draw(Camera camera,RenderTexture target,Texture2D cpu,Rect area)
  {
    var previous=RenderTexture.active;
    try {
      long a=Clock.GetTimestamp();
      camera.Render();
      long b=Clock.GetTimestamp();
      RenderTexture.active=target;
      cpu.ReadPixels(area,0,0,false);
      long c=Clock.GetTimestamp();
      double scale=1000.0/Clock.Frequency;
      return new Sample{render=(b-a)*scale,read=(c-b)*scale};
    } finally { RenderTexture.active=previous; }
  }
  static Sample[] SampleView(Camera camera,RenderTexture target,Texture2D cpu,
               int warm,int count)
  {
    Rect area=new Rect((W-cpu.width)/2,(H-cpu.height)/2,cpu.width,cpu.height);
    var samples=new Sample[count];
    for(int i=-warm;i<count;i++){
      var s=Draw(camera,target,cpu,area);
      if(i>=0)samples[i]=s;
    }
    return samples;
  }
  static double Quantile(Sample[] sample,Func<Sample,double> value,int pct=50)
  {
    var sorted=Array.ConvertAll(sample,s=>value(s));
    Array.Sort(sorted);
    int half=sorted.Length/2;
    if(pct==50)return (sorted[(sorted.Length-1)/2]+sorted[half])*.5;
    return sorted[(pct*sorted.Length+99)/100-1]; // nearest rank
  }
  static void AppendRaw(StringBuilder output,string view,string mode,Sample[] samples)
  {
    for(int j=0;j<samples.Length;j++){
      var s=samples[j];
      output.AppendLine($"{view},{mode},{j+1},{F(s.render)},{F(s.read)},{F(s.Total)}");
    }
  }

  // Estimate one LOD by relative projected size, before occlusion. Count
  // complete in-frustum mesh bounds. These are not submitted draw calls.
  static string Estimate(Camera camera)
  {
    var chosen=new Dictionary<Renderer,int>();
    float scale=.5f*QualitySettings.lodBias/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
    var scene=camera.gameObject.scene;
    foreach(var group in Object.FindObjectsOfType<LODGroup>()){
      if(!group.enabled||group.gameObject.scene!=scene)continue;
      var levels=group.GetLODs();
      if(levels.Length==0)continue;
      var t=group.transform;
      var s=t.lossyScale;
      float span=group.size*Mathf.Max(Mathf.Abs(s.x),Mathf.Max(Mathf.Abs(s.y),Mathf.Abs(s.z)));
      float d=Vector3.Distance(t.TransformPoint(group.localReferencePoint),camera.transform.position);
      float relative=span*scale/Mathf.Max(.0001f,d);
      int use=-1;
      int first=Mathf.Clamp(QualitySettings.maximumLODLevel,0,levels.Length-1);
      for(int k=first;k<levels.Length;k++){
        if(relative>=levels[k].screenRelativeTransitionHeight){use=k;break;}
      }
      for(int k=0;k<levels.Length;k++){
        foreach(var r in levels[k].renderers){
          if(r&&(k==use||!chosen.ContainsKey(r)))chosen[r]=k==use?k:-1;
        }
      }
    }
    var planes=GeometryUtility.CalculateFrustumPlanes(camera);
    int renderers=0,submeshes=0,unknown=0,rejected=0,l0=0,l1=0,l2=0,plain=0;
    long triangles=0;
    foreach(var r in Object.FindObjectsOfType<Renderer>()){
      if(r.gameObject.scene!=scene||!r.enabled||r.forceRenderingOff||
       r.shadowCastingMode==ShadowCastingMode.ShadowsOnly||
       (camera.cullingMask&(1<<r.gameObject.layer))==0||
       !GeometryUtility.TestPlanesAABB(planes,r.bounds))continue;
      if(chosen.TryGetValue(r,out int level)){
        if(level<0){rejected++;continue;}
        if(level==0)l0++;else if(level==1)l1++;else l2++;
      }else plain++;
      renderers++;
      Mesh mesh=null;
      if(r is SkinnedMeshRenderer skin)mesh=skin.sharedMesh;
      else if(r is MeshRenderer){
        var filter=r.GetComponent<MeshFilter>();
        if(filter)mesh=filter.sharedMesh;
      }
      if(!mesh){unknown++;continue;}
      submeshes+=mesh.subMeshCount;
      for(int i=0;i<mesh.subMeshCount;i++){
        long n=mesh.GetIndexCount(i);
        var topology=mesh.GetTopology(i);
        if(topology==MeshTopology.Triangles)triangles+=n/3;
        if(topology==MeshTopology.Quads)triangles+=n/2;
      }
    }
    return $"{renderers},{submeshes},{triangles},{unknown},{l0},{l1},{l2},{plain},{rejected}";
  }

  public static void Run()
  {
    if(!Application.isBatchMode||Application.isPlaying)
      throw new InvalidOperationException("Use -batchmode -force-d3d11 -executeMethod HidaPerf.Run in Edit Mode.");
    if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D11)
      throw new InvalidOperationException("Expected D3D11. Omit -nographics.");
    var plan=Mizunose.Read();
    var shots=Array.ConvertAll(Views,name=>Array.Find(plan.shots,s=>s.name==name)
      ??throw new InvalidDataException("Missing camera "+name));
    EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
    var light=Object.FindObjectOfType<HidaLight>();
    if(!light||!light.festival||!light.morning)
      throw new InvalidOperationException("Missing HidaLight or light rigs");
    bool initialNight=light.festival.activeSelf;
    string id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",Inv);
    string dir=Path.Combine(Mizunose.Root,"Reports","PerfV4",id);
    Directory.CreateDirectory(dir);
    var summary=new StringBuilder("view,night,fov_y,width,height,msaa,render_path,n,sync1_total_p50_ms,sync1_total_p95_ms,render_call_p50_ms,read1_p50_ms,full_n,full_total_p50_ms,read_full_p50_ms,est_renderers,est_submeshes,est_triangles,est_no_mesh,est_lod0,est_lod1,est_lod2plus,est_ungrouped,est_lod_rejected\n");
    var raw=new StringBuilder("view,mode,sample,render_call_ms,read_ms,total_ms\n");
    var info=new StringBuilder();
    info.AppendLine("Editor batch / D3D11 / single camera, fixed poses. Not VRChat client, HMD FPS or GPU-only timings.");
    info.AppendLine("Camera.Render + synchronous RGB24 ReadPixels. The read includes binding, resolve, transfer and waiting for queued work.");
    info.AppendLine("A centre pixel reduces CPU data; the driver may still resolve/stage the full target. Do not subtract medians.");
    info.AppendLine($"sync1: {Warm} warm + {Trials} measured. full: 1 warm + {Full} measured separately. Median and nearest-rank P95.");
    info.AppendLine("Estimates: active renderer bounds vs frustum, one LOD by size/distance. No occlusion, crossfade, pass, batching, pixel or shadow accounting.");
    info.AppendLine("Triangle/submesh estimates omit non-mesh renderers. LOD columns count selected renderers; rejected counts alternate or culled levels.");
    info.AppendLine($"UTC {id} | Unity {Application.unityVersion} | {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceVersion}");
    info.AppendLine($"Quality {QualitySettings.names[QualitySettings.GetQualityLevel()]} | {QualitySettings.activeColorSpace} | lodBias {F(QualitySettings.lodBias)} | maximumLODLevel {QualitySettings.maximumLODLevel}");
    info.AppendLine($"Shadows {QualitySettings.shadows} {QualitySettings.shadowResolution} distance {F(QualitySettings.shadowDistance)} | pixel lights {QualitySettings.pixelLightCount}");
    info.AppendLine($"CPU {SystemInfo.processorType} | stopwatch Hz {Clock.Frequency}");
    var clock=Clock.StartNew();
    var g=new GameObject("HidaPerf camera");
    var camera=g.AddComponent<Camera>();
    var previous=RenderTexture.active;
    RenderTexture rt=null;
    Texture2D one=null,full=null;
    int done=0;
    try {
      camera.enabled=false;
      camera.nearClipPlane=.015f;camera.farClipPlane=3600;
      camera.allowHDR=true;camera.allowMSAA=true;
      camera.clearFlags=CameraClearFlags.Skybox;
      rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,AA);
      if(rt.antiAliasing!=AA||SystemInfo.GetRenderTextureSupportedMSAASampleCount(rt.descriptor)!=AA)
        throw new InvalidOperationException("Requested 2x MSAA render target is unavailable");
      camera.targetTexture=rt;camera.aspect=W/(float)H;
      one=new Texture2D(1,1,TextureFormat.RGB24,false);
      full=new Texture2D(W,H,TextureFormat.RGB24,false);
      info.AppendLine($"Target {rt.width}x{rt.height} {rt.format} depth {rt.depth} MSAA {rt.antiAliasing} HDR allowed {camera.allowHDR}");
      foreach(var shot in shots){
        if(clock.Elapsed.TotalSeconds>=55){
          Debug.LogWarning("HidaPerf: soft time limit reached. See partial results.");
          break;
        }
        if(shot.night!=light.festival.activeSelf)light.Interact();
        if(shot.night!=light.festival.activeSelf)throw new InvalidOperationException("Day/night switch failed");
        camera.transform.position=Mizunose.V(shot.eye);
        camera.transform.LookAt(Mizunose.V(shot.target));
        camera.fieldOfView=shot.fov;
        string geometry=Estimate(camera);
        var small=SampleView(camera,rt,one,Warm,Trials);
        var large=SampleView(camera,rt,full,1,Full);
        AppendRaw(raw,shot.name,"sync1",small);
        AppendRaw(raw,shot.name,"full",large);
        summary.AppendLine($"{shot.name},{(shot.night?1:0)},{F(shot.fov)},{W},{H},{AA},{camera.actualRenderingPath},{Trials},"+
          $"{F(Quantile(small,s=>s.Total))},{F(Quantile(small,s=>s.Total,95))},{F(Quantile(small,s=>s.render))},{F(Quantile(small,s=>s.read))},"+
          $"{Full},{F(Quantile(large,s=>s.Total))},{F(Quantile(large,s=>s.read))},{geometry}");
        string a=ColorUtility.ToHtmlStringRGB(one.GetPixel(0,0));
        string b=ColorUtility.ToHtmlStringRGB(full.GetPixel((W-1)/2,(H-1)/2));
        info.AppendLine($"{shot.name} centre RGB hex (last sync1 / last full): {a} / {b}");
        done++;
      }
    }finally{
      RenderTexture.active=previous;
      camera.targetTexture=null;
      if(rt)RenderTexture.ReleaseTemporary(rt);
      if(one)Object.DestroyImmediate(one);
      if(full)Object.DestroyImmediate(full);
      Object.DestroyImmediate(g);
      if(light&&light.festival.activeSelf!=initialNight)light.Interact();
      info.AppendLine($"Completed {done}/{shots.Length} | elapsed {F(clock.Elapsed.TotalSeconds)} s excluding scene load and report write.");
      File.WriteAllText(Path.Combine(dir,"views.csv"),summary.ToString(),Utf8);
      File.WriteAllText(Path.Combine(dir,"samples.csv"),raw.ToString(),Utf8);
      File.WriteAllText(Path.Combine(dir,"method.txt"),info.ToString(),Utf8);
      Debug.Log($"HIDA_PERF {done}/{shots.Length} {dir}");
    }
  }
}
