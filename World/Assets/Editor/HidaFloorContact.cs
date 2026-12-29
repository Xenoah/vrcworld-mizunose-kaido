// All 8 shops share one linear occlusion map. No runtime component.
// Only the upper faces of planks tagged 244..250 in TimberFace are remapped.
// The per-pixel contact field replaces vertex AO for these polygons in UV4.
using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
public static class HidaFloorContact {
 const string Path="Assets/Hida/Palette/Surface_OiledFloor.mat";
 public static readonly string[] Rooms={"soba60","craft64","cafe68","inn72","craft76","soba84","inn88","cafe92"};
 static int sceneNumber=-1;
 static Material surface;
 public static Material Surface(Material timber){
  int scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
  if(surface&&sceneNumber==scene)return surface;
  var field=HidaMapFiles.Load("roomContact");
  if(!field||field.width!=2048||field.height!=2048||field.mipmapCount!=12)
   throw new InvalidOperationException("Expected 2048 sq. floor mask and complete mips");
  surface=AssetDatabase.LoadAssetAtPath<Material>(Path);
  if(!surface){
   surface=new Material(timber);
   AssetDatabase.CreateAsset(surface,Path);
  }else{
   surface.shader=timber.shader;
   surface.CopyPropertiesFromMaterial(timber);
  }
  surface.name="Surface_OiledFloor";
  surface.EnableKeyword("HIDA_PBR");surface.EnableKeyword("HIDA_FLOOR");
  surface.SetTexture("_ShopContact",field);surface.SetFloat("_FloorWeight",1);
  sceneNumber=scene;
  EditorUtility.SetDirty(surface);
  return surface;
 }
 public static void Assign(string label,int tier,Mesh mesh,Mizunose.Plan plan){
  string key=label.Substring("Interior_".Length);
  int room=Array.IndexOf(Rooms,key);
  if(room<0||tier>1)throw new InvalidOperationException("Missing floor "+label+" "+tier);
  var reference=plan.hits.Where(h=>h.group.StartsWith("Town_")&&h.group.Substring(5).Replace("_","")==key
    &&Math.Abs(h.size[0]-9f)<.001f&&Math.Abs(h.size[1]-.2f)<.001f&&Math.Abs(h.size[2]-12f)<.001f)
     .OrderBy(h=>h.pos[1]).First();
  var centre=Mizunose.V(reference.pos);
  var inverse=Quaternion.Euler(0,-reference.yaw,0);
  var input=mesh.vertices;var shade=mesh.uv4;var colours=mesh.colors32;var normals=mesh.normals;
  int count=0;
  for(int i=0;i<input.Length;i++){
   byte a=colours[i].a;
   if(a<244||a>250)continue;
   Vector3 local=inverse*(input[i]-centre);
   if(Math.Abs(local.y-.1049f)>.0015f||Math.Abs(local.x)>4.201f||
       Math.Abs(local.z)>5.723f||normals[i].y<.995f)throw new InvalidOperationException("Invalid board "+key+" "+local);
   shade[i]=new Vector2(((room%4)+.5f+local.x/9.6f)*.25f,((room/4)+.5f+local.z/12.8f)*.5f);
   count++;
  }
  if(count!=(tier==0?480:4))throw new InvalidOperationException("Board count "+label+" "+count);
  mesh.uv4=shade;
 }
 public static Material Bound(){
  var m=AssetDatabase.LoadAssetAtPath<Material>(Path);
  if(!m||!m.IsKeywordEnabled("HIDA_FLOOR")||!m.GetTexture("_ShopContact"))
    throw new InvalidOperationException("Missing floor contact field");
  return m;
 }
}
