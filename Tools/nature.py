"""Original vegetation textures and field synthesis. No recording or music samples."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from math import sin,cos,pi
import numpy as np,random
from scipy import signal
from scipy.io import wavfile
base=Path(__file__).resolve().parents[1];maps=base/'Art'/'Maps';R=random.Random(9084);u=R.uniform
def tree(mode):
 w,h=(768,1536) if mode=='cedarTree' else (1024,1024)
 im=Image.new('RGBA',(w,h),(0,0,0,0));d=ImageDraw.Draw(im)
 def line(x,y,a,b,size,color):d.line((x,y,a,b),color,max(1,int(size)))
 def tuft(x,y,sz,c,leaf=False):
  for k in range(34):
   a=x+u(-sz,sz);b=y+u(-sz*.62,sz*.62);r=u(2,sz*.33)
   br=u(.64,1.45)+.23*(y-b)/sz
   col=tuple(int(v*br) for v in c)
   if leaf:d.ellipse((a-r,b-r*.67,a+r,b+r*.67),col)
   else:line(a,b,a+u(-7,7),b+u(-14,6),u(1,4),col)
 if mode=='cedarTree':
  d.polygon([(379,42),(355,1536),(402,1536)],(58,42,30))
  for j in range(255):
   y=R.randrange(90,1224);s=R.choice([-1,1]);length=(y/1224)**.8*u(85,339)+11
   if y>1000:length*=1-(y-1000)*.00097
   drop=length*u(.02,.67);line(378,y,378+s*length,y+drop,5,(59,48,37))
   for i in range(15):
    t=i/15;a=378+s*t*length;b=y+t*drop+u(-13,13)-29*t**6
    tuft(a,b,12+u(3,18)*t,(29+31*t,48+32*t,32+6*t))
  for i in range(35):tuft(378+u(-i,i),i*4+27,9+i*.4,(70,92,54))
 elif mode=='oakTree':
  d.polygon([(473,1024),(500,340),(513,311),(532,1024)],(64,52,38))
  ls=[]
  for j in range(29):
   a=u(83,940);b=u(129,607)+abs(a-512)*.22
   line(501,u(680,835),500+(a-500)*.64,b+120,18,(61,47,35));line(500+(a-500)*.64,b+120,a,b,10,(48,39,27));ls.append((a,b))
  for a,b in sorted(ls,key=lambda p:-p[1]):
   for _ in range(62):
    x=a+u(-85,85);y=b+u(-96,78);f=u(.74,1.32)*(.89+(b-y)*.003)
    if 39<x<w-39 and y>42:tuft(x,y,27,(69*f,88*f,36*f),True)
 else:
  for _ in range(260):
   a=u(213,806);b=a+u(-220,220);y=u(34,909);col=R.choice([(97,125,48),(63,97,41),(54,79,24),(128,142,56)])
   d.polygon([(a,1024),(a+4,1024),(b,y),(a+7,789)],col)
 im.save(maps/(mode+'.png'))
for m in ['cedarTree','oakTree','reed']:tree(m)
for key,txt in [('switch','朝　⇄　星夜'),('directions','朝市　｜　宿場 →')]:
 im=Image.new('RGB',(768,205),(42,30,24));d=ImageDraw.Draw(im);d.rectangle((10,10,757,194),outline=(182,148,98),width=4)
 f='C:/Windows/Fonts/yumin.ttf'
 font=ImageFont.truetype(f if Path(f).exists() else '/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc',81)
 d.text((384,91),txt,font=font,anchor='mm',fill=(247,225,177));im.save(maps/(key+'.png'))
rng=np.random.default_rng(4539);out=base/'World'/'Assets'/'Hida'/'Sounds';out.mkdir(exist_ok=True)
fs=24000
for name,secs,freq in [('wind',19,[53,630]),('rill',16,[570,6700]),('river',18,[110,4190]),('birds',31,[380,3520]),('room',16,[120,380])]:
 t=np.arange(fs*secs)/fs;w=signal.sosfilt(signal.butter(3,freq,btype='bandpass',fs=fs,output='sos'),rng.normal(size=len(t)))
 w*=.65+.11*np.sin(t*1.98)+.12*np.cos(.93*t)+.06*np.sin(t*4.1)
 if name=='birds':
  w*=.026
  for i in range(7):
   start=R.uniform(.3,secs-2);p=R.uniform(1570,3000)
   for j in range(R.randint(2,5)):
    a=int(fs*start);q=np.arange(R.randint(1650,4750))/fs
    f=p+np.linspace(400,-600,len(q))+330*np.sin(q*47)
    w[a:a+len(q)]+=.26*np.sin(2*pi*np.cumsum(f)/fs)*np.hanning(len(q))**1.5;start+=R.uniform(.15,.29)
 if name in ('rill','river'):
  for i in range(900):
   a=R.randrange(len(t)-1000);q=t[:1000];f=R.uniform(545,2430)
   w[a:a+len(q)]+=R.uniform(.12,.57)*np.sin(2*pi*f*q*(1+q*3))*np.exp(-q*R.uniform(54,143))
 if name=='room':
  for i in range(6):
   a=R.randrange(len(t)-6200);q=t[:6200];w[a:a+6200]+=.24*np.sin(q*R.uniform(4100,9600))*np.exp(-q*23)
 w[:850]*=np.linspace(0,1,850);w[-850:]*=np.linspace(1,0,850)
 wavfile.write(out/(name+'.wav'),fs,(w*(24000/max(abs(w)))).astype('int16'))

