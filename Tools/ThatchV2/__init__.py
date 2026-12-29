"""Close-up thatch details for the original gassho and yose plans.

Call dress(g, i, w, d, kind) once immediately after houses.house(...),
with the same Geo frame and before g.finish(). All coordinates in metres.
Only appends faces to existing material groups. No collisions or file I/O.
"""
from math import cos, sin, pi, dist, floor, sqrt
from random import Random
from struct import iter_unpack


def _sub(a,b):
    return a[0]-b[0],a[1]-b[1],a[2]-b[2]


def _offset(a,b,t):
    return a[0]+b[0]*t,a[1]+b[1]*t,a[2]+b[2]*t


def _lerp(a,b,t):
    return _offset(a,_sub(b,a),t)


def _normal(q):
    x,y,z=_sub(q[1],q[0])
    a,b,c=_sub(q[2],q[0])
    i,j,k=y*c-z*b,z*a-x*c,x*b-y*a
    length=max(1e-12,sqrt(i*i+j*j+k*k))
    return i/length,j/length,k/length


class _Skin:
    """Read the original triangulation, including course offsets and hip sag.
    Sample in local XZ using the same 0-2 diagonal as the Unity mesh writer.
    """
    def __init__(self,g,steep,depth):
        self.cells={}
        self.cuts=[]
        self.cap=None
        self.style='wood'
        cap_candidates=[]
        def point(x,y,z):
            x-=g.x
            z-=g.z
            return g.c*x-g.s*z,y-g.y,g.s*x+g.c*z
        for mat in ('thatch','straw','moss'):
            for record in iter_unpack('<20f',g.parts.get(mat,b'')):
                q=[point(*record[j:j+3]) for j in (0,5,10,15)]
                nx,ny,nz=_normal(q)
                if ny>.25:
                    self._add(q[0],q[1],q[2])
                    self._add(q[0],q[2],q[3])
                if ny>.999:
                    dx=max(p[0] for p in q)-min(p[0] for p in q)
                    if abs(dx-(.815 if steep else .824))<.001 and mat!='moss':
                        self.cap=(q[0][1],min(p[2] for p in q),max(p[2] for p in q))
                    if mat=='straw' and abs(dx-.591)<.001:
                        cap_candidates.append(('tie',q[0][1]))
                    if mat=='moss' and abs(dx-.92)<.001:
                        cap_candidates.append(('grass',q[0][1]))
                if g.lod or mat=='moss':
                    continue
                if not steep:
                    # UV band of the middle cut, between roll and soffit.
                    if abs(record[4]-.580)<.0001 and abs(record[9]-.739)<.0001:
                        self.cuts.append((q,(nx,ny,nz),False))
                    continue
                # On the steep house distinguish the irregular individual
                # end-grain faces from the two long, exposed gable verges.
                dz=max(p[2] for p in q)-min(p[2] for p in q)
                dy=max(p[1] for p in q)-min(p[1] for p in q)
                verge=abs(nz)>.999 and dy>5
                bundle=ny<-.7 and abs(dz-((depth+1.864)/25-.008))<.0005
                if not (verge or bundle):
                    continue
                for j in range(4):
                    a,b=q[j],q[(j+1)%4]
                    if b[1]-a[1]>.22 and dist(a,b)<.79:
                        self.cuts.append((q[j:]+q[:j],(nx,ny,nz),verge))
                        break
        if self.cap:
            for key,y in cap_candidates:
                if y>self.cap[0]:
                    self.style=key

    def _add(self,a,b,c):
        u,v=_sub(b,a),_sub(c,a)
        den=u[0]*v[2]-u[2]*v[0]
        if abs(den)<1.e-7:
            return
        tri=(a,u,v,1./den)
        for i in range(floor(min(a[0],b[0],c[0])),floor(max(a[0],b[0],c[0]))+1):
            for j in range(floor(min(a[2],b[2],c[2])),floor(max(a[2],b[2],c[2]))+1):
                self.cells.setdefault((i,j),[]).append(tri)

    def height(self,x,z):
        best=None
        for a,u,v,inv in self.cells.get((floor(x),floor(z)),()):
            dx,dz=x-a[0],z-a[2]
            i=(dx*v[2]-dz*v[0])*inv
            j=(u[0]*dz-u[2]*dx)*inv
            if i<-.0001 or j<-.0001 or i+j>1.0001:
                continue
            y=a[1]+i*u[1]+j*v[1]
            if best is None or y>best:
                best=y
        return best


def _strip(g,m,a,b,u,v,low,high):
    g.face(m,(a[low],a[high],b[high],b[low]),
           ((u,.07*low),(u,.07*high),(v,.07*high),(v,.07*low)))


def _cut(g,r,q,n,verge):
    # The lower wedge tucks back inside the bottom of each original bundle.
    # Outer profiles emerge at unequal intervals, so individual cuts can
    # share a ragged edge without repeating a line of rectangular end caps.
    a,b,c,d=q
    span=dist(a,d)
    pitch=r.uniform(.135,.212) if not verge else r.uniform(.19,.281)
    count=max(3,round(span/pitch))
    phase=r.uniform(0,2*pi)
    start=r.random()
    old=None
    for j in range(count+1):
        t=(j+(r.uniform(-.27,.27) if 0<j<count else 0))/count
        left=_lerp(a,d,t)
        right=_lerp(b,c,t)
        def point(h,extent):
            x,y,z=_offset(_lerp(left,right,h),n,extent)
            return x,max(y,2.025),z
        buried=j==0 or j==count
        bulge=-.013 if buried else r.uniform(.023,.083)+(.029 if verge else 0)
        sag=0 if buried else r.uniform(.02,.128)+.029*sin(8*t+phase)
        section=(point(.08,-.055),point(-sag,bulge*.71),
                 point(.218+r.uniform(-.09,.12),bulge),
                 point(r.uniform(.56,.945),-.024))
        u=start+t*span*.72
        if old:
            tint='thatch' if sin(t*9+phase)+r.uniform(-.7,.7)>.19 else 'straw'
            _strip(g,tint,old,section,last,u,0,1)
            _strip(g,tint,old,section,last,u,1,2)
            _strip(g,'thatch',old,section,last,u,2,3)
            if r.random()<.35:
                # Frayed teeth at the clipped ends. The first two vertices
                # follow an existing edge and the point inclines outwards.
                p=_lerp(old[1],section[1],.66)
                end=_offset(p,n,r.uniform(.012,.054))
                end=(end[0],max(2.012,end[1]-r.uniform(.03,.096)),end[2])
                g.quad(tint,end,_lerp(old[1],section[1],.53),
                       _lerp(old[1],section[1],.81),_lerp(old[1],section[1],.81))
        last,old=u,section


def _moss(g,skin,r,x,z,size,tail):
    # Clustered tapered cushions grow in small drainage furrows. Every
    # perimeter point follows the actual tile below, even across a hip.
    points=[]
    n=r.randrange(5,9)
    phase=r.random()*pi
    for j in range(n):
        a=phase-2*pi*(j+r.uniform(-.19,.19))/n
        s=size*r.uniform(.73,1.17)
        dx,dz=s*cos(a),s*sin(a)
        if tail[0]:
            dx*=1.67
        else:
            dz*=1.67
        u,v=x+dx,z+dz
        y=skin.height(u,v)
        if y is None:
            return
        points.append((u,y-r.uniform(.004,.018),v))
    y=skin.height(x,z)
    if y is None:
        return
    top=(x,y+r.uniform(.018,.048)+size*.13,z)
    for i,p in enumerate(points):
        q=points[(i+1)%n]
        g.quad('moss',top,p,q,q)


def _repair(g,skin,r,x,z,up,side,steep,index):
    # One short inserted course. The upslope end disappears beneath older
    # reeds, while the lower edge casts a shadow on the uncut surface.
    width=r.uniform(.62,1.23) if not index else r.uniform(.395,.834)
    length=r.uniform(.265,.583) if steep else r.uniform(.355,.733)
    lean=r.uniform(-.073,.073)
    depth=r.uniform(.052,.104)
    warm=r.random()<.57
    count=3 if g.lod else max(4,round(width/.134))
    previous=None
    base=r.uniform(.05,.61)
    for j in range(count+1):
        t=(j+(r.uniform(-.26,.26) if 0<j<count else 0))/count
        xx=x+(t-.5)*width*side[0]
        zz=z+(t-.5)*width*side[1]
        wear=r.uniform(-.037,.038)+lean*(t-.5)
        rise=depth*r.uniform(.69,1.16) if j not in (0,count) else -.014
        def under(s,lift):
            a,b=xx+s*up[0],zz+s*up[1]
            return a,skin.height(a,b)+lift,b
        profile=(under(wear,-.024),under(wear-.027,rise*.81),
                 under(length*.29+wear,rise),under(length+r.uniform(-.09,.085),-.029))
        u=base+t*width*.53
        if previous:
            tint='straw' if warm else 'thatch'
            _strip(g,tint,previous,profile,last,u,0,1)
            _strip(g,tint,previous,profile,last,u,1,2)
            _strip(g,'thatch',previous,profile,last,u,2,3)
        previous,last=profile,u


def _face(g,skin,seed,steep,sign,end,w,d):
    xspan=w*.5+.76
    span=d*.5+.932
    half=(skin.cap[2]-skin.cap[1]-.326)*.5
    up=(0,-sign) if end else (-sign,0)
    side=(-sign,0) if end else (0,sign)
    r=Random('%s:repair:%s:%s'%(seed,sign,end))
    def centre(t,k):
        if end:
            return -sign*k*xspan*t,d*.5+sign*(half+(span-half)*t)
        return sign*xspan*t,d*.5+sign*k*(span if steep else half+(span-half)*t)
    # Large patches occupy the same footprints at both LODs. Seed the
    # smaller fibres separately so changing tessellation cannot move them.
    for j in range(3 if steep else 2):
        x,z=centre(r.uniform(.46,.84),(-1 if j==0 else 1)*r.uniform(.155,.48))
        if not g.lod or not j:
            patch=Random('%s:reed:%s:%s:%s'%(seed,sign,end,j))
            _repair(g,skin,patch,x,z,up,side,steep,j)
    if g.lod:
        return
    # Asymmetric runs of weathering. One bank is wetter than its opposite.
    count=3+(sign==1)+(2 if steep else 0)
    for _ in range(count):
        t=r.uniform(.38,.84)
        x,z=centre(t,r.uniform(-.62,.62))
        size=r.uniform(.068,.167)
        steps=r.randrange(2,5)
        for k in range(steps):
            _moss(g,skin,r,x,z,size,up)
            x-=up[0]*size*r.uniform(1.,1.98)+side[0]*size*r.uniform(-.66,.66)
            z-=up[1]*size*r.uniform(1.,1.98)+side[1]*size*r.uniform(-.66,.66)
            size*=r.uniform(.45,.81)


def _ridge(g,skin,seed,steep):
    # Irregular tied splices at existing ridge joints. Avoid the original
    # transverse batten coordinates. No second ridge beam is inserted.
    top,a,b=skin.cap
    r=Random(str(seed)+'_ridge_dressing')
    if skin.style=='grass':
        # Small tufts rooting into the existing grass ridge. Blades are bent
        # triangles sharing a spine, rather than mirrored coplanar cards.
        for _ in range(round((b-a)*2.7)):
            x=r.uniform(-.36,.36)
            z=r.uniform(a+.11,b-.11)
            for j in range(r.randrange(3,7)):
                m=r.choice(('moss','green','leaves'))
                h=r.uniform(.093,.23)
                angle=r.uniform(0,2*pi)
                root=(x,top+.057,z)
                tip=(x+cos(angle)*h*.83,top+.075+h,z+sin(angle)*h*.83)
                mid=_lerp(root,tip,.46)
                mid=(mid[0],mid[1]+.029,mid[2])
                cross=(sin(angle)*.019,0,-cos(angle)*.019)
                g.quad(m,root,_offset(mid,cross,1.),tip,_offset(mid,cross,-1.))
        return
    if steep:
        count=8
        start,stop=a+.144,b-.144
        rim=.4075
        high=.062
    else:
        start,stop=a+.163,b-.163
        count=max(2,round((stop-start)/(.93 if skin.style=='tie' else 1.43)))
        rim=.412
        high=.154 if skin.style=='tie' else .026
    for k in range(count):
        z=start+(stop-start)*(k+r.uniform(.24,.77))/count
        if r.random()<.26:
            continue
        # A thin straw rope crosses the cap with tension and a little skew.
        # The folded trapezoid sits against (or is buried in) the cover.
        tilt=r.uniform(-.083,.083)
        for s in (-1,1):
            u=z+s*tilt
            v=r.uniform(.019,.037)
            a0=(s*(rim-.046),top-.33,u-s*.026)
            a1=(s*(rim+.018),top-.223,u)
            a2=(s*(rim+.027),top-.067,u+.029)
            a3=(s*.27,top+high-.016,u+.047)
            chain=(a0,a1,a2,a3) if s>0 else (a3,a2,a1,a0)
            for p,q in zip(chain,chain[1:]):
                g.quad('bamboo',p,q,_offset(q,(0,0,1),v),_offset(p,(0,0,1),v))
            if s<0:
                g.beam('straw',a1,(a1[0]-.039,a1[1]-.123,a1[2]+.041),.026,.021)


def dress(g,i,w,d,kind):
    """Append details to the current building mesh, preserving original seeds."""
    if kind not in ('gassho','yose') or g.lod>=2:
        return
    steep=kind=='gassho'
    skin=_Skin(g,steep,d)
    if not skin.cap:
        raise ValueError('ThatchV2 needs the host roof before Geo.finish()')
    if not g.lod:
        r=Random(str(i)+'_frayed_edge')
        import ReedV4
        for index,(q,n,verge) in enumerate(skin.cuts):
            if not ReedV4.edge(g,i,index,d,q,n,verge,steep):
                _cut(g,r,q,n,verge)
        _ridge(g,skin,i,steep)
    for sign in (-1,1):
        _face(g,skin,i,steep,sign,False,w,d)
        if not steep:
            _face(g,skin,i,False,sign,True,w,d)
