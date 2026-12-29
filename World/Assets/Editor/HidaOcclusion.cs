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
 // Coarse room-scale escape to door and side apertures, independent of
 // the mesh-local one metre field. All dimensions are metres in shell().
 sealed class Shop {
  readonly V3 centre,right,forward;
  Shop(Mizunose.Hit floor){
   centre=Mizunose.V(floor.pos);
   var rotation=Quaternion.Euler(0,floor.yaw,0);
   right=rotation*V3.right;forward=rotation*V3.forward;
  }
  public static Shop Match(string label,Mizunose.Plan plan){
   if(plan==null||plan.hits==null)return null;
   int end=label.LastIndexOf("_L",StringComparison.Ordinal);
   if(end<=9)return null;
   string id=label.Substring(9,end-9);
   Mizunose.Hit floor=null;
   foreach(var h in plan.hits){
    if(!h.group.StartsWith("Town_")||h.group.Substring(5).Replace("_","")!=id)continue;
    if(Abs(h.size[0]-9f)>.001f||Abs(h.size[1]-.2f)>.001f||Abs(h.size[2]-12f)>.001f)continue;
    if(floor==null||h.pos[1]<floor.pos[1])floor=h;
   }
   return floor==null?null:new Shop(floor);
  }
  public float Loss(V3 world,V3 normal){
   V3 p=world-centre;
   float x=Abs(V3.Dot(p,right)),z=6f+V3.Dot(p,forward),y=p.y;
   if(z<=.38f||z>11.74f||x>4.21f||y<.09f||y>3.21f)return 0f;
   float dz=z-.38f;
   float front=dz*dz/(dz*dz+14.44f);
   float wx=4.2f-x;
   float wz=Max(0f,Min(Abs(z-3.3f),Abs(z-8.6f))-1.1f);
   float wy=Max(0f,Abs(y-1.75f)-.75f);
   float window=1f/(1f+.85f*(wx*wx+wz*wz+wy*wy));
   float depth=.286f*front*(1f-.59f*window);
   // Only near-vertical faces at furniture feet. Never darken the
   // horizontal floor twice, nor place marks under moving people.
   float foot=Min(1f,Max(0f,(.34f-y)/.24f));
   float contact=.098f*foot*foot*Max(0f,1f-Abs(normal.y));
   const float strength=.65f; // 0 = baseline, 1 = stronger comparison
   return strength*(depth+(1f-depth)*contact);
  }
 }
 public static void Bake(string label, Mesh mesh,Mizunose.Plan plan=null){
  bool room=label.StartsWith("Interior_"),stall=label.StartsWith("Stall_");
  if(!room&&!stall&&!label.StartsWith("Edo_")&&!label.StartsWith("Town_"))return;
  if(label.EndsWith("_L2"))return;
  var p=mesh.vertices; var n=mesh.normals;
  var field=new Field(mesh.bounds,stall ? .051f : room ? .059f : .103f);
  var shop=room?Shop.Match(label,plan):null;
  var result=new Vector2[p.Length];
  for(int i=0;i<p.Length;i++){
   if(shop!=null&&n[i].sqrMagnitude>=.8f)result[i].x=shop.Loss(p[i],n[i]);
   p[i]=field.Loc(p[i]);
  }
  var indices=mesh.triangles;
  for(int i=0;i<indices.Length;i+=3)field.Face(p[indices[i]],p[indices[i+1]],p[indices[i+2]]);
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
    float ao=Min(.75f,blocked*(room?1.25f:1.03f));
    if(shop!=null)ao=Min(.798f,ao+(1f-ao)*result[i].x);
    result[i]=new Vector2(ao,0);
  });
  mesh.uv4=result;
 }
}