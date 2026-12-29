"""Street-side stalls for Hida Kaido. Local metres, Y-up, counter faces -Z."""
import math
import random
import MarketV4


def stall(g, seed):
    rng = random.Random(seed)
    pick = rng.choice
    u = rng.uniform
    full = g.lod == 0
    box, beam, quad, cyl = g.box, g.beam, g.quad, g.cyl
    # Stable design between LODs. Goods and fabric are selected before any
    # geometry so unloading a detail tier never re-rolls the stall.
    menu = [
        ['tomato', 'cabbage', 'radish', 'eggplant'],
        ['radish', 'greens', 'carrot', 'cabbage'],
        ['apple', 'pear', 'tomato', 'apple'],
        ['mushroom', 'greens', 'mushroom', 'greens'],
        ['urushi', 'hinoki', 'boards', 'urushi'],
        ['jar_red', 'jar_gold', 'jar_green', 'jar_red'],
        ['carrot', 'tomato', 'greens', 'radish'],
        ['eggplant', 'cabbage', 'tomato', 'pear'],
    ]
    goods = list(menu[seed % len(menu)] if isinstance(seed, int) else pick(menu))
    rng.shuffle(goods)
    colors = dict(apple='red', pear='lemon', greens='leaves', mushroom='brown',
                  urushi='dark', hinoki='bamboo', boards='cedar', jar_red='radish',
                  jar_gold='amber', jar_green='green')
    theme = pick(['indigo', 'indigo', 'green', 'blue', 'cloth', 'red', 'brown'])
    canvas = pick(['white', 'cloth', 'white', 'white', 'paper', 'cloth', theme])
    edge = pick([canvas, theme, canvas])
    frame = pick(['tin', 'tin', 'bamboo', 'cedar'])
    counter = pick(['board', 'cedar', 'wood'])
    skirt = pick([theme, theme, 'indigo', 'cloth'])
    fascia = u(2.06, 2.20)
    peak = fascia + u(.32, .57)
    ridge = pick([1.12, 1.28, 1.78, 2.02])
    pitch = u(-.055, .055)
    h = u(.67, .77)
    scallop = u(.117, .181)
    flap = pick([-1, 0, 0, 0, 1])
    rail = pick(['blue', 'board', 'wood', 'amber'])
    apron = pick([.36, .52, .62])
    tray = [(i*.646 - .969, u(-.011, .011), u(.035, .075)) for i in range(4)]

    def fabric(mat, a, b, c, d):
        quad(mat, a, b, c, d)
        quad(mat, d, c, b, a)

    def roof(x, k):
        return (x, (fascia, peak, fascia + pitch)[k], (.025, ridge, 2.279)[k])

    # Two pitches and a weighted, uneven hem. Near view picks up the ridge
    # seams, the little abrupt folds at each tie, and light underneath.
    count = 14 if full else 1
    for i in range(count):
        a = (i/count-.5)*3.064
        b = ((i+1)/count-.5)*3.064
        for j in (0, 1):
            fabric(canvas, roof(a,j), roof(a,j+1), roof(b,j+1), roof(b,j))
        def hem(x, k):
            return (x, fascia - scallop + (.016*math.cos(k*2.15) if full else 0),
                    .038 + (.013*math.sin(k*2.4) if full else 0))
        fabric(edge, hem(a, i), roof(a, 0), roof(b, 0), hem(b, i+1))
        if full:
            def border(x,k):
                _, y, z = hem(x,k)
                return (x,y+.015,z-.003)
            quad(theme if edge != theme else 'cloth', hem(a,i), border(a,i), border(b,i+1), hem(b,i+1))
    for s in (-1, 1):
        for j, z in enumerate((.13,2.17)):
            top = fascia + j*pitch
            box(frame, 1.426*s, (top-.018)/2, z, .036, top-.018, .036)
            if not g.lod >= 2:
                box('concrete',1.426*s,.081,z,.155,.17,.192)
            if full:
                box('black',1.426*s,top-.237,z,.044,.071,.044)
                beam(frame,(1.426*s,top-.27,z),(1.07*s,top-.035,z),.018)
                beam(frame,(1.426*s,top-.27,z),(1.426*s,top-.035,z+(.26 if not j else -.26)),.018)
        if g.lod < 2:
            for j in (0,1):
                pa, pb = roof(1.426*s,j),roof(1.426*s,j+1)
                beam(frame,(pa[0],pa[1]-.019,pa[2]),(pb[0],pb[1]-.019,pb[2]),.035)
            beam(frame,(1.426*s,fascia-.035,.12),(1.426*s,fascia+pitch-.035,2.17),.026)
        if flap == s:
            x = 1.438*s
            fabric(canvas,(x,.55,1.02),(x,fascia-.01,1.02),(x,fascia+pitch-.01,2.21),(x,.38,2.21))
    if g.lod < 2:
        for j, z in enumerate((.13,ridge,2.17)):
            box(frame,0,(fascia,peak,fascia+pitch)[j]-.032,z,2.87,.039,.039)
    if full:
        for x in (-.767,0,.767):
            for j in (0,1):
                beam(canvas,roof(x,j),roof(x,j+1),.009)
        for j in (0,2):
            for s in (-1,1):
                beam('cloth',roof(1.532*s,j),(1.426*s,fascia-.23,(.13 if j==0 else 2.17)),.009)
        # Carry bags suspended from one pole.
        side = rng.choice([-1,1])
        for i in range(3):
            x = 1.379*side + .005*i
            beam('paper',(1.426*side,1.45,.13),(x,1.30-i*.014,.18+i*.022),.012)
            box('paper',x,1.17-i*.014,.18+i*.022,.149,.268,.012,-3,i*5,2*i)

    # Folding trestles and a broken line of fabric under the counter.
    box(counter,0,h-.027,.515,2.70,.054,.718)
    if g.lod >= 2:
        box(skirt,0,h*.5,.53,2.59,h,.61)
    else:
        for x in (-1.235,0,1.235):
            for s in (-1,1):
                beam(frame,(x-.018*s,.008,.52+s*.304),(x-.018*s,h-.053,.52-s*.289),.035)
        box(frame,0,.145,.795,2.51,.029,.028)
        box(skirt,0,h+.005,.512,2.708,.013,.716)
        n = 15 if full else 1
        for i in range(n):
            def fold(k):
                return (-1.354+2.708*k/n,h-apron+.012*math.cos(k*1.67),.129+.023*math.sin(k*1.77))
            fabric(skirt,fold(i),(fold(i)[0],h+.01,.154),(fold(i+1)[0],h+.01,.154),fold(i+1))
        box(rail,-.92,.157,1.877,.752,.319,.512)
        box(rail,-.896,.47,1.891,.744,.299,.519,0,4)
        if full:
            for y in (.295,.595):
                box(rail,-.915,y,1.883,.812,.048,.584)
                for i in range(9):
                    box('dark',-1.21+i*.073,y-.12,1.62,.044,.115,.01)
            box('board',.872,.263,1.80,.392,.053,.335,0,7)
            for x in (.733,1.01):
                for z in (1.69,1.91):
                    box('wood',x,.122,z,.032,.244,.032)

    def turn(mat,x,z,profile,n=7):
        # Surface of revolution for lacquerware, fruits, jars, bamboo.
        ring = [(math.cos(2*math.pi*j/n),math.sin(2*math.pi*j/n)) for j in range(n)]
        prev = None
        for r,y in profile:
            curr = [(x+cx*r,y,z+cz*r) for cx,cz in ring]
            if prev is not None:
                for j in range(n):
                    quad(mat,prev[j-1],curr[j-1],curr[j],prev[j])
            prev = curr

    for k,(x,shift,rise) in enumerate(tray):
        name = goods[k]
        mat = colors.get(name,name)
        z = .496+shift
        y = h+.017+rise
        # Low-poly piles keep the same material breaks as the high-poly version.
        if g.lod >= 2:
            box(mat,x,h+.112,z,.557,.211,.543)
            continue
        box('bamboo',x,h+.014+rise/2,z,.61,rise,.571)
        if not full:
            box(mat,x,y+.085,z,.533,.174,.504)
            box(mat,x+.015,y+.197,z+.037,.354,.058,.329)
            box(counter,x,y+.036,z-.279,.607,.098,.025)
            continue
        for s in (-1,1):
            box(counter,x+s*.296,y+.048,z,.017,.103,.566)
            for i in (0,1):
                box('wood',x,y+.02+i*.056,z+s*.282,.611,.041,.015)
            for j in (-1,1):
                box('cedar',x+s*.272,y+.057,z+j*.256,.033,.126,.032)

        if name in ('hinoki','urushi'):
            outside = 'dark' if name == 'urushi' else 'wood'
            inside = 'red' if name == 'urushi' else 'bamboo'
            for i in (-1,0,1):
                for j in (-1,1):
                    px,pz = x+i*.172,z+j*.122
                    stacks = 1 + int((k+i+j)%3 == 0)
                    cyl(outside,px,y+.014,pz,.042,.031,10)
                    for q in range(stacks):
                        by = y+.026+.05*q
                        turn(outside,px,pz,[(.04,by),(.069,by+.031),(.078,by+.076)],10)
                    turn(inside,px,pz,[(.078,by+.076),(.071,by+.076),(.060,by+.034),(.033,by+.013)],10)
                    cyl(inside,px,by+.011,pz,.035,.006,10)
        elif name == 'boards':
            for i in (-1,1):
                for j in range(6):
                    box(pick(['cedar','wood','bamboo']),x+i*.129,y+.014+j*.029,z,.231,.028,.433,0,u(-4,4))
                for j in range(4):
                    px = x+i*.129-.074+j*.047
                    beam('bamboo',(px,y+.187,z-.146),(px+.018,y+.187,z+.082),.017)
                    g.ell('wood',px+.018,y+.188,z+.11,.021,.009,.044,6)
        elif name.startswith('jar_'):
            for i in (-1,0,1):
                for j in (-1,0,1):
                    px,pz=x+i*.17,z+j*.162
                    height = .171+u(-.015,.022)
                    turn(mat,px,pz,[(.054,y),(.066,y+.012),(.066,y+height-.029),(.052,y+height-.013)],9)
                    cyl('paper',px,y+height*.53,pz,.067,.064,9)
                    cyl('brass',px,y+height-.008,pz,.056,.024,9)
                    box('red',px+.019,y+height*.53,pz-.064,.013,.032,.007)
                    box('black',px-.007,y+height*.53,pz-.064,.009,.039,.007)
        elif name == 'greens':
            for i in range(5):
                px=x+(i-2)*.101
                for j in range(7):
                    dx=u(-.031,.031)
                    dz=u(-.025,.025)
                    by=y+.036+.031*(j%3)
                    end=(px+dx*1.34,by+.142+dz,z+.141+dz)
                    beam('green' if j%2 else 'leaves',(px+dx*.4,by,z-.197+dz),end,.014)
                    g.ell('leaves',end[0],end[1],end[2],.021,.029,.052,5)
                box('bamboo',px,y+.093,z-.087,.087,.103,.021,-22)
        elif name == 'carrot':
            for j in range(3):
                for i in range(6-j):
                    px=x+(i-2.5+.5*j)*.082+u(-.006,.006)
                    by=y+.039+j*.066
                    pz=z+u(-.038,.038)
                    MarketV4.carrot(g,px,by,pz,i,j)
                    beam('leaves',(px,by+.02,pz+.138),(px+.02,by+.038,pz+.208),.02)
        else:
            small = name not in ('cabbage','radish')
            n = 4 if small else 3
            for layer in range(2):
                m = n-layer
                for i in range(m):
                    for j in range(m):
                        px = x+(i-(m-1)*.5)*(.49/n)+u(-.008,.008)
                        pz = z+(j-(m-1)*.5)*(.49/n)+u(-.008,.008)
                        s = .228/n*u(.89,1.12)
                        by = y+s*(1+1.53*layer)
                        if name == 'mushroom':
                            cyl('paper',px,by-.014,pz,.025,.087,6)
                            g.ell('brown',px,by+.039,pz,s,.033,s,6)
                        elif name == 'eggplant':
                            g.ell(mat,px,by+.027,pz,s*.73,s*1.47,s*.75,6)
                            cyl('green',px,by+.027+s*1.47,pz,.024,.032,5)
                        else:
                            MarketV4.fruit(g,name,mat,px,by,pz,s,layer,i,j)
                            if name == 'cabbage':
                                for sign in (-1,1):
                                    g.ell('leaves',px+sign*s*.62,by-.003,pz,s*.47,s*.89,s*.88,5)
                            if name == 'radish' or name == 'tomato':
                                for sign in (-1,1):
                                    beam('leaves',(px,by+s*.83,pz),
                                         (px+sign*s*.54,by+s*(1.65 if name=='radish' else 1.02),pz+.01),.013)
                            if name in ('pear','apple'):
                                beam('brown',(px,by+s*.91,pz),(px+.006,by+s+.017,pz),.007)
        # An upright postcard, backed in wood and held by a metal clip.
        tx=x+u(-.187,.187)
        ty=y+u(.084,.122)
        tz=z-.304
        box('dark',tx,ty-.025,tz+.014,.012,.119,.012)
        box('paper',tx,ty+.044,tz+.006,.172,.103,.006)
        card=dict(tomato=0,cabbage=1,radish=2,eggplant=3,carrot=4,greens=5,apple=6,pear=7,mushroom=8,hinoki=10,boards=11,urushi=12).get(name,9)
        quad('tag_'+str(card),(tx-.083,ty-.005,tz),(tx-.083,ty+.093,tz),
             (tx+.083,ty+.093,tz),(tx+.083,ty-.005,tz))
        box('tin',tx,ty-.004,tz,.028,.02,.008)
        MarketV4.clip(g,tx,ty,tz)
    if full:
        MarketV4.dress(g,seed,fascia,skirt,h,apron)
