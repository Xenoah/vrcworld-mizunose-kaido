"""LOD0 replacement trim for the street-facing thatched eaves and drying racks.

Use with the accompanying reed.patch. ThatchV2 still measures the original
cut polygons and handles ridge dressing, leeward cuts, moss and repairs.
No scene, collider, global RNG, third-party data or material additions.
"""
from math import cos, sin, tau, dist
from random import Random


def _lerp(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))


def _ribbon(g,left,right,uv0,uv1):
    for k in range(3):
        g.face('thatch',
               (left[k],left[k+1],right[k+1],right[k]),
               (uv0[k],uv0[k+1],uv1[k+1],uv1[k]))


def _fibre(g,r,base,end,n,downhill,verge,t):
    """Tapered reed splinters rooted directly on the new broken edge."""
    w = dist(base,end)
    if w < .026:
        return
    half = min(.12,r.uniform(.0031,.0084)/w)
    a = _lerp(base,end,t-half)
    b = _lerp(base,end,t+half)
    root = _lerp(a,b,.43)
    length = r.uniform(.036,.119)
    # Feed along the rake on the gable. At the drip line carry the reed
    # beyond the cut, then let the projecting tip sag under its own weight.
    slip = length*r.uniform(.45,.79) if verge else r.uniform(-.019,.019)
    out = length*(.32 if verge else .77)
    fall = length*(.38 if verge else r.uniform(.43,.83))
    x,y,z = (root[j]+n[j]*out+downhill[j]*slip for j in range(3))
    p = x,max(2.018,y-fall),z
    mat = 'straw' if r.random() < .38 else 'thatch'
    uv = ((.176,.485),(.19,.485),(.182,.368),(.182,.368))
    g.face(mat,(a,b,p,p),uv)
    g.face(mat,(b,a,p,p),(uv[1],uv[0],uv[2],uv[2]))


def edge(g,seed,index,d,q,n,verge,steep):
    """True means this face has already received its close treatment."""
    a,b,c,e = q
    if g.lod or min(a[2],e[2]) > d*.26:
        return False
    span = dist(a,e)
    r = Random('cut4:%s:%s'%(seed,index))
    count = max(3,round(span/(.177 if verge else .126)))
    forward = 1 if e[1] < a[1] else -1
    downhill = tuple((e[k]-a[k])*forward/span for k in range(3))
    phase = r.random()*tau
    # 436 longitudinal fibres per texture repeat. Use real lengths for
    # both axes; on the sloping gable the two grain directions must swap.
    u0,v0 = r.random(),r.random()
    worn = .5+.5*sin(seed*1.753+index*.15)
    previous = last = None
    for j in range(count+1):
        t = (j+(r.uniform(-.215,.215) if 0<j<count else 0))/count
        if verge:
            # More sections at the accessible ends than high against the sky.
            t = t**1.31 if forward < 0 else 1-(1-t)**1.31
        bottom,top = _lerp(a,e,t),_lerp(b,c,t)
        depth = dist(bottom,top)
        def seat(h,lift):
            # Sample the same 0-2 diagonal as the imported original surface.
            if h >= t:
                p = tuple(a[k]+(b[k]-a[k])*h+(c[k]-b[k])*t for k in range(3))
            else:
                p = tuple(a[k]+(e[k]-a[k])*t+(c[k]-e[k])*h for k in range(3))
            x,y,z = (p[k]+lift*n[k] for k in range(3))
            return x,max(y,2.03),z
        # Keep bundle age continuous across each local run. Trim the rolled
        # edge to a narrow lip instead of extending coloured triangles up it.
        scallop = .006*sin(phase+t*span*17)+.003*sin(t*span*28)
        projection = r.uniform(.014,.031)+.009*worn+scallop
        if steep:
            projection += .013 if verge else .004
        drop = r.uniform(.013,.041)+.018*worn+scallop
        if j in (0,count):
            projection,drop = .004,.003
        heights = (.038,-drop/depth,r.uniform(.22,.32),1.)
        profile = (seat(heights[0],-.042),seat(heights[1],projection*.71),
                   seat(heights[2],projection),top)
        if verge:
            uv = [(u0+h*depth*.61,v0-forward*t*span*.295) for h in heights]
        else:
            uv = [(u0+t*span*.668,v0+h*depth*.397) for h in heights]
        if previous is not None:
            _ribbon(g,previous,profile,last,uv)
            if not verge and (seed+index+j)%4 == 0:
                # A folded, sun-bleached splint. Both shoulders are sewn to
                # the lip. Its narrow tip picks up shaded and lit facets.
                a0 = _lerp(previous[1],profile[1],.264)
                b0 = _lerp(previous[1],profile[1],.392)
                p = _lerp(previous[2],profile[2],.382)
                root = _lerp(a0,b0,.61)
                tip = (root[0]+n[0]*.011,max(2.019,root[1]+n[1]*.011-.026),
                       root[2]+n[2]*.011)
                g.face('straw',(a0,p,tip,tip),
                       ((.41,.13),(.416,.203),(.415,.122),(.415,.122)))
                g.face('thatch',(tip,p,b0,b0),
                       ((.415,.122),(.416,.203),(.421,.13),(.421,.13)))
            # Individual tufts have different lean and length. Avoid a saw
            # tooth at every panel seam, particularly along the ridge line.
            low = min(previous[1][1],profile[1][1])
            if not verge or low < 7.5:
                number = r.choice((0,1,1,2,2,3)) if low < 4.4 else 1
                for f in range(number):
                    x = (f+r.uniform(.33,.67))/number
                    _fibre(g,r,previous[1],profile[1],n,downhill,verge,x)
        previous,last = profile,uv
    return True


def persimmon(g,u,v,i,j):
    """A shrunken, slightly lobed fruit centred on the existing drying cord."""
    r = Random('hoshigaki:%d:%d:%d'%(i,j,round(g.z*10)))
    n = 7
    radius = r.uniform(.044,.058)
    half = r.uniform(.053,.064)
    phase = r.random()*tau
    lean = r.uniform(-.011,.011)
    warm = 'brown' if (i+j)%5==0 else ('red' if r.random()<.19 else 'carrot')
    crown = warm if j%3 else 'brown'
    rings = []
    for y,s in ((-.69,.59),(-.14,1.),(.56,.87)):
        row = []
        for k in range(n):
            t = phase+tau*k/n
            w = radius*s*(1+.066*cos(3*t+phase))
            row.append((u+w*cos(t)+lean*.5*(1-y),
                        v+half*y+.002*sin(t+phase),w*.93*sin(t)))
        rings.append(row)
    bottom = (u+lean,v-half,0)
    top = (u,v+half,0)
    for k in range(n):
        p = (k+1)%n
        a,b,c = (q[k] for q in rings)
        d,e,f = (q[p] for q in rings)
        g.quad(warm,bottom,a,d,d)
        g.quad(warm,a,b,e,d)
        g.quad(warm,b,c,f,e)
        g.quad(crown,top,f,c,c)
    # A small dry, folded four-lobed calyx wraps the twine.
    for k in range(4):
        t = phase+k*tau*.25
        def lobe(a,s,h):
            return u+radius*s*cos(a),v+half*h,radius*s*sin(a)
        a = lobe(t-.46,.065,.982)
        b = lobe(t+.46,.065,.982)
        c = lobe(t,.62,.70)
        key = 'brown' if (i+j+k)%4 else 'green'
        g.quad(key,a,b,c,c)
        g.quad(key,c,b,a,a)
