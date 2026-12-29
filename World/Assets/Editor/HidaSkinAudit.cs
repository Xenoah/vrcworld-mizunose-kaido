// Editor-only diagnostics for procedurally authored characters.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;
public static partial class HidaWalkers {
 static void AuditOne(Mesh m,string origin,StringBuilder report,SkinnedMeshRenderer live=null){
  int[] tri=m.triangles;var uv=m.uv;var pos=m.vertices;var bw=m.boneWeights;
  int invalid=0,mixed=0,colors=0,large=0,nan=0,warning=0;
  float distance=0;string worst="";
  if(live){
   if(tri.Max()>=pos.Length || bw.Length!=pos.Length)return;
   var baked=new Mesh();live.BakeMesh(baked);
   pos=baked.vertices;UnityEngine.Object.DestroyImmediate(baked);
  }
  for(int n=0;n<tri.Length;n+=3){
   int a=tri[n],b=tri[n+1],c=tri[n+2];
   if(Mathf.Max(a,b,c)>=Math.Min(bw.Length,Math.Min(pos.Length,uv.Length))||Mathf.Min(a,b,c)<0){invalid++;continue;}
   int i=bw[a].boneIndex0,j=bw[b].boneIndex0,k=bw[c].boneIndex0;
   bool blend=i!=j||j!=k;
   bool sample=uv[a]!=uv[b]||uv[b]!=uv[c];
   if(blend)mixed++;
   if(sample)colors++;
   float len=Mathf.Max(Vector3.Distance(pos[a],pos[b]),Vector3.Distance(pos[b],pos[c]),Vector3.Distance(pos[a],pos[c]));
   if(float.IsNaN(len)||float.IsInfinity(len))nan++;
   if(len>.8f)large++;
   if(distance<len){distance=len;worst=$"{n/3} {a} {b} {c} {i} {j} {k}";}
   if((blend||sample||len>.8f)&&warning++<1)Debug.Log($"MIZUNOSE defect {m.name} {origin} tri {n/3} index {a},{b},{c} bones {i},{j},{k} distance {len:F3}");
  }
  report.AppendLine(FormattableString.Invariant($"{m.name},{origin},{pos.Length},{tri.Length/3},{bw.Length},{invalid},{mixed},{colors},{large},{nan},{distance:F5},{worst}"));
 }
 public static void RepairSkin(){
  EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  var people=GameObject.Find(Crowd).transform;
  foreach(Transform actor in people){
    int index=int.Parse(actor.name.Split('_')[1])-1;
    var live=actor.GetComponentInChildren<SkinnedMeshRenderer>();
    var ghost=new GameObject("Transient preview");
    var rig=new Rig(ghost.transform,actor.name+"Probe",index,actor.name.StartsWith("Pass"));
    rig.root.position=actor.position;
    var mesh=rig.Model(actor.name,false);
    if(mesh.vertexCount!=mesh.boneWeights.Length||mesh.triangles.Max()>=mesh.vertexCount)throw new Exception("Source corruption");
    if(live.bones.Length!=rig.bones.Count)throw new Exception("Expected original skeleton");
    for(int i=0;i<live.bones.Length;i++)if(live.bones[i].name!=rig.bones[i].name)throw new Exception("Inconsistent bone order");
    if(AssetDatabase.GetAssetPath(live.sharedMesh)!=Folder+"/"+actor.name+".asset")throw new Exception("Unexpected actor path");
    if(Store(mesh,actor.name+".asset")!=live.sharedMesh)throw new Exception("Asset identity mismatch");
    UnityEngine.Object.DestroyImmediate(ghost);
  }
  AssetDatabase.SaveAssets();
  AuditSkin();
 }
 public static void AuditSkin(){
  EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  var report=new StringBuilder("model,origin,verts,tris,weights,invalid,mixedBone,mixedUV,longTriangle,nonfinite,maxEdge_m,worst\n");
  var people=GameObject.Find(Crowd).transform;
  foreach(Transform actor in people){
    int index=int.Parse(actor.name.Split('_')[1])-1;
    var live=actor.GetComponentInChildren<SkinnedMeshRenderer>();
    var m=live.sharedMesh;
    AuditOne(m,"disk",report);
    AuditOne(m,"posed",report,live);
    var ghost=new GameObject("Transient local rig");
    var rig=new Rig(ghost.transform,actor.name+"Probe",index,actor.name.StartsWith("Pass"));
    rig.root.position=actor.position;
    var fresh=rig.Model(actor.name,false);
    AuditOne(fresh,"source",report);
    int ti=m.triangles.Zip(fresh.triangles,(a,b)=>a==b?0:1).Sum();
    int tx=m.uv.Zip(fresh.uv,(a,b)=>a==b?0:1).Sum();
    int bi=m.boneWeights.Zip(fresh.boneWeights,(a,b)=>a.boneIndex0==b.boneIndex0?0:1).Sum();
    Debug.Log($"MIZUNOSE {actor.name} different triangle indices {ti} palette keys {tx} skin indices {bi}");
    UnityEngine.Object.DestroyImmediate(fresh);UnityEngine.Object.DestroyImmediate(ghost);
  }
  File.WriteAllText(Path.Combine(Mizunose.Root,"Reports","Unity-character-integrity.csv"),report.ToString());
  var check=new StringBuilder("asset,vertices,indices,invalid,nonfinite,skinFaults,materials\n");
  var library=UnityEngine.Object.FindObjectsOfType<MeshFilter>(true).Select(x=>x.sharedMesh)
   .Concat(UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>(true).Select(x=>x.sharedMesh))
   .Concat(UnityEngine.Object.FindObjectsOfType<MeshCollider>(true).Select(x=>x.sharedMesh))
   .Where(x=>x!=null).Distinct().OrderBy(x=>x.name);
  int issues=0;
  foreach(var item in library){
   if(!item.isReadable){Debug.Log("MIZUNOSE skipped non-readable "+item.name);continue;}
   int invalid=0,faults=0,bad=0,count=0,total=item.vertexCount;
   for(int i=0;i<item.subMeshCount;i++){
    int[] ii=item.GetIndices(i);count+=ii.Length;
    foreach(var j in ii)if(j<0||j>=total)invalid++;
   }
   foreach(var v in item.vertices)if(float.IsNaN(v.sqrMagnitude)||float.IsInfinity(v.sqrMagnitude))bad++;
   if(item.bindposeCount>0){
    var weights=item.boneWeights;
    if(weights.Length!=total)faults++;
    foreach(var w in weights)if(w.boneIndex0>=item.bindposeCount||w.boneIndex0<0||Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.001f)faults++;
   }
   if(invalid+bad+faults>0){
     issues++;
     Debug.Log("MIZUNOSE invalid geometry "+item.name+" "+invalid+" "+bad+" "+faults);
   }
   check.AppendLine($"{item.name.Replace(',','_')},{total},{count},{invalid},{bad},{faults},{item.subMeshCount}");
  }
  File.WriteAllText(Path.Combine(Mizunose.Root,"Reports","Unity-geometry-integrity.csv"),check.ToString());
  if(issues>0)throw new Exception("Investigate "+issues+" rendered meshes before shipping");
  Debug.Log("MIZUNOSE all active and inactive mesh indices in bounds");
  string[] guids={"ca8797bd0f7934e4e98fd29962c732cc","491f38c4a78d62d42803470bba41c5f6"};
  foreach(string guid in guids){
   var obj=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
   var player=obj.GetComponentsInChildren<MonoBehaviour>(true).First(x=>x&&x.GetType().Name=="ClientSimPlayer");
   var prop=new SerializedObject(player).FindProperty("PlayerDataPrefab");
   if(prop==null||!prop.objectReferenceValue)throw new Exception("Missing player data on "+obj.name);
   Debug.Log("MIZUNOSE persistence prefab verified "+obj.name);
  }
 }
}