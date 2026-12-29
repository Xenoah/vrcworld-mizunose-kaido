"""Non-colliding, metric summit flora. No new materials or scene-wide RNG."""
from functools import lru_cache
from math import sin,cos,tau,floor,hypot
from random import Random
from geo import Geo,add,mul,vec,unit,cross


def terrain(road,landY):
    """Match valley.land's west 86 columns, 4 m rows and 0-2 diagonal."""
    @lru_cache(None)
    def stride(z):
        return (road(z)+475)/86
    @lru_cache(None)
    def y(i,z):
        return landY(-500+i*(road(z)+475)/86,z)
    def surface(x,z):
        z0=4*floor(z/4); z1=z0+4
        v=(z-z0)*.25
        a,b=stride(z0),stride(z1)
        i=floor((x+500)/(a+(b-a)*v))
        if not 0<=i<86:
            raise ValueError('summit detail outside western terrace')
        u=x+500-i*(a+(b-a)*v)
        if u<=v*b:
            dx=(y(i+1,z1)-y(i,z1))/b
            dz=(y(i,z1)-y(i,z0)-i*(b-a)*dx)*.25
        else:
            dx=(y(i+1,z0)-y(i,z0))/a
            dz=(y(i+1,z1)-y(i+1,z0)-(i+1)*(b-a)*dx)*.25
        h=y(i,z0)+dx*(x+500-i*a)+dz*(z-z0)
        return h,unit((-dx,1,-dz))
    return surface


def _dir(angle):
    return cos(angle),0,sin(angle)


def _twig(g,p,q,r,m='brown'):
    # A triangular open taper. Both ends join a parent twig or foliage.
    axis=unit(vec(p,q))
    side=unit(cross(axis,(0,0,1) if abs(axis[2])<.9 else (1,0,0)))
    up=cross(axis,side)
    ends=[]
    for i in range(3):
        a=i*tau/3
        n=add(mul(side,r*cos(a)),mul(up,r*sin(a)))
        ends.append((add(p,n),add(q,mul(n,.41))))
    for i in range(3):
        a,b=ends[i-1]; c,d=ends[i]
        g.quad(m,a,c,d,b)


def _flank(g,h,x,z,r,angle,seed,soil=False):
    rng=Random(seed); f=rng.uniform
    y,n=h(x,z)
    if n[1]<.74:return
    # Each toe is embedded in its own terrain triangle. Flatten the top of
    # a projecting ledge a little, retaining the fall of the ground below.
    main=_dir(angle); side=_dir(angle+tau*.25)
    count=6 if soil else 7
    mag=f(.044,.089) if soil else r*f(.42,.89)
    ratio=f(.48,.84)
    buried=[]; top=[]
    for i in range(count):
        a=(i+f(-.21,.21))*tau/count
        u=add(mul(main,r*cos(a)*f(.81,1.27)),mul(side,r*ratio*sin(a)*f(.9,1.18)))
        px,pz=x+u[0],z+u[2]
        base=h(px,pz)[0]
        buried.append((px,base-(.039 if soil else .18*r),pz))
        scale=f(.45,.72)
        tx,tz=x+u[0]*scale,z+u[2]*scale
        hh=h(tx,tz)[0]
        level=hh+mag*f(.66,.97) if soil else .64*hh+.36*y+mag*f(.62,.96)
        top.append((tx,level,tz))
    cap=(x,y+mag,z)
    for i in range(count):
        a,b=buried[i-1],buried[i]
        c,d=top[i-1],top[i]
        if g.lod:
            g.quad('rock',a,cap,b,b)
        else:
            g.quad('earth' if soil else 'rock',a,c,d,b)
            # Shade-facing moss follows individual top facets, with no
            # floating overlay or coplanar duplicate.
            mat='earth' if soil else 'moss' if sin(angle+i*tau/count)>.12 and f(0,1)<.83 else 'rock'
            g.quad(mat,c,cap,d,d)


def _grass(g,h,x,z,s,a):
    y,n=h(x,z)
    if n[1]<.72:return
    for j in range(1 if g.lod else 2):
        u=mul(_dir(a+j*1.495),s*.72)
        p=(x,y-.057,z)
        tip=add(p,add(mul(n,.19*s),(.07*s,.93*s,0)))
        g.quad('reed',add(p,mul(u,-1)),add(tip,mul(u,-1)),add(tip,u),add(p,u))


def _fan(g,p,a,span,rise,length,tile):
    # Use the existing 4x4 twig atlas with each root at local (.5,.045).
    side=_dir(a+tau*.25)
    base=tile%4; row=3-tile//4
    steps=(0,1) if g.lod else (0,.56,1)
    prev=None
    for t in steps:
        middle=add(p,add(mul(_dir(a),length*t),(0,rise*t+span*.35*t*(1-t),0)))
        wing=add(mul(side,span*.49),(0,span*.086*sin(a+t*2),0))
        pts=add(middle,mul(wing,-1)),add(middle,wing)
        v=(row+.04+.946*t)*.25
        uv=((base+.012)*.25,v),((base+.988)*.25,v)
        if prev:
            old,tex=prev
            g.face('leafTree',(old[0],pts[0],pts[1],old[1]),(tex[0],uv[0],uv[1],tex[1]))
        prev=pts,uv


def _shrub(g,h,x,z,s,seed):
    r=Random(seed); f=r.uniform
    y,n=h(x,z)
    if n[1]<.77:return
    p=(x,y-.069,z)
    phase=f(0,tau)
    start=r.choice((0,9,9,9))
    for j in range(4 if g.lod else 7):
        a=phase+2.39996*j+f(-.34,.34)
        line=mul(_dir(a),s*f(.14,.36))
        branch=add(p,add(line,(0,s*f(.24,.5),0)))
        if g.lod:
            _fan(g,p,a,.97*s,.74*s,.69*s,start+j%3)
        else:
            _twig(g,p,branch,s*.024)
            for k in (-1,1):
                _fan(g,branch,a+k*f(.37,.92),s*f(.42,.69),s*f(.13,.53),
                     s*f(.19,.53),start+r.randrange(3))


def _sasa(g,h,x,z,s,seed):
    # Short bamboo culms, alternating lanceolate leaves, pale undersides.
    r=Random(seed); f=r.uniform
    y,n=h(x,z)
    if n[1]<.74:return
    root=(x,y-.042,z); phase=f(0,tau)
    for j in range(3):
        a=phase+j*2.094+f(-.39,.39)
        stalk=add(mul(_dir(a),s*f(.12,.45)),(0,s*f(.62,1),0))
        _twig(g,root,add(root,stalk),.0078*s,'leaves')
        for k in range(5):
            heading=a+2.63*k+f(-.31,.31)
            p=add(root,mul(stalk,.42+.145*k))
            L=s*f(.184,.49)
            width=mul(_dir(heading+tau*.25),L*f(.067,.127))
            mid=add(p,add(mul(_dir(heading),.42*L),(0,L*f(.09,.36),0)))
            tip=add(p,add(mul(_dir(heading),L),(0,L*f(-.32,.14),0)))
            left=add(mid,mul(width,-1)); right=add(mid,width)
            g.quad(r.choice(('green','leaves','leaves','bamboo')),p,right,tip,left)
            g.quad('cabbage' if k==4 else 'leaves',p,left,tip,right)


def _bloom(g,h,x,z,s,seed):
    r=Random(seed); f=r.uniform
    for j in range(4):
        u,v=x+f(-.14,.14),z+f(-.14,.14)
        y=h(u,v)[0]
        tip=(u+f(-.05,.05),y+s*f(.13,.25),v+f(-.05,.05))
        _twig(g,(u,y-.028,v),tip,.0026,'leaves')
        for k in range(5):
            a=k*tau/5+j
            d=mul(_dir(a),s*.022)
            mid=add(tip,add(d,(0,.007,0)))
            side=mul(_dir(a+tau*.25),s*.011)
            g.quad('paper' if k%2 else 'cloth',tip,add(mid,side),add(mid,d),add(mid,mul(side,-1)))
        a,b,c=[add(tip,add(mul(_dir(k*tau/3),.010),(0,.008,0))) for k in (0,2,1)]
        g.quad('lemon',a,b,c,c)


def _snag(g,h,x,z,a):
    def point(d,e,dy):
        u=x+d*cos(a)-e*sin(a);v=z+d*sin(a)+e*cos(a)
        return u,h(u,v)[0]+dy,v
    root=point(-.55,0,-.05)
    joint=point(.16,.075,.094)
    _twig(g,root,joint,.041)
    _twig(g,joint,point(.88,.19,-.027),.026)
    _twig(g,joint,point(.47,-.29,.142),.017)

def dress(scene,road,landY):
    h=terrain(road,landY)
    deck=road(-104)-333
    def clear(x,z,rad):
        # Protect the complete walk, both handrails and the deck/switch.
        if abs(z+104)<2.04+rad:return False
        if abs(x-deck)<6.37+rad and -116.13-rad<z<-101.93+rad:return False
        return x<-70-rad and h(x,z)[1][1]>.74

    def clump(g,x,z,s,seed,bank):
        r=Random(seed); f=r.uniform
        a=f(0,tau)
        def scatter(rad):
            # Wind-stretched, uneven colonies rather than an even strip.
            d=f(-rad,rad);e=f(-.46,.46)*rad
            return x+d*cos(a)-e*sin(a),z+d*sin(a)+e*cos(a)
        if not g.lod and clear(x,z,1.39*s):
            _flank(g,h,x,z,s,a,seed+1,True)
        for i in range(5 if bank else 3):
            u,v=scatter(2.06*s)
            rad=f(.19,.54)*s if i else .75*s
            if (not g.lod or i<2) and clear(u,v,1.42*rad):
                _flank(g,h,u,v,rad,a+.43*i,seed+i+31)
        for i in range(3 if bank else 1):
            u,v=scatter(2.17*s)
            size=s*f(.54,1.12)
            if clear(u,v,1.42*size):
                _shrub(g,h,u,v,size,seed+131+i)
        for i in range(27 if bank else 18):
            u,v=scatter(3.25*s)
            size=f(.24,.715)*s
            angle=f(0,tau)
            if (not g.lod or i<9) and clear(u,v,1.09*size):
                _grass(g,h,u,v,size,angle)
        if g.lod:return
        for i in range(2 if bank else 3):
            u,v=scatter(1.97*s)
            size=s*f(.52,.92)
            if clear(u,v,size):
                _sasa(g,h,u,v,size,seed+221+i)
        if not bank and seed%5 in (0,1,3):
            u,v=scatter(1.76)
            if clear(u,v,.38):_bloom(g,h,u,v,.96,seed+348)
        if seed%3==1 and clear(x,z,1.09):
            _snag(g,h,x,z,a-.84)

    # First six groups follow the ascent. Three more break up the shoulder
    # below the lookout, well below the lake and cloud-bank sightlines.
    for i,cx in enumerate((-85,-123,-158,-201,-239,-321,-305,-284,-262)):
        bank=i>=6
        spots=[]
        rng=Random(5537+i*3571)
        f=rng.uniform
        if bank:
            centers=((-115,-123,-113,-126,-119),(-114,-125,-133,-116,-123),
                     (-121,-112,-136,-126,-115))[i-6]
            for k,cz in enumerate(centers):
                x=cx+(k-2)*3.74+f(-1.65,1.65)
                spots.append((x,cz+f(-1.68,1.68),f(1.2,1.92)))
        else:
            for j in range(4):
                side=1 if (i+j)%3==0 else -1
                spots.append((cx+(j-1.5)*4.48+f(-1.88,1.88),
                              -104+side*f(3.02,4.64),f(.72,1.12)))
        for lod in (0,1):
            g=Geo(scene,'Summit_%02d'%i,lod,2)
            for j,(x,z,s) in enumerate(spots):
                clump(g,x,z,s,75142+193*i+73*j,bank)
            # Small remnants on the rim between the last two stretches of trail.
            if i==7:clump(g,-291.5,-100.2,.93,43265,False)
            if i==8:clump(g,-270.8,-108.2,.89,45685,False)
            g.finish()
