"""Working yards on the old road. Local -Z faces out of each private lot.
The cart axle, rack feet and tray trestles stand on the hard-packed shoulders.
All small props are decorative. They add no collision or waypoint records.
"""
import math
import random
from geo import Geo


def _bale(g,x,y,z,r=.225,h=.47):
    """Rice straw pack with two split-bamboo hoops and crossed bindings."""
    n=9 if not g.lod else 6
    g.cyl('straw',x,y+h*.5,z,r,h,n)
    if not g.lod:
        for t in (.23,.76):
            g.cyl('bamboo',x,y+t*h,z,r+.008,.025,n)
        for a in (27,117):
            g.box('wood',x,y+h+.008,z,r*2+.03,.019,.024,0,a)
            dx,dz=r*math.cos(math.radians(a)),-r*math.sin(math.radians(a))
            for s in (-1,1):
                g.box('wood',x+s*dx,y+h*.5,z+s*dz,.017,h,.023,0,a)


def _wheel(g,z):
    # The wheel lies in XY, with an actual open spoke bed. Use a banded
    # annulus instead of a set of overlapping boxes around the rim.
    n=20 if not g.lod else 12
    def point(i,r,dz=0):
        a=2*math.pi*i/n
        return r*math.cos(a),.547+r*math.sin(a),z+dz
    for i in range(n):
        for s in (-1,1):
            p=i if s>0 else i+1
            q=i+1 if s>0 else i
            g.quad('wood',point(p,.456,s*.042),point(p,.552,s*.042),
                   point(q,.552,s*.042),point(q,.456,s*.042))
        g.quad('dark',point(i,.552,-.045),point(i+1,.552,-.045),
               point(i+1,.552,.045),point(i,.552,.045))
        g.quad('wood',point(i,.456,.042),point(i+1,.456,.042),
               point(i+1,.456,-.042),point(i,.456,-.042))
    for i in range(5 if not g.lod else 3):
        a=n*.5*i/(5 if not g.lod else 3)
        g.beam('wood',point(a,.469),point(a+n/2,.469),.043,.054)
    g.box('dark',0,.547,z,.156,.156,.239,0,0,45)
    g.box('wood',0,.547,z,.154,.154,.251)


def _cart(g,r):
    """Two wheeled handcart resting on a folding prop with a curved crossbar."""
    g.box('dark',0,.547,0,.128,.123,1.48)
    for s in (-1,1):
        _wheel(g,.601*s)
        g.beam('wood',(-.83,.656,.399*s),(1.99,.762,.329*s),.086,.078)
        g.box('wood',-.12,.873,.427*s,1.52,.23,.052)
        for x in (-.837,.009,.568):
            g.box('dark',x,.942,.452*s,.062,.477,.057)
        g.beam('wood',(1.42,.752,s*.289),(1.29,-.079,s*.275),.064)
        g.beam('cedar',(1.854,.831,s*.195),(1.843,.719,s*.554),.076)
        if not g.lod:
            g.box('wood',-.126,1.118,.453*s,1.55,.061,.057)
            g.box('bamboo',1.848,.792,s*.335,.102,.11,.086)
    g.box('wood',1.854,.831,0,.081,.077,.405)
    g.box('board',-.12,.736,0,1.53,.088,.895)
    g.box('wood',-.858,.948,0,.059,.372,.864)
    _bale(g,-.539,.78,-.177,.209,.481)
    _bale(g,-.526,.78,.209,.182,.432)
    g.box('indigo',.137,.935,0,.638,.308,.73)
    g.box('indigo',.126,1.162,.044,.567,.153,.634)
    if not g.lod:
        for x in (-.084,.327):
            g.box('bamboo',x,1.238,.033,.031,.023,.728)
            for s in (-1,1):
                g.beam('bamboo',(x,1.237,.032+.36*s),(x,.736,.46*s),.026)
        g.box('cloth',.13,1.246,0,.565,.022,.066)


def _porter(g,r):
    # A shoulder pole across tied packs. Cords coil around its two ends.
    for s in (-1,1):
        x=.673*s
        _bale(g,x,-.024,0,.301,.65)
        g.beam('bamboo',(s*.485,.698,0),(s*.898,.637,0),.074,.065)
        if not g.lod:
            for z in (-.289,.289):
                g.beam('bamboo',(x,.319,z),(x,.683,0),.022)
            g.box('dark',x,.671,0,.09,.096,.092)
    g.box('bamboo',0,.698,0,1.01,.067,.071)
    g.box('cloth',-.031,.687,0,.419,.099,.124)
    _bale(g,-.112,-.024,.179,.2,.407)


def _rack(g,r,kind):
    """Split bamboo horses carry tied sheaves, persimmons or dyed cotton."""
    height=2.023 if kind!='rice' else 1.678
    w=1.33 if kind!='kaki' else 1.109
    for s in (-1,1):
        x=w*s
        for z in (-1,1):
            g.beam('wood',(x*1.04,-.089,z*.396),(x,height+.203,-z*.064),.072)
        g.box('dark',x,height,0,.129,.145,.153)
        if not g.lod:g.box('bamboo',x,.569,0,.059,.059,.636)
    g.box('bamboo',0,height,0,2*w+.525,.077,.081)
    if kind=='kaki':
        import ReedV4
        for i in range(9):
            x=(i-4)*.223
            n=r.randrange(4,8)
            dx=r.uniform(-.035,.039)
            g.beam('bamboo',(x,height,0),(x+dx,height-.144*n-.094,0),.011)
            if g.lod:
                g.box('carrot',x+dx*.5,height-.069*(n+1),0,.085,n*.144,.068)
            else:
                for j in range(n):
                    u=x+dx*(.159+j*.144)/(.144*n+.094)
                    v=height-.159-j*.144
                    ReedV4.persimmon(g,u,v,i,j)
        return
    if kind=='indigo':
        # Open space between panels and subtle folds leave the pole visible.
        for i,m in enumerate(('indigo','cloth','indigo','indigo','cloth')):
            x=(i-2)*.488
            drop=r.uniform(1.23,1.59)
            n=4 if not g.lod else 1
            for j in range(n):
                g.box(m,x+(j-(n-1)*.5)*.429/n,height+.042-drop*.5,
                      -.051+.031*math.sin(i+j*2),.437/n+.008,drop,.067,0,0,0)
            if not g.lod:
                g.box(m,x,height+.04,.006,.44,.045,.159)
                g.box(m,x,height-.136,.076,.44,.36,.032)
                g.box('bamboo',x+.083,height+.059,0,.025,.075,.205)
        return
    # Tied sheaves splay out towards the ground. The knotted waist narrows
    # above the free ends on each side of the drying pole.
    for j in range(11):
        x=(j-5)*.227
        h=height+r.uniform(-.073,.025)
        dy=r.uniform(.783,1.228)
        col='thatch' if j%4==2 else 'straw'
        g.box(col,x,h+.051,0,.174,.313,.233,0,0,r.uniform(-13,12))
        g.box('wood',x,h-.095,0,.183,.056,.262)
        for s in (-1,1):
            for q in ((-.078,.078) if not g.lod else (0,)):
                g.beam(col,(x+q*.39,h-.098,s*.071),
                       (x+q*1.17,h-dy+.33*q,s*.302),.148 if not g.lod else .241,.154)


def _stall(g,r,pottery=False):
    # Low, open-front roadside bench, with no shop signage or storefront.
    for s in (-1,1):
        for z in (-.291,.291):
            g.box('dark',s*.864,.277,z,.073,.739,.072)
        g.box('wood',s*.864,.539,0,.121,.086,.812)
    g.box('wood',0,.627,0,2.12,.086,.826)
    g.box('indigo' if pottery else 'straw',0,.68,0,1.968,.025,.749)
    if pottery:
        for i in range(6):
            x=(i-2.5)*.303
            h=r.uniform(.31,.458)
            col=('brown','black','indigo')[i%3]
            g.ell(col,x,.693+.47*h,.074,.158,.582*h,.162,7)
            g.cyl(col,x,.691+h,.074,.071,.107,7)
            if not g.lod:
                g.cyl('black',x,.748+h,.074,.052,.011,7)
                g.cyl('cloth' if i%3 else 'brown',x,.751,-.227,.098,.116,7)
                g.cyl('dark',x,.804,-.227,.083,.023,7)
        return
    for i,m in enumerate(('carrot','radish','cabbage')):
        x=(i-1)*.656
        for s in (-1,1):
            g.box('wood',x+s*.297,.746,0,.042,.134,.609)
            g.box('wood',x,.746,s*.311,.631,.125,.042)
        if g.lod:
            g.box(m,x,.823,0,.542,.144,.562)
            continue
        for j in range(3):
            for k in range(3):
                a=x+(j-1)*.179+r.uniform(-.017,.016)
                b=(k-1)*.179+r.uniform(-.017,.016)
                if m=='cabbage':
                    g.ell(m,a,.815,b,.114,.121,.111,6)
                    g.ell('leaves',a+.043,.845,b+.041,.081,.068,.083,5)
                else:
                    q=r.uniform(.06,.172)
                    g.beam(m,(a-.054,.713,b-.069),(a+.047,.827+q,b+.027),.071,.084)
                    g.beam('leaves',(a+.047,.827+q,b+.027),(a+.079,.872+q,b+.121),.043,.056)


def dress(S,edo,grade):
    """Batch related shoulder props into short, two-tier Unity LOD groups."""
    # World Z, bank sign, setback from route centre, yaw correction, activity.
    # Irregular clusters leave through-gaps at the bridge, alleys and stops.
    yards=(
        ((-13.62,-1,5.19,-4,'cart'),(-11.32,1,5.12,3,'kaki'),
         (-3.64,-1,4.94,1,'produce')),
        ((4.85,-1,5.04,-3,'rice'),(-3.75,1,5.09,-3,'porter'),
         (12.74,1,4.91,-2,'pottery')),
        ((19.56,1,5.18,-3,'indigo'),(27.12,1,5.06,7,'porter')),
        ((52.51,-1,5.14,3,'kaki'),(60.88,1,5.07,2,'rice'),
         (69.16,-1,5.43,-8,'porter')),
        ((92.82,-1,5.12,-4,'indigo'),(100.91,1,5.41,4,'rice')),
        ((116.94,-1,5.3,7,'rice'),(123.79,1,5.11,-4,'produce')))
    for i,sites in enumerate(yards):
        for lod in (0,1):
            g=Geo(S,'Edo_Gardens_Work_%02d'%i,lod,2)
            for z,side,offset,bias,kind in sites:
                r=random.Random('edo_'+str(z))
                yaw=math.degrees(math.atan2(edo(z+.1)-edo(z-.1),.2))
                g.frame(edo(z)+side*offset,grade(z)+6,z,yaw+90*side+bias)
                if kind=='cart':_cart(g,r)
                elif kind=='porter':_porter(g,r)
                elif kind in ('pottery','produce'):_stall(g,r,kind=='pottery')
                else:_rack(g,r,kind)
            g.finish()
