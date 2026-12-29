"""Hand-sited trees on the two kaido, stepped alleys and river banks.

Local X faces the opening, Y is up. Geometry is in metres. Use the canopy
cutout's peripheral foliage islands, retaining their leaf silhouettes and
UV-driven wind response, rather than repeating a complete tree per bough.
"""
from math import atan, cos, degrees, dist, pi, sin, tau
from random import Random
from geo import Geo, add, mul, vec, unit, cross


def _limb(g, a, b, base, tip, n):
    # Open taper. The first ring is buried a little into the parent limb.
    axis = unit(vec(a, b))
    u = unit(cross(axis, (0,0,1) if abs(axis[2]) < .9 else (1,0,0)))
    v = cross(axis, u)
    a = add(a, mul(axis, -.42*base))
    h, w = dist(a,b)*.5, pi*(base+tip)*.5
    def ring(i):
        theta = tau*(i % n)/n
        d = add(mul(u,cos(theta)),mul(v,sin(theta)))
        return add(a,mul(d,base)), add(b,mul(d,tip))
    p,q = ring(0)
    for i in range(n):
        r,s = ring(i+1)
        left,right = w*i/n,w*(i+1)/n
        g.face('bark',(p,r,s,q),((left,0),(right,0),(right,h),(left,h)))
        p,q = r,s


# Leaf islands at left and right of the source crown. UVs exclude the trunk.
_ISLANDS = (
    ((.18,.485), ((.006,.24),(.22,.247),(.256,.33),(.355,.39),
                  (.379,.621),(.285,.698),(.091,.712),(.006,.649))),
    ((.814,.58), ((.698,.333),(.873,.299),(.998,.366),(.998,.757),
                  (.951,.859),(.772,.885),(.629,.774),(.608,.553)))
)


def _spray(g, pos, angle, width, height, tilt, seed, drape=False):
    # Cup a leaf cluster around its terminal twig. Inclined surfaces keep
    # crowns full from the terrace above as well as from directly underneath.
    mid, ring = _ISLANDS[seed % 2]
    u = (cos(angle),0,sin(angle))
    v = (-sin(angle)*cos(tilt),sin(tilt),cos(angle)*cos(tilt))
    normal = cross(v,u)
    depth = (.09 if drape else .23)*width
    def point(uv):
        x = (uv[0]-mid[0])*5.27
        y = (uv[1]-mid[1])*(4.15 if seed%2 == 0 else 3.62)
        return add(pos,add(mul(u,width*x),mul(v,height*y)))
    if g.lod:
        (x,y) = mid
        sy = .22 if seed%2 == 0 else .255
        uv = ((x-.171,y-sy),(x-.171,y+sy),(x+.171,y+sy),(x+.171,y-sy))
        g.face('oakTree',tuple(map(point,uv)),uv)
        return
    c = add(pos,mul(normal,depth))
    for j,b in enumerate(ring):
        a = ring[j-1]
        g.face('oakTree',(point(b),point(a),c,c),(b,a,mid,mid))


def _tip(g, p, a, length, down, shade):
    # Two-sided, narrow folded lanceolate leaves and bud tips on the rim.
    d = (length*cos(a),down,length*sin(a))
    q = add(p,d)
    m = add(add(p,mul(d,.42)),(0,length*.13,0))
    edge = mul((-sin(a),0,cos(a)), .148*dist(p,q))
    r,s = add(m,edge),add(m,mul(edge,-1))
    g.quad(shade,p,r,q,s)
    g.quad(shade,p,s,q,r)


def _tree(g, seed, kind, clear, crown, radius, lean, lateral=1.0):
    # A vase-shaped keyaki, wide momiji, layered garden pine or bank willow.
    # Keep the random draws identical for every tier, including omitted twigs.
    r = Random(seed)
    willow, pine = kind == 'yanagi', kind == 'matsu'
    stem = .044+.015*(clear+crown)+(.044 if willow else 0)
    bend = r.uniform(-.13,.13)
    p = (0,-.42,0)
    fork = (lean*.42,clear*.92,bend)
    top = (lean,clear+crown*.92,bend*.45)
    if g.lod == 2:
        _limb(g,p,fork,stem,.58*stem,3)
        _limb(g,fork,top,.61*stem,.022,3)
    else:
        path = [p,(0,.11,0),(-.041,clear*.43,-bend*.36),fork,
                (lean*.81,clear+crown*.39,bend*1.41),top]
        thick = (1.38,1.19,.87,.73,.47,.06)
        for j in range(5):
            _limb(g,path[j],path[j+1],stem*thick[j],stem*thick[j+1],4 if g.lod else 7)
        if not g.lod:
            g.hit(0,.82,0,1.8*stem,1.89,1.8*stem)
            for j in range(4):
                a = seed+j*1.57
                _limb(g,(0,.265,0),(stem*2.65*cos(a),-.094,stem*2.65*sin(a)),stem*.66,.021,3)
    phase = r.uniform(-pi,pi)
    spread = .38 if pine else .67 if kind=='momiji' else .88
    for i in range(6):
        f = i/5
        a = phase+2.4*i+r.uniform(-.23,.23)
        d = radius*r.uniform(.75,1.06)*(1-.37*f)
        start = add(fork,mul(vec(fork,(lean*.81,clear+crown*.39,bend*1.41)),f))
        h = clear+crown*(.22+.59*f)
        elbow = (start[0]+cos(a)*d*.37, h-crown*(.11 if pine else .202),
                 start[2]+sin(a)*d*.43*lateral)
        end = (lean+d*cos(a), h, bend+d*sin(a)*lateral)
        if g.lod == 0:
            _limb(g,start,elbow,stem*(.48-.18*f),stem*.244,4)
            _limb(g,elbow,end,stem*.29,.014,4)
        elif g.lod == 1:
            _limb(g,start,end,stem*.41,.018,3)
        size = radius*(.56-.087*f)
        for j in (-1,0,1):
            heading = a+j*r.uniform(.67,1.27)
            width = size*r.uniform(.86,1.14)
            thick = min(width*spread,crown*(.16 if pine else .253))
            tilt = r.uniform(.34,1.21)
            if j:
                p = (elbow[0]+d*cos(heading)*.47,h+r.uniform(-.04,.116)*crown,
                     elbow[2]+d*sin(heading)*.51*lateral)
                if not g.lod:
                    _limb(g,elbow,p,stem*.183,.011,3)
            else:
                p = end
            if not g.lod or (g.lod==1 and j>=0) or (g.lod==2 and j==0):
                # The lowest rim stays clear of the uphill side of steep lanes.
                fac = (1,1.19,1.34 if i else 1.10)[g.lod]
                _spray(g,p,heading+pi/2,width*fac,thick*fac,tilt,seed+i+j)
                if not g.lod or (g.lod==1 and not j):
                    _spray(g,p,heading-.13,width*.86,thick*1.17,1.31,seed+i-j+1)
            if not g.lod:
                for k in (-1,1):
                    tip = add(p,(-k*width*.83*sin(heading),.012,k*width*.83*cos(heading)))
                    _tip(g,tip,heading+k*.8,.128,-.043,('leaves','green','leaves','cabbage')[(seed+i+j+k)%4])
        if willow:
            # Weeping terminal sprays descend from the outer branches.
            for k in (-1,0,1):
                drop = r.uniform(.88,1.98)
                w = r.uniform(.118,.221)
                strand = add(end,(cos(a)*.27-k*.31*sin(a),-drop*.39,sin(a)*.27+k*.31*cos(a)))
                if g.lod < 2 or k==0:
                    _spray(g,strand,a+1.51+k*.47,w*(1.4 if g.lod else 1),drop*.58,1.73,seed+i+k,True)
                if not g.lod:
                    _limb(g,end,add(strand,(0,.09,0)),.019,.005,3)
                    for j in range(3):
                        leaf = add(strand,(0,-drop*(.26+j*.134),0))
                        _tip(g,leaf,a+j*2.41,.082,-.233,'green' if j else 'leaves')
    for j in range(3 if not g.lod else 2):
        _spray(g,top,phase+1.93*j,radius*.57,crown*(.145 if pine else .243),.27+j*.59,seed+j)


def _shrub(g, seed, radius):
    # Mounded clipped azaleas, a scattering of new leaves below the crown.
    if g.lod == 2:
        return
    r = Random(seed)
    for j in range(4):
        a = seed+2.4*j
        y = radius*r.uniform(.63,.93)
        d = radius*(.51 if j else .04)
        p = (d*cos(a),y,d*sin(a))
        if not g.lod:
            _limb(g,(0,-.145,0),p,.031,.009,3)
        for i in range(2):
            _spray(g,p,a+i*1.69,radius*.678,radius*.616,.689+i*.713,seed+j+i)
    if not g.lod:
        for j in range(9):
            a = j*2.4+seed
            p = (.79*radius*cos(a),.8*radius,.79*radius*sin(a))
            _tip(g,p,a,.135,r.uniform(-.029,.151),('leaves','green','cabbage')[j%3])


def dress(S, road, grade, landY, river, edo):
    """Emit independent spatial LOD groups. Keep paths and entries clear."""
    groups = {}
    def plant(group, x, z, yaw, kind, *dimensions):
        groups.setdefault(group,[]).append((x,landY(x,z),z,yaw,kind,dimensions))

    # Alternate setbacks at the gaps between lots. On the market side leave
    # the lower 3.4 m bare above the awnings. Smaller trees on the millrace
    # shoulder sit below the service lines, before the high lantern of a pair.
    stations = (
        ('Asa', -54.16,-5.93,'keyaki',3.91,2.58,1.56,1.03),
        ('Asa', -53.98, 4.99,'matsu', 2.77,1.73, .84, .19),
        ('Mizu',-30.53,-5.88,'momiji',3.99,2.24,1.48,1.16),
        ('Mizu',-30.01, 5.09,'momiji',3.19,1.53, .87, .24),
        ('Saka', -6.01, 4.95,'matsu', 2.69,1.82, .91, .23),
        ('Saka',  5.48,-5.99,'keyaki',4.01,2.66,1.58, .97),
        ('Yado', 65.91, 5.12,'momiji',3.03,1.65, .91, .24),
        ('Kura',113.81,-5.39,'matsu', 3.22,2.07,1.21, .62),
        ('EdoA',-11.08,-4.93,'matsu', 3.08,2.32,1.27, .56),
        ('EdoA',  4.98, 5.12,'momiji',3.22,2.19,1.34, .49),
        ('EdoB', 20.47,-5.42,'keyaki',3.47,2.68,1.53, .61),
    )
    for group,z,offset,kind,clear,h,r,lean in stations:
        fn = edo if group.startswith('Edo') else road
        side = 1 if offset>0 else -1
        yaw = degrees(atan(fn(z+.5)-fn(z-.5)))+(180 if side==1 else 0)
        plant(group,fn(z)+offset,z,yaw,kind,clear,h,r,lean)
        # Keep the narrow west market loading strip clear of underplanting.
        if offset>0 or group.startswith('Edo') or group=='Kura':
            dz = -.63 if side>0 else .74
            plant(group,fn(z+dz)+offset+.072*side,z+dz,yaw,'azalea',.396)
    for group,z,offset,r in (
        ('Asa',-41.95,4.91,.47),('Mizu',-18.38,5.09,.465),
        ('Saka',17.86,4.89,.431),('Yado',66.62,5.035,.48),
        ('Kura',113.24,-5.16,.473),('Kura',114.06,5.03,.491)):
        plant(group,road(z)+offset,z,0,'azalea',r)

    # The cross alleys climb at 35 percent. Sample height for each root,
    # independently of the adjacent step, to keep the stone parapet readable.
    for z,distances in ((0,(25.8,33.67,42.32)),(84,(29.38,40.76))):
        for i,d in enumerate(distances):
            side = 1 if (i+z//84)%2 else -1
            x = road(z)-d
            group = 'Ishi'+str(z)
            kind = ('momiji','matsu','keyaki')[i]
            plant(group,x,z+side*(2.76+.22*i),90*side,kind,
                  3.67,2.38+.21*i,1.41+.14*i,.49)
            plant(group,x+1.18,z+side*2.32,0,'azalea',.618)
            if i==0:
                plant(group,x-2.21,z-side*2.34,0,'azalea',.575)
        k = z+7.22
        plant(group,road(k)-55.22,k,0,'keyaki',3.67,2.78,1.52,.53)
    # Asymmetric weeping silhouettes outside the ends of the rail.
    for sign in (-1,1):
        group = 'Kishi'+str(sign)
        x = river(36)+sign*18.85
        z = 36-sign*4.76
        plant(group,x,z,-90*sign,'yanagi',
              4.87,3.22,2.02,-.25 if sign<0 else -.17,1.12)
        for dx,dz,r in ((.7,3.78,.734),(-1.26,4.48,.681),(-2.33,-4.37,.65),(.16,-3.74,.76)):
            plant(group,x+sign*dx,36+dz,0,'azalea',r)

    for group, plants in groups.items():
        for tier in (0,1,2):
            g = Geo(S,'Garden_'+group,tier,2)
            for i,(x,y,z,yaw,kind,args) in enumerate(plants):
                g.frame(x,y,z,yaw)
                seed = 37117+int(x*1543)+int(z*429)+i*193
                if kind == 'azalea':
                    _shrub(g,seed,*args)
                else:
                    _tree(g,seed,kind,*args)
            g.finish()

