"""Mizunose contour chart and trail furniture in the same metric frame as valley.py."""
from valley import *
from pathlib import Path
def signs():
 from PIL import Image,ImageFont,ImageDraw
 import numpy as np
 def font(size,sans=False):
  jp='C:/Windows/Fonts/'+('meiryob.ttc' if sans else 'yumin.ttf')
  fallback='/usr/share/fonts/opentype/noto/Noto'+('Sans' if sans else 'Serif')+'CJK-Bold.ttc'
  return ImageFont.truetype(jp if Path(jp).exists() else fallback,size)
 canvas=Image.new('RGB',(2048,1472),'#f5f0df')
 ink='#182f30';sub='#476761';lake='#397f95';red='#b0452d';gold='#b78137';ivory='#fff8e6';pine='#2a6255'
 # 1.28 pixels per metre, north up. Hill shading is derived from modeled elevations.
 step=2
 Y=np.array([[landY(x,z) for x in range(-500,501,step)] for z in range(500,-501,-step)])
 dz,dx=np.gradient(Y,step)
 elev=np.clip((Y-8)/196,0,1)[...,None]
 col=np.array([231,230,199])*(1-elev)+np.array([102,142,108])*elev
 illumination=np.clip(.97+.13*(dx+dz),.7,1.15);col*=illumination[...,None]
 col-=((np.mod(Y,17.5)<.92)&(Y>22))[...,None]*np.array([15,16,14])
 canvas.paste(Image.fromarray(np.clip(col,0,255).astype(np.uint8)).resize((1280,1280),Image.Resampling.BICUBIC),(64,110))
 draw=ImageDraw.Draw(canvas)
 def p(x,z):return (round(704+x*1.28),round(750-z*1.28))
 def text(x,y,m,f,c=ink,anchor='lm',sans=False):draw.text((x,y),m,fill=c,font=font(f,sans),anchor=anchor)
 def line(points,c,w):draw.line([p(x,z) for x,z in points],c,width=w,joint='curve')
 def dot(x,z,r,fill,outline=None):
  a,b=p(x,z);draw.ellipse((a-r,b-r,a+r,b+r),fill,outline=outline,width=3)
 def house(x,z,w,d):
  a,b=p(x,z);draw.rectangle((a-w,b-d,a+w,b+d),'#856343')
 def tag(x,z,tx,tz,s,c=ink):
  a,b=p(x,z);u,v=p(tx,tz);end=(u+12 if u<a else u-12,v)
  draw.line([(a,b),(a+(end[0]-a)*.46,v),end],c,width=2)
  dot(x,z,6,c)
  w=int(font(30).getlength(s));left=u if u>a else u-w
  draw.rounded_rectangle((left-9,v-23,left+w+9,v+23),radius=6,fill=ivory)
  text(left,v-2,s,30,c)
 shoreline=[]
 for i in range(256):
  a=i*2*pi/256;x=38+193*cos(a);z=-348+143*sin(a)
  shoreline.append(p(x-8*sin(z/22),z-5*sin(x/18)))
 draw.polygon(shoreline,fill='#76aeba')
 line([(river(z),z) for z in range(-244,501,2)],'#72adbb',31)
 for z in range(-144,151,12):
  for side in [-1,1]:
   if (z==36 and side==1) or (z in (-108,-96,0,84) and side==-1):continue
   house(road(z)+side*12,z,6,5)
 for z in range(-35,145,16):
  for side in [-1,1]:
   if side==-1 and 21<z<49:continue
   house(edo(z)+side*12,z,7,6)
 for z,s in [(172,1),(182,-1),(205,1),(212,-1),(233,1),(244,-1),(266,1)]:house(road(z)+s*17,z,9,8)
 for z in (-116,-90,-72,-55,-29,-13,17,40,63,98,116):house(road(z)-59,z,4,4)
 def trail(points,c,wide):
  line(points,ivory,wide+5);line(points,c,wide)
 trail([(road(z),z) for z in range(-173,286)],red,6)
 trail([(edo(z),z) for z in range(-46,150)],gold,6)
 trail([(road(36),36),(edo(36),36)],red,7)
 trail([(road(z)-52,z) for z in range(-127,123)],pine,4)
 for z in (0,84):trail([(road(z)-52,z),(road(z),z)],pine,4)
 trail([(road(-104),-104),(road(-104)-333,-104)],pine,5)
 trail([(road(-164-i)+.45*i,-164-i) for i in range(89)],pine,5)
 tag(road(211),211,-89,284,'合掌の里',red)
 tag(edo(62),62,212,136,'茅葺きの宿場',red)
 tag(river(36),36,136,-8,'朱の橋',red)
 tag(road(12)-52,12,-147,58,'土蔵小路',pine)
 tag(road(-104)-333,-104,-253,-37,'雲海の展望台',pine)
 tag(road(-64),-64,97,-97,'朝市・町家',red)
 tag(road(-250)+38,-250,157,-202,'星見の桟橋',lake)
 dot(road(-64),-64,12,red,ivory)
 text(*p(41,-361),'水ノ瀬湖',37,ivory,'mm')
 draw.rectangle((64,110,1344,1390),outline='#8b9a84',width=2)
 draw.line([(116,1311),(244,1311)],ink,width=5)
 for xx in (116,244):draw.line([(xx,1299),(xx,1323)],ink,width=4)
 text(179,1347,'100 m',25,ink,'mm',True)
 draw.polygon([(1271,190),(1250,241),(1271,232),(1292,241)],ink);text(1271,163,'N',29,ink,'mm',True)
 text(67,55,'飛騨山間　水ノ瀬街道',42)
 text(1343,55,'散 策 案 内 図',28,sub,'rm')
 draw.line([(1410,111),(1410,1389)],'#a4ac92',width=2)
 text(1466,164,'水ノ瀬',76)
 text(1469,254,'M I Z U N O S E',27,sub,'lm',True)
 text(1466,350,'朝市から歩く',39,red)
 for i,(title,body) in enumerate([('朝市と町家','水路に架かる石蓋を渡って店内へ'),('朱の橋と宿場','街道を北へ、朱の橋を渡り東へ'),('合掌の里','橋の分かれ道からさらに北へ'),('雲海の展望台','朝市の南端から石段を西へ上る'),('星見の桟橋','湖に向かって街道を南へ下る')]):
  y=451+i*145
  draw.line([(1467,y-55),(1980,y-55)],'#c7c8aa',width=2)
  text(1467,y,'0'+str(i+1),29,sub,'lm',True);text(1530,y,title,38)
  text(1468,y+60,body,28,sub)
 draw.rounded_rectangle((1467,1167,1985,1364),radius=14,fill=ink)
 text(1492,1220,'朝と星夜の切り替え',38,ivory)
 text(1492,1281,'朝市・桟橋・展望台の札に',28,ivory)
 text(1492,1321,'触れると景色が変わります。',28,ivory)
 canvas.save(root/'Art'/'Maps'/'guide.png')
def place():
 for i,z in enumerate((-67,31,163)):
  g=group('Guide_%d'%i).frame(road(z)+5.30,grade(z),z,58+slope(z))
  g.box('dark',0,1.54,.0,1.59,1.17,.134)
  g.quad('guide',(-.763,.99,-.069),(-.763,2.09,-.069),(.763,2.09,-.069),(.763,.99,-.069))
  for a in (-.697,.697):g.box('wood',a,1,.092,.12,2.39,.137)
  g.box('tile',0,2.204,0,1.91,.078,.487,-10)
  g.hit(0,1.08,.051,1.56,2.19,.18);g.finish()
  if i==0:cam('15_Map',g.p(0,1.67,-1.52),g.p(0,1.55,0),48)
if __name__=='__main__':signs()

