"""Curved, branching foliage fans for authored near gardens only, metres Y up.

The painted stem starts at tile position (.5,.045). Attach it to the end of
a tapered twig. All UVs stay inside that tile including on the curled rim.
"""
from math import cos, sin, pi
from random import Random
from geo import add, mul, unit, cross

START = {'keyaki':0, 'momiji':3, 'matsu':6, 'satsuki':9, 'yanagi':12}


def _fan(g, origin, angle, radius, rise, span, twist, bow, tile, rng):
    # A folded, cambered compound branch. Each row turns around the curved
    # centreline. A twig points along local V; the wind weight follows it.
    step = (radius*cos(angle),rise,radius*sin(angle))
    axis = unit(step)
    side = (-sin(angle),0,cos(angle))
    up = cross(side,axis)
    curl = rng.uniform(.07,.21)*span
    torsion = rng.uniform(-.33,.33)
    skew = rng.uniform(-.13,.13)*span
    uvx = tile%4
    uvy = 3-tile//4
    mirror = rng.choice((-1,1))
    last = None
    for t in (0,.357,.714,1):
        arc = 4*t*(1-t)
        middle = add(add(origin,mul(step,t)),add(mul(up,bow*arc),mul(side,skew*arc)))
        theta = twist+torsion*t
        u = add(mul(side,cos(theta)),mul(up,sin(theta)))
        n = cross(u,axis)
        row = []
        for j in (-1,0,1):
            point = add(middle,add(mul(u,j*span*.489),mul(n,-curl*abs(j)*(.65+.35*t))))
            uv = ((uvx+.5+.489*j*mirror)*.25,(uvy+.04+.946*t)*.25)
            row.append((point,uv))
        if last:
            for k in (0,1):
                quad = (last[k],row[k],row[k+1],last[k+1])
                p,uv = zip(*quad)
                g.face('leafTree',p,uv)
        last = row


def flush(g, origin, heading, width, thick, seed, kind, limb, apical=False):
    """Fork out from the existing bough without changing its random stream."""
    assert g.lod == 0
    rng = Random(seed)
    f = rng.uniform
    bush = kind=='satsuki'
    pine = kind=='matsu'
    count = 3 if bush else 4
    rake = {'keyaki':.13,'momiji':.014,'matsu':.11,'satsuki':.134,'yanagi':-.162}[kind]
    phase = f(-.54,.54)
    for n in range(count):
        a = heading+phase+(n-(count-1)*.5)*(1.76 if bush else 1.47)+f(-.24,.24)
        lateral = width*f(.203,.347)
        slope = (.41 if apical else rake)+.596*sin(1.76*n+phase)
        node = add(origin,(lateral*cos(a),thick*slope*.305,lateral*sin(a)))
        limb(g,origin,node,.0116 if not bush else .008,.0031,3)
        for side in (-1,1):
            angle = a+side*f(.24,.82)
            length = width*f(.55,.846)
            rise = thick*(slope*.697+side*f(.168,.473))
            span = width*f(.754,1.053)
            roll = side*f(.27,.732 if pine else 1.21)
            if pine:rise*=.812
            _fan(g,node,angle,length,rise,span,roll,thick*f(.083,.234),
                 START[kind]+rng.randrange(3),rng)


def pendant(g, end, angle, k, w, drop, seed, limb):
    """Willow whips split into two light trailing fronds."""
    rng=Random(seed)
    a=angle+k*.67
    joint=add(end,(cos(a)*.29,-drop*.132,sin(a)*.29))
    limb(g,end,joint,.011,.004,3)
    for sign in (-1,1):
        _fan(g,joint,a+sign*.67,.153,-drop*rng.uniform(.684,.904),
             w*rng.uniform(1.37,1.83),sign*.56,.117,15 if sign==1 else 12+rng.randrange(3),rng)
