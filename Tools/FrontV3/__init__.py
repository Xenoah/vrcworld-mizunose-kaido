"""Exterior fittings for the eight walk-in buildings.
Call dress(obj, i, kind) after StoreV2.dress on the same interior LOD group.
Uses metres in the local shop frame. +Y up, storefront facing -Z.
"""
from math import cos, sin, pi, hypot, floor
from random import Random
from .ink import board, stroke

TAU=2*pi

# Number, shade of the noren, number of drops, cut length, crest pattern.
SHOPS={
    60:('soba','indigo',3,.512,'water'),
    64:('craft','green',3,.388,'diamond'),
    68:('cafe','red',4,.495,'moon'),
    72:('inn','cloth',3,.602,'peak'),
    76:('craft','indigo',2,.696,'ring'),
    84:('soba','green',4,.449,'peak'),
    88:('inn','red',5,.361,'wind'),
    92:('cafe','indigo',3,.502,'drop'),
}


def _floor(g,x,z):
    # Sample the longitudinal 4 m terrain triangles on the east shoulder.
    # This narrow strip lies beyond the race and below the stone apron.
    y=g.z-g.s*x+g.c*z
    k=floor(y/4)*4
    t=(y-k)*.25
    return 8.8+.024*y+.42*((1-t)*sin(k/37)+t*sin((k+4)/37))-g.y


def _plinth(g,x,z,w,d,top,mat='stone'):
    bottom=min(_floor(g,x+s*w*.5,z+t*d*.5) for s in (-1,1) for t in (-1,1))-.026
    g.box(mat,x,(top+bottom)*.5,z,w,top-bottom,d)


def _turn(g,x,y,z,profile,n=11):
    # Radial section. Each outer wall turns back over a rim to an inner wall.
    ring=None
    for rad,h,key in profile:
        next_ring=[(x+rad*cos(TAU*k/n),y+h,z+rad*sin(TAU*k/n)) for k in range(n)]
        if ring:
            for k in range(n):
                g.quad(key,ring[k-1],next_ring[k-1],next_ring[k],ring[k])
        ring=next_ring


def _crest(g,point,ink,pattern):
    # Cloth dye follows the actual fold, using local panel coordinates.
    def line(points,w=.027):
        for a,b in zip(points,points[1:]):
            # Split long inlaid strokes at the scale of the cloth folds.
            n=1+int(abs(b[0]-a[0])/.078)
            def between(t):
                return (a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t)
            for k in range(n):
                stroke(g,point,between(k/n),between((k+1)/n),w,w*.92,ink)
    def ring(r):
        for k in range(20):
            a=TAU*k/20
            b=TAU*(k+1)/20
            def arc(angle,radius):
                return point(.5+radius*cos(angle),.5+radius*sin(angle))
            g.quad(ink,arc(a,r),arc(b,r),arc(b,r-.035),arc(a,r-.035))
    if pattern in ('diamond','peak'):
        if pattern=='diamond':
            line([(.5,.16),(.85,.5),(.5,.84),(.15,.5),(.5,.16)],.05)
            line([(.5,.32),(.68,.5),(.5,.68),(.32,.5),(.5,.32)],.035)
        else:
            line([(.08,.71),(.36,.28),(.56,.60)],.052)
            line([(.43,.73),(.70,.36),(.94,.70)],.049)
    elif pattern in ('water','wind'):
        for j in range(3):
            line([(.09+.082*k,.31+.18*j+.065*sin(.618*k+.69*j)) for k in range(11)],.039)
    elif pattern=='drop':
        line([(.21,.36),(.27,.63),(.39,.73),(.59,.73),(.68,.62),(.72,.36),(.21,.36)],.041)
        line([(.69,.59),(.82,.58),(.86,.44),(.72,.44)],.036)
        line([(.15,.82),(.79,.82)],.043)
        for i in (.365,.56):
            line([(i,.29),(i-.03,.22),(i+.02,.11)],.028)
    elif pattern=='moon':
        for j in range(18):
            a,b=TAU*j/36,TAU*(j+1)/36
            def edge(t,q):
                return point(.45+q*sin(t),.5-.35*cos(t))
            if j==0:
                g.quad(ink,edge(a,.34),edge(b,.34),edge(b,-.155),edge(b,-.155))
            elif j==17:
                g.quad(ink,edge(a,-.155),edge(a,.34),edge(b,.34),edge(b,.34))
            else:
                for k in range(5):
                    q=-.155+.099*k
                    g.quad(ink,edge(a,q),edge(a,q+.099),edge(b,q+.099),edge(b,q))
    else:
        ring(.38)
        ring(.242)
        ring(.10)


def _noren(g,r,i,dye,n,h,pattern):
    x0,x1=(-3.865,-1.48) if i not in (64,76) else (-3.754,-1.952)
    if i==88:
        x0,x1=-3.23,-1.495
    y=2.364
    rod=-.382
    for x in (x0-.044,x1+.044):
        g.box('dark',x,2.288,-.251,.057,.074,.379)
        g.box('wood',x,2.351,rod,.061,.097,.079)
    g.box('bamboo',(x0+x1)/2,y,rod,x1-x0+.31,.038,.043)
    pitch=(x1-x0)/n
    border='indigo' if dye=='cloth' else 'cloth'
    for j in range(n):
        a=x0+j*pitch+.009
        width=pitch-.019
        drop=h+r.uniform(-.028,.027)
        phase=r.uniform(0,TAU)
        tilt=r.uniform(-.012,.013)
        count=4 if g.lod else (8 if i==60 else 12)
        folds=[.022*sin(phase+TAU*1.75*k/count)+.008*sin(2.1*phase+TAU*3*k/count)
               for k in range(count+1)]
        def position(u,v,offset=0):
            t=u*count
            k=min(count-1,int(t))
            wave=folds[k]+(t-k)*(folds[k+1]-folds[k])
            return (a+u*width+tilt*v,y-.016-v*(drop+.014*(u-.5)),
                    rod-.021+wave-.046*v+offset)
        for t in (.13,.87):
            x=a+t*width
            g.box(dye,x,y-.007,rod-.008,.048,.089,.067)
        rows=[(0,1,dye)] if g.lod else [(0,.864,dye),(.864,.895,border),(.895,1,dye)]
        for k in range(count):
            u,v=k/count,(k+1)/count
            for lo,hi,m in rows:
                g.quad(m,position(u,hi),position(u,lo),position(v,lo),position(v,hi))
            if not g.lod:
                # Folded back face and a seamed lower edge.
                g.quad(dye,position(v,1,.009),position(v,0,.009),
                       position(u,0,.009),position(u,1,.009))
                g.quad(dye,position(u,1),position(v,1),position(v,1,.009),position(u,1,.009))
        if not g.lod and (j==1 if i==60 else (n<=3 or j in (1,n-2))):
            scale=min(.28,.71*width,.61*drop)
            def pattern_point(u,v):
                return position(.5+(u-.5)*scale/width,.47+(v-.5)*scale/drop,-.009)
            _crest(g,pattern_point,border,pattern)


def _bench(g,x,w,y,style='wood',cushion=False):
    z=-.369
    for s in (-1,1):
        xx=x+s*(w*.5-.117)
        _plinth(g,xx,z,.171,.448,.057)
        for back in (-1,1):
            g.box('dark',xx,(.057+y-.077)*.5,z+.137*back,.078,y-.134,.081)
        g.box('wood',xx,y*.58,z,.055,.056,.278)
        g.box('wood',xx,y-.081,z,.112,.078,.43)
    g.box('dark',x,y*.58,z,w-.155,.06,.055)
    if g.lod:
        g.box(style,x,y-.025,z,w,.05,.437)
        return
    for j in range(4):
        pz=z+.111*(j-1.5)
        g.box(style,x,y-.025,pz,w,.05,.105)
        for s in (-1,1):
            u=x+(w*.5-.119)*s
            g.quad('dark',(u-.007,y+.001,pz-.007),(u-.007,y+.001,pz+.007),
                   (u+.007,y+.001,pz+.007),(u+.007,y+.001,pz-.007))
    if cushion:
        for k in range(2 if w>1.5 else 1):
            xx=x+(.55-k)*.51
            g.box('red' if style=='dark' else 'indigo',xx,y+.026,z,.422,.052,.386,0,3-k*6)
            g.box('cloth',xx,y+.027,z-.191,.369,.006,.009,0,0)
            for j in (-1,1):
                u=xx+.095*j
                g.quad('brass',(u-.009,y+.053,z),(u,y+.053,z+.009),
                       (u+.009,y+.053,z),(u,y+.053,z-.009))


def _bowl(g,x,y,z,size,m,edge='dark'):
    r=size
    _turn(g,x,y,z,[(r*.42,0,m),(r*.43,.13*r,m),(r*.86,.44*r,m),
                    (r,.74*r,m),(r,.825*r,edge),(.89*r,.825*r,edge),
                    (.81*r,.52*r,m),(.42*r,.24*r,m)],9)
    g.cyl(m,x,y+.22*r,z,r*.44,r*.066,9)


def _flower(g,r,x,z,color,pot,scale=1):
    top=.054
    _plinth(g,x,z,.373*scale,.367*scale,top)
    s=scale
    _turn(g,x,top,z,[(s*a,s*b,m) for a,b,m in (
        (.096,0,pot),(.112,.03,pot),(.149,.157,pot),(.153,.224,pot),
        (.17,.233,'dark'),(.166,.266,pot),(.144,.266,pot),(.142,.221,pot))],10)
    g.cyl('earth',x,top+.224*s,z,.144*s,.027*s,9)
    if g.lod:
        g.ell('green',x,.054+.393*s,z,.194*s,.227*s,.161*s,7)
        return
    for j in range(5 if color=='white' else 7):
        a=2.4*j
        h=r.uniform(.484,.806)*s
        tip=(x+.096*cos(a)*s,top+h,z+.086*sin(a)*s)
        root=(x+.034*cos(a)*s,top+.223*s,z+.042*sin(a)*s)
        g.beam('green',root,tip,.007)
        for k in range(3):
            t=a+2.26*k
            ap=.23*k+.19
            p=tuple(lo+ap*(hi-lo) for lo,hi in zip(root,tip))
            d=.105*s
            u,v=cos(t)*d,sin(t)*d
            left=p[0]+.55*u+.35*v,p[1]+.046,p[2]+.55*v-.35*u
            right=p[0]+.55*u-.35*v,p[1]+.046,p[2]+.55*v+.35*u
            end=p[0]+u,p[1]+r.uniform(.01,.082),p[2]+v
            g.quad('leaves' if k%2 else 'green',p,right,end,left)
        if not color:
            continue
        cx,cy,cz=tip
        for k in range(5):
            angle=TAU*k/5+.31*j
            def petal(a,b):
                return cx+s*a*cos(b),cy+s*a*sin(b),cz-s*.27*a
            g.quad(color,tip,petal(.032,angle+.57),petal(.044,angle),petal(.032,angle-.57))
        g.quad('lemon',(cx-.013,cy,cz-.005),(cx,cy+.014,cz-.005),
               (cx+.013,cy,cz-.005),(cx,cy-.014,cz-.005))


def _lamp(g,x,m,round_shade):
    # A backplate fastened to the post, and a hooked projecting bracket.
    z=-.461
    g.box('dark',x,2.168,-.089,.126,.278,.206)
    g.box('wood',x,2.279,-.362,.063,.062,.47)
    g.beam('wood',(x,2.09,-.182),(x,2.269,-.372),.041)
    g.cyl('black',x,2.171,z,.009,.184,5)
    if round_shade:
        profile=[(.065,.023,m)]
        if g.lod:
            profile.extend([(.133,.078,m),(.161,.191,m),(.16,.333,m),(.124,.411,m)])
        else:
            # Split the shade at each reed binding to leave no floating ribs.
            for k,rad in enumerate((.133,.147,.158,.162,.162,.161,.156,.134)):
                profile.extend([(rad,.078+.044*k,m),(rad+.001,.083+.044*k,'brown')])
        profile.append((.07,.469,m))
        _turn(g,x,1.608,z,profile,9 if g.lod else 12)
        for h in (1.622,2.087):
            g.cyl('dark',x,h,z,.093,.047,10)
        if not g.lod:
            for a in (0,.5*pi,pi,1.5*pi):
                g.beam('dark',(x+.067*cos(a),1.604,z+.067*sin(a)),
                       (x+.048*cos(a),1.568,z+.048*sin(a)),.009)
    else:
        g.box(m,x,1.858,z,.247,.416,.217)
        for h in (1.628,2.079):
            g.box('dark',x,h,z,.317,.049,.273)
        for s in (-1,1):
            for t in (-1,1):
                g.box('wood',x+s*.123,1.856,z+t*.109,.023,.422,.024)
        if not g.lod:
            for yy in (1.702,1.752,1.961,2.011):
                g.box('wood',x,yy,z,.27,.013,.237)


def _screen(g,side,x,w,y,h,form):
    # Offset copper pins, rails and diagonal fretwork sit forward of the
    # existing vertical window lattice, without duplicating its uprights.
    z=-.147
    for s in (-1,1):
        u=x+s*w/2
        y0,y1=(.782,y+h/2+.033) if y<1.65 else (y-h/2-.033,2.307)
        g.box('dark',u,(y0+y1)/2,-.097,.041,y1-y0,.174)
        g.box('wood',x,y+s*h/2,z,w,.046,.041)
        if not g.lod:
            for j in (-1,1):
                g.box('brass',u,y+j*h*.46,z-.021,.025,.026,.012)
    if g.lod or form==0:
        return
    n=round(w/.269)
    for j in range(n):
        x0=x-w/2+j*w/n
        x1=x0+w/n
        xm=(x0+x1)/2
        a=(x0,y,z)
        b=(xm,y+h*.46,z)
        c=(x1,y,z)
        d=(xm,y-h*.46,z)
        # Continuous diagonal bars pass through the diamond junctions.
        # Adjacent cells must not emit two caps in the same plane.
        if j==0:
            g.beam('cedar',a,b,.015,.020)
            g.beam('cedar',a,d,.015,.020)
        if j==n-1:
            g.beam('cedar',b,c,.015,.020)
            g.beam('cedar',d,c,.015,.020)
        else:
            g.beam('cedar',b,(xm+w/n,y-.46*h,z),.015,.020)
            g.beam('cedar',d,(xm+w/n,y+.46*h,z),.015,.020)
        if form==2:
            if j==0:
                g.box('wood',x,y,z,w,.013,.013)
            for s in (-1,1):
                g.beam('wood',(xm-w/n*.235*s,y-h*.23*side,z),
                       (xm+w/n*.235*s,y+h*.23*side,z),.012)


def _chime(g,x,height):
    z=-.503
    g.box('dark',x,2.289,-.323,.044,.046,.474)
    g.cyl('black',x,(height+2.28)*.5,z,.005,2.28-height,5)
    g.ell('brass',x,height-.039,z,.073,.07,.072,9)
    g.cyl('brass',x,height-.084,z,.069,.011,10)
    g.cyl('black',x,height-.155,z,.005,.156,5)
    g.box('paper',x,height-.308,z,.068,.204,.006,3,10,-4)


def _soba(g,i):
    # Watermill pair with an eccentric handle versus a sieve-and-paddle rack.
    if i==60:
        _bench(g,-2.018,1.16,.606)
        x,z=-2.126,-.37
        # Continuous side wall, open underside and a single working face.
        _turn(g,x,.606,z,[(.192,0,'stone'),(.192,.158,'stone'),(.192,.175,'dark'),
                        (.192,.329,'stone'),(.042,.329,'stone')],16)
        g.cyl('bamboo',x+.123,1.042,z,.027,.254,8)
        g.cyl('black',x,.935,z,.045,.011,9)
        g.cyl('wood',x,.955,z,.062,.038,9)
        if not g.lod:
            _bowl(g,-1.664,.606,z,.122,'wood')
            g.ell('bamboo',-1.664,.677,z,.101,.044,.085,8)
            for k in range(12):
                u=TAU*k/12
                def groove(rad,w):
                    return (x+rad*cos(u)-w*sin(u),.936,z+rad*sin(u)+w*cos(u))
                g.quad('dark',groove(.092,-.003),groove(.092,.003),groove(.181,.003),groove(.181,-.003))
        _bench(g,2.244,1.642,.402,'dark',True)
        _flower(g,Random(61),3.531,-.381,'white','indigo',.91)
    else:
        _bench(g,2.609,2.215,.596,'dark')
        for idx in range(4):
            x=1.825+.526*idx
            count=(2,4,1,3)[idx]
            if g.lod:
                g.cyl('bamboo',x,.596+.0315*count,-.364,.197,.063*count,8)
            else:
                profile=[(.197,0,'bamboo')]
                for k in range(count):
                    profile.append((.197,k*.063+.055,'bamboo'))
                    profile.append((.198,k*.063+.063,'dark'))
                profile.append((.147,count*.063,'bamboo'))
                _turn(g,x,.596,-.364,profile,11)
                g.cyl('bamboo',x,.594+.063*count,-.364,.151,.004,11)
            if not g.lod:
                y=.600+.063*(2,4,1,3)[idx]
                for k in range(-4,5):
                    length=2*(.0317-(.037*k)**2)**.5
                    g.box('wood',x+.037*k,y,-.364,.014,.009,length)
                    g.box('wood',x,y+.004,-.364+.037*k,length,.009,.014)
        _flower(g,Random(84),-2.099,-.34,None,'brown',1.07)


def _craft(g,i):
    if i==64:
        _bench(g,2.649,2.304,.685)
        # A low planing bench with cut mortises, kanna and curls of cedar.
        g.box('cedar',2.625,.731,-.368,1.917,.09,.264)
        g.box('wood',2.075,.826,-.373,.368,.103,.128)
        g.box('tin',2.09,.87,-.37,.022,.216,.116,0,0,28)
        g.box('dark',2.005,.91,-.37,.018,.029,.122)
        if not g.lod:
            for k in range(4):
                g.box('dark',2.73+k*.196,.777,-.352,.101,.006,.047)
                g.box('wood',2.73+k*.196,.8,-.352,.067,.091,.041)
            for k in range(3):
                def curl(j):
                    angle=j*TAU/8
                    radius=.04-.0017*j
                    return (2.416+.12*k+cos(angle)*radius,.81+sin(angle)*radius,-.39+k*.058)
                for j in range(14):
                    a,b=curl(j),curl(j+1)
                    g.quad('cedar',a,b,(b[0],b[1],b[2]+.029),(a[0],a[1],a[2]+.029))
        _flower(g,Random(64),-1.799,-.342,None,'indigo')
        _screen(g,1,2.598,2.31,1.402,.437,2)
    else:
        _bench(g,-2.64,2.369,.627,'dark')
        g.box('cedar',-2.663,.77,-.263,2.032,.282,.162)
        if not g.lod:
            for k in range(7):
                _bowl(g,-3.493+.28*k,.911,-.265,.108+.007*(k%2),
                      ('wood','red','dark')[k%3],'brass')
            for k in range(6):
                _bowl(g,-3.447+.319*k,.627,-.469,.123,
                      ('black','wood','red')[k%3],'cedar')
        _screen(g,-1,2.64,2.43,1.986,.382,1)
        _flower(g,Random(76),3.73,-.354,'red','wood',.877)


def _tea(g,i):
    _bench(g,2.533,2.21,.633,'dark')
    if i==68:
        _bench(g,-2.541,1.807,.412,'wood',True)
        x,z=2.18,-.36
        _turn(g,x,.633,z,[(.121,0,'black'),(.146,.053,'black'),(.136,.159,'black'),
               (.082,.21,'black'),(.089,.224,'brass'),(.029,.239,'black')],12)
        g.cyl('black',x,.889,z,.031,.047,8)
        g.beam('black',(x+.089,.715,z),(x+.194,.788,z),.061)
        g.beam('black',(x+.194,.788,z),(x+.223,.843,z),.047)
        for j in range(9):
            def handle(k):
                return x+.126*cos(pi*k/9),.811+.194*sin(pi*k/9),z
            g.beam('dark',handle(j),handle(j+1),.015)
        if not g.lod:
            for j in range(3):
                _bowl(g,2.726+j*.238,.633,-.267,.092,('cloth','blue','paper')[j],'bamboo')
                g.cyl('green',2.726+j*.238,.691,-.267,.078,.008,9)
            g.box('cedar',2.917,.649,-.482,.768,.036,.159)
            for j in range(3):
                x=2.681+.245*j
                g.box('bamboo',x,.696,-.478,.226,.008,.008)
                for t,m in enumerate(('paper','green','red')):
                    g.ell(m,x-.07+t*.063,.704,-.478,.037,.039,.037,8)
        _flower(g,Random(68),3.984,-.38,'blue','dark',.86)
    else:
        # Hand grinder with a brass funnel and crank beside ceramic cups.
        x,z=2.113,-.365
        g.box('wood',x,.773,z,.292,.271,.263)
        g.box('dark',x,.894,z,.321,.036,.294)
        g.box('cedar',x,.757,z-.139,.239,.143,.023)
        g.ell('brass',x,.754,z-.159,.019,.021,.032)
        _turn(g,x,.912,z,[(.064,0,'brass'),(.047,.052,'brass'),(.14,.186,'brass'),
                          (.123,.185,'brown'),(.04,.051,'dark')],11)
        g.cyl('black',x,1.062,z,.012,.246,6)
        g.box('black',x+.111,1.18,z,.251,.014,.019)
        g.cyl('dark',x+.228,1.214,z,.029,.101,9)
        if not g.lod:
            for k in range(3):
                x=2.62+.327*k
                h=.245+.142*(k%2)
                g.cyl('brown',x,.634+h*.5,-.236,.096,h,10)
                g.cyl('brass',x,.645+h,-.236,.105,.029,10)
                g.box('paper',x,.634+h*.49,-.332,.133,.09,.008)
                _bowl(g,x,.633,-.477,.087,'paper','indigo')
                g.cyl('brown',x,.689,-.477,.071,.006,9)
        _flower(g,Random(92),-2.656,-.39,'lemon','red',.91)
        _flower(g,Random(193),3.967,-.34,'white','blue',.82)


def _lodging(g,i):
    if i==72:
        # A rain stand with three furled umbrellas and a low geta step.
        x,z=-1.941,-.36
        _plinth(g,x,z,.756,.398,.073)
        for h in (.114,.532):
            g.box('wood',x,h,z,.71,.062,.341)
        for s in (-1,1):
            g.box('wood',x+s*.329,.317,z,.041,.426,.293)
        for j,m in enumerate(('red','indigo','cloth')):
            xx=x-.211+j*.211
            g.cyl('bamboo',xx,.698,z,.014,1.093,7)
            _turn(g,xx,.242,z,[(.016,0,m),(.061,.417,m),(.091,.692,m),
                              (.077,.714,'dark'),(.013,.731,m)],9)
            g.cyl('wood',xx,1.16,z,.023,.192,8)
        _bench(g,2.36,1.782,.438,'dark',True)
        _plinth(g,3.751,z,.532,.389,.068)
        for t in (-1,1):
            xx=3.751+t*.091
            for s in (-1,1):
                g.box('wood',xx,.103,z+s*.089,.104,.07,.026)
                g.beam('indigo',(xx+s*.059,.161,z+.042),(xx,.216,z-.064),.018)
            g.box('cedar',xx,.154,z,.129,.036,.287)
            g.cyl('indigo',xx,.187,z-.064,.009,.059,5)
    else:
        # Stone wash basin, dipper, and a freestanding paper lantern.
        x,z=2.342,-.368
        _plinth(g,x,z,.578,.466,.085)
        _turn(g,x,.083,z,[(.141,0,'rock'),(.222,.068,'rock'),(.236,.274,'stone'),
                           (.179,.287,'stone'),(.144,.16,'dark')],11)
        g.cyl('glass',x,.327,z,.165,.012,11)
        g.box('bamboo',x+.037,.382,z,.59,.033,.041,0,12,0)
        g.cyl('bamboo',x-.129,.433,z+.026,.057,.086,8)
        g.cyl('dark',x-.129,.475,z+.026,.047,.009,8)
        for j in range(2):
            _chime(g,-3.587-j*.345,1.954+j*.148)
        x=-1.947
        _plinth(g,x,z,.464,.426,.075)
        g.box('dark',x,.155,z,.361,.176,.322)
        g.box('amber',x,.525,z,.306,.555,.272)
        for s in (-1,1):
            for k in (-1,1):
                g.box('wood',x+s*.158,.53,z+k*.14,.032,.598,.029)
        for h in (.284,.426,.748):
            g.box('dark',x,h,z,.333,.024,.302)
        g.box('wood',x,.838,z,.419,.061,.394)
        _flower(g,Random(88),-2.474,-.359,'red','dark',.716)


def dress(g,i,kind):
    """Decorate a single open shop. Leave its doorway and approach clear."""
    if g.lod>1 or i not in SHOPS or SHOPS[i][0]!=kind:
        return
    _,dye,count,drop,emblem=SHOPS[i]
    _noren(g,Random('noren%d'%i),i,dye,count,drop,emblem)
    if i in (60,68,72,84,92):
        _lamp(g,4.114,'amber' if i in (72,92) else 'paper',i in (72,84))
    if kind=='soba':
        _soba(g,i)
    elif kind=='craft':
        _craft(g,i)
    elif kind=='inn':
        _lodging(g,i)
    else:
        _tea(g,i)
    if i not in (60,64,76):
        _screen(g,-1,-2.659,2.335,1.294 if i==72 else 1.136,.382,2 if i==72 else 1)
    if i in (60,68,84,92):
        board(g,i,2.21 if i==60 else -1.761 if i==84 else 2.842,
              1.398 if i!=92 else 1.544)
