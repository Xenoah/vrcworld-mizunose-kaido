"""Off-map headwater and recessed gutter facing. Geometry only."""
from math import cos,sin,tau
from random import Random


def headwater(group,rows,rim):
    # Keep the square boundary, first crest and every outer ring unchanged.
    # Only the six intermediate, non-colliding near rings are adjusted.
    # At the north edge the original parallel-sided 90 m notch projected
    # upwards like a second river. Bend the ravine behind an irregular spur.
    base=rows[0]
    north=[i for i,(x,y,z) in enumerate(base) if z>499.99 and 16<x<65]
    middle=min(north,key=lambda i:(base[i][1],abs(base[i][0]-40)))
    x0,y0,_=base[middle]
    rng=Random(672118)
    foliage=[]
    for k,(drift,lift) in enumerate(((21,10),(42,23),(54,47),(44,81),(27,123),(8,166)),1):
        for i,(bx,by,bz) in enumerate(base):
            if bz<499.99 or abs(bx-x0)>115:continue
            x,y,z=rows[k][i]
            dx=bx-x0
            u=min(1,max(0,(115-abs(dx))/48))
            weight=u*u*(3-2*u)
            # Avoid a terrace at the head of the valley. Slopes rise toward
            # the original crest and cross-drainage remains asymmetric.
            rise=abs(dx-drift)
            spur=.79*rise+4.7*sin(.092*x-.045*z)+2.5*sin(.203*x+.086*z)
            target=min(rows[7][i][1]-3,y0+lift+max(0,spur-2))
            mix=weight*(1 if k<=4 else .73 if k==5 else .38)
            h=y+(target-y)*mix
            rows[k][i]=(x,h,z)
            if k<=4 and abs(dx)<78 and rng.random()<.68:
                foliage.append((x,h,z))
    # Follow the exact boundary triangulation for the first, irregular
    # strip. The crowns break the visible seam of the upper catchment.
    i=j=0
    n=len(base)
    while i+1<len(rim) or j<n:
        a,c=rim[i][1],rows[1][j%n]
        if j==n or (i+1<len(rim) and rim[i+1][0]<=tau*(j+1)/n):
            i+=1
            b=rim[i][1]
        else:
            j+=1
            b=rows[1][j%n]
        if a[2]<499.9 or abs(a[0]-x0)>57:continue
        if rng.random()<.29:continue
        v=rng.uniform(.14,.68)
        u=rng.uniform(.07,.92-v)
        p=tuple(aa+(bb-aa)*u+(cc-aa)*v for aa,bb,cc in zip(a,b,c))
        if p[2]>503 and p[1]>y0+5:foliage.append(p)
    # Irregular mixed stands on the actual surface of the newly fitted
    # apron. No colliders, additional materials, source RNG or runtime logic.
    g=group('Headwater_woods')
    for x,y,z in foliage:
        oak=rng.random()<.31
        ht=rng.uniform(8,15) if oak else rng.uniform(11,23)
        w=ht*(.51 if oak else .226)
        start=rng.random()*tau
        for a in (start,start+tau*.25):
            u,v=w*cos(a),w*sin(a)
            g.quad('oakTree' if oak else 'cedarTree',
                   (x-u,y-2.3,z-v),(x-u,y+ht,z-v),
                   (x+u,y+ht,z+v),(x+u,y-2.3,z+v))
    g.finish()


def facing(g,old,fn,Y,side,b,e):
    # Only the north village. Preserve the underside, sheet of water,
    # near kerb, concrete structure and all four covered metres per cycle.
    if old:return
    for z in range(max(158,b),min(264,e)):
        if z%12 in (0,1,10,11):continue
        rng=Random(7398+z*197)
        def point(t,u,h):
            return (fn(z)+(fn(z+1)-fn(z))*t+side+.8-u,
                    Y(z)+(Y(z+1)-Y(z))*t+h,z+t)
        def section(t):
            d=rng.uniform(-.006,.006)
            return [point(t,u,h) for u,h in (
                (.047,.018),(.116,.021+d*.32),(.157+d,-.012),
                (.190+d,-.052),(.252+d,-.113),(.270+d,-.188))]
        cut=rng.uniform(.37,.66)
        for i,(l,r) in enumerate(((.018,cut-.004),(cut+.004,.982))):
            q,w=section(l),section(r)
            tone=rng.choice(('rock','rock','stone','concrete'))
            for j in range(5):
                mat=tone if j<3 else 'moss' if rng.random()<.28 else 'rock'
                # West-facing risers separated by shallow sun-catching ledges.
                g.quad(mat,q[j],q[j+1],w[j+1],w[j])
            # Cap exposed joints without moving the underlying concrete.
            for profile,flip in ((q,True),(w,False)):
                for j in range(1,5):
                    a,c=profile[j],profile[j+1]
                    d=profile[0]
                    if flip:a,c=c,a
                    g.quad('rock',d,a,c,c)
