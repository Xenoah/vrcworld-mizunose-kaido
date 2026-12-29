"""Optional replacement for the deck-surface loop in valley.bridge, Y up."""
from math import floor, sin


def bridge_join(g, deck, v, start, z, grade, road, edo):
    # Use the actual piecewise-linear edge of each road. The post road has
    # a 47 cm stone verge sampled every 2 m. Leave that and its crown intact.
    offsets = (-2.4,-2,-1,0,1,2,2.4)
    def linear(fn, q, step):
        a = floor(q/step)*step
        return fn(a)+(fn(a+step)-fn(a))*((q-a)/step)
    def smooth(t):
        t = min(1,max(0,t))
        return t*t*(3-2*t)

    def section(i, dz):
        q = z+dz
        if i < 0:
            # Meet asphalt just inside the millrace cover, then rise over
            # the existing stone slabs. No change to the flowing water.
            x0 = linear(road,q,1)
            dx,h = ((2.74,.072+.049*(1-2.74/3.23)),(2.96,.127),(4.47,.132))[i+3]
            return x0+dx,linear(grade,q,1)+h,q
        if i == 140:
            return linear(edo,q,2)-3.44,linear(grade,q,2)+6.049,q
        # Keep the timber span and base grade tied to deck().
        cross = (grade(q)-grade(z))*.88-.005*abs(dz)
        amount = smooth((v-21-i)/6)+smooth((i-v-22)/6)
        # The east bank terrain blends towards the Edo plateau ahead
        # of the original deck curve. Clear its 62 mm mesh intrusion
        # without altering deck(), route samples or the timber span.
        lift = .103*smooth((i-110)/7)*smooth((127-i)/7)
        h = deck(i)+cross*amount+lift
        if i>135:
            end = linear(edo,q,2)-3.44
            h += (linear(grade,q,2)+6.049-deck(end)-cross)*smooth((i-135)/(end-135))
        return i,h,q

    previous = None
    for i in [-3,-2,-1]+list(range(int(start)+4,141)):
        row = [section(i,dz) for dz in offsets]
        if previous is not None:
            wood = abs(previous[3][0]-v)<21
            for j in range(len(row)-1):
                g.quad('wood' if wood else 'earth',previous[j],previous[j+1],row[j+1],row[j])
            if not wood:
                # Canted stone pitching sinks into the embankment. A narrow
                # irregular edge follows the grade instead of a floating lip.
                for side,index in ((-1,0),(1,-1)):
                    a,b = previous[index],row[index]
                    def edge(p,t):
                        x,h,q = p
                        w = .173+.028*sin(x*7.91+side)+.016*sin(x*1.71)
                        return x,h-(.028+.012*sin(x*5.1))*t-2.8*max(0,t-1),q+side*w*t
                    material = 'rock' if (i+side)%5 else 'stone'
                    for s,t in ((0,1),(1,1.56)):
                        pts = (edge(a,s),edge(a,t),edge(b,t),edge(b,s))
                        g.quad(material,*(pts if side>0 else pts[::-1]))
        previous = row

