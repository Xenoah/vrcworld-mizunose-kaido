"""Bake the actual Hida reservoir, mountain rings and woods. Python stdlib only.

Reads Source/district.bin without importing valley.py. Writes exclusively to
this script's Source subdirectory. Run again if terrain, woods or sun change.
Raw RGBA8 linear, row 0 at texture V=0. Direction U wraps toward +X from -Z.
Rows 0..608 are 29 X samples for each of 21 Z samples. RGBA = elevation
sines of far ridges, terrain, crown tops, corresponding tree bases.
Rows 609..992 are depth / 3.5 m, shore range / 16 m, sun and moon tree shade.
"""
from pathlib import Path
from math import atan2, hypot, sin, cos, sqrt, tau, floor, ceil
from struct import iter_unpack
from hashlib import sha256

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
W,H,NX,NZ = 512,384,29,21
X0,Z0,WX,WZ,Y = -170,-500,416,304,-3
SX,SZ = (W-1)/WX,(H-1)/WZ
TURN = W/tau


def district():
    high,rings,woods = set(),[],{}
    bottom=[None]*(W*H)
    def raster(a,b,c):
        # Match the Unity split at vertices 0 and 2. Sample texel centres.
        x,y,z=a
        i0=max(0,ceil((min(x,b[0],c[0])-X0)*SX))
        i1=min(W-1,floor((max(x,b[0],c[0])-X0)*SX))
        j0=max(0,ceil((min(z,b[2],c[2])-Z0)*SZ))
        j1=min(H-1,floor((max(z,b[2],c[2])-Z0)*SZ))
        u,v=b[0]-x,b[2]-z
        r,s=c[0]-x,c[2]-z
        det=u*s-r*v
        for j in range(j0,j1+1):
            dz=Z0+j/SZ-z
            for i in range(i0,i1+1):
                dx=X0+i/SX-x
                e=(dx*s-dz*r)/det
                f=(dz*u-dx*v)/det
                if e>=-1e-6 and f>=-1e-6 and e+f<=1.000001:
                    bottom[j*W+i]=Y-y-e*(b[1]-y)-f*(c[1]-y)
    with (ROOT/'Source'/'district.bin').open('rb') as src:
        def num():return int.from_bytes(src.read(4),'little')
        def label():return src.read(num()).decode('utf8')
        while src.peek(1):
            group=label()
            tier,flags,parts=num(),num(),num()
            for _ in range(parts):
                material=label()
                n=num()
                if tier or not group.startswith(('Terrace_','Woods_','Distant_Hida_ridges','Distant_Hida_slopes')):
                    src.seek(n*80,1)
                    continue
                for face in iter_unpack('<20f',src.read(n*80)):
                    a,b,c,d=[face[k:k+3] for k in (0,5,10,15)]
                    if group=='Distant_Hida_slopes':
                        # Oblique shoreline views can intersect a spur before
                        # the original crest. Leave bathymetry and trees intact.
                        high.update((a,b,c,d))
                    elif group.startswith('Distant'):
                        rings.append((c,d))
                    elif group.startswith('Terrace'):
                        high.update((a,b,c,d))
                        if a[2]<=Z0+WZ and max(a[0],b[0],c[0],d[0])>=X0 and min(a[0],b[0],c[0],d[0])<=X0+WX:
                            raster(a,b,c)
                            raster(a,c,d)
                    elif material in ('oakTree','cedarTree'):
                        x,z=(a[0]+d[0])*.5,(a[2]+d[2])*.5
                        r=.5*hypot(a[0]-d[0],a[2]-d[2])
                        h=b[1]-a[1]
                        oak=material=='oakTree'
                        woods[round(x,2),round(z,2)]=(x,z,b[1]-Y-.064*h,
                            a[1]-Y+h*(.218 if oak else .126),r*(.84 if oak else .62),oak)
    assert len(rings)==3000 and all(d is not None for d in bottom)
    # Include tall forest crests on upland slopes in the terrain silhouette.
    terrain=[(x,z,y-Y) for x,y,z in sorted(high) if y>Y+.07]
    trees=list(woods.values())
    terrain.extend((x,z,top) for x,z,top,base,r,oak in trees if base>28)
    print('Vertices, far edges, trees:',len(high),len(rings),len(trees),flush=True)
    return terrain,rings,trees,bottom


def radial(x,z,terrain,rings,trees):
    distant=[0.]*W
    hill=[0.]*W
    tree=[0.]*W
    base=[0.]*W
    # Intersect bin-centre bearings with the polyline, including across
    # U=0. Splatting only vertices can expose a lower ridge behind a peak.
    for (a,b,c),(d,e,f) in rings:
        dx,dz=a-x,c-z
        r0=atan2(dx,-dz)*TURN-.5
        r1=atan2(d-x,z-f)*TURN-.5
        if r1-r0>W/2:r1-=W
        elif r0-r1>W/2:r1+=W
        for j in range(ceil(min(r0,r1)),floor(max(r0,r1))+1):
            k=j%W
            u,v=sin((k+.5)/TURN),-cos((k+.5)/TURN)
            det=(d-a)*v-(f-c)*u
            if abs(det)<1.e-12:continue
            t=(dz*u-dx*v)/det
            length=(dx+t*(d-a))*u+(dz+t*(f-c))*v
            height=b-Y+t*(e-b)
            y=height/hypot(length,height)
            if y>distant[k]:distant[k]=y
    # Point splat the source terrain over its approximate angular footprint.
    # The river mouth remains open between banks.
    for a,c,h in terrain:
        dx,dz=a-x,c-z
        d2=dx*dx+dz*dz
        k=floor(atan2(dx,-dz)*TURN)
        val=h/sqrt(d2+h*h+.01)
        if val<=hill[k]*.968:continue
        if val>hill[k]:hill[k]=val
        if d2<208000:
            span=min(24,int(231/sqrt(d2+.03)+.49))
            for i in range(1,span+1):
                l,r=(k-i)%W,(k+i)%W
                if val>hill[l]:hill[l]=val
                if val>hill[r]:hill[r]=val
    for a,c,top,low,r,oak in trees:
        dx,dz=a-x,c-z
        d2=dx*dx+dz*dz
        if d2>470**2 or low>28 or top<=0:continue
        centre=atan2(dx,-dz)*TURN-.5
        span=max(.64,min(68,TURN*r/sqrt(d2+.12)))
        for j in range(ceil(centre-span),floor(centre+span)+1):
            t=abs(j-centre)/span
            h=top-(top-low)*(.29*t*t if oak else .64*t)
            val=h/sqrt(d2+h*h+.01)
            k=j%W
            if val>tree[k]:
                tree[k]=val
                base[k]=max(0,low)/sqrt(d2+low*low+.01)
    assert min(distant)>0
    return bytes(round(255*n) for p in zip(distant,hill,tree,base) for n in p)


def bank(trees,bottom):
    # Chamfer distance to dry land. The field also accounts for the actual
    # finite lake boundary at the south edge and the upstream mouth.
    d=[0. if h<=0 or ((k%W)/(W-1)*2-1)**2+((k//W)/(H-1)*2-1)**2>1 else 16. for k,h in enumerate(bottom)]
    dx,dz=1/SX,1/SZ
    diag=hypot(dx,dz)
    for k in range(W+1,len(d)-1):
        d[k]=min(d[k],d[k-1]+dx,d[k-W]+dz,d[k-W-1]+diag,d[k-W+1]+diag)
    for k in range(len(d)-W-2,0,-1):
        d[k]=min(d[k],d[k+1]+dx,d[k+W]+dz,d[k+W+1]+diag,d[k+W-1]+diag)
    def shade(sx,sy,sz):
        mask=[0.]*(W*H)
        for x,z,top,base,r,oak in trees:
            if abs(x-38)>285 or abs(z+348)>223 or base>24:continue
            for j in range(8):
                f=j/8
                h=base+(top-base)*f
                radius=r*(1-.66*f if not oak else 1-.84*(f-.49)**2)+.67
                u=(x-X0-h*sx/sy)*SX
                v=(z-Z0-h*sz/sy)*SZ
                for row in range(max(0,ceil(v-radius*SZ)),min(H,floor(v+radius*SZ)+1)):
                    for col in range(max(0,ceil(u-radius*SX)),min(W,floor(u+radius*SX)+1)):
                        k=row*W+col
                        shade=1-(((u-col)/SX)**2+((v-row)/SZ)**2)/(radius*radius)
                        mask[k]=max(mask[k],shade)
        return mask
    sun=shade(.47,.62,-.72)
    moon=shade(-.02526,.48022,-.87679)
    return bytes(round(max(0,min(1,n))*255) for h,dist,a,b in zip(bottom,d,sun,moon) for n in (h/3.5,dist/16,a,b))


def build():
    terrain,rings,trees,bottom=district()
    available=[]
    for j in range(NZ):
        for i in range(NX):
            k=round(j*(H-1)/(NZ-1))*W+round(i*(W-1)/(NX-1))
            p=(X0+i*WX/(NX-1),Z0+j*WZ/(NZ-1))
            if bottom[k]>.2:available.append(p)
    raw=bytearray()
    memo={}
    for j in range(NZ):
        for i in range(NX):
            x,z=X0+i*WX/(NX-1),Z0+j*WZ/(NZ-1)
            p=min(available,key=lambda a:(x-a[0])**2+(z-a[1])**2)
            if p not in memo:memo[p]=radial(*p,terrain,rings,trees)
            raw.extend(memo[p])
        if not j%5:print('Row',j,'of',NZ,'unique views',len(memo),flush=True)
    raw.extend(bank(trees,bottom))
    assert len(raw)==4*W*(NX*NZ+H)
    file=HERE/'Source'/'LakeHorizons.rgba'
    file.parent.mkdir(exist_ok=True)
    file.write_bytes(raw)
    print(file.name,len(raw),'bytes',sha256(raw).hexdigest(),flush=True)


if __name__=='__main__':
    build()
