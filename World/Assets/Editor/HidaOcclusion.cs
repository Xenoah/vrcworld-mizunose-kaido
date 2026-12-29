// Local diffuse accessibility for timber joints, eaves, furniture and produce.
// Per-mesh editor bake, deterministic, ignores the directional light and texture colors.
// Vertex UV4 is separate from lightmap UVs and from albedo, roughness and tint.
using UnityEngine;
using System;
using System.Threading.Tasks;
using V3=UnityEngine.Vector3;
using static System.Math;
public static class HidaOcclusion {
 sealed class Field {
  readonly int nx,ny,nz;
  readonly float density;
  readonly V3 origin;
  readonly byte[] cells;
  public readonly float size;
  public Field(Bounds b,float s){
   size=s;density=1f/s;
   origin=b.min-V3.one*(s*3);
   nx=(int)Ceiling(b.size.x*density)+7;
   ny=(int)Ceiling(b.size.y*density)+7;
   nz=(int)Ceiling(b.size.z*density)+7;
   cells=new byte[checked(nx*ny*nz)];
  }
  public V3 Loc(V3 p)=>(p-origin)*density;
  int Addr(int x,int y,int z)=>x+nx*(y+ny*z);
  public void Face(V3 a,V3 b,V3 c){
   V3 e=b-a,f=c-a;
   float le=e.magnitude,lf=f.magnitude;
   if(le<lf){var tmp=e;e=f;f=tmp;float t=le;le=lf;lf=t;}
   if(lf<.012f)return;
   int rows=Max(1,(int)Ceiling(lf*1.54f));
   var step=f/rows;
   int n=Max(1,(int)Ceiling(le*1.54f));
   var dx=e/n;
   for(int i=0;i<=rows;i++){
    var p=a+step*i;
    int cols=n*(rows-i)/rows;
    for(int j=0;j<=cols;j++,p+=dx)cells[Addr((int)p.x,(int)p.y,(int)p.z)]=1;
   }
  }
  public float Probe(V3 p,V3 n,V3 ray){
   // One-cell offset prevents the surface itself from being counted.
   p+=n*1.22f;
   float t=1.05f;
   for(int j=0;j<12;j++){
    int x=(int)(p.x+t*ray.x),y=(int)(p.y+t*ray.y),z=(int)(p.z+t*ray.z);
    if((uint)x>=(uint)nx||(uint)y>=(uint)ny||(uint)z>=(uint)nz)break;
    if(cells[Addr(x,y,z)]!=0)return 1f/(1f+t*size*1.82f);
    t+=.92f+.092f*t;
   }
   return 0;
  }
 }
 static V3[] Directions(){
  var ds=new V3[18];
  for(int j=0;j<ds.Length;j++){
   double phi=j*2.39996323,r=Sqrt((j+.5)/ds.Length);
   ds[j]=new V3((float)(Cos(phi)*r),(float)(Sin(phi)*r),(float)Sqrt(1-r*r));
  }
  return ds;
 }
 static readonly V3[] directions=Directions();
 public static void Bake(string label, Mesh mesh){
  bool room=label.StartsWith("Interior_"),stall=label.StartsWith("Stall_");
  if(!room&&!stall&&!label.StartsWith("Edo_")&&!label.StartsWith("Town_"))return;
  if(label.EndsWith("_L2"))return;
  var p=mesh.vertices; var n=mesh.normals;
  var field=new Field(mesh.bounds,stall ? .051f : room ? .059f : .103f);
  for(int i=0;i<p.Length;i++)p[i]=field.Loc(p[i]);
  var indices=mesh.triangles;
  for(int i=0;i<indices.Length;i+=3)field.Face(p[indices[i]],p[indices[i+1]],p[indices[i+2]]);
  var result=new Vector2[p.Length];
  Parallel.For(0,p.Length,new ParallelOptions{MaxDegreeOfParallelism=2},i=>{
    V3 normal=n[i];if(normal.sqrMagnitude<.8f)return;
    var a=V3.Cross(normal,Abs(normal.y)>.89f?V3.right:V3.up).normalized;
    var b=V3.Cross(normal,a);
    float sum=0;
    foreach(var d in directions){
     V3 ray=d.x*a+d.y*b+d.z*normal;
     sum+=field.Probe(p[i],normal,ray);
    }
    float blocked=sum/directions.Length;
    result[i]=new Vector2(Min(.75f,blocked*(room?1.25f:1.03f)),0);
  });
  mesh.uv4=result;
 }
}