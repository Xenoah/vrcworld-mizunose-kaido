"""Near-bank details in the existing Race mesh. World metres, Y up.

Call dress(g, old, fn, Y, side, b, e) once after the cover loop in valley.land.
No valley import, scene writes, collider changes, extra groups or shared RNG.
"""
from math import cos, sin, tau
from random import Random


def _covered(old,z):
    if old:
        return z%16 in (11,12,13) or min(abs(z+16),abs(z-84)) < 4
    return z%12 in (0,1,10,11) or 42<=z<46


def _active(old,z):
    # Leave the bridge and its slopes, cross-street and reversing bays intact.
    if 31 <= z < 41:
        return False
    if old:
        return -42 <= z < 144 and not (-21 <= z < -11 or 79 <= z < 89)
    return -144 <= z < 146 and not -109 <= z < -99


def _point(fn,Y,z,side):
    # Follow exactly the same one-metre chords as the brook and beam ends.
    x, h = fn(z)+side, Y(z)
    dx, dh = fn(z+1)-fn(z), Y(z+1)-h
    def p(u,t,v):
        return x+dx*t+u, h+dh*t+v, z+t
    return p


def _bank(g,p,old,far,r,special,z):
    # u is measured from the nearer edge of either kerb into the stream.
    # Both 134 mm beams remain fully in place below this thin facing.
    def point(u,t,v):
        return p(.8-u if far else u,t,v)
    def face(m,a,b,c,d):
        if far:
            g.quad(m,d,c,b,a)
        else:
            g.quad(m,a,b,c,d)
    def end(q,reverse):
        a,b,c,d,e,f,h = q
        for pts in ((a,b,c,d),(a,d,e,h)):
            g.quad('rock',*(pts[::-1] if reverse else pts))
        if reverse:
            g.quad('rock',h,f,e,e)
        else:
            g.quad('rock',h,e,f,f)
    def section():
        rise = r.uniform(.019,.026)
        toe = r.uniform(.132,.138)
        wet = r.uniform(-.131,-.088)
        return ((.005,.004),(.018,rise-.002),(.116,rise),
                (toe,r.uniform(-.012,-.002)),(toe+.001,wet),
                (toe+.003,-.18),(.071,-.18))
    def damp(a,b,left,right):
        # Follow the stone's inner profile, including the change in pitch
        # at the water stain. Keep the film against the actual stone face.
        def at(profile,v):
            i = 3 if v >= profile[4][1] else 4
            x,h = profile[i]
            u,k = profile[i+1]
            return x+(u-x)*(v-h)/(k-h)
        def spot(t,v):
            u = (1-t)*at(left,v)+t*at(right,v)+.0026
            return point(u,a+t*(b-a),v)
        start = r.uniform(.04,.28)
        span = r.uniform(.42,.69)
        crest = r.uniform(-.128,-.054)
        depths = [-.153,crest-.019,crest,max(-.154,crest-r.uniform(.008,.05)),-.155]
        for j in range(4):
            s,t = start+span*j/4,start+span*(j+1)/4
            face('moss' if j in (1,2) else 'green',
                 spot(s,depths[j]),spot(t,depths[j+1]),
                 spot(t,-.167),spot(s,-.167))
    # Recessed joint bed. Gap lines vary in width independently on each bank.
    face('rock',point(.119,.003,.008),point(.119,.997,.008),
         point(.119,.997,-.176),point(.119,.003,-.176))
    cuts = [0,1]
    if old and r.random() < .44:
        cuts = [0,r.uniform(.24,.36),r.uniform(.59,.76),1]
    elif old or r.random() < .89:
        cuts = [0,r.uniform(.36,.69),1]
    def joint(sign):
        if _covered(old,z+sign):
            return .021
        return .008+.003*sin(3.87*z+2.2*far+sign)
    for a,b in zip(cuts,cuts[1:]):
        a += r.uniform(.005,.011) if a else joint(-1)
        b -= r.uniform(.005,.011) if b<1 else joint(1)
        left,right = section(),section()
        q = [point(u,a,v) for u,v in left]
        w = [point(u,b,v) for u,v in right]
        stone = r.choice(('stone','rock','stone') if old else
                         ('rock','stone','rock','concrete'))
        for j in range(5):
            face(stone if j < 4 else 'rock',q[j],w[j],w[j+1],q[j+1])
        end(q,far)
        end(w,not far)
        if not special and r.random() < (.52 if old else .32):
            damp(a,b,left,right)


def _fringe(g,p,far,r):
    # Edge-rooted sedges and loose oval leaves, just above the sloping water.
    mid = r.uniform(.22,.78)
    def point(u,t,h):
        return p(.8-u if far else u,t,h)
    for i in range(r.randint(4,8)):
        t = mid+r.uniform(-.053,.053)
        u = r.uniform(.136,.15)
        w = r.uniform(.004,.009)
        reach = r.uniform(.027,.112)
        height = r.uniform(.066,.186)
        drift = r.uniform(-.092,.047)
        a,b = point(u,t-w,-.175),point(u,t+w,-.175)
        c,d = point(u+reach*.32,t+w+drift*.34,-.162+height*.69), \
              point(u+reach*.32,t-w+drift*.34,-.162+height*.69)
        e = point(u+reach,t+drift,-.162+height)
        mat = 'green' if i%3 else 'leaves'
        g.quad(mat,a,b,c,d)
        g.quad(mat,d,c,b,a)
        g.quad(mat,d,c,e,e)
        g.quad(mat,e,c,d,d)
    for i in range(3):
        t = mid-.147+i*.048
        u = .212+r.uniform(-.032,.055)
        w = r.uniform(.009,.022)
        a,b = point(u-w,t,-.16),point(u,t+w,-.16)
        c,d = point(u+w,t,-.16),point(u,t-w,-.16)
        g.quad('leaves' if i==1 else 'green',*((d,c,b,a) if far else (a,b,c,d)))


def _cover_end(g,fn,Y,z,side,sign,old,r):
    # Restrict the finish to the two exposed ends of a run of covers.
    # The 990 mm slab is centred on the half-station, with its top at .0285.
    # Its existing upper walking face and the full 1 m collider stay intact.
    t = z + (.995 if sign > 0 else .005)
    base = fn(z+(1 if sign>0 else 0))+side
    h = Y(z+.5)
    width = 5 if old else 3
    step = .754/width
    for i in range(width):
        a = base+.023+i*step+.003
        b = a+step-.006
        d = r.uniform(.011,.017)
        lip = h+r.uniform(.013,.018)
        def edge(x):
            return [(x,h+.0285,t),(x,lip,t+sign*d),
                    (x,h-.039,t+sign*d),(x,h-.051,t)]
        q,w = edge(a),edge(b)
        for j in range(3):
            pts = q[j],q[j+1],w[j+1],w[j]
            mat = ('wood' if j==1 else 'cedar') if old else ('rock' if j==1 else 'stone')
            g.quad(mat,*(pts if sign>0 else pts[::-1]))
        g.quad('wood' if old else 'rock',*(q[::-1] if sign>0 else q))
        g.quad('wood' if old else 'rock',*(w if sign>0 else w[::-1]))
    if old:
        # Narrow recesses suggest individual planks at the exposed edge.
        for i in range(1,width):
            x = base+.023+i*step
            g.box('brown',x,h+.0299,t-sign*.048,.004,.003,.092)
    else:
        # Dark casting recesses and lifting pins, flush with the old lid.
        for x in (base+.113,base+.687):
            g.box('black',x,h+.0292,t-sign*.063,.094,.0027,.022)
            g.box('tin',x,h+.0311,t-sign*.063,.01,.0027,.024)


def _mouth(g,p,old):
    # Geometry is recessed against the building-side wall only.
    def bar(m,u,t0,t1,v,w,d):
        g.beam(m,p(u,t0,v),p(u,t1,v),w,d)
    lo,hi = (.419,.581) if old else (.293,.707)
    g.quad('black',p(.652,lo,-.15),p(.652,hi,-.15),
           p(.652,hi,-.021),p(.652,lo,-.021))
    for t in (lo,hi):
        g.beam('wood' if old else 'rust',p(.653,t,-.155),p(.653,t,-.016),.064,.022)
    for v in (-.149,-.021):
        bar('wood' if old else 'tin',.65,lo-.012,hi+.012,v,.063,.016)
    if not old:
        for k in range(1,9):
            t = lo+(hi-lo)*k/9
            g.beam('tin' if k%3 else 'rust',p(.635,t,-.146),p(.635,t,-.028),.015,.013)
        for v in (-.071,-.11):
            bar('tin',.623,lo,hi,v,.01,.008)
        for t in (lo,hi):
            for y in (-.138,-.036):
                g.box('tin',*p(.617,t,y),.013,.011,.011)
        return
    # A short pegged timber feed, open on top, discharging toward the stream.
    g.beam('wood',p(.659,.5,-.067),p(.421,.5,-.093),.021,.118)
    for t in (.446,.554):
        g.beam('cedar',p(.656,t,-.046),p(.419,t,-.072),.056,.012)
        g.box('brown',*p(.473,t,-.048),.012,.025,.014)
    g.quad('brook',p(.422,.454,-.074),p(.422,.546,-.074),
           p(.651,.546,-.049),p(.651,.454,-.049))
    prev = (p(.422,.454,-.074),p(.422,.546,-.074))
    for u,span,v in ((.397,.039,-.081),(.374,.032,-.106),(.355,.025,-.165)):
        cur = p(u,.5-span,v),p(u,.5+span,v)
        g.quad('brook',prev[0],cur[0],cur[1],prev[1])
        prev = cur


def _tub(g,x,y,z,old,phase,flip):
    # Open staves, fine projecting hoops and the visible interior.
    n = 12
    def point(i,r,h):
        a = i*tau/n + phase
        return x+r*cos(a),y+h,z+r*sin(a)
    for i in range(n):
        m = 'cedar' if (i+phase)%3<1 else 'wood'
        g.quad(m,point(i,.091,0),point(i,.108,.164),
               point(i+1,.108,.164),point(i+1,.091,0))
        g.quad('cedar',point(i,.108,.164),point(i,.096,.164),
               point(i+1,.096,.164),point(i+1,.108,.164))
        g.quad('wood',point(i,.096,.164),point(i,.087,.063),
               point(i+1,.087,.063),point(i+1,.096,.164))
        g.quad('brook',(x,y+.091,z),point(i+1,.091,.091),
               point(i,.091,.091),point(i,.091,.091))
        for h in (.022,.127):
            ra = .094+h*.106
            g.quad('bamboo' if old else 'tin', point(i,ra,h),point(i,ra+.001,.014+h),
                   point(i+1,ra+.001,h+.014),point(i+1,ra,h))
    # Bamboo scoop laid across the lip.
    g.beam('bamboo',(x-.072,y+.170,z+.055*flip),(x+.053,y+.170,z-.183*flip),.013)
    g.cyl('cedar',x-.057,y+.194,z+.033*flip,.044,.043,9)
    g.cyl('brown',x-.057,y+.217,z+.033*flip,.036,.005,9)


def _wash(g,p,old,r):
    # Half-width cantilever over the race. The supports sit inside the far
    # kerb. Follow its shear in plan, but keep the work surface level.
    x,h,z = p(.598,.5,.075)
    dx = p(0,1,0)[0]-p(0,0,0)[0]
    for t in (.263,.737):
        a = p(.726,t,.015)
        g.beam('wood',a,(a[0],h-.015,a[2]),.031)
        g.beam('wood',p(.684,t,-.104),(a[0]-.242,h-.031,a[2]),.028)
        g.box('wood',a[0]-.124,h-.036,a[2],.298,.031,.031)
    for i in range(4):
        u = .466+i*.088
        g.block('wood' if i%3 else 'cedar',(x+u-.598,h-.012,z),
                (.083,0,0),(0,.024,0),(dx*.612,0,.612))
    flip = r.choice((-1,1))
    _tub(g,x+dx*.049*flip,h,z+.049*flip,old,r.uniform(0,2),flip)
    stripe = r.choice(('indigo','indigo','brown') if old else ('blue','green','indigo'))
    # A rinsing rag turns over the edge. A brush rests on its wooden back.
    def corner(t,u,v):
        return x+dx*t*flip+u,h+v,z+t*flip
    for i in range(4):
        def edge(k):
            t = -.242+.036*k
            return (corner(t,-.039,.0015),corner(t,-.177,.0015),
                    corner(t,-.187,-.061-.009*cos(k)),
                    corner(t,-.203-.01*sin(k),-.126-.011*cos(k*1.6)))
        a,b = edge(i),edge(i+1)
        for j in range(3):
            q = a[j],a[j+1],b[j+1],b[j]
            key = stripe if i==1 else 'cloth'
            g.quad(key,*q)
            g.quad(key,*q[::-1])
    g.box('brown',*corner(-.219,.078,.017),.065,.034,.102)
    g.box('bamboo',*corner(-.219,.078,.042),.057,.018,.091)
    for k in range(4):
        g.box('bamboo',*corner(-.254+.023*k,.078,.057),.052,.016,.014)


# One-metre open stations, sparse around entrances, the bus stop and bridge.
_GRATES = frozenset((-138,-115,-91,-78,-67,-53,-42,-33,-17,-6,7,29,
                     54,78,93,104,126,137))
_SPOUTS = frozenset((-39,-25,-8,8,22,54,73,99,122,135))
_WASH = (frozenset((-123,-89,-56,-30,18,65,115)),
         frozenset((-30,1,18,46,68,102,133)))


def dress(g,old,fn,Y,side,b,e):
    """Extend only visible lengths of the existing road-side race."""
    outlets = _SPOUTS if old else _GRATES
    for z in range(b,e):
        if not _active(old,z):
            continue
        rng = Random(427501 + z*109 + 7427*int(old))
        if _covered(old,z):
            for sign in (-1,1):
                if not _covered(old,z+sign) and _active(old,z+sign):
                    _cover_end(g,fn,Y,z,side,sign,old,rng)
            continue
        p = _point(fn,Y,z,side)
        special = z in outlets or z in _WASH[old]
        for far in (False,True):
            _bank(g,p,old,far,rng,far and special,z)
        if z in outlets:
            _mouth(g,p,old)
        elif z in _WASH[old]:
            _wash(g,p,old,rng)
        if not special and rng.random() < (.34 if old else .20):
            _fringe(g,p,rng.random() < .68,rng)
