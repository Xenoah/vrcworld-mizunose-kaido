"""Morning-market close-ups for the 22 original stalls. Geometry only.

Coordinates are metres in market.stall's local frame. No Scene I/O, new
material keys, extra objects, collision shapes or global RNG state.
"""
from math import cos, sin, tau
from random import Random


def _sheet(g, mat, a, b, c, d):
    g.quad(mat, a, b, c, d)
    g.quad(mat, d, c, b, a)


def _leaf(g, mat, root, end, width):
    # A folded leaf. The central ridge catches daylight from either side.
    x, y, z = root
    u, v, w = end
    cx, cy, cz = (x+u)*.5, (y+v)*.5, (z+w)*.5
    a = (cx-width, cy+.003, cz+.005)
    b = (cx+width, cy-.006, cz-.004)
    for tip in (a, b):
        g.quad(mat, root, tip, end, end)
        g.quad(mat, end, tip, root, root)


def _lathe(g, n, loops, bottom, top, colors):
    """Closed convex shell. loops are rings ordered from stem base toward tip."""
    for i in range(n):
        j = (i+1) % n
        a, b = loops[0][i], loops[0][j]
        g.quad(colors[0], bottom, a, b, b)
        for k in range(1, len(loops)):
            c, d = loops[k][i], loops[k][j]
            g.quad(colors[k], a, c, d, b)
            a, b = c, d
        g.quad(colors[-1], top, b, a, a)


def _round(g, colors, x, y, z, r, profile, n=7):
    loops = []
    for h, w in profile:
        loops.append([(x+r*w*cos(tau*i/n), y+r*h, z+r*w*sin(tau*i/n))
                      for i in range(n)])
    _lathe(g, n, loops, (x,y-.97*r,z), (x,y+.97*r,z), colors)


def fruit(g, name, mat, x, y, z, s, layer, i, j):
    """Replacement for the last fruit ellipsoid only. Stems remain in market.py."""
    if name == 'radish':
        # The existing tag_2 reads aka-kabu. The fine pale root gives way to
        # a deep red shoulder. Keep the original leaf and stacking origins.
        band = 'tomato' if (i+2*j) % 3 == 1 else 'red'
        _round(g, ('radish',band,band,'red'), x,y,z,s,
               ((-.63,.45),(-.08,.86),(.53,.80)))
        if layer:
            for side in (-1,1):
                _leaf(g, 'green' if side < 0 else 'leaves',
                      (x+side*s*.4,y+s*1.43,z+.008),
                      (x+side*s*.77,y+s*1.8,z+.043), .015)
        return
    if not layer or name not in ('apple','pear','tomato'):
        g.ell(mat,x,y,z,s,s*.97,s,7)
        return
    choice = (i+3*j+int(1000*z)) % 7
    if name == 'pear':
        color = 'lemon' if choice else 'bamboo'
        shape = ((-.62,.68),(-.13,.87),(.52,.72))
    elif name == 'apple':
        color = 'red' if choice > 2 else 'tomato'
        shape = ((-.58,.65),(.14,.86),(.64,.74))
    else:
        color = 'red' if choice == 2 else 'tomato'
        shape = ((-.55,.71),(.03,.87),(.61,.70))
    _round(g, (color,)*4, x,y,z,s,shape)
    if name == 'tomato':
        # Short calyx between the two existing stems.
        for a in range(3):
            t = a*tau/3+choice
            _leaf(g,'green',(x,y+s*.94,z),
                  (x+s*.82*cos(t),y+s*.72,z+s*.82*sin(t)),.006)
    elif choice % 2 == 0:
        _leaf(g,'leaves',(x+.004,y+s+.009,z),
              (x+.042,y+s+.019,z-.023),.012)


def carrot(g, x, y, z, i, j):
    # The old rectangular beam and terminal bulb are replaced together.
    # Horizontal +Z axis. The existing short leafy stem starts at z+.138.
    n = 6
    kink = .004*((2*i+j)%5-2)
    rings = []
    for dz, dx, dy, r in ((-.169,kink,.004,.008),(-.071,.003,.009,.018),
                          (.049,.009,.018,.034),(.109,.01,.019,.033)):
        rings.append([(x+dx+r*cos(tau*q/n), y+dy-r*sin(tau*q/n), z+dz)
                      for q in range(n)])
    _lathe(g,n,rings,(x+kink,y,z-.206),(x+.009,y+.019,z+.156),
           ('carrot',)*5)
    if j == 2:
        for side in (-1,1):
            _leaf(g, 'green' if i%3 == 0 else 'leaves',
                  (x+.017,y+.034,z+.194),
                  (x+.025*side,y+.081,z+.217),.011)


def clip(g, x, y, z):
    """Folded steel wire on the existing price-card foot, below the print."""
    for side in (-1, 1):
        a = (x+side*.009, y-.009, z-.004)
        b = (x+side*.005, y-.024, z-.009)
        _sheet(g,'tin',a,b,(b[0]+.0027,b[1],b[2]),(a[0]+.0027,a[1],a[2]))
    _sheet(g,'tin',(x-.005,y-.024,z-.009),(x+.0077,y-.024,z-.009),
           (x+.0077,y-.026,z-.009),(x-.005,y-.026,z-.009))


def _parcel(g,x,y,z,w,h,d,cord):
    """A folded kraft-paper parcel, tied across the lid and down each face."""
    g.box('paper',x,y+.5*h,z,w,h,d)
    a, b = x-w*.5-.0016, x+w*.5+.0016
    f, t = z-d*.5-.0016, z+d*.5+.0016
    u = y+h+.0014
    # Creased end flap and seal.
    g.quad('cloth',(a,y+h,f),(b,y+h,f),(x,y+h*.24,f),(x,y+h*.24,f))
    g.box(cord,x,u,z,w+.005,.0035,.007)
    g.box(cord,x,u+.002,z,.007,.0035,d+.005)
    for q in (-1,1):
        side = x+q*(w*.5+.001)
        end = z+q*(d*.5+.0025)
        g.box(cord,side,y+h*.5,z,.003,h,.007)
        g.box(cord,x,y+h*.5,end,.007,h,.003)
    g.beam(cord,(x-.026,u+.006,z-.021),(x+.016,u+.006,z+.025),.006)


def _basket(g,x,y,z,menu,rng):
    # Bent splints pass alternately above and below four bands. The coloured
    # outer warp is clipped to every other panel, so no hidden interior grid.
    n = 14
    r = .198
    def rim(i,k):
        a = tau*i/n
        radius = r-.045+.01125*k
        return (x+cos(a)*radius, y+.046*k, z+sin(a)*radius)
    for i in range(n):
        for k in range(4):
            a,b,c,d = rim(i,k),rim(i,k+1),rim(i+1,k+1),rim(i+1,k)
            g.quad('bamboo' if k%2 else 'cedar',a,b,c,d)
            if (i+k)%2 == 0:
                def slat(p,q,t):
                    # Lift the visible strip 2.5 mm off the chord.
                    return (x+((p[0]-x)*(1-t)+(q[0]-x)*t)*1.014,p[1],
                            z+((p[2]-z)*(1-t)+(q[2]-z)*t)*1.014)
                g.quad('brown',slat(a,d,.32),slat(b,c,.32),
                       slat(b,c,.68),slat(a,d,.68))
        a,b = rim(i,4),rim(i+1,4)
        c = (a[0],a[1]+.014,a[2])
        d = (b[0],b[1]+.014,b[2])
        g.quad('brown',a,c,d,b)
        g.quad('bamboo',(x,y+.184,z),b,a,a)
        p,q = rim(i,0),rim(i+1,0)
        g.quad('brown',(x,y,z),p,q,q)
    # Split-cane handle bowed toward the back so the stock remains visible.
    def handle(i):
        u = tau*i/16
        return x+.196*cos(u),y+.19+.224*sin(u),z+.048*sin(u)
    for i in range(8):
        a,b = handle(i),handle(i+1)
        g.beam('bamboo',a,b,.016,.023)
    if menu == 4:
        # Deeper centre pocket holds the bamboo utensils against the handle.
        g.cyl('brown',x,y+.238,z,.079,.108,9)
        for i in range(5):
            a = i*.049-.098
            g.beam('cedar' if i%2 else 'bamboo',(x+a*.32,y+.29,z),
                   (x+a,y+.354+.026*(i%2),z-.026),.016,.007)
    elif menu == 5:
        _parcel(g,x,y+.184,z,.203,.086,.173,'red')
    else:
        mat = ('tomato','red','lemon','brown',None,None,'red','eggplant')[menu]
        for i in range(5):
            a = i*tau/5
            u, v = x+.103*cos(a), z+.099*sin(a)
            h = rng.uniform(.054,.079)
            if menu == 3:
                g.cyl('cloth',u,y+.218,v,.019,.068,5)
                g.ell('brown',u,y+.254,v,.057,h*.41,.057,6)
                continue
            g.ell(mat if i or menu not in (0,2,6) else 'tomato',
                  u,y+.184+h,v,.058,h,.058,6)
            _leaf(g, 'green' if i%2 else 'leaves',(u,y+.18+2*h,v),
                  (u+.046*cos(a),y+.204+2*h,v+.031*sin(a)),.012)


def _reserve(g,menu,rng,variant):
    # Two existing crates at (-.915,1.883) carry this portable shelf. Their
    # tallest rim is at .6195. Leave the packing aisle behind the table free.
    if variant == 1 and menu in (0,2,5):
        # Some sellers use the crate itself as the packing bench.
        _basket(g,-1.048,.6195,1.883,menu,rng)
        _parcel(g,-.686,.6195,1.869,.195,.14,.248,'brown')
        _parcel(g,-.698,.7595,1.878,.184,.125,.227,'indigo')
        return
    top = (.978,1.014,.953)[variant]
    for x in (-1.206,-.624):
        for z in (1.704,2.062):
            g.box('wood',x,(.6195+top-.024)*.5,z,.031,top-.024-.6195,.033)
    g.box('cedar',-.915,top-.012,1.883,.79,.024,.489)
    g.box('brown',-.915,top-.044,1.706,.614,.043,.018)
    side = 1 if variant == 1 else -1
    _basket(g,-.915+side*.13,top,1.883,menu,rng)
    count = 2 if menu in (4,5) or variant == 2 else 1
    for i in range(count):
        _parcel(g,-.915-side*.218,top+i*.104,1.847+i*.027,.188-i*.02,
                .104,.229-i*.018,'indigo' if menu == 4 else 'brown')


def _apron(g,h,drop,ink,variant):
    # Exact existing fold vertices, extended along the lower edge only.
    def fold(k):
        return -1.354+2.708*k/15,h-drop+.012*cos(k*1.67),.129+.023*sin(k*1.77)
    def hem(k):
        x,y,z = fold(k)
        d = min(.038+variant*.014,y-.019)
        return x,y-d,z-.008+.013*sin(k*.93+variant)
    for i in range(15):
        _sheet(g,ink,hem(i),fold(i),fold(i+1),hem(i+1))


def _clipbar(g,x,y,width,mat):
    g.beam(mat,(x-width*.5,y,.149),(x+width*.5,y,.149),.017)
    for side in (-1,1):
        a = x+side*(width*.5-.038)
        g.beam('bamboo',(a,y,.149),(a,y+.193,.131),.006)
        g.box('tin',a,y+.19,.129,.03,.054,.05)
        g.box('black',a,y+.156,.109,.018,.036,.015,12)


def _towel(g,x,y,w,h,mat,thread,phase):
    # Static, sewn panels. The bottom twists gently relative to the clips.
    def point(i,t):
        a = i*1.94+phase
        return x+w*(i/5-.5)+t*.012*sin(phase), y-t*(h+.012*cos(a)), \
               .149+t*(.012+.023*sin(a))
    for i in range(5):
        _sheet(g,mat,point(i,1),point(i,0),point(i+1,0),point(i+1,1))
        def seam(j,t):
            a,b,c = point(j,t)
            return a,b,c-.003
        g.quad(thread,seam(i,.94),seam(i,.9),seam(i+1,.9),seam(i+1,.94))
    for s in (-1,1):
        g.box('tin',x+w*.32*s,y-.006,.146,.018,.035,.027,0,0,4*s)


def _string(g,menu,x,y,z,rng,j):
    # Groups are kept well above the tallest produce and below the valance.
    tie = y-rng.uniform(.052,.099)
    g.beam('bamboo',(x,y,z),(x,tie,z),.005)
    g.box('cloth',x,tie,z,.023,.018,.025)
    if menu == 3:
        # Dried shiitake: thin caps skewed around a single thread.
        g.beam('bamboo',(x,tie,z),(x,tie-.226,z),.005)
        for i in range(4):
            v = tie-.035-i*.059
            u = x+.008*(-1 if i%2 else 1)
            g.ell('brown' if i != 2 else 'bamboo',u,v,z,.057,.024,.053,6)
            g.cyl('cloth',u,v-.024,z,.013,.027,5)
    elif menu == 4:
        # Long handles with oval, shallow blades, tied in alternating woods.
        wood = 'cedar' if j%2 else 'wood'
        u = x+.022*sin(j*2.4)
        g.beam(wood,(x,tie,z),(u,tie-.164,z),.019,.009)
        g.ell(wood,u,tie-.193,z,.039,.063,.008,8)
        g.box('brown',x,tie-.019,z,.023,.009,.016)
    elif menu in (1,6):
        for side in (-1,1):
            u = x+side*.039
            v = tie-.112+.011*side
            g.beam('green',(x,tie,z),(u,v+.041,z),.008)
            _round(g,('radish','red','red'),u,v,z,.044,
                   ((-.31,.74),(.36,.86)),6)
            _leaf(g,'green' if side == -1 else 'leaves',(x,tie,z),
                  (u+side*.037,v-.035,z+.012),.024)
            g.beam('radish',(u,v-.038,z),(u+side*.01,v-.079,z),.003)
    else:
        # Curved, tapered red peppers with one sun-dried dark pod per bunch.
        for i in range(4):
            a = tau*i/4+j*.6
            dx,dz = cos(a),sin(a)
            u, v = x+.035*dx,z+.032*dz
            bottom = (x+.061*dx,tie-rng.uniform(.143,.206),z+.045*dz)
            loops = []
            for off,r,t in ((-.108,.012,.047),(-.043,.022,.027)):
                loops.append([(x+t*dx+r*cos(q*tau/5),tie+off,z+t*dz+r*sin(q*tau/5))
                              for q in range(5)])
            color = 'red' if i == j or menu == 5 else 'tomato'
            _lathe(g,5,loops,bottom,(x,tie,z),(color,color,'green'))
            _leaf(g,'green',(x,tie,z),(u,tie-.062,v),.011)


def dress(g,seed,fascia,skirt,h,apron):
    """Run once per LOD0 stall, after all four original price cards."""
    if g.lod or not isinstance(seed,int):
        return
    menu,variant = seed%8,(seed//8)%3
    rng = Random(48913+7919*seed)
    ink = 'indigo' if skirt in ('paper','cloth','white') else 'cloth'
    _apron(g,h,apron,ink,variant)
    _reserve(g,menu,rng,variant)
    side = -1 if (seed+variant)%2 or seed%4 == 1 else 1
    x = side*rng.uniform(.53,.717)
    y = fascia-.225
    if menu in (2,7):
        _clipbar(g,x,y,.691,'bamboo')
        for i in range(3):
            _towel(g,x+(i-1)*.222,y,.199,rng.uniform(.247,.322),
                   skirt if i != 1 else ink,ink if i != 1 else skirt,i+seed)
    else:
        _clipbar(g,x,y,.694,'bamboo' if menu in (3,4) else 'tin')
        n = 5 if menu == 4 else 3
        for j in range(n):
            _string(g,menu,x+.594*((j+.5)/n-.5),y,.149,rng,j)
        if seed%3 == 1:
            _clipbar(g,-x,y,.414,'tin')
            _towel(g,-x,y,.37,.266,skirt,ink,seed+.9)
