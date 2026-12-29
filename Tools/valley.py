from geo import *
from lookout import carve,exclude_tree
import WaterwayV4
S=Scene();R=random.Random(9453)
def t(a,b,x):
 f=min(1,max(0,(x-a)/(b-a)));return f*f*(3-2*f)
def road(z):return 6.8*sin(z/47)+4.4*sin(z/27)-.015*z
def slope(z):return degrees(atan2(road(z+.1)-road(z-.1),.2))
def grade(z):return 8.8+.024*z+.42*sin(z/37)
def river(z):return 48+4*sin(z/42)+5*sin(z/107)
def edo(z):return 147-6*cos((z-30)/41)+.075*z
def level(z):return -3+max(0,z+232)*.026
def basin(x,z):return hypot((x-38+8*sin(z/22))/193,(z+348+5*sin(x/18))/143)
def landY(x,z):
 a=x-road(z);b=abs(x-river(z));w=grade(z);q=abs(x-edo(z))
 noise=11*sin(.045*x+.019*z)+7*cos(.078*z-.034*x)+3*sin(x/7+cos(z/8))*cos(z/11)+2*sin(.27*x-.246*z)
 crest=(28*sin(z/45-x/100)+31*cos(x/47+z/61)+noise)
 west=max(0,-a-24)
 y=w+max(0,min(west*.35,7.2))+max(0,west-37)*.315+max(0,x-192)*.38
 y+=max(0,z-307)*.50+max(0,-z-375)*.39
 y+=t(175,371,max(-x,x-120,abs(z)-193))*(crest+42)
 y+=6*t(72,125,x)
 y+=t(19,82,abs(a))*(1-t(32,9,q))*(noise*.112+1.65*sin(z*.072))
 if a<0:
  h=w+min(7.2,max(0,-a-24)*.35)+min(265,max(0,-a-61))*.315-.52*t(21,30,-a)
  y+=(h-y)*t(25,4,abs(z+104))*t(390,332,-a)
  y=carve(x,z,a,y,h)
  if -61<a<-12:y+=(h-y)*t(9,3,min(abs(z),abs(z-84)))*t(-61,-55,a)*t(-12,-20,a)
  y+=(w+7.2-y)*t(10.5,6,abs(a+52))*t(175,121,abs(z))
 if x>=road(z):y+=(w+6*t(73,127,x)-y)*t(13,3,abs(z-36))*t(188,155,x)
 y+=(w+6-y)*t(32,18,q)*t(170,128,abs(z-53))
 y-=(.29 if 3.24<a<4.02 and -178<z<286 else 0)
 y-=(.26 if 2.97<x-edo(z)<3.79 and -51<z<157 else 0)
 y+=(level(z)-1.5-y)*t(20,9,b)*t(-303,-217,z)
 # Benches at the old high-water mark keep the banks shallow and vegetated.
 l=basin(x,z)
 if l<2.1 and z< -175:
  low=-3.4+max(0,l-.96)*39+.8*sin(x/8+z/20)+.64*cos(z/6-x/13)
  edge=.5*(y+low-hypot(y-low,2))
  y+=(edge-y)*t(2.1,1.19,l)*t(-175,-240,z)
 y+=(-6.1-y)*t(1.09,.88,l)
 return y
def cam(name,eye,target,fov=60,night=False):S.shots.append(dict(name=name,eye=eye,target=target,fov=fov,night=night))
def route(name,points):S.route.append(dict(name=name,points=[dict(p=p) for p in points]))
def sound(name,p,volume,rad):S.sound.append(dict(name=name,p=p,vol=volume,radius=rad))
def lamp(p,r=5,intensity=1.1):S.lamps.append(dict(p=p,radius=r,intensity=intensity))
def group(name,lod=0,flags=0):return Geo(S,name,lod,flags)
def ribbon(g,m,fn,lo,hi,step=2):
 for i in range(lo,hi,step):
  a,b=fn(i);d,c=fn(min(i+step,hi));g.quad(m,a,d,c,b)
def land():
 def samples(z):
  A=road(z);E=edo(z);V=river(z)
  row=([-500+i*(A+475)/86 for i in range(86)]+[A+k for k in [-25,-20,-14,-8,-5,-3,0,3.22,3.28,3.97,4.04,6,10,14]]+
   [V+k for k in [-20,-18,-16,-14,-12,-10,-6,0,6,10,12,14,16,18,20]]+
   [V+20+i*(E-V-39)/18 for i in range(1,18)]+[E+k for k in [-19,-13,-7,-4,0,2.96,3.02,3.74,3.82,6,12,19]]+
   [E+19+i*(481-E)/59 for i in range(1,60)])
  assert all(a<b for a,b in zip(row,row[1:])),z
  return [(x,landY(x,z),z) for x in row]
 a=samples(-500)
 for z in range(-500,500,4):
  if (z+500)%100==0:G=[group('Terrace_%d_%d'%(z,j),0,1) for j in range(5)]
  b=samples(z+4)
  for j in range(len(a)-1):
   x,y,_=a[j];dh=abs(y-a[j+1][1])/max(.2,a[j+1][0]-x)
   m='grass'
   if abs(x-road(z))<18 or abs(x-edo(z))<16 or abs(x-river(z))<15 or basin(x,z)<1.02:m='earth'
   elif dh>.85:m='rock'
   elif y>30:m='hill'
   cell=G[min(4,max(0,int((x+500)//200)))]
   # The north road ends at z=286. Continue the surrounding hill cover
   # above 30 m, keeping the riverbank and the original material slots.
   if m=='earth' and z>=300 and y>30 and abs(x-road(z))<18 and abs(x-river(z))>=15:
    cell.parts.setdefault('earth',bytearray())
    m='hill'
   cell.quad(m,a[j],b[j],b[j+1],a[j+1])
  a=b
  if (z+504)%100==0:
   for g in G:g.finish()
 from HorizonV4 import build as build_horizon
 build_horizon(group,samples,landY)
 g=group('Watercourse')
 ribbon(g,'flow',lambda z:((river(z)-13.4,level(z),z),(river(z)+13.4,level(z),z)),-234,500)
 for i in range(144):
  def shore(k):
   a=k*2*pi/144;return (38+208*cos(a),-3,-348+152*sin(a))
  g.quad('lake',(38,-3,-348),shore(i+1),shore(i),shore(i))
 g.finish()
 for old,fn,start,end,side in [(False,road,-174,286,3.23),(True,edo,-46,150,2.97)]:
  def Y(z):return grade(z)+(6 if old else 0)+.072
  for b in range(start,end,36):
   e=min(end,b+36);g=group(('PostRoad' if old else 'Kaido')+str(b),0,1)
   for p,q,u,v in [(-side,0,0,.049),(0,side,.049,0)]:
    ribbon(g,'earth' if old else 'asphalt',lambda z:((fn(z)+p,Y(z)+u,z),(fn(z)+q,Y(z)+v,z)),b,e,1)
   ribbon(g,'stone',lambda z:((fn(z)-side-.47,Y(z)-.023,z),(fn(z)-side,Y(z),z)),b,e)
   g.finish();g=group('Race_'+str(old)+str(b))
   ribbon(g,'brook',lambda z:((fn(z)+side+.04,Y(z)-.163,z),(fn(z)+side+.752,Y(z)-.163,z)),b,e,1)
   for z in range(b,e):
    if not old and (z<-153 or z>=268):continue
    for r in [side+.045,side+.755]:
     g.beam('rock' if (z%7==2) else 'concrete' if not old else 'stone',(fn(z)+r,Y(z)-.162,z),(fn(z+1)+r,Y(z+1)-.162,z+1),.134,.35)
    if WaterwayV4._covered(old,z):
     g.frame(fn(z+.5)+side+.4,Y(z+.5),z+.5)
     g.box('wood' if old else 'rock',0,-.012,0,1.16,.081,.99);g.hit(0,-.012,0,1.16,.081,1.0);g.frame(0,0,0)
   WaterwayV4.dress(g,old,fn,Y,side,b,e)
   from BanksV5 import facing
   facing(g,old,fn,Y,side,b,e)
   sound('rill',(fn(b+15)+side,Y(b+15),b+15),.37,23)
   g.finish()
 # Low speed reversing areas, chamfered approaches and a slab over the race.
 for a,b in [(-174,-152),(267,286)]:
  g=group('TurningBay_'+str(a),0,1)
  for sign in [-1,1]:
   def strip(z):
    width=3.24+2.17*(t(-152,-156,z) if a<0 else t(267,271,z))
    x=road(z);y=grade(z)+.072
    x1,x2=sorted((x+sign*3.23,x+sign*width))
    # Match the existing asphalt edge at both turning aprons.
    return ((x1,y,z),(x2,y,z))
   ribbon(g,'asphalt',strip,a,b,1)
  g.finish()
def bridge():
 z=36;v=river(z);y=grade(z)+.154;start=road(z)+2
 g=group('Crossing',0,1)
 def deck(x):return max(grade(z)+.135+6*t(73,127,x),y+1.35*t(25,0,abs(x-v)))
 from terrain_refine import bridge_join
 bridge_join(g,deck,v,start,z,grade,road,edo)
 g.finish();g=group('BridgeCarpentry')
 for j in range(-20,21):
  x=v+j;h=deck(x)
  for s in (-1,1):
   a=z+2.22*s
   if j%2==0:
    g.box('red',x,h+.4,a,.18,1.51,.18);g.box('brass',x,h+1.18,a,.23,.092,.23)
    g.hit(x,h+.54,a,2.04,1.16,.19)
   if j<20:
    for k in [.19,.68,1.03]:g.beam('red' if k<1 else 'dark',(x,h+k,a),(x+1,deck(x+1)+k,a),.115,.13)
    g.beam('dark',(x,h-.28,a),(x+1,deck(x+1)-.28,a),.37,.55)
   if j%10==0:
    g.box('stone',x,h-4.7,z+s*1.56,.93,8.6,1.2)
    for dx in (-3,3):
     if abs(j+dx)<21:g.beam('wood',(x,h-3,z+s*1.56),(x+dx,deck(x+dx)-.29,a),.3,.29)
  if j<20:
   for k in range(4):g.box('dark',x+k*.25,deck(x+k*.25),z,.013,.018,4.4)
 g.finish();sound('river',(v,level(z),z),.62,53)
 route('crossing',[(x,deck(x),z) for x in range(int(start),146)])
 cam('05_Crossing',(v-19,y+1.6,z+.5),(v+28,y+1.25,z-1))
 cam('06_River',(v-11,y-.85,z-24),(v+3,y,z+6),54)
def high():
 z=-104;start=road(z)
 def h(i):return grade(z)+.165+min(7.2,max(0,i-24)*.35)+min(265,max(0,i-61))*.315
 g=group('MountainWalk',0,1)
 # Underlap the west shoulder, then ramp onto the original ridge walk.
 def edge(j,q):
  return (start-j,h(j)+(grade(q)+.061-h(j))*(1-t(3,5,j)),q)
 for i in range(2,335):
  g.quad('earth',edge(i,z-1.64),edge(i+1,z-1.64),edge(i+1,z+1.64),edge(i,z+1.64))
 g.finish();route('ridge',[(start-i,h(i),z) for i in range(2,335)])
 g=group('StepsAndWalls')
 for i in range(24,44):
  for q in (0,.5):
   a=start-i-q;g.box('rock',a-.25,h(i+q)-.056,z,.512,.229,3.14)
 for i in range(21,332,3):
  if 48<=i<=54:continue
  x=start-i
  g.beam('stone',(x,h(i)-.87,z-1.56),(x-3,h(i+3)-.87,z-1.56),1.85,.42)
  for s in (-1,1):
   if s==1 and i%24>9:continue
   g.cyl('wood',x,h(i)+.45,z+1.5*s,.069,1.12)
   g.beam('cedar',(x,h(i)+.89,z+1.5*s),(x-3,h(i+3)+.89,z+1.5*s),.085)
   g.hit(-i+start-1.5,h(i+1)+.52,z+1.5*s,3,1.22,.13)
 g.finish();x=start-333;y=h(333);g=group('SecretLookout')
 for i in range(39):g.box('wood',x-5.7+i*.3,y,z-5,.29,.18,13)
 g.hit(x,y,z-5,11.8,.18,13)
 for s in (-1,1):
  for i in range(7):
   a=x-5.7+i*1.9
   g.cyl('dark',a,y+.21,z-11,.086,2)
   g.cyl('wood',x+s*5.7,y-3.7,z-11+i*1.9,.17,8.9)
  g.box('wood',x+s*5.7,y+.92,z-6,.12,.12,10);g.hit(x+s*5.7,y+.5,z-6,.18,1.16,10)
 g.box('wood',x,y+1,z-11,11.7,.14,.14);g.hit(x,y+.5,z-11,11.7,1,.15);g.finish()
 cam('10_AboveClouds',(x+4.52,y+1.77,z-9.66),(38,48,-348),52,True)
 cam('09_Lookout',(x+4.52,y+1.77,z-9.66),(38,48,-348),52)
def lakeside():
 g=group('QuayWalk',0,1);pts=[]
 # Hide the quay trail under the south turnaround until it clears
 # the swept tire path. Preserve all original pedestrian waypoints.
 def lip(j):
  _,py,pz=pts[j]
  return py+(grade(pz)+.066-py)*(1-t(3,6,j))
 for i in range(89):
  z=-164-i;x=road(z)+.45*i;h=max(-2.45,landY(x,z)+.14)
  if i<=22:h=max(h,grade(z)+.15)
  if i>22:h=max(h,grade(-186)+.1-(i-22)*.132)
  pts.append((x,h,z))
  if i:
   a,_,c=pts[-2];b=lip(i-1);y=lip(i)
   g.quad('board' if i>20 else 'earth',(a-1.65,b,c),(a+1.65,b,c),(x+1.65,y,z),(x-1.65,y,z))
 g.finish();route('pier',pts[:-1]);g=group('Quay')
 for x,h,z in pts[19::4]:
  for s in (-1,1):
   g.cyl('bark',x+1.5*s,h-2.25,z,.116,5.49)
   if z>-241:g.beam('wood',(x+1.5*s,h-.13,z),(pts[int(-164-z)+4][0]+1.5*s,pts[int(-164-z)+4][1]-.13,z-4),.2,.2)
 g.finish()
 for night in (False,True):cam('13_StarLake' if night else '12_Mizunose',(x,h+1.64,z+.1),(x-22,h+9,z-150),72,night)

