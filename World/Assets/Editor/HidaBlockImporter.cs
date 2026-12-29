// Lossless, deterministic storage of static Unity render/collision meshes.
// Edited scenes retain normal Mesh references. No serializer is present in a player.
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Collections;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Object=UnityEngine.Object;

[ScriptedImporter(2,"mizumesh")]
public sealed class HidaBlockImporter:ScriptedImporter {
 public const string Folder="Assets/Hida/GeoSource/";
 const int Magic=0x314d5a48;
 const int MaxBuffer=96000000;
 static int Check(int n,int max,int min=0){
  if(n<min||n>max)throw new InvalidDataException("Out of bounds field "+n);
  return n;
 }
 static void Vec(BinaryWriter w,Vector3 p){w.Write(p.x);w.Write(p.y);w.Write(p.z);}
 static Vector3 Vec(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 static void Box(BinaryWriter w,Bounds b){Vec(w,b.center);Vec(w,b.extents);}
 static Bounds Box(BinaryReader r){return new Bounds{center=Vec(r),extents=Vec(r)};}
 static void Planes(BinaryWriter w,NativeArray<byte> arr,int stride){
  int size=Check(arr.Length,MaxBuffer);
  byte[] raw=arr.ToArray(),plane=new byte[size];
  int idx=0;
  // Group float bytes by significance for deflate. Reversible, with no rounding.
  for(int b=0;b<stride;b++)for(int j=b;j<size;j+=stride)plane[idx++]=raw[j];
  w.Write(stride);w.Write(size);w.Write(plane);
 }
 static void Restore(BinaryReader r,NativeArray<byte> dst,int expectedStride){
  int stride=Check(r.ReadInt32(),256,1),size=Check(r.ReadInt32(),MaxBuffer);
  if(stride!=expectedStride||size!=dst.Length)throw new InvalidDataException("Layout changed");
  var inBytes=r.ReadBytes(size);if(inBytes.Length!=size)throw new EndOfStreamException();
  byte[] raw=new byte[size];int idx=0;
  for(int b=0;b<stride;b++)for(int j=b;j<size;j+=stride)raw[j]=inBytes[idx++];
  dst.CopyFrom(raw);
 }
 public static void Write(BinaryWriter w,Mesh mesh){
  w.Write(mesh.name);Box(w,mesh.bounds);
  using(var data=Mesh.AcquireReadOnlyMeshData(mesh)){
   var src=data[0];
   w.Write(src.vertexCount);w.Write((int)src.indexFormat);
   var attrs=mesh.GetVertexAttributes();
   w.Write(attrs.Length);
   foreach(var a in attrs){
    w.Write((int)a.attribute);w.Write((int)a.format);w.Write(a.dimension);w.Write(a.stream);
   }
   w.Write(src.vertexBufferCount);
   for(int j=0;j<src.vertexBufferCount;j++)Planes(w,src.GetVertexData<byte>(j),src.GetVertexBufferStride(j));
   int stride=src.indexFormat==IndexFormat.UInt16?2:4;
   var index=src.GetIndexData<byte>();
   w.Write(index.Length/stride);Planes(w,index,stride);
   w.Write(src.subMeshCount);
   for(int j=0;j<src.subMeshCount;j++){
    var s=src.GetSubMesh(j);
    w.Write(s.indexStart);w.Write(s.indexCount);w.Write((int)s.topology);
    w.Write(s.baseVertex);w.Write(s.firstVertex);w.Write(s.vertexCount);
    Box(w,s.bounds);
   }
  }
 }
 static Mesh Read(BinaryReader r){
  var name=r.ReadString();var bounds=Box(r);
  int vc=Check(r.ReadInt32(),1500000,1);
  IndexFormat fmt=(IndexFormat)Check(r.ReadInt32(),1);
  var attrs=new VertexAttributeDescriptor[Check(r.ReadInt32(),14,1)];
  for(int k=0;k<attrs.Length;k++)attrs[k]=new VertexAttributeDescriptor(
    (VertexAttribute)Check(r.ReadInt32(),13),(VertexAttributeFormat)Check(r.ReadInt32(),11),
    Check(r.ReadInt32(),4,1),Check(r.ReadInt32(),3));
  var data=Mesh.AllocateWritableMeshData(1);
  bool applied=false;
  try{
   var dst=data[0];dst.SetVertexBufferParams(vc,attrs);
   int streamCount=Check(r.ReadInt32(),4,1);
   if(dst.vertexBufferCount!=streamCount)throw new InvalidDataException("Stream count mismatch "+name);
   for(int j=0;j<streamCount;j++)Restore(r,dst.GetVertexData<byte>(j),dst.GetVertexBufferStride(j));
   int ic=Check(r.ReadInt32(),6000000,1);
   dst.SetIndexBufferParams(ic,fmt);
   Restore(r,dst.GetIndexData<byte>(),fmt==IndexFormat.UInt16?2:4);
   int n=Check(r.ReadInt32(),256,1);
   dst.subMeshCount=n;
   for(int j=0;j<n;j++){
    int first=Check(r.ReadInt32(),ic),count=Check(r.ReadInt32(),ic-first);
    int topology=Check(r.ReadInt32(),0);
    var desc=new SubMeshDescriptor(first,count,(MeshTopology)topology);
    desc.baseVertex=Check(r.ReadInt32(),vc);desc.firstVertex=Check(r.ReadInt32(),vc);
    desc.vertexCount=Check(r.ReadInt32(),vc-desc.firstVertex);desc.bounds=Box(r);
    dst.SetSubMesh(j,desc,MeshUpdateFlags.DontRecalculateBounds);
   }
   var result=new Mesh{name=name};
   Mesh.ApplyAndDisposeWritableMeshData(data,result,MeshUpdateFlags.DontRecalculateBounds);
   applied=true;result.bounds=bounds;
   return result;
  }finally{if(!applied)data.Dispose();}
 }
 public static void Create(string path,Mesh[] meshes){
  using(var f=File.Create(path))
  using(var zip=new DeflateStream(f,System.IO.Compression.CompressionLevel.Optimal))
  using(var writer=new BinaryWriter(zip,Encoding.UTF8)){
   writer.Write(Magic);writer.Write(meshes.Length);
   foreach(var mesh in meshes)Write(writer,mesh);
  }
 }
 public override void OnImportAsset(AssetImportContext context){
  using(var file=File.OpenRead(context.assetPath))
  using(var zip=new DeflateStream(file,CompressionMode.Decompress))
  using(var r=new BinaryReader(zip,Encoding.UTF8)){
   if(r.ReadInt32()!=Magic)throw new InvalidDataException("Unknown Mizunose file");
   int n=Check(r.ReadInt32(),40,1);
   var manifest=new TextAsset("Mizunose static geometry. Mesh count "+n);
   context.AddObjectToAsset("source",manifest);context.SetMainObject(manifest);
   for(int j=0;j<n;j++){
    var mesh=Read(r);context.AddObjectToAsset(mesh.name,mesh);
   }
  }
 }
}
// Convert only this project's static generated meshes, check bit-for-bit,
// then remap filters and physical colliders in one scene save.
public static class HidaMeshPack {
 const string Home=HidaBlockImporter.Folder;
 static string Report(string f)=>Path.Combine(Mizunose.Root,"Reports",f);
 static byte[] Exact(Mesh m){
  using(var stream=new MemoryStream()){
   using(var w=new BinaryWriter(stream,Encoding.UTF8,true))HidaBlockImporter.Write(w,m);
   return stream.ToArray();
  }
 }
 static Dictionary<string,Mesh> Reopen(IEnumerable<string> paths){
  var result=new Dictionary<string,Mesh>(StringComparer.Ordinal);
  foreach(var path in paths){
   var objects=AssetDatabase.LoadAllAssetsAtPath(path);
   foreach(var m in objects.OfType<Mesh>()){
    if(result.ContainsKey(m.name))throw new Exception("Duplicate mesh name "+m.name);
    result.Add(m.name,m);
   }
  }
  return result;
 }
 static void Check(Mesh old,Mesh packed){
  if(!old||!packed)throw new InvalidDataException("Mesh missing");
  var a=Exact(old);var b=Exact(packed);
  if(!a.SequenceEqual(b)){
   int first=0;while(first<Math.Min(a.Length,b.Length)&&a[first]==b[first])first++;
   throw new InvalidDataException($"Mismatch {old.name} at byte {first} of {a.Length}/{b.Length}");
  }
 }
 // Always read serialized mesh data again. The asset importer can run in another process.
 [MenuItem("Mizunose/6. Archive static meshes and verify scene")]
 public static void Run(){WriteSet(null);}
 public static void Recheck(){WriteSet("S915d0aa91bbc");}
 static void WriteSet(string stage){
  if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  var scene=EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  var filters=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)).ToArray();
  var cols=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshCollider>(true)).ToArray();
  var source=filters.Select(f=>f.sharedMesh).Concat(cols.Select(c=>c.sharedMesh))
   .Where(m=>m&&AssetDatabase.GetAssetPath(m).StartsWith(Mizunose.gen,StringComparison.Ordinal))
   .Distinct().OrderBy(m=>m.name,StringComparer.Ordinal).ToArray();
  if(source.Length<700)throw new Exception("Run Mizunose.Generate before packing the scene");
  var paths=source.Select(m=>AssetDatabase.GetAssetPath(m)).ToArray();
  if(paths.Any(p=>!p.EndsWith(".asset",StringComparison.OrdinalIgnoreCase)))throw new Exception("Unexpected path");
  if(!AssetDatabase.IsValidFolder("Assets/Hida/GeoSource"))AssetDatabase.CreateFolder("Assets/Hida","GeoSource");
  string batch=Guid.NewGuid().ToString("N").Substring(0,12);
  string output=Home+(stage??("S"+batch));
  if(stage==null)AssetDatabase.CreateFolder("Assets/Hida/GeoSource","S"+batch);
  var blocks=new List<string>();
  int k=0;
  while(k<source.Length){
   int start=k,vc=0;
   while(k<source.Length&&k<start+32&&vc<185000)vc+=source[k++].vertexCount;
   string name=output+"/Terrain"+blocks.Count.ToString("D3")+".mizumesh";
   if(stage==null)HidaBlockImporter.Create(name,source.Skip(start).Take(k-start).ToArray());
   blocks.Add(name);
  }
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var packed=Reopen(blocks);
  if(source.Length!=packed.Count)throw new Exception($"Decoder produced {packed.Count} of {source.Length} expected meshes");
  var refs=new Dictionary<Mesh,Mesh>();
  var proof=new StringBuilder("mesh,old,packed,vertices,indexCount,submeshes,byteMatch\n");
  foreach(var old in source){
   if(!packed.TryGetValue(old.name,out Mesh copy))throw new Exception("Lost name "+old.name);
   Check(old,copy);
   refs.Add(old,copy);
   long ic=0;for(int j=0;j<old.subMeshCount;j++)ic+=old.GetIndexCount(j);
   proof.AppendLine($"{old.name},{AssetDatabase.GetAssetPath(old)},{AssetDatabase.GetAssetPath(copy)},{old.vertexCount},{ic},{old.subMeshCount},1");
  }
  int renders=0,colliders=0;
  foreach(var f in filters)if(f.sharedMesh&&refs.TryGetValue(f.sharedMesh,out Mesh mesh)){
   f.sharedMesh=mesh;EditorUtility.SetDirty(f);renders++;
  }
  foreach(var c in cols)if(c.sharedMesh&&refs.TryGetValue(c.sharedMesh,out Mesh physMesh)){
   c.sharedMesh=physMesh;EditorUtility.SetDirty(c);colliders++;
  }
  if(colliders<1||renders<700)throw new Exception("Not all static meshes found");
  EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene,Mizunose.scenePath))throw new IOException("Scene could not be written");
  AssetDatabase.SaveAssets();
  var deps=new HashSet<string>(AssetDatabase.GetDependencies(Mizunose.scenePath,true));
  if(paths.Any(deps.Contains)||blocks.Any(p=>!deps.Contains(p)))throw new Exception("Check scene dependencies");
  long before=paths.Sum(p=>new FileInfo(p).Length),after=blocks.Sum(p=>new FileInfo(p).Length);
  File.WriteAllText(Report("Unity-mesh-identity.csv"),proof.ToString());
  string msg=$"Matched {source.Length} meshes incl. indices, UVs, colors, tangent frames and bounds. Rebound {renders} renderers, {colliders} colliders. {blocks.Count} blocks, {before} -> {after} bytes.";
  File.WriteAllText(Report("Unity-mesh-size.txt"),msg);
  Debug.Log("MIZUNOSE "+msg);
 }
 public static void Verify(){
  var scene=EditorSceneManager.OpenScene(Mizunose.scenePath,OpenSceneMode.Single);
  var blocks=AssetDatabase.GetDependencies(Mizunose.scenePath,true).Where(p=>p.EndsWith(".mizumesh")).ToArray();
  var meshes=Reopen(blocks);
  int count=0;long vertices=0;
  foreach(var s in File.ReadLines(Report("Unity-mesh-identity.csv")).Skip(1)){
   var d=s.Split(',');Mesh m=meshes[d[0]];
   if(!m||AssetDatabase.GetAssetPath(m)!=d[2]||m.vertexCount!=int.Parse(d[3]))throw new Exception("Archive unavailable "+d[0]);
   if(File.Exists(d[1]))Check(AssetDatabase.LoadAssetAtPath<Mesh>(d[1]),m);
   count++;vertices+=m.vertexCount;
  }
  if(count!=meshes.Count||count<700)throw new Exception("Unexpected mesh count");
  var filters=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)).ToArray();
  var cs=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshCollider>(true)).ToArray();
  if(filters.Any(f=>!f.sharedMesh)||cs.Any(c=>!c.sharedMesh))throw new Exception("Invalid mesh after scene reload");
  var msg=$"Reloaded {count} meshes and {vertices} vertices. MeshFilters {filters.Length}, MeshColliders {cs.Length}. Assets {Directory.GetFiles(Application.dataPath,"*",SearchOption.AllDirectories).Sum(p=>new FileInfo(p).Length)} bytes.";
  Debug.Log("MIZUNOSE "+msg);
  File.AppendAllText(Report("Unity-mesh-size.txt"),Environment.NewLine+msg);
 }
}