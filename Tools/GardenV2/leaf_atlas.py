"""Original leafy twigs for near gardens only. Standard Python, no image inputs.

Run from any directory. Default output is beside this script in Art/Maps.
Rows counted from the top: three keyaki, three momiji, three matsu, three
satsuki, three yanagi and one sparse pendant willow. Each root is at u=.5,
v=.045 within its own tile. Rebuilds are deterministic.
"""
from math import atan2, cos, sin, pi, hypot, ceil
from pathlib import Path
from random import Random
from struct import pack
import zlib

TILE = 512
N = TILE*2
KINDS = ['keyaki']*3+['momiji']*3+['matsu']*3+['satsuki']*3+['yanagi']*4
COLORS = dict(keyaki=(84,113,44), momiji=(94,125,47), matsu=(51,87,52),
              satsuki=(68,101,41), yanagi=(87,119,57))


def shift(p, a, length):
    return p[0]+length*cos(a),p[1]+length*sin(a)


def lerp(a,b,t):
    return a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1])


def tone(color,k):
    return tuple(min(252,max(2,round(k*c))) for c in color)


def twig(index):
    rng=Random(39001+index*653)
    u=rng.uniform
    kind=KINDS[index]
    pine=kind=='matsu'
    willow=kind=='yanagi'
    commands=[]
    def line(a,b,w,c):
        dx,dy=b[0]-a[0],b[1]-a[1]
        k=.5*w/max(.00001,hypot(dx,dy))
        x,y=k*dy,-k*dx
        commands.append((c,[(a[0]+x,a[1]+y),(a[0]-x,a[1]-y),
                            (b[0]-.65*x,b[1]-.65*y),(b[0]+.65*x,b[1]+.65*y)]))
    def leaf(p,a,size,c):
        tip=shift(p,a,size)
        right=a+pi/2
        if pine:
            for _ in range(13):
                q=shift(p,a+u(-.84,.84),size*u(.65,1.36))
                line(p,q,u(.004,.011),tone(c,u(.64,1.47)))
            return
        if kind=='momiji':
            # Five palmately divided, pointed lobes from a common petiole.
            p=lerp(p,tip,.13)
            for i in (-2,2,-1,1,0):
                axis=a+i*.55
                end=shift(p,axis,size*(.91-.13*abs(i)))
                left=shift(lerp(p,end,.56),axis+pi/2,.134*size)
                side=shift(lerp(p,end,.43),axis-pi/2,.128*size)
                commands.append((tone(c,1.07),[p,left,end]))
                commands.append((tone(c,.87),[p,side,end]))
                line(p,lerp(p,end,.77),.003,tone(c,1.39))
            return
        width=size*u(.178,.338)
        if willow: width*=.48
        if kind=='satsuki': width*=1.24
        for side in (-1,1):
            edge=[p]
            for h,w in ((.18,.57),(.42,.98),(.66,.91),(.87,.53)):
                if willow: w*=1.3-h*.71
                if kind=='satsuki': w*=.65+h*.69
                edge.append(shift(lerp(p,tip,h),right,side*width*w))
            edge.append(tip)
            commands.append((tone(c,.87 if side==-1 else 1.09),edge))
            if size>.16:
                for h in (.21,.44):
                    line(lerp(p,tip,h),shift(lerp(p,tip,h+.25),right,side*width*.73),
                         .0023,tone(c,1.16))
        line(p,lerp(p,tip,.91),.0042,tone(c,1.44))

    # Branches are painted back to front from a curved leader. The cap
    # and lateral rosettes vary independently for every species variant.
    lean=u(-.311,.311)
    phase=u(-1.4,1.4)
    def spine(t):
        return (t*lean+.137*sin(5*t)*t,1.67*t)
    def shoot(p,q,size,t):
        c=tone(COLORS[kind],u(.65,1.29)*(.74+.41*t))
        line(p,q,.0088,(78,81,37))
        a=atan2(q[1]-p[1],q[0]-p[0])
        n=6 if pine else rng.randrange(7,11)
        for j in range(n):
            f=(j+1)/n
            side=1 if j%2 else -1
            angle=a+side*u(.54,1.51)*(1-.52*f)
            if willow: angle=.57*angle+.43*pi/2
            if pine: angle=.57*angle+.43*pi/2
            length=size*u(.66,1.22)
            p0=lerp(p,q,f)
            p1=shift(p0,angle,length*.14)
            line(p0,p1,.0043,(96,105,41))
            leaf(p1,angle,length,tone(c,u(.74,1.19)*(.87+.25*f)))
    for i in range(16):
        line(spine(i/16),spine((i+1)/16),.039-.027*i/16,(66,52,35))
    limbs=[]
    count=12 if index==15 else 17
    for j in range(count):
        t=.118+.848*(j+u(.006,.987))/count
        side=(-1)**j
        p=spine(t)
        size=.193
        reach=(.134+.678*sin(pi*t))*u(.517,1.13)
        if willow: reach*=.68
        q=(p[0]+side*reach,p[1]+u(.098,.469)+.084*sin(phase+5*t))
        knee=shift(lerp(p,q,u(.163,.453)),pi/2,u(-.084,.091))
        line(p,knee,.012,(64,57,32))
        line(knee,q,.009,(67,69,35))
        limbs.append((knee,q,t,size,side))
    rng.shuffle(limbs)
    for p,q,t,size,side in limbs:
        shoot(p,q,size,t)
        for j in (-1,1):
            if index==15 and j==1:continue
            f=u(.22,.61)
            node=lerp(p,q,f)
            end=(node[0]+side*u(.054,.231),max(.215,node[1]+j*u(.117,.336)))
            shoot(node,end,size*u(.75,1.09),t)
    for j in range(3):
        t=.21+j*.235
        shoot(spine(t),shift(spine(t),pi/2+u(-.84,.84),u(.21,.39)),.177,t)
    shoot(spine(.87),shift(spine(1),pi/2,.081),.2,1)
    return commands


def raster(index):
    # 2x supersampling and straight-alpha output. A full transparent
    # perimeter prevents neighbouring blades leaking through atlas mips.
    commands=twig(index)
    points=[pt for _,poly in commands for pt in poly]
    sx=.448*N/max(abs(p[0]) for p in points)
    sy=.905*N/max(p[1] for p in points)
    sy=min(sy,.028*N/max(.00001,-min(p[1] for p in points)))
    pixels=bytearray(N*N*4)
    for col,poly in commands:
        pts=[(.5*N+x*sx,N*.955-y*sy) for x,y in poly]
        row=bytes((*col,255))
        edges=[]
        for j,a in enumerate(pts):
            b=pts[j-1]
            if b[1]<a[1]: a,b=b,a
            if b[1]>a[1]:
                edges.append((a[1],b[1],a[0],(b[0]-a[0])/(b[1]-a[1])))
        lo=max(0,ceil(min(y for _,y in pts)-.5))
        hi=min(N,ceil(max(y for _,y in pts)-.5))
        for y in range(lo,hi):
            cy=y+.5
            hits=sorted(ceil(x+(cy-a)*k-.5) for a,b,x,k in edges if a<=cy<b)
            for j in range(1,len(hits),2):
                a,b=hits[j-1:j+1]
                if b>a:
                    n=(y*N+a)*4
                    pixels[n:n+4*(b-a)]=row*(b-a)
    out=bytearray(TILE*TILE*4)
    stride=N*4
    for j in range(TILE):
        for i in range(TILE):
            k=(2*j*N+2*i)*4
            q=k+stride
            a=(pixels[k+3]+pixels[k+7]+pixels[q+3]+pixels[q+7])//255
            if not a:continue
            start=(j*TILE+i)*4
            for ch in range(3):
                out[start+ch]=(pixels[k+ch]+pixels[k+4+ch]+pixels[q+ch]+pixels[q+4+ch])//a
            out[start+3]=(255*a+2)//4
    return out


def generate(path):
    def chunk(key,body):
        return pack('>I',len(body))+key+body+pack('>I',zlib.crc32(key+body))
    side=4*TILE
    png=bytearray(b'\x89PNG\r\n\x1a\n')
    png+=chunk(b'IHDR',pack('>IIBBBBB',side,side,8,6,0,0,0))
    z=zlib.compressobj(7)
    for row in range(4):
        tiles=[raster(4*row+i) for i in range(4)]
        for i,tile in enumerate(tiles):
            count=sum(a>=107 for a in tile[3::4])
            print(row*4+i,KINDS[4*row+i],round(count/(TILE*TILE),4),flush=True)
            assert 0<count<TILE*TILE*.8
            assert not any(tile[:TILE*4*6]) and not any(tile[-TILE*4*6:])
        for y in range(TILE):
            line=b'\x00'+b''.join(a[y*TILE*4:(y+1)*TILE*4] for a in tiles)
            part=z.compress(line)
            if part:png+=chunk(b'IDAT',part)
    png+=chunk(b'IDAT',z.flush())+chunk(b'IEND',b'')
    path.write_bytes(png)
    print(path,len(png),'bytes')


if __name__=='__main__':
    folder=Path(__file__).resolve().parent/'Art'/'Maps'
    folder.mkdir(parents=True,exist_ok=True)
    generate(folder/'leafTree.png')

