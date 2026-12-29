from valley import *
import houses,market,RoomsV5,ThatchV2,FrontV3
def town():
 def building(i,z,side,kind,w,d,old=False,extra=0):
  fn=edo if old else road
  yaw=side*90+degrees(atan2(fn(z+.1)-fn(z-.1),.2))
  x=fn(z)+side*(6.55+extra);y=grade(z)+(6 if old else 0)+.084
  enter=kind in ('soba','craft','cafe','inn')
  name=('Edo' if old else 'Town')+'_'+kind+'_'+str(i)
  for l in range(1 if enter else 3):
   g=group(name,l,0 if enter else 2).frame(x,y,z,yaw)
   if enter:
    houses.shell(g,i,kind);m=('ryokan' if kind=='inn' else kind)+('2' if i>=76 else '')
    g.box('dark',2.73,2.69,-.24,1.95,.65,.06)
    g.quad(m,(1.78,2.39,-.274),(1.78,2.99,-.274),(3.68,2.99,-.274),(3.68,2.39,-.274))
    # Front apron eases the final step, and lines up with the slabs across the mill race.
    g.box('stone',0,.013,-1.1,2.25,.10,2.23);g.hit(0,.013,-1.1,2.25,.10,2.23)
    for tier in range(2):
     obj=group('Interior_'+kind+str(i),tier,2).frame(x,y,z,yaw)
     RoomsV5.furnish(obj,i,kind);FrontV3.dress(obj,i,kind);obj.finish()
    for a in (-2.55,2.55):
     for b in (2.4,5.95,9.45):lamp(g.p(a,2.35,b),4.6,1.16)
    cam('Store_'+kind+str(i),g.p(-.18,1.67,1.1),g.p(.93,1.28,6.8),73)
    route('entry_'+kind+str(i),[g.p(0,.124,-5.65+i*.25) for i in range(37)])
    sound('room',g.p(0,1,6),.19,6.3)
   else:
    houses.house(g,i,w,d,kind);ThatchV2.dress(g,i,w,d,kind);g.hit(0,2.23,d*.5,w,5.75,d)
   g.finish()
 stores={-84:'soba',-60:'craft',-36:'cafe',-12:'inn',12:'craft',60:'soba',84:'inn',108:'cafe'}
 for i,z in enumerate(range(-144,151,12)):
  for s in (1,-1):
   if (z==36 and s==1) or (z in (-108,-96,0,84) and s==-1):continue
   if s==1 and z in stores:kind=stores[z];w=9;d=12
   else:
    kind=R.choice(['kura','house','house','farm' if abs(z)>92 else 'house'])
    w=R.uniform(6.4,9.6);d=R.uniform(7.9,11.3)
   building(50+2*i+s//2,z,s,kind,w,d,extra=0 if s>0 else R.uniform(.36,1.28))
 for i,z in enumerate(range(-35,145,16)):
  for s in (-1,1):
   if s==-1 and 21<z<49:continue
   building(200+i*2+s//2,z,s,'yose',R.uniform(8.7,10.4),R.uniform(9,11.8),True,R.uniform(.56,1.57))
 for i,z in enumerate([-90,-85.5,-81,-76.5,-72,-67.5,-61,-56.6,-51.6,-44,-39.4,-34.7,-27,-21.7,-15,-10.1,-5,1.8,8.6,14,19,24.5]):
  for l in range(3):
   g=group('Stall_%02d'%i,l,2).frame(road(z)-3.15,grade(z)+.078,z,slope(z)-90)
   market.stall(g,i);g.hit(0,.54,.96,2.96,1.06,2.03)
   if l==0 and i%4==1:
    g.cyl('bamboo',1.56,1.53,-.01,.025,3.28)
    for j in range(5):
     p=j*.093;r=p+.093
     def F(p,y):return (1.53-p,y,-.043+.035*sin(p*17))
     g.face('market',(F(r,1.38),F(r,3.04),F(p,3.04),F(p,1.38)),((1-r/.465,0),(1-r/.465,1),(1-p/.465,1),(1-p/.465,0)))
   g.finish()
 for i,(z,s) in enumerate([(172,1),(182,-1),(205,1),(212,-1),(233,1),(244,-1),(266,1)]):
  building(300+i,z,s,'gassho',11.6+i%3,14.5,False,2.48+i%2*1.2)
 g=group('TerracedBeds')
 for k in range(6):
  x=95+(k%2)*20;z=-8-(k//2)*30;y=landY(x,z)
  g.box('stone',x,y-.96,z,19,2.2,29)
  g.box('earth',x,y+.20,z,18.85,.22,28.77)
  g.hit(x,y-.78,z,19,2.18,29)
  for j in range(16):
   g.box('field',x-8+j*1.07,y+.36,z,.77,.14,26)
   for q in range(23):g.ell('leaves' if q%4 else 'green',x-8+j*1.07,y+.52,z-12+q*1.1,.29,.21,.31,5)
 g.finish()
 route('modern',[(road(z),grade(z)+.125,z) for z in range(-94,75,2)])
 route('edo',[(edo(z),grade(z)+6.125,z) for z in range(-16,85,2)])
 route('highway',[(road(z),grade(z)+.13,z) for z in range(-166,281,2)])
 for j,z in enumerate([-64,-38,4,103,188]):
  cam(['01_MorningMarket','02_Race','03_Kaido','04_Machiya','07_Gassho'][j],(road(z)+(2.99 if j==1 else .45),grade(z)+1.76,z),(road(z+16)-(.87 if j!=1 else -3.76),grade(z+16)+(1.36 if j!=1 else .04),z+16),61 if j!=1 else 56)
 cam('08_Edo',(edo(-19)+1,grade(-19)+7.8,-19),(edo(11)-1,grade(11)+7.58,11),60)
 cam('11_Lanterns',(road(-59)+2.45,grade(-59)+1.34,-59),(road(-41)+2.22,grade(-41)+4.2,-41),70,True)
 cam('00_Valley',(-210,325,372),(25,8,-77),66)
 cam('00_Town',(92,87,-149),(7,8,-24),53)
 z=-69
 for n,y in [('grain',.183),('street',1.56)]:cam('Road_'+n,(road(z)+.55,grade(z)+.125+y,z),(road(z)+.55,grade(z)+.117,z+y*1.46),47)
def forest():
 def card(g,x,y,z,r,h,angle,m):
  u=r*cos(angle);v=r*sin(angle)
  g.quad(m,(x-u,y,z-v),(x-u,y+h,z-v),(x+u,y+h,z+v),(x+u,y,z+v))
 for i in range(-5,5):
  for j in range(-5,5):
   g=group('Woods_%d_%d'%(i,j))
   for _ in range(230):
    x=100*(i+R.random());z=100*(j+R.random());a=x-road(z);v=x-river(z);b=x-edo(z)
    if exclude_tree(x,z) or (abs(a+52)<12 and abs(z)<140) or (-55<a<0 and min(abs(z),abs(z-84))<6.6):continue
    if abs(v)<17 or basin(x,z)<1.063 or (abs(a)<23 and -185<z<295) or (abs(b)<22 and -61<z<164):continue
    if abs(z-36)<5 and 0<x<163 or abs(z+104)<6 and -357<x<1 or (72<x<129 and -93<z<19) or (x<-300 and -155<z<-100):continue
    if -267<z<-166 and abs(a-(abs(z)-164)*.45)<6:continue
    y=landY(x,z);h=R.uniform(7,20);isOak=R.random()<.28
    if isOak:h*=.66
    r=h*(.55 if isOak else .235);theta=R.random()*pi;m='oakTree' if isOak else 'cedarTree'
    for q in range(2):card(g,x,y-1.25,z,r,h+1.25,theta+pi*.5*q,m)
    if abs(a)<31 and abs(z)<283 or abs(z-36)<12 and abs(x-89)<59 or abs(z+104)<17 and x<0:
     g.cyl('bark',x,y+h*.23,z,h*.014,h*.65,7);g.hit(x,y+2,z,.28,5,.28);card(g,x,y-1.25,z,r,h+1.25,theta+.78,m)
   g.finish()
 # The sellers, counters and awnings share the collider's local frame.
 # Reeds should not pierce the slat decks or goods. Keep the RNG sequence.
 awnings=[(b['pos'][0],b['pos'][2],cos(radians(b['yaw'])),sin(radians(b['yaw'])))
          for b in S.hits if b['group'].startswith('Stall_')]
 def in_market(x,z,r):
  for cx,cz,c,s in awnings:
   dx,dz=x-cx,z-cz
   if abs(dx*c-dz*s)<1.6+r and -1.06-r<dx*s+dz*c<1.36+r:return True
  return False
 for i in range(-7,12):
  g=group('Verge_'+str(i))
  for j in range(110):
   z=25*i+R.random()*25;x=road(z)+(R.choice((-1,1)))*R.uniform(4.35,5.45)
   if z<-152 or z>267 or z%12<2 or z%12>10 or abs(z+104)<2:continue
   y=landY(x,z);h=R.uniform(.12,.53);angle=R.random()*pi
   if not in_market(x,z,h*.7):card(g,x,y-.025,z,h*.7,h,angle,'reed')
  for j in range(75):
   z=25*i+R.random()*25;x=river(z)+R.choice([-1,1])*R.uniform(11,16);y=landY(x,z)
   if abs(z-36)>4:g.ell('rock',x,y+.17,z,R.uniform(.3,1.3),R.uniform(.32,.74),R.uniform(.4,1.38))
  g.finish()
 for z in range(-160,281,44):sound('birds',(road(z)-14,grade(z)+4,z),.28,49)
 for z in range(-180,286,52):sound('river',(river(z),level(z),z),.52,51)
 for x in (-305,-150,99,199):sound('wind',(x,landY(x,-104)+2,-104),.45,95)
def upper_lane():
 # A second band of timber storehouses and a contour lane linked to two stepped alleys.
 g=group('UplandLane',0,1)
 def upper(z):
  x=road(z)-52;h=grade(z)+7.36
  return ((x-1.56,h,z),(x+1.56,h,z))
 ribbon(g,'earth',upper,-127,122,2);g.finish()
 route('upland_lane',[(road(z)-52,grade(z)+7.36,z) for z in range(-127,123)])
 for i,z in enumerate((-116,-90,-72,-55,-29,-13,17,40,63,98,116)):
  s=1 if i%2 else -1
  x=road(z)-52+s*2.66
  for l in (0,1,2):
   h=group('Storehouse_%02d'%i,l,2).frame(x,grade(z)+7.35,z,s*90+slope(z))
   houses.house(h,670+i,6.82,5.26,'kura' if i%3 else 'farm');h.hit(0,2.32,2.63,6.82,5.37,5.26);h.finish()
 for z in (0,84):
  g=group('Alley_'+str(z),0,1)
  def pos(a):return road(z)-a,grade(z)+.15+min(7.2,max(0,a-24)*.35),z
  # Tuck each alley beneath the crowned road before rising at the verge.
  def verge(j,q):
   x,y,_=pos(j)
   return (x,y+(grade(q)+.061-y)*(1-t(4,6,j)),q)
  for i in range(2,52):
   g.quad('rock' if 24<=i<=44 else 'earth',verge(i,z-1.19),verge(i+1,z-1.19),verge(i+1,z+1.19),verge(i,z+1.19))
  g.finish();route('alley_'+str(z),[pos(i) for i in range(2,53)])
  g=group('GardenWall_'+str(z))
  for i in range(22,48):
   x,y,_=pos(i)
   if 24<=i<45:
    for f in (0,.5):g.box('rock',x-f-.25,pos(i+f)[1]-.036,z,.504,.19,2.31)
   for side in (-1,1):
    a=z+side*1.24
    g.box('stone',x-.52,y-.44,a,1.06,1.82,.26)
    g.box('moss',x-.52,y+.49,a,1.08,.088,.32)
    g.hit(x-.52,y-.42,a,1.06,1.84,.24)
    g.beam('wood',(x,y+.97,a),(x-1,pos(i+1)[1]+.97,a),.075)
    if not i%2:g.cyl('dark',x,y+.72,a,.051,.63)
  g.finish()
 cam('14_Alley',(road(0)-21,grade(0)+1.78,0),(road(0)-43,grade(0)+7,0),57)
if __name__=='__main__':
 print('terrain',flush=True);land();bridge();high();lakeside()
 print('buildings',flush=True);town();print('forest',flush=True);forest()
 if (root/'Tools'/'hamlet.py').exists():
  import hamlet
  hamlet.farmsteads(S,road,grade,landY)
 if (root/'Tools'/'streetscape.py').exists():
  import streetscape
  streetscape.dress(S,road,grade,edo)
 upper_lane()
 import edogardens,gardens
 import Signs05
 Signs05.place(S,road,grade,slope,edo)
 edogardens.dress(S,edo,grade)
 gardens.dress(S,road,grade,landY,river,edo)
 from SummitV5 import dress as dress_summit
 dress_summit(S,road,landY)
 S.save()

