r"""Original seamless field materials and market lettering for the Hida world.

PowerShell, from the project root:
& "$HOME\venv\Scripts\python.exe" Tools\materials.py
Requires numpy, Pillow, opencv-python, scipy and either Japanese Windows fonts or Noto CJK on Linux.
The optional *_arh.png are packed data textures (linear R=AO G=roughness B=height).
All surface maps are generated in a periodic domain. Base colors are sRGB.
The tangent normals encode +Y green (Unity normal map, Blender non-color).
"""
from pathlib import Path
import sys
import math
import numpy as np
import cv2 as cv
from scipy.spatial import cKDTree
from PIL import Image, ImageDraw, ImageFont

out = Path(__file__).resolve().parents[1] / 'Art' / 'Maps'
out.mkdir(parents=True,exist_ok=True)
cv.setNumThreads(2)
tau = np.float32(np.pi*2)
def init(seed,side):
    global N,R,Y,X
    N=side
    R=np.random.default_rng(seed)
    Y,X=np.indices((N,N),dtype=np.float32)
def clip(x):
    return np.clip(x,0,1)
def fade(x):
    z=clip(x)
    return z*z*(3-2*z)
def noise(w,h=None):
    h=h or w
    return cv.remap(R.standard_normal((h,w),dtype=np.float32),X*(w/N),Y*(h/N),cv.INTER_CUBIC,borderMode=cv.BORDER_WRAP)
def fract(w,amp=.65,count=5):
    a=noise(w)
    for i in range(1,count):
        a+=noise(w*2**i)*amp**i
    return a
def grit():
    return R.standard_normal((N,N),dtype=np.float32)
def periodic(data,dx=0,dy=0):
    return cv.remap(data,X+dx,Y+dy,cv.INTER_LINEAR,borderMode=cv.BORDER_WRAP)
def smooth(x,s):
    d=math.ceil(4*s)
    a=cv.copyMakeBorder(x,d,d,d,d,cv.BORDER_WRAP)
    return cv.GaussianBlur(a,(0,0),s)[d:-d,d:-d]
def rgb(base,lum=0,warm=0,green=0):
    return np.stack([base[0]+lum+warm,base[1]+lum+green,base[2]+lum-warm],axis=2)
def im(data):
    return Image.fromarray(np.clip(data,0,255).astype(np.uint8))
def save(name,color,height,strength=1):
    im(color).save(out/(name+'.png'),compress_level=2)
    x=(np.roll(height,1,1)-np.roll(height,-1,1))*strength*.5
    y=(np.roll(height,-1,0)-np.roll(height,1,0))*strength*.5
    f=127.5/np.sqrt(1+x*x+y*y)
    normal=np.stack([127.5+x*f,127.5+y*f,127.5+f],axis=2)
    im(normal+.5).save(out/(name+'_n.png'),compress_level=2)
    # Approximate cavity occlusion by the recess relative to three scales of
    # surrounding height. The channel remains white on flat, exposed planes.
    del x,y,f,normal
    h=height*strength
    cavity=0
    for rad in (1.5,5,15):
        cavity += np.maximum(0,smooth(h,rad)-h)/np.sqrt(rad)
    ao=np.exp(-.255*cavity)
    lum=color[:,:,1]
    micro=np.abs(h-smooth(h,1.5))
    base={'wood':.59,'board':.72,'tile':.36,'stone':.76,'asphalt':.79,
          'rock':.74,'bark':.84,'plaster':.81,'thatch':.82,'earth':.8,
          'grass':.72,'moss':.85,'rust':.65}[name]
    rough=base+.102*micro+.15*(1.-ao)+.0016*(lum.mean()-lum)
    if name=='rust':
        rough+=.24*clip((color[:,:,0]-color[:,:,2])/85)-.13
    lo,hi=np.percentile(h,[.16,99.84])
    depth=(h-float(lo))/float(max(hi-lo,.0001))
    im(np.stack([ao,clip(rough),clip(depth)],axis=-1)*255+.5).save(out/(name+'_arh.png'),compress_level=2)
    print(name,N,flush=True)

def timber(name):
    # Longitudinal fibers bend around pin knots. Heartwood, pores and grey checking.
    b=name=='board'
    x,y=(Y,X) if b else (X,Y)
    dust=grit()
    warp=6*noise(5,17)+2*noise(10,45)+.45*noise(24,140)
    if b: warp=warp.T.copy()
    knot=np.zeros_like(X)
    for i in range(19 if b else 11):
        ox,oy=R.uniform(0,N,2)
        rx,ry=R.uniform(15,46),R.uniform(7,18)
        dx=((x-ox+N*.5)%N-N*.5)/rx
        dy=((y-oy+N*.5)%N-N*.5)/ry
        d=dx*dx+dy*dy
        warp += (9*ry)*dy*np.exp(-d*.18)
        knot += fade(1.2-d*.8)*(-32+8*np.sin(d*21))-7*np.exp(-.5*d)
    def grain(w,h):
        return periodic(noise(w,h),dy=warp) if not b else periodic(noise(h,w),dx=warp)
    hue=grain(4,49)
    streak=grain(11,450)
    fibers=grain(30,1060)+.55*grain(120,1510)
    rings=(.5+.5*np.cos((y+warp)*tau*103/N+1.7*grain(3,39)+.15*streak))**6
    weather=fade(.38*fract(5)+.21*hue+.33*streak)
    checks=fade((-grain(4,950)-1.48)*1.85)*fade(.5+fract(10)*.6)
    lum=hue*6+4*fract(6)+streak*7+fibers*5+3*dust-17*rings+knot-29*checks+15*weather
    height=.44*streak+.23*fibers+.08*dust-.38*rings+.02*knot-.91*checks
    if b:
        x1=X+.42*noise(15,4)+.16*noise(58,81)
        step=N/14
        plank=np.floor(x1/step).astype(int)%14
        a=x1%step
        d=np.minimum(a,step-a)
        edge=fade((d-.8)/6)
        lum+=R.uniform(-15,14,14).astype('f')[plank]-50*(1-edge)+4*fade((12-d)/6)
        height+=5*edge+R.uniform(-1,1,14).astype('f')[plank]
    return save(name,rgb((76,52,38) if b else (121,83,56),lum,2*hue-10*weather+noise(19)*2),height,.66)

def cells(nx,ny,warp,offset=.5,stagger=True):
    # Toroidal nearest-neighbor distances in anisotropic space.
    pts=np.stack(np.meshgrid(np.arange(nx),np.arange(ny)),axis=2).reshape(-1,2).astype(float)
    if stagger: pts[:,0]+=(pts[:,1]%2)*.5
    pts=(pts+R.uniform(-offset,offset,pts.shape))%[nx,ny]
    points=cKDTree(pts,boxsize=[nx,ny])
    q=np.stack([(X+warp*fract(8,.59,7))*(nx/N),(Y+warp*fract(8,.59,7))*(ny/N)],axis=-1)
    dist,idx=points.query(q,k=2,workers=2)
    return dist[:,:,0].astype('f'),(dist[:,:,1]-dist[:,:,0]).astype('f'),idx[:,:,0].astype(np.int32)
def masonry():
    d,gap,idx=cells(8,12,10,.31)
    delta=fract(30,.70)+grit()*.24
    edge=gap+.012*delta
    joint=fade((edge-.02)/.082)
    facet=fade((edge-.06)/.20)
    rough=fract(51,.81,6)
    m=R.standard_normal((8*12,3),dtype=np.float32)[idx]
    moss=fade(.54*fract(5)+.18*rough-.88*facet-.43)
    vein=fade((.15-np.abs(delta))/.12)*fade(.7*fract(8))
    height=rough*.34+joint*(7+2*m[:,:,0])+facet*3+joint*(1.9*fract(13)+1.1*delta-5*d)+.13*grit()
    lum=13*rough+5*fract(5)+joint*(54+14*m[:,:,1]+7*delta-14*d)+13*facet+18*vein-18*moss
    save('stone',rgb((57,55,47),lum,6*m[:,:,2]*joint+8*moss,14*moss),height,.63)

def crag():
    grain=grit()
    warp=23*fract(7,.71,8)
    fold=periodic(noise(9,93),dy=warp)
    chips=fract(51,.83)
    base=fract(6,.78,7)+fold*.63
    streak=fade((.30-np.abs(base+.09*chips))/.3)*fade(.6*noise(17)+.19)
    fissure=fade((.145-np.abs(fold-.3+.1*chips))/.145)*fade(fract(10))
    moss=fade(.61*fract(4)+.24*chips-1)
    h=6*base+.65*chips+.14*grain+streak*.52-fissure*2
    l=12*base+10*chips+4*grain+streak*31-32*fissure-24*moss
    save('rock',rgb((113,109,99),l,5*noise(12)+5*moss,12*moss),h,.61)

def kawara():
    # Overlapping courses. Rounded left seam and broad shallow valley.
    nx,ny=9,8
    u=X*nx/N+noise(8)*.003
    v=Y*ny/N+noise(7)*.009
    i=(np.floor(v).astype(int)%ny)*nx+np.floor(u).astype(int)%nx
    u,v=u%1,v%1
    lip=fade(v/.075)*fade((1-v)/.038)
    shape=np.exp(-((u-.155)/.126)**2)+np.exp(-((u-1.155)/.126)**2)+.34*np.cos((u-.13)*tau)
    join=fade((.024-np.minimum(u,1-u))/.024)
    fleck=fract(53,.80)
    h=13*shape+v*4+lip*5-join*2.3+.14*fleck+.05*grit()
    tone=R.normal(0,5,nx*ny).astype('f')[i]+7*shape-20*join-26*(1-lip)+7*v+3*fleck+3*fract(5)+grit()*3
    save('tile',rgb((55,61,65),tone,noise(12)*2),h,1.22)
def stucco():
    trowel=fract(5,.67,7)
    grain=grit()
    pore=fade((noise(440)-1.49)*1.85)
    patina=fade((noise(9,2)+.5*noise(71,11)-1.1))
    l=3*trowel+3*grain-20*pore-17*patina+noise(120)*2.5
    h=.2*trowel+.09*grain-.44*pore+.13*noise(124)
    save('plaster',rgb((212,204,183),l,noise(7)*1.75+3*patina),h,.76)
def rind():
    warp=8*noise(5,7)+4*noise(21,14)+2*noise(85,23)
    ridge=periodic(noise(65,5)+.6*noise(110,18)+.4*noise(218,46),dx=warp)
    tooth=periodic(noise(346,63),dx=warp)
    grit1=grit()
    dark=fade(-ridge*1.4-.68)
    lichen=fade(.45*fract(4)+.3*fract(41)-.92)
    l=14*ridge+8*tooth+5*grit1+fract(8)*5-22*dark+22*lichen
    h=ridge*2.6+tooth*.56+grit1*.21-3.3*dark
    save('bark',rgb((80,63,48),l,-9*lichen+noise(13)*3,12*lichen),h,.80)

def reed():
    shift=noise(8,4)*6+noise(36,5)*2+noise(140,18)*.8
    bundles=periodic(noise(24,6)+noise(60,5)*.63,dx=shift)
    straw=periodic(noise(436,6)+noise(720,25)*.57+noise(960,58)*.4,dx=shift)
    # Broken ends, short split reeds, alternating dried and mossy fringes.
    ends=((Y+9*noise(10,5)+2.3*straw+bundles*3.5)*4/N)%1
    layering=fade(ends/.16)*fade((1-ends)/.017)
    hue=fract(6)
    tip=fade((straw-.91)*2)*fade(1.6*noise(37,30))
    grain=grit()
    l=7*bundles+15*straw+6*hue+3.5*grain+15*layering-21*(1-layering)+12*tip
    h=bundles*.91+straw*.49+layering*3.5+grain*.15+.56*tip
    save('thatch',rgb((109,85,55),l,4*hue+3*straw),h,.8)

def gravel(name):
    road=name=='asphalt'
    fines=grit()
    wear=fract(4,.76,7)
    gravel=fract(147,.84,4)
    total=19 if road else 26
    grain=(.42*fines+.36*gravel)*total
    mask=np.zeros_like(X)
    col=np.zeros_like(X)
    # Small angular inclusions cut through the binder.
    for i in range(23000 if road else 14500):
        x,y=R.integers(0,N,2)
        r=(.5+R.exponential(1.3 if road else 2.65))
        radii=R.uniform(.72,1.35,6)*r
        ang=np.arange(6)*math.pi/3+R.uniform(0,1)
        shape=np.stack([x+np.cos(ang)*radii,y+np.sin(ang)*radii*.81],axis=-1).round().astype(np.int32)
        tone=float(R.uniform(-33,51))
        for sx in ([0,-N] if x>N-2*r else [0,N] if x<2*r else [0]):
            for sy in ([0,-N] if y>N-2*r else [0,N] if y<2*r else [0]):
                poly=shape+np.array([sx,sy],np.int32)
                cv.fillConvexPoly(mask,poly,1)
                cv.fillConvexPoly(col,poly,tone)
    mask=smooth(mask,.61)
    col=smooth(col,.54)
    if road:
        _,gap,_=cells(3,3,36,.45)
        crack=fade(.9*fract(5)-.1)*fade((.010-gap)/.008)
        age=fade(.7*wear-.64)
        l=grain+col+7*wear+6*age-57*crack
        h=mask*.4+.17*gravel+.13*fines-1.3*crack
        save(name,rgb((103,101,95),l,1.9*fract(5)+2.5*age),h,.73)
    else:
        pits=fade(wear*.67-.34)
        l=grain+col+wear*10-16*pits+8*noise(17)
        h=mask*1.34+.29*gravel+.24*fines+1.64*wear
        save(name,rgb((148,124,93),l,4*noise(23)-8*mask),h,.79)

def meadow():
    land=fract(6,.67,7)
    hue=fract(8)
    grain=grit()
    # Offset overlaid tapered blades in bent tussocks. Paint wrapped copies.
    blades=np.zeros((N,N,3),dtype=np.float32)
    for x,y,t,shade,length in zip(R.integers(N,size=92000),R.integers(N,size=92000),
                                    R.uniform(0,6.2832,92000),R.uniform(-1,1,92000),
                                    R.uniform(4,31,92000)):
        a,b=math.cos(t),math.sin(t)
        w=length*.091
        poly=np.array([[x-w*b,y+w*a],[x+length*.58*a-w*b*1.4,y+length*.58*b+w*a*1.4],
                       [x+length*a,y+length*b],[x+length*.47*a+w*b,y+length*.47*b-w*a],[x+w*b,y-w*a]],dtype=np.int32)
        for dx in ([0,-N] if x>N-33 else [0,N] if x<33 else [0]):
            for dy in ([0,-N] if y>N-33 else [0,N] if y<33 else [0]):
                cv.fillConvexPoly(blades,poly+np.array([dx,dy],np.int32),
                                  (float(shade*26+6),float(shade*6),float(.53+shade*.4)))
    l=smooth(blades[:,:,0],.53)+land*9+grain*6+noise(161)*7
    warm=smooth(blades[:,:,1],.55)+hue*6
    h=smooth(blades[:,:,2],.82)+.14*grain+.21*fract(79,.79)+land
    save('grass',rgb((83,99,48),l,warm,noise(9)*4),h,.91)

def oxide():
    # Galvanised iron with exposed red oxide, pinholes and runoff.
    blooms=fract(7,.78,8)
    rain=noise(76,5)+.5*noise(276,9)
    sand=grit()
    mask=fade((blooms+.22*rain+.15*sand-.2)*2.45)
    grain=fract(85,.77,5)
    rim=4*mask*(1-mask)
    l=12*grain+6*rain+7*sand+9*blooms
    scale=rgb((133,61,31),l+blooms*9,rain*4)
    steel=rgb((117,114,102),l,noise(14)*5)
    c=steel*(1-mask[:,:,None])+scale*mask[:,:,None]-rim[:,:,None]*32
    h=mask*(.55*grain+.8)-rim*.74+.23*rain+.15*sand+.07*grain
    save('rust',c,h,.73)

def bryophyte():
    cushions=fract(10,.73,6)
    filaments=fract(88,.86,4)
    seed=grit()
    tips=fade((filaments+.15*seed-1.2)*1.9)
    body=fade(cushions*.77+.44+filaments*.22)
    l=cushions*5+filaments*7+16*tips+seed*6
    green=rgb((73,88,37),l,noise(20)*6,noise(17)*4)
    loam=rgb((60,54,34),l,noise(24)*3)
    c=loam*(1-body[:,:,None])+green*body[:,:,None]
    h=body*2.4+filaments*.46+seed*.16+tips*.37+cushions*1.62
    save('moss',c,h,.84)

def lettering():
    # Raster only. No font files are copied or redistributed.
    def face(size,file='HGRGY.TTC'):
        for font in (file,'yumin.ttf','msmincho.ttc'):
            try: return ImageFont.truetype('C:/Windows/Fonts/'+font,size)
            except OSError: pass
        variant='NotoSansCJK-Bold.ttc' if file.startswith('UD') else 'NotoSerifCJK-Bold.ttc'
        return ImageFont.truetype('/usr/share/fonts/opentype/noto/'+variant,size,index=0)
    def mark(img,xy,text,font,ink,angle=0,stroke=0):
        x,y=xy
        left,top,right,bottom=font.getbbox(text,stroke_width=stroke)
        plane=Image.new('L',(right-left+16,bottom-top+16))
        ImageDraw.Draw(plane).text((8-left,8-top),text,font=font,fill=255,stroke_width=stroke)
        plane=plane.rotate(angle,Image.Resampling.BICUBIC,expand=True)
        a,b=round(x-plane.width/2),round(y-plane.height/2)
        img.paste(ink,(a,b,a+plane.width,b+plane.height),plane)
    def stamp(img,x,y):
        red=(162,49,30)
        draw=ImageDraw.Draw(img)
        draw.rounded_rectangle((x-30,y-30,x+30,y+30),4,outline=red,width=5)
        mark(img,(x,y),'山',face(43,'HGRKK.TTC'),red,0,1)
    init(179,1024)
    price=im(rgb((230,207,163),3*grit()+3*noise(18)+noise(5,211)*2,noise(6)*3)).crop((0,0,1024,512))
    draw=ImageDraw.Draw(price)
    ink=(47,34,28)
    mark(price,(211,98),'一袋',face(151),ink,3,3)
    draw.line((69,178,360,169),fill=(152,44,23),width=8)
    mark(price,(465,336),'200',face(346,'UDDigiKyokashoN-B.ttc'),(145,38,23),2,4)
    mark(price,(883,364),'円',face(201),ink,5,2)
    price.save(out/'price.png')
    for name,base,chrs in [('inn',(45,31,24),'山の瀬'),('shop',(155,106,62),'飛騨屋'),('market',(28,53,79),'朝市')]:
        ink=(233,223,191) if name!='shop' else (42,31,21)
        weave=noise(506,10)*3+noise(11,503)*2 if name=='market' else noise(58,5)*7+noise(338,21)*4
        panel=im(rgb(base,3*noise(6)+weave+grit()*3)).crop((0,0,256,1024))
        d=ImageDraw.Draw(panel)
        if name=='inn':
            d.rounded_rectangle((45,55,211,211),radius=29,outline=ink,width=4)
            mark(panel,(127,130),'宿',face(133),ink,0,1)
        if name=='shop':
            d.rectangle((14,15,241,1008),outline=(95,56,30),width=4)
            d.rectangle((20,21,235,1002),outline=(188,149,98),width=2)
        if name=='market':
            for x in [10,246]: d.line((x,0,x,1023),fill=ink,width=3)
            for y in [88,95,902,909]: d.line((0,y,255,y),fill=ink,width=3)
            d.ellipse((91,132,165,206),fill=(203,71,43))
        for j,char in enumerate(chrs):
            y={'market':(364,633),'inn':(336,554,766),'shop':(209,479,750)}[name][j]
            mark(panel,(129,y),char,face(201 if char!='の' else 154),ink,float(R.uniform(-2,2)),2)
        stamp(panel,62,904 if name!='market' else 822)
        panel.save(out/(name+'.png'))
    for name,title,base in [('soba','蕎麦処 水音',(67,45,30)),('craft','山の木工',(159,109,57)),('cafe','茶房 月白',(54,69,58)),('ryokan','旅籠 山の瀬',(55,33,22)),('soba2','手打ち 峰屋',(45,59,61)),('craft2','木地師 榧',(118,57,33)),('cafe2','喫茶 燈々',(61,35,31)),('ryokan2','旅宿 風音',(60,51,69))]:
        ink=(238,224,193) if name!='craft' else (44,30,20)
        board=im(rgb(base,6*noise(7)+noise(8,64)*6+noise(25,419)*4+grit()*3)).crop((0,0,1023,341))
        d=ImageDraw.Draw(board)
        d.rectangle((9,10,1013,330),outline=tuple(c+31 for c in base),width=5)
        d.rectangle((17,17,1006,323),outline=tuple(c-16 for c in base),width=3)
        size=162 if len(title)>4 else 197
        mark(board,(500,161),title,face(size),ink,0,2)
        stamp(board,941,264)
        board.save(out/(name+'.png'))
    print('price, inn, shop, market',flush=True)

if __name__=='__main__':
    selected=set(sys.argv[1:])
    for seed,(name,res,fn) in enumerate([
        ('wood',2048,lambda:timber('wood')), ('board',2048,lambda:timber('board')), ('stone',2048,masonry),
        ('rock',1024,crag),('tile',1024,kawara),('plaster',1024,stucco),('bark',1024,rind),
        ('thatch',2048,reed),('asphalt',2048,lambda:gravel('asphalt')),
        ('earth',2048,lambda:gravel('earth')),('grass',2048,meadow),('signs',1024,lettering),
        ('rust',1024,oxide),('moss',1024,bryophyte)
    ],80):
        if not selected or name in selected:
            init(seed,res)
            fn()

