"""Generate the portable sRGB atlas. Only needed on a build machine with
Noto CJK JP (SIL OFL 1.1), Pillow and numpy. The geometry generator uses none
of them. From project root: python -B Tools/Signs05/draw.py
"""
import os,sys,json,math
from pathlib import Path
from functools import lru_cache
import numpy as np
from PIL import Image,ImageDraw,ImageFont
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from Signs05 import BOARDS,SHOPS,PANELS,ATLAS,cell

source=Path('Source/layout.json')
data=json.loads(source.read_text('utf8'))
routes={r['name']:np.array([p['p'] for p in r['points']]) for r in data['route']}
main=routes['highway']
def length(a):return np.linalg.norm(np.diff(a,axis=0),axis=1).sum()
mile=np.r_[0,np.cumsum(np.linalg.norm(np.diff(main,axis=0),axis=1))]
def sta(z):return np.interp(z,main[:,2],mile)
def along(z,p):
    return abs(sta(z)-sta(p))
def connection(z,key):
    path=routes[key]
    v=path[0]
    start=[np.interp(v[2],main[:,2],col) for col in main.T]
    return along(z,v[2])+math.dist(start,v)+length(path)
def metres(d):
    return str(int(round(d/(10 if d>80 else 5))*(10 if d>80 else 5)))+' m'
@lru_cache(None)
def font(sz,serif):
    name='Noto'+('Serif' if serif else 'Sans')+'CJK-Bold.ttc'
    path=Path(os.environ.get('NOTO_CJK','/usr/share/fonts/opentype/noto'))/name
    if not path.is_file():raise FileNotFoundError('Noto CJK was not found. Use the baked way05.png, or set NOTO_CJK to the directory containing '+name)
    return ImageFont.truetype(str(path),sz,index=0)
def text(x,y,s,sz,c,serif=False,left=False):
    f=font(sz,serif)
    a,b,e,h=pen.textbbox((0,0),s,font=f)
    pen.text((x-a if left else x-(a+e)/2,y-(b+h)/2),s,font=f,fill=c)
def dot(x,y,r,c):pen.ellipse((x-r,y-r,x+r,y+r),fill=c)
def box(a,b,x,y,c):pen.rectangle((a,b,x,y),fill=c)
def line(seq,c,w=2):pen.line(seq,fill=c,width=w,joint='curve')
def arr(x,y,d,c,r=21,w=5):
    a={'U':-math.pi/2,'D':math.pi/2,'L':math.pi,'R':0}[d]
    def p(i,j):
        return round(x+r*(math.cos(a)*i-math.sin(a)*j)),round(y+r*(math.sin(a)*i+math.cos(a)*j))
    line([p(-1,0),p(1,0)],c,w)
    line([p(.31,-.64),p(.99,0),p(.31,.64)],c,w)
def grain(im,wood,rng):
    w,h=im.size
    y,x=np.indices((h,w),dtype='f4')
    amt=rng.normal(0,2.1,(h,w))
    if wood:
        q=rng.uniform(0,40)
        bands=np.asarray(Image.fromarray(rng.normal(0,3.9,(91,6)).astype('f4')).resize((w,h),Image.Resampling.BICUBIC))
        rings=y*.53+q+2.6*np.sin(x*.016+q+y*.012)+1.7*np.sin(.063*y+.008*x)
        amt+=bands+np.sin(rings)*3.5+2.2*np.sin(rings*2.1)+2.35*np.sin(.037*x+y*2)
    else:
        amt+=np.asarray(Image.fromarray(rng.normal(0,1.22,(43,23)).astype('f4')).resize((w,h),Image.Resampling.BICUBIC))
    return Image.fromarray(np.clip(np.asarray(im)+amt[...,None],0,255).astype('u1'))
ink='#163935';red='#a4341f';gold='#bf8d49';ivory='#fff1cf';paper='#f3e8ca';blue='#206481';brown='#6c432b';rule='#ad9973';night='#26334e'
def board(i,im):
    z,_,_,title=BOARDS[i]
    box(0,0,991,96,ink)
    dot(52,47,30,red)
    line([(28,53),(43,34),(56,46),(63,39),(75,54)],ivory,4)
    line([(34,60),(69,60)],ivory,3)
    text(98,45,'水ノ瀬街道',53,ivory,True,True)
    text(678,48,'現在地　'+title,41,ivory)
    box(0,96,991,102,gold)
    line([(471,113),(471,614)],rule,2)
    # The trunk is straightened for reading on foot. The junctions are
    # measured in route order, the colour scheme follows the printed map.
    def yof(z):return int(np.interp(z,[-164,-104,36,172],[540,464,306,186]))
    def xof(z):return round(202+np.interp(z,main[:,2],main[:,0])*1.25)
    dist=[metres(d) for d in (along(z,172),connection(z,'crossing'),connection(z,'ridge'),connection(z,'pier'))]
    text(201,139,'合掌の里',41,ink,True)
    text(370,140,dist[0],32,brown)
    text(42,139,'北',30,ink)
    arr(88,140,'U',red,21,6)
    # Nearby mountain and the watercourse derived from actual street position.
    for a,h in [(58,206),(104,187),(145,232)]:
        pen.polygon([(a-38,260),(a,h),(a+39,260)],fill='#b7c4a0',outline='#839c79',width=2)
    for a in (44,74,101,134):
        pen.polygon([(a,224),(a-13,251),(a+13,251)],fill='#5b8465')
        line([(a,245),(a,267)],ink,3)
    curve=[(round(258+6*math.sin(y*.027)),y) for y in range(183,549,2)]
    line(curve,'#86bcb6',23)
    line(curve,'#c2dfcc',3)
    line([(xof(t),yof(t)) for t in range(-164,173,2)],red,13)
    arr(xof(172),185,'U',red,16,6)
    line([(xof(36),306),(355,306)],brown,11)
    line([(238,306),(280,306)],red,20)
    for x in (242,277):line([(x,294),(x,318)],brown,5)
    arr(355,306,'R',brown,18,7)
    text(361,258,'宿場',43,ink,True)
    text(357,358,dist[1],34,brown)
    line([(xof(-104),464),(78,464)],ink,11)
    arr(79,464,'L',ink,19,7)
    text(93,414,'展望台',40,ink,True)
    text(88,511,dist[2],33,brown)
    pen.ellipse((153,529,294,554),fill='#85b9b8')
    line([(xof(-164),527),(221,549)],blue,10)
    text(51,580,'南',30,ink)
    arr(96,578,'D',blue,20,6)
    text(193,584,'桟橋',41,ink,True)
    text(364,584,dist[3],33,brown)
    if i:
        text(354,452,'朝市',39,ink,True)
        line([(302,436),(286,413),(xof(-64),yof(-64))],brown,4)
        dot(xof(-64),yof(-64),7,brown)
    else:
        box(292,413,431,483,red);text(361,448,'朝市',42,ivory,True)
    x,y=xof(z),yof(z)
    dot(x,y,26,ivory);dot(x,y,20,red);dot(x,y,9,ivory)
    if i:
        box(30,y-23,140,y+23,red)
        text(85,y,'ここ',33,ivory)
        line([(140,y),(x-26,y)],red,4)
    else:
        line([(x+21,y),(292,445)],red,5)
    text(509,139,'水路沿いの八軒',36,ink,True,True)
    text(879,139,'道のり',29,brown)
    for j,(key,name) in enumerate(SHOPS[::-1]):
        yy=193+j*56
        d=sta(routes['entry_'+key][0,2])-sta(z)
        line([(490,yy-28),(968,yy-28)],rule,1)
        dot(516,yy,22,red);text(516,yy,str(8-j),32,ivory)
        text(553,yy,name,36,ink,True,True)
        text(880,yy,('北 ' if d>=0 else '南 ')+str(round(abs(d)))+' m',31,ink)
    box(0,626,991,715,night)
    dot(52,670,26,'#f5c772');dot(63,661,22,night)
    text(99,671,'朝と星夜の切替　朝市・展望台・桟橋の札へ',38,ivory,False,True)
def arrow(i):
    title,d=PANELS[i]
    line([(8,8),(471,8),(471,143),(8,143),(8,8)],'#ac8650',3)
    if d:arr(406 if d=='R' else 70,76,d,ivory,39,12)
    text(240 if not d else 194 if d=='R' else 284,75,title,78 if len(title)<=3 else 72,ivory,True)
def badge(i):
    box(10,10,157,179,ivory);box(15,15,152,174,red)
    text(84,91,str(i+1),125,ivory,True)
def make():
    global pen
    rng=np.random.default_rng(20261231)
    atlas=Image.new('RGB',(ATLAS,ATLAS),'#775638')
    for kind,total,c in [('board',3,paper),('mark',8,red),('arrow',len(PANELS),'#4d2e20')]:
        for i in range(total):
            x,y,w,h=cell(kind,i)
            part=Image.new('RGB',(w,h),c)
            pen=ImageDraw.Draw(part)
            if kind=='board':board(i,part)
            elif kind=='arrow':arrow(i)
            else:badge(i)
            part=grain(part,kind!='board',rng)
            # Extrude all cell boundaries, including the four corners, into
            # unused texels to avoid colour bleed in distant filtered mips.
            pixels=np.pad(np.asarray(part),((12,12),(12,12),(0,0)),mode='edge')
            atlas.paste(Image.fromarray(pixels),(x-12,y-12))
    return atlas

if __name__=='__main__':
    import io
    img=make()
    b=io.BytesIO();img.save(b,'PNG',compress_level=7)
    file=Path(__file__).with_name('way05.png')
    content=b.getvalue()
    if file.exists():
        if file.read_bytes()!=content:raise FileExistsError('Different atlas already exists at '+str(file))
    else:
        with file.open('xb') as output:output.write(content)
    print(file,len(content),'bytes')
