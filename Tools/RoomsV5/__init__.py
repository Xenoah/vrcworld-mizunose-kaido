"""Near-only fittings for 9 by 12 m street shops. No new collision or lights.

Call furnish(obj, i, kind) instead of interiors.interior + StoreV2.dress,
then keep the existing FrontV3.dress call. Do not run StoreV2 a second time.
The original floor faces and their TimberFace inputs are left untouched.
"""
from math import cos, sin, pi, sqrt
import interiors
import StoreV2

ROOMS = {60:'soba',64:'craft',68:'cafe',72:'inn',
         76:'craft',84:'soba',88:'inn',92:'cafe'}
TAU=2*pi


class _NewBay:
    """Omit exactly StoreV2.ink_panel, while retaining the original RNG stream."""
    def __init__(self, geo, kind):
        self.g=geo
        self.side=-1 if kind=='soba' else 1
        self.centre=dict(soba=5.223,cafe=5.224,craft=5.152,inn=5.238)[kind]
        self.removed=0

    def __getattr__(self,name):
        return getattr(self.g,name)

    def in_frame(self,x,y,z):
        return 4.069<=x*self.side<=4.163 and abs(z-self.centre)<.598 and 1.28<=y<=2.08

    def box(self,m,x,y,z,*args):
        if self.in_frame(x,y,z):
            self.removed+=1
        else:
            self.g.box(m,x,y,z,*args)

    def quad(self,m,*pts):
        if all(self.in_frame(*p) for p in pts):
            self.removed+=1
        else:
            self.g.quad(m,*pts)


def furnish(g,i,kind):
    if ROOMS.get(i)!=kind:
        raise ValueError('Unexpected shop layout')
    interiors.interior(g,i,kind)
    if g.lod:
        StoreV2.dress(g,i,kind)
        return
    bay=_NewBay(g,kind)
    StoreV2.dress(bay,i,kind)
    if bay.removed!=46:
        raise ValueError('Recheck the StoreV2 wall panel before updating RoomsV5')
    dress(g,i,kind)


def dress(g,i,kind):
    if g.lod:
        return
    north=i>=76
    b,q,bar=g.box,g.quad,g.beam
    dye={60:'indigo',64:'green',68:'red',72:'indigo',
         76:'indigo',84:'green',88:'red',92:'indigo'}[i]

    # Iron saddles on the actual intersections. Lower edges return under
    # each girder and two differently sized square pegs capture the tenon.
    for index,z in enumerate((3.228,6.107,8.923)):
        for side in (-1,1):
            x=1.313*side
            if index!=1 or kind in ('inn','soba'):
                b('dark',x,2.699,z,.202,.013,.079)
                for s in (-1,1):
                    b('dark',x+s*.098,2.803,z,.012,.213,.078)
                    b('black',x+s*.106,2.757,z,.009,.021,.021,45)
                b('cedar',x,2.953,z-.117,.092,.056,.017)
                b('dark',x,2.953,z-.129,.034,.028,.013)
            else:
                b('wood',x,2.702,z,.191,.036,.312)
                for t in (-1,1):
                    b('dark',x+t*.059,2.679,z,.021,.013,.027)
    # Rebated tracks under the closed back shoji. Two 3 mm inlays in a
    # timber sill meet the bottom rail. No changes to player floor height.
    # The north inn has an adjacent raised alcove over the right-hand leaf.
    right=1.137 if i==88 else 1.869
    x=(right-1.869)/2
    b('cedar',x,.112,11.495,right+1.869,.017,.181)
    for z in (11.445,11.488):
        b('dark',x,.121,z,right+1.854,.003,.009)

    # Shallow rolled sudare seen on leaving. Brackets land on the interior
    # face of the upper casing. A deliberate variety of rope spacings.
    if kind in ('soba','inn'):
        b('dark',0,2.61,.407,1.957,.213,.055)
        for k in range(7):
            b(('wood','cedar','bamboo')[k%3],0,2.528+k*.025,.445,1.892,.022,.024)
        for s in (-1,1):
            x=s*(.624 if north else .698)
            b('dark',x,2.61,.467,.034,.188,.017)
            b('brass',x,2.695,.464,.044,.036,.03)
            bar('brown',(x,2.536,.468),(x+s*.018,2.48,.463),.013)
    else:
        b('wood',0,2.584,.402,1.832,.197,.048)
        for k in range(9):
            x=(k-4)*.193
            for s in (-1,1):
                bar('cedar',(x,2.655,.438),(x+s*.095,2.508,.438),.017)
        b('dark',0,2.479,.441,1.922,.038,.071)
    # Front wall. A cotton or linen work garment on its own hanger.
    # Its hook hangs from the lintel above the glass. The lower hem is
    # shaped by gravity, with a single stitched edge and a differently
    # oriented folded corner. Feet, shutters, stools and entrance stay clear.
    x0={60:-3.42,84:-1.82,64:-1.76,76:1.84,
        68:3.423,92:1.89,72:-3.52,88:-1.798}[i]
    b('dark',x0,2.278,.42,.106,.081,.048)
    bar('brass',(x0,2.261,.439),(x0,2.242,.513),.015)
    bar('brass',(x0,2.242,.513),(x0,2.279,.519),.015)
    for s in (-1,1):
        bar('wood',(x0,2.246,.487),(x0+.258*s,2.136,.483),.024)
    b('bamboo',x0,2.136,.485,.539,.021,.023)
    h={60:.673,64:.818,68:.839,72:.563,76:.665,84:.594,88:.66,92:.758}[i]
    fabric='cloth' if kind=='inn' or i==68 else dye
    border='indigo' if fabric=='cloth' else 'cloth'
    towel=kind in ('inn','soba')
    def linen(t,v,back=False):
        wave=sin(t*5*pi+.3*v)
        w=.162 if towel else min(.233,.122+.248*v)
        return (x0+w*(2*t-1)+.021*v*v,2.137-h*v+v*.012*wave,
                (.466 if back else .505)+(.011+.009*v)*wave)
    def both(mat,a,c,d,e):
        q(mat,a,c,d,e)
        q(mat,e,d,c,a)
    for k in range(9):
        t=k/9; u=(k+1)/9
        for lo,hi,m in ((0,.44,fabric),(.44,.889,fabric),(.889,.923,border),(.923,1,fabric)):
            both(m,linen(t,lo),linen(t,hi),linen(u,hi),linen(u,lo))
        both(fabric,linen(t,0,True),linen(t,0),linen(u,0),linen(u,0,True))
        both(fabric,linen(t,0,True),linen(t,.386,True),linen(u,.386,True),linen(u,0,True))
    if not towel:
        for s in (-1,1):
            bar(fabric,(x0+s*.231,2.137-h*.462,.501),
                (x0+s*.28,2.137-h*.817,.519),.024,.009)

    # A common local wall plane with positive depth measured into the room.
    # Main plaster bays begin 4.2 m from shop centre. Back panels sit at
    # z=11.608. No lights, signage or hand-carried objects are duplicated.
    side=-1 if kind=='soba' else 1
    def wall(u,v,d):
        return side*(4.2-d),v,cz+u
    def piece(m,u,v,d,w,h,t):
        b(m,side*(4.2-d),v,cz+u,t,h,w)
    def stroke(m,a,c,width,depth=None):
        bar(m,wall(*a),wall(*c),width,depth)
    def patch(m,*pts):
        p=list(map(lambda k:wall(*k),pts))
        # points laid out counter-clockwise on the side wall
        if side<0:
            p=[p[0],p[2],p[1],p[1]] if p[2]==p[3] else p[::-1]
        q(m,*p)
    cz=5.222

    def sieve(u,y,r,n):
        # Split-bamboo zaru, two woven layers inside a bound oval rim.
        piece('brass',u,y+r+.079,.074,.031,.026,.052)
        for s in (-1,1):
            stroke('brown',(u,y+r+.08,.087),(u+s*.083,y+r-.009,.112),.011)
        def p(k,ratio,z):
            a=k*TAU/n
            return (u+sin(a)*r*ratio,y+cos(a)*r*ratio,z)
        for k in range(n):
            patch('wood',(u,y,.062),p(k+1,.965,.083),p(k,.965,.083),p(k,.965,.083))
            patch('bamboo',p(k,.92,.082),p(k+1,.92,.082),
                  p(k+1,1,.118),p(k,1,.118))
            stroke('dark' if not k%5 else 'brown',p(k,1,.116),p(k+1,1,.116),.019)
            if k%5==0:
                stroke('bamboo',p(k,1.04,.119),p(k,.924,.101),.013)
        for j in range(-7,8):
            a=j*.117*r
            w=sqrt((r*.950)**2-a*a)
            piece('bamboo',u+a,y,.088,.008,2*w,.008)
            piece('cedar',u,y+a,.095,2*w,.009,.009)

    def panel(width,height,cy,paper):
        piece('dark',0,cy,.039,width+.113,height+.115,.078)
        piece('cedar',0,cy,.086,width+.041,height+.045,.016)
        piece(paper,0,cy,.099,width,height,.012)
        for s in (-1,1):
            piece('wood',0,cy+s*(height/2+.027),.094,width+.094,.031,.044)

    def blossom():
        # A single branch of pressed fruit or blossom on fibrous paper.
        panel(.703,.736,1.694,'paper')
        pts=[(-.291,1.38),(-.187,1.566),(-.041,1.69),(.09,1.862),(.239,1.988)]
        twigs=[(1,(-.227,1.775)),(2,(.229,1.698)),(3,(-.062,1.996))]
        for j in range(4):
            stroke('wood',(*pts[j],.112),(*pts[j+1],.112),.014-j*.002)
        for j,(u,v) in twigs:
            stroke('dark',(*pts[j],.112),(u,v,.112),.008)
        for k,(u,v) in enumerate(pts[1:]+[pt for j,pt in twigs]):
            s=(-1)**k
            patch('green',(u,v,.119),(u+.049, v+.01,.119),
                  (u+.094,v+.073,.119),(u+.031,v+.056,.119))
            for a in range(5):
                t=a*TAU/5+k
                g.ell('red' if north else 'cloth',side*4.082,v+.024*sin(t),cz+u-.018*s+.024*cos(t),
                      .011,.021,.019,5)
            piece('brass',u-.018*s,v,.128,.021,.021,.009)
        piece('red',.286,1.397,.111,.05,.051,.007)

    def textile():
        # Framed old kasuri sample. Three different sashiko border widths.
        panel(.841,.705,1.698,'indigo' if not north else 'green')
        for s in (-1,1):
            for j,w in enumerate((.006,.014,.006)):
                piece('cloth',0,1.698+s*(.291+.019*j),.111,.832,w,.006)
        for k in range(3):
            u=(k-1)*.248
            h=.167 if k==1 else .098
            for a in (-1,1):
                for s in (-1,1):
                    stroke('cloth',(u,1.698+a*h,.114),(u+s*.113,1.698,.114),.011)
                    stroke('bamboo',(u,1.698+a*h*.69,.114),(u+s*.071,1.698,.114),.007)
            piece('cloth',u,1.698,.114,.036,.036,.005)
        for j in range(12):
            for s in (-1,1):
                piece('paper',-.359+j*.065,1.698+s*.24,.111,.034,.005,.006)

    def kumiko():
        # A six-sided asanoha sample on an indigo backing. Fine joinery
        # held by a single continuous hexagon, without a second display case.
        y=1.74
        panel(.774,.77,y,'indigo' if north else 'green')
        def pt(k,r,offset=0):
            return (sin(k*pi/3+offset)*r,y+cos(k*pi/3+offset)*r,.119)
        for k in range(6):
            u,v,t=pt(k,.357)
            a,c,d=pt(k+1,.357)
            m=pt(k,.193,pi/6)
            stroke('cedar',(u,v,t),(a,c,d),.025)
            stroke('bamboo',(0,y,t),(u,v,t),.016)
            stroke('bamboo',(0,y,t),m,.008)
            for end in ((u,v,t),(a,c,d)):
                stroke('bamboo',end,m,.013)
            stroke('wood',m,pt(k,.297,pi/6),.009)

    if kind in ('soba','cafe'):
        # Brass sleeves on the fixed stool rungs. Each lies within its
        # original stool footprint and leaves all cabinet doors operable.
        s=-1 if kind=='cafe' else 1
        for k in range(5):
            z=3.413+.924*k
            b('brass',s*1.416,.284,z,.041,.012,.272)
            b('brass',s*1.43,.267,z,.013,.028,.272)
            for j in (-1,1):
                b('dark',s*1.413,.271,z+j*.123,.05,.043,.019)
        if kind=='soba':
            piece('wood',0,2.091,.027,1.031,.061,.054)
            if north:
                sieve(-.196,1.782,.23,20)
                sieve(.249,1.825,.187,20)
            else:
                sieve(.108,1.717,.295,25)
                for k in range(2):
                    u=-.393+k*.103
                    piece('brass',u,2.086,.077,.017,.018,.067)
                    stroke('cedar',(u,2.093,.105),(u,1.783+.087*k,.105),.028)
                    g.ell('bamboo',-4.086,1.707+.087*k,cz+u,.018,.095,.047,9)
            # Rolling pins hung on the rear wall clear the stock shelf.
            b('wood',2.92,2.078,11.578,1.473,.101,.061)
            for j in range(2):
                x=2.407+j*1.04
                b('dark',x,2.071,11.508,.033,.031,.097)
                b('brass',x,2.104,11.464,.025,.065,.028)
            bar('bamboo',(2.283,2.112,11.49),(3.575,2.112,11.49),.047)
            for s in (-1,1):
                x=2.929+s*.628
                b('dark',x,2.112,11.49,.024,.053,.053)
        else:
            blossom()
            # Small wall-mounted journal rack alongside the reading alcove.
            cz=10.331
            piece('wood',0,1.546,.029,.831,.649,.059)
            for k in range(2):
                y=1.256+.298*k
                piece('cedar',0,y,.106,.853,.03,.142)
                for j in range(3):
                    u=(j-1)*.253
                    h=.23+.023*((j+k+i)%3)
                    piece('paper',u,y+.015+h/2,.086,.212,h,.048)
                    col=('brown','indigo','green','red')[(i+j+2*k)%4]
                    piece(col,u,y+.015+h/2,.113,.216,h,.009)
                    piece('cloth',u-.029,y+h-.038,.122,.114,.032,.009)
                    piece('cloth',u-.039,y+h-.064,.122,.094,.008,.004)
                piece('dark',0,y+.101,.151,.823,.061,.036)
            for s in (-1,1):
                piece('dark',s*.414,1.533,.104,.036,.587,.148)
    elif kind=='craft':
        # The old landscape was obscured by a shelf in both studios.
        # Leave that bay bare and take advantage of the rear plaster instead.
        cz=10.382
        if north:
            kumiko()
        else:
            # Three fan-shaped urushi colour swatches with handle pegs.
            piece('dark',0,2.083,.034,.862,.082,.068)
            for k in range(3):
                u=.249*(k-1)
                colour=('red','green','black')[k]
                piece('brass',u,2.082,.101,.021,.022,.069)
                piece('bamboo',u,1.971,.124,.038,.251,.019)
                for a in range(10):
                    def ray(n,r):
                        t=(n-5)*.201
                        return u+r*sin(t),1.851-r*cos(t),.126
                    patch(colour,(u,1.851,.126),ray(a,.131),ray(a+1,.131),ray(a+1,.131))
                    stroke('brass',ray(a,.113),ray(a+1,.113),.006)
    else:
        textile()
        # Flat bamboo screen in the rear tea alcove. The slats wrap
        # only a solid plaster bay and do not reduce the daylight openings.
        cz=10.398
        piece('wood',0,1.673,.027,.782,.943,.054)
        piece('paper',0,1.673,.059,.693,.847,.019)
        for k in range(16):
            u=(k-7.5)*.043
            piece('bamboo',u,1.673,.081,.016,.856,.026)
        for j in (-1,0,1):
            piece('cedar',0,1.673+j*.416,.099,.711,.022,.027)
