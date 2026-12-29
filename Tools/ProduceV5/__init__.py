"""Mizunose close market produce. Keep district.bin's XYZUV stride intact.

LOD0 Stall only. Solid uses vertex sRGB, not a texture. UV0 in the reserved
[1/128,1.25/128) x [1/256,1.25/256) rectangle carries exactly representable float32 fractions
to the editor, which restores normals and RGB before occlusion. A zero
normal code requests normal hard edges. Other props never use this code.
"""
from math import cos, sin, tau
from random import Random
from geo import add, mul, vec, unit, cross


def _rng(x, y, z):
    return Random(round(x*1e5)*73781 ^ round(y*1e5)*983 ^ round(z*1e5))


def _mix(a, b, t):
    return add(a, mul(vec(a, b), min(1., max(0., t))))


def _pack(g, rgb, normal=None):
    def bits(a, b, c):
        return ((a << 14) | (b << 7) | c) / 8388608.
    v = bits(*(min(127, max(0, round(k*.5))) for k in rgb))
    u = 0
    if normal:
        x,y,z = unit(normal)
        world = g.c*x+g.s*z, y, g.c*z-g.s*x
        u = bits(*(64+round(63*k) for k in world))
    return (1.+u)/128, (1.+v)/256


def _face(g, mat, a, b, c, d=None):
    vs = a,b,c,d or c
    g.face(mat, tuple(k[0] for k in vs), tuple(k[1] for k in vs))


def _basis(tilt):
    up = unit(tilt)
    across = unit(cross(up,(0,0,1) if abs(up[2])<.86 else (0,-1,0)))
    return across, up, cross(across,up)


def _shell(g, mat, org, up, profile, n, rgb, rng, flecks=0, wobble=.022):
    """A closed skin with pointed or inset poles and continuous ring lighting.
    Profile rows = elevation, radius, optional sideways offset in metres.
    """
    X,Y,Z = _basis(up)
    start = rng.uniform(0,tau)
    angles = [start+tau*i/n for i in range(n)]
    rings = []
    for k,(h,r,*off) in enumerate(profile):
        center = add(org,add(mul(Y,h),mul(X,off[0] if off else 0)))
        ring = []
        for a in angles:
            radius = r*(1+wobble*(sin(3*a+start)+.43*sin(5*a+k*.53)))
            ring.append(add(center,add(mul(X,radius*cos(a)),mul(Z,radius*sin(a)))))
        rings.append(ring)
    prev = []
    for k,ring in enumerate(rings):
        pole = k==0 or k==len(rings)-1
        row = []
        for i,p in enumerate(ring):
            if pole:
                normal = Y if k else mul(Y,-1)
            else:
                side = vec(ring[i-1],ring[(i+1)%n])
                rise = add(unit(vec(rings[k-1][i],p)),unit(vec(p,rings[k+1][i])))
                normal = cross(rise,side)
            row.append((p,_pack(g,rgb(k,start if pole else angles[i]),normal)))
        if k:
            for i in range(n):
                if k==1:
                    _face(g,mat,prev[i],row[i-1],row[i])
                elif pole:
                    _face(g,mat,row[i],prev[i],prev[i-1])
                else:
                    _face(g,mat,prev[i-1],row[i-1],row[i],prev[i])
        prev = row
    # Tiny lenticels / earth marks on real triangles, not a remote decal plane.
    for q in range(flecks):
        k = rng.randint(1,len(rings)-3)
        i = rng.randrange(n)
        a,b,c = rings[k][i-1],rings[k+1][i-1],rings[k+1][i]
        ab,ac = vec(a,b),vec(a,c)
        normal = unit(cross(ab,ac))
        m = add(add(a,mul(ab,rng.uniform(.18,.39))),mul(ac,rng.uniform(.21,.44)))
        m = add(m,mul(normal,.00045))
        e = mul(unit(ab),rng.uniform(.00095,.00225))
        f = mul(unit(cross(normal,e)),rng.uniform(.0007,.00155))
        uv = _pack(g,_mix(rgb(k,angles[i]),(99,65,40),.66),normal)
        _face(g,mat,(add(m,e),uv),(add(m,f),uv),(add(m,mul(add(e,f),-.76)),uv))
    return rings[-1][0]


def _leaf(g, base, tip, width, color, arch=.004):
    # A double-sided blade folded along a raised central vein.
    axis = unit(vec(base,tip))
    edge = mul(unit(cross(axis,(0,1,0) if abs(axis[1])<.92 else (0,0,1))),width)
    mid = add(_mix(base,tip,.51),(0,arch,0))
    a,b = (base,_pack(g,mul(color,1.23))),(tip,_pack(g,color))
    for sign in (-1,1):
        c = (add(mid,mul(edge,sign)),_pack(g,mul(color,.79)))
        _face(g,'leaves',a,b,c)
        _face(g,'leaves',a,c,b)


def _stick(g,mat,a,b,ra,rb,base,tip,n=4):
    X,Y,Z = _basis(vec(a,b))
    prev = None
    for i in range(n+1):
        t = tau*(i%n)/n
        normal = add(mul(X,cos(t)),mul(Z,sin(t)))
        v = (add(a,mul(normal,ra)),_pack(g,base,normal))
        w = (add(b,mul(normal,rb)),_pack(g,tip,normal))
        if prev:
            _face(g,mat,*prev,w,v)
            _face(g,mat,(b,_pack(g,tip,Y)),w,prev[1])
        prev = v,w

# Shape, stem recess and sun-facing colour vary independently. Japanese
# pears are broad and russet. The local red turnip fades into a pale root.
_KIND = {
 'apple':    ((-.96,-.59,.13,.71,.77),(.72,.99,.72),(139,36,36),(181,58,38),(224,158,70)),
 'tomato':   ((-.86,-.57,.03,.61,.69),(.76,1.,.76),(160,43,31),(204,67,39),(211,139,55)),
 'pear':     ((-.91,-.53,-.02,.62,.76),(.79,.99,.72),(158,122,56),(199,157,75),(202,183,107)),
 'radish':   ((-1.,-.55,.05,.62,.82),(.57,.96,.78),(124,36,49),(175,50,56),(184,89,81)),
 'eggplant': ((-1.4,-.93,-.28,.87,1.32),(.80,.92,.53),(44,29,45),(72,51,85),(99,80,109)),
 'cabbage':  ((-.94,-.52,.09,.64,.93),(.76,.95,.71),(95,134,59),(140,163,85),(202,210,132)),
}

def fruit(g,name,mat,cx,floor,cz,x,z,size,layer,i,j):
    rng = _rng(x,floor,z)
    u = rng.uniform
    mark = u(0,tau)
    # Keep independent local jitter, but seat upper fruit between its four
    # neighbours instead of scaling the entire pile height with one fruit.
    large = name in ('cabbage','radish')
    ref = .228/(3 if large else 4)
    s = ref*1.04 + .40*(size-ref)
    n = 10 if layer else 8
    if name=='mushroom':
        # Tilt the top layer into a supporting cap. Pale gills, curled rim.
        if layer:
            x += .031*(-1 if i%2 else 1)
            z += .028*(-1 if j%2 else 1)
        y = floor + (.080 if layer else -.003)
        mushroom(g,x,y,z,s,rng,layer)
        return
    heights,radii,shade,ripe,blush = _KIND[name]
    pitch = dict(apple=1.22,pear=1.15,radish=1.10,tomato=1.08,
                 cabbage=1.21,eggplant=1.86)[name]
    if name=='eggplant':
        x = cx + .91*(x-cx)
        z = cz + .91*(z-cz)
    up = unit((u(-.19,.19),1,u(-.21,.15)))
    y = floor - .003 - heights[0]*s*up[1] + layer*ref*pitch
    base = _mix(shade,ripe,u(.08,1.0))
    rows = list(zip(heights,(0,*radii,0)))
    if layer:
        # Smaller ring around the stalk socket avoids a pyramid silhouette.
        rows.insert(-1,((rows[-2][0]+rows[-1][0])*.5 + (.12 if name!='eggplant' else .07),
                        .39 if name!='eggplant' else .31))
    end = len(rows)-1
    def paint(k,a):
        t = k/end
        sun = (.5+.5*cos(a-mark))**2
        rgb = _mix(base,blush,.08+.35*sun*t)
        if name=='radish':
            rgb = _mix(rgb,(222,196,158),1.14-k*.81+.10*cos(a))
        elif name=='cabbage':
            rgb = _mix(rgb,blush,t*t*.81)
        elif name=='pear':
            rgb = _mix(rgb,(137,105,54),.14+.11*sin(5*a+mark))
        if k==end and name!='cabbage':
            rgb = _mix(rgb,(98,69,40),.49)
        return mul(rgb,.88+.13*min(1.,2*t)+.048*sin(3*a+mark+k*.42))
    marks = rng.randrange(2,6) if name=='pear' else rng.randrange(1,4) if name=='radish' else rng.randrange(2)
    profile = [(h*s,r*s) for h,r in rows]
    top = _shell(g,mat,(x,y,z),up,profile,n,paint,rng,marks,.037 if name=='tomato' else .023)
    green = _mix((57,84,39),(114,131,54),u(.12,.95))
    if name=='cabbage':
        # Cupped overlapping outer leaves with pale midribs.
        for l in range(3):
            a = mark+l*tau/3
            strips = []
            for k,(h,r,w) in enumerate(((-.79,.53,.28),(-.09,1.06,1.13),(.49,.975,.91),(.77,.72,.48))):
                row = []
                for q in (-1,0,1):
                    angle = a+w*q+k*.13
                    d = r*(1-.077*abs(q))+.014*l
                    p = (x+s*d*cos(angle), y+s*(h+q*.078*sin(l+2.3*k)), z+s*d*sin(angle))
                    row.append((p,_pack(g,_mix(base,(210,219,143),(.32 if q==0 else .025)+.059*k))))
                if strips:
                    for q in (0,1):
                        _face(g,'cabbage',strips[q],row[q],row[q+1],strips[q+1])
                strips = row
    elif name=='radish':
        for q in range(3 if layer else 2):
            a = mark+q*2.39
            mid = add(top,(s*.28*cos(a),s*u(.34,.52),s*.28*sin(a)))
            tip = add(mid,(s*.39*cos(a),s*u(.22,.54),s*.39*sin(a)))
            _stick(g,'green',top,mid,.0043,.003,(151,88,61),green,3)
            _leaf(g,mid,tip,.019,green,.009)
    elif name in ('tomato','eggplant'):
        thick = name=='eggplant'
        if thick: green = _mix(green, (50,34,46),.68)
        axis = add(mul(up,.194*s),(.003,.002,-.002))
        stalk = add(top,axis)
        r = .008 if thick else .0031
        _stick(g,'green',add(top,mul(axis,-.42)),stalk,r,r*.73,green,mul(green,1.26),3)
        for l in range(5):
            a = mark+l*tau/5
            reach = s*u(.46,.69)
            wing = (sin(a)*.008,0,-cos(a)*.008)
            tip = add(top,(reach*cos(a),s*(u(-.53,-.27) if thick else u(-.15,.08)),reach*sin(a)))
            center = add(top,mul(axis,.66))
            mid = add(_mix(center,tip,.39),(0,.006,0))
            a = center,_pack(g,green)
            b = tip,_pack(g,mul(green,1.19))
            edge = _pack(g,mul(green,.84))
            _face(g,'green',a,b,(add(mid,wing),edge))
            _face(g,'green',a,(add(mid,mul(wing,-1)),edge),b)
    else:
        stalk = add(top,(.009*cos(mark),u(.017,.025),.009*sin(mark)))
        _stick(g,'brown',top,stalk,.0036,.0027,(70,45,26),(131,91,53),3)
        if layer and rng.random()<.54:
            _leaf(g,_mix(top,stalk,.84),add(stalk,(.041*cos(mark),.007,.039*sin(mark))),.013,green)


def mushroom(g,x,y,z,s,rng,layer):
    t = rng.uniform(.071,.083)
    base = (x,y,z)
    up = unit((rng.uniform(-.24,.24),1,rng.uniform(-.17,.17)))
    top = add(base,mul(up,t))
    _stick(g,'paper',base,top,.019,.014,(185,159,128),(233,214,180),5)
    color = _mix((93,57,37),(147,95,51),rng.random())
    def paint(k,a):
        if k<2: return (204,173,130)
        return mul(color, .99+.092*cos(a*3)+.046*sin(5*a+k*.34))
    _shell(g,'brown',top,up,[(-.007,0),(-.012,s*.83),(-.005,s),(.021,s*.73),(.031,0)],
           9 if layer else 8,paint,rng,rng.randint(0,2),.034)


def carrot(g,x,y,z,i,j):
    rng = _rng(x,y,z)
    u = rng.uniform
    bend = u(-.012,.012)
    base = _mix((176,71,25),(220,108,36),rng.random())
    def paint(k,a):
        return _mix(mul(base,.99+.075*cos(a*3)+.035*sin(k+a)),(111,72,39),
                    max(.0,.68-.203*k)+.13*max(0,sin(k*.9+a*2)))
    p = [(d,r,bend*t) for d,r,t in ((-.203,0,1),(-.147,.011,.93),
          (-.027,.024,.47),(.077,.036,.09),(.124,.031,0),(.139,0,0))]
    root = _shell(g,'carrot',(x,y-.014-.009*j,z),(u(-.043,.043),.113,1),p,8,paint,rng,4)
    for q in (-1,1):
        tip = add(root,(q*.015,.026,.049))
        _stick(g,'leaves',root,tip,.005,.003,(113,129,58),(74,98,46),3)
        if j or i%2:
            _leaf(g,tip,add(tip,(q*.018,.038,.022)),.012,(82,108,51))


def greens(g,x,y,z,rng):
    # Consume market.stall's original 70 placement draws in the same order.
    local = _rng(x,y,z)
    u = local.uniform
    for i in range(5):
        px = x+(i-2)*.101
        for j in range(7):
            dx = rng.uniform(-.031,.031)
            dz = rng.uniform(-.025,.025)
            h = y+.012+.013*(j%3)
            a = (px+dx*.46,h,z-.197+dz)
            b = (px+dx*.86,h+.051,z-.068)
            c = (px+dx*1.32,h+u(.132,.177)+dz,z+.113+dz)
            tip = add(c,(u(-.031,.031),u(.024,.071),u(.026,.063)))
            shade = _mix((55,79,41),(118,141,69),local.random())
            _stick(g,'green',b,a,.006,.007,shade,(177,173,110),3)
            _stick(g,'leaves',b,c,.0062,.0038,mul(shade,1.19),shade,3)
            _leaf(g,c,tip,.014,shade,.013)
            for sign in (-1,1):
                base = _mix(b,c,.79)
                _leaf(g,base,add(c,(sign*.026,.011,.024)),.014,shade,.011)
        # Thin curved wrap, kept open at the underside.
        prev = None
        for k in range(10):
            a = -.43 + k*.44
            dx,dy = .039*cos(a),.035*sin(a)
            pair = [(px+dx,y+.063+dy+t*.44,z-.087+t-dy*.44) for t in (-.009,.009)]
            if prev:
                g.quad('bamboo',prev[1],prev[0],pair[0],pair[1])
            prev = pair


def basket(g,menu,x,y,z,h):
    # Rear shelf and suspended turnips in MarketV4 are visible at eye height.
    rng = _rng(x,y,z)
    if menu==3:
        mushroom(g,x,y,z,.056,rng,0)
        return
    key = ('tomato','red','lemon',None,None,None,'red','eggplant')[menu]
    color = dict(tomato=(180,58,37),red=(145,44,45),lemon=(192,154,80),eggplant=(61,46,74))[key]
    base = mul(color,rng.uniform(.89,1.14))
    top = _shell(g,key,(x,y+h,z),(rng.uniform(-.14,.14),1,.05),
                 [(-h,0),(-h*.58,.042),(.0,.055),(.62*h,.044),(.91*h,0)],
                 8,lambda k,a: mul(base,.92+k*.029+.054*cos(3*a)),rng)
    _leaf(g,top,add(top,(.031,.023,.025)),.011,(80,109,55))


def hanging(g,x,y,z):
    rng = _rng(x,y,z)
    tone = _mix((127,38,52),(177,59,51),rng.random())
    _shell(g,'red',(x,y,z),(0,1,0),
           [(-.044,0),(-.028,.021),(0,.039),(.025,.033),(.043,0)],
           8,lambda k,a: _mix(tone,(219,198,157),max(0,1-k*.54)),rng)


def dried(g,x,y,z,i):
    rng = _rng(x,y,z)
    tone = (178,141,80) if i==2 else _mix((92,57,37),(132,86,47),rng.random())
    up = unit((rng.uniform(-.14,.14),1,rng.uniform(-.16,.16)))
    _shell(g,'brown',(x,y,z),up,
           [(-.013,0),(-.012,.046),(-.004,.056),(.015,.041),(.023,0)],
           8,lambda k,a:(191,161,114) if k<2 else mul(tone,1+.084*sin(4*a)),rng,0,.051)
    _stick(g,'paper',(x,y,z),add((x,y,z),mul(up,-.037)),.012,.009,
           (171,132,88),(204,177,137),4)
