"""Source model in metric Unity Y-up. Each face has four xyzuv records; triangles repeat last point."""
from pathlib import Path
import math,random,struct,json
from math import sin,cos,sqrt,pi,radians,hypot,atan2,degrees
from collections import defaultdict
root=Path(__file__).resolve().parents[1]
def vec(a,b):return tuple(y-x for x,y in zip(a,b))
def mul(a,s):return tuple(x*s for x in a)
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def unit(a):return mul(a,1/max(1e-9,sqrt(sum(v*v for v in a))))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def st(s):
 b=s.encode('utf8');return struct.pack('<i',len(b))+b
class Scene:
 def __init__(self):
  self.f=None;self.tris=0;self.meshes=0;self.hits=[];self.shots=[];self.lamps=[];self.sound=[];self.route=[];self.mat=set()
 def write(self,g):
  if not g.parts:return
  if self.f is None:self.f=open(root/'Source'/'district.tmp','wb')
  self.f.write(st(g.name)+struct.pack('<iii',g.lod,g.flags,len(g.parts)))
  for m,b in g.parts.items():
   self.f.write(st(m)+struct.pack('<i',len(b)//80)+b);self.mat.add(m)
  self.meshes+=1;g.parts.clear()
 def save(self):
  self.f.close();(root/'Source'/'district.tmp').replace(root/'Source'/'district.bin')
  (root/'Source'/'layout.json').write_text(json.dumps({k:getattr(self,k) for k in ('hits','shots','lamps','sound','route')},indent=1))
  print('Meshes:',self.meshes,'triangles incl all LOD levels:',self.tris,'collision boxes:',len(self.hits),sorted(self.mat),flush=True)
class Geo:
 def __init__(self,scene,name,lod=0,flags=0):
  self.scene=scene;self.name=name;self.lod=lod;self.flags=flags;self.parts=defaultdict(bytearray);self.frame(0,0,0)
 def frame(self,x,y,z,yaw=0):
  self.x=x;self.y=y;self.z=z;self.yaw=yaw;self.c=cos(radians(yaw));self.s=sin(radians(yaw));return self
 def p(self,x,y,z):return self.x+self.c*x+self.s*z,self.y+y,self.z-self.s*x+self.c*z
 def hit(self,x,y,z,sx,sy,sz):
  if not self.lod:self.scene.hits.append(dict(pos=self.p(x,y,z),size=(sx,sy,sz),yaw=self.yaw,group=self.name))
 def finish(self):self.scene.write(self)
 def face(self,m,P,uv=None):
  a,b,c,d=P
  if m.startswith("tag_"):
   idx=int(m[4:]);m="price";u=idx%4*.25;v=1-idx//4*.25;uv=((u+.002,v-.248),(u+.002,v-.002),(u+.248,v-.002),(u+.248,v-.248))
  if uv is None:
   if m in ('price','shop','inn','market','soba','craft','cafe','ryokan','cedarTree','oakTree','reed','switch','directions','banner','guide','soba2','craft2','cafe2','ryokan2'):uv=((0,0),(0,1),(1,1),(1,0))
   else:
    n=cross(vec(a,b),vec(a,c));k=max(range(3),key=lambda i:abs(n[i]))
    scale=4 if m in ('asphalt','grass','earth','field','hill') else 3 if m in ('stone','rock') else 2
    if k==1:uv=[(x/scale,z/scale) for x,y,z in P]
    elif k==2:uv=[(x/scale,y/scale) for x,y,z in P]
    else:uv=[(z/scale,y/scale) for x,y,z in P]
  if c==d:uv=(*uv[:3],uv[2])
  self.parts[m]+=struct.pack('<20f',*self.p(*a),*uv[0],*self.p(*b),*uv[1],*self.p(*c),*uv[2],*self.p(*d),*uv[3])
  self.scene.tris+=1 if c==d else 2
 def quad(self,m,a,b,c,d):self.face(m,(a,b,c,d))
 def block(self,m,p,u,v,w):
  a=add(add(add(p,mul(u,-.5)),mul(v,-.5)),mul(w,-.5));b=add(a,u);c=add(b,v);d=add(a,v)
  e=add(a,w);f=add(b,w);h=add(d,w);j=add(c,w)
  for F in ((a,d,c,b),(e,f,j,h),(a,e,h,d),(b,c,j,f),(d,h,j,c),(a,b,f,e)):self.face(m,F)
 def box(self,m,x,y,z,sx,sy,sz,rx=0,ry=0,rz=0):
  if not(rx or ry or rz):self.block(m,(x,y,z),(sx,0,0),(0,sy,0),(0,0,sz));return
  a,b,c=map(radians,(rx,ry,rz));u,v=cos(a),sin(a);s,t=cos(b),sin(b);k,l=cos(c),sin(c)
  def r(x,y,z):
   y,z=u*y-v*z,v*y+u*z;x,z=s*x+t*z,-t*x+s*z;return k*x-l*y,k*y+l*x,z
  self.block(m,(x,y,z),r(sx,0,0),r(0,sy,0),r(0,0,sz))
 def beam(self,m,p1,p2,width,depth=None):
  v=vec(p1,p2);t=unit(v);u=unit(cross(t,(0,0,1) if abs(t[2])<.9 else (0,1,0)))
  self.block(m,mul(add(p1,p2),.5),mul(u,width),v,mul(cross(u,t),depth or width))
 def cyl(self,m,x,y,z,r,h,n=10):
  for i in range(n):
   t=i*2*pi/n;s=t+2*pi/n
   a=x+r*cos(t),y-h*.5,z+r*sin(t);b=x+r*cos(s),y-h*.5,z+r*sin(s)
   c=add(a,(0,h,0));d=add(b,(0,h,0))
   self.quad(m,a,c,d,b);self.quad(m,(x,y-h*.5,z),a,b,b);self.quad(m,(x,y+h*.5,z),d,c,c)
 def ell(self,m,x,y,z,sx,sy,sz,n=7):
  def p(i,v):
   t=i*2*pi/n;return x+sx*cos(t)*.85,y+sy*v,z+sz*sin(t)*.85
  for i in range(n):
   a,b,c,d=p(i,-.47),p(i,.47),p(i+1,.47),p(i+1,-.47)
   self.quad(m,a,b,c,d);self.quad(m,(x,y+sy,z),c,b,b);self.quad(m,(x,y-sy,z),a,d,d)

