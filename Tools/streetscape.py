"""Details along the two kaido shoulders. Metres, +Y up.
Group by street segment and leave the clear shop thresholds and drains free.
"""
import math
import random
from geo import Geo

tau = 2*math.pi


def _garden(g,r,old=False):
    # Tapered stoneware, separate rim and soil, ribbed hydrangea leaves.
    ceramic=r.choice(['rust','rust','indigo','stone','brown'] if not old else ['stone','wood','dark'])
    height=r.uniform(.254,.385)
    for i in range(11):
        def pt(j,rr,yy):
            return rr*math.cos(tau*j/11),yy,rr*math.sin(tau*j/11)
        g.quad(ceramic,pt(i,.124,-.017),pt(i,.196,height),
               pt(i+1,.196,height),pt(i+1,.124,-.017))
    g.cyl(ceramic,0,height,0,.211,.041,11)
    g.cyl('dark',0,height+.023,0,.183,.01,11)
    for k in range(6):
        a=k*2.4
        u,v=math.cos(a),math.sin(a)
        y=height+r.uniform(.212,.498)
        d=r.uniform(.09,.253)
        g.beam('green',(u*.066,height,v*.066),(u*d,y,v*d),.011)
        for j in (-1,1):
            x,z=d*u*.84,d*v*.84
            p=(x,y-.086,z)
            q=(x-j*v*.133+u*.041,y-.045,z+j*u*.133+v*.041)
            m=((p[0]+q[0])*.5,y-.033,(p[2]+q[2])*.5)
            for s in (-1,1):
                e=(m[0]+s*u*.054,m[1]-.022,m[2]+s*v*.054)
                for a1,b1 in ((p,q),(q,p)):
                    g.quad('green' if s>0 else 'leaves',a1,m,b1,e)
        if k%2==0:
            # Small blossoms form a rounded inflorescence around a darker core.
            g.ell('blue' if k!=2 else 'white',u*d,y,v*d,.109,.095,.108,6)
            for j in range(10):
                ang=2.4*j
                rr=.094*math.sqrt(1-(j*.1)**2)
                px,pz=u*d+rr*math.cos(ang),v*d+rr*math.sin(ang)
                py=y+.01*j
                col='blue' if k!=2 else 'white'
                a1=(px-.033,py,pz)
                a2=(px,py+.027,pz-.036)
                a3=(px+.036,py,pz)
                a4=(px,py+.029,pz+.035)
                g.quad(col,a1,a4,a3,a2)
                g.quad(col,a2,a3,a4,a1)
            g.ell('white',u*d,y+.083,v*d,.04,.036,.04,5)


def _crate(g,r,old=False):
    m=r.choice(['wood','cedar'] if old else ['wood','blue','green','blue'])
    n=r.choice((2,3,4))
    for i in range(n):
        x=r.uniform(-.029,.029)
        y=.229*i
        g.box(m,x,y+.01,0,.432,.033,.605)
        for s in (-1,1):
            for j in range(3):
                g.box(m,x+s*.206,y+.051+.073*j,0,.025,.051,.626)
                g.box(m,x,y+.051+.073*j,s*.304,.429,.051,.024)
            for t in (-1,1):
                g.box(m,x+s*.18,y+.11,.273*t,.038,.216,.041)
    g.hit(0,.113*n,0,.437,.226*n,.628)


def _tools(g,r):
    # Dibber, rake, broom, bamboo carrier and woven harvest basket.
    for i in range(3):
        p=(-.212,.034,i*.169-.171)
        q=(.178,1.128+i*.152,i*.199-.182)
        g.beam('wood' if i==0 else 'bamboo',p,q,.03)
        if i==0:
            g.box('tin',-.181,.139,p[2],.029,.239,.145,0,0,-19)
        elif i==1:
            g.box('dark',-.202,.087,p[2],.041,.045,.278)
            for j in range(8):
                g.box('black',-.215,.046,p[2]-.118+j*.034,.013,.081,.013)
        else:
            for j in range(-4,5):
                g.beam('straw',(-.212,.006,p[2]+.031*j),(-.13,.257,p[2]+.009*j),.021)
            g.box('dark',-.151,.179,p[2],.053,.037,.139)
    for i in range(7):
        g.cyl('bamboo' if i%2 else 'wood',.02,.02+i*.037,-.571,.132+i*.009,.039,9)
    g.cyl('dark',.02,.263,-.571,.161,.012,9)
    for i in range(8):
        def hoop(k):
            a=math.pi*k/8
            return (.02+.189*math.cos(a),.253+.183*math.sin(a),-.571)
        g.beam('bamboo',hoop(i),hoop(i+1),.019)


def _wall(g,r,fence):
    for j in range(3):
        n=5+(j%2)
        for i in range(n):
            pz=(i-(n-1)*.5)*2.52/n
            g.box(r.choice(['rock','stone','stone','stone']),0,.048+.142*j,pz,
                  r.uniform(.306,.363),r.uniform(.127,.152),2.52/n-.009,
                  r.uniform(-2,2),r.uniform(-3,3),r.uniform(-3,3))
    g.box('stone',0,.453,0,.384,.073,2.586)
    if fence:
        for i in range(19):
            g.cyl('bamboo',0,.815,i*.131-1.179,.038,.718+r.uniform(-.06,.03),6)
        for y in (.627,1.033):
            g.box('wood',-.06,y,0,.057,.067,2.522)
            for k in (-1,0,1):
                g.box('dark',-.068,y,k*1.045,.071,.076,.036)
    else:
        for j in range(8):
            g.ell('moss',-.174,.396,r.uniform(-1.2,1.2),.059,.034,.131,5)
    g.hit(0,.534 if fence else .23,0,.368,1.068 if fence else .46,2.555)


def _water(g,r,pump):
    # Stone catch basin; bamboo flume on the old route, hand pump in town.
    g.box('stone',-.122,.121,0,.593,.286,.698)
    g.box('brook',-.126,.263,0,.479,.018,.584)
    for s in (-1,1):
        g.box('stone',-.122+s*.268,.291,0,.063,.102,.698)
        g.box('stone',-.122,.291,s*.318,.479,.102,.061)
    if pump:
        g.box('concrete',.273,.046,0,.326,.152,.577)
        g.cyl('green',.283,.616,0,.092,1.003,10)
        for y in (.174,.272,.83,1.088):
            g.cyl('black',.283,y,0,.118,.044,10)
        g.cyl('green',.283,.157,0,.148,.047,10)
        g.beam('green',(.276,.918,0),(-.105,.875,0),.072)
        g.cyl('brass',-.101,.848,0,.041,.116,8)
        g.beam('black',(.291,1.219,0),(.277,1.057,0),.028)
        g.beam('green',(.29,1.216,0),(.28,.753,-.433),.043)
        g.beam('wood',(.28,.753,-.433),(.28,.627,-.584),.049)
        g.box('red',.27,.976,.377,.155,1.973,.071)
        for i in range(3):
            g.box('white',.27,1.316+.149*i,.377,.159,.079,.078)
        g.cyl('red',.272,2.002,.377,.138,.097,9)
    else:
        g.cyl('bamboo',.225,.513,0,.069,1.093,9)
        g.beam('bamboo',(.304,.918,0),(-.127,.79,0),.077)
        g.cyl('dark',.226,.856,0,.074,.053,9)
        g.cyl('flow',-.124,.527,0,.01,.527,6)
        g.beam('bamboo',(-.317,.354,-.139),(.082,.354,.182),.021)
        g.cyl('bamboo',.063,.409,.178,.063,.117,8)
        g.cyl('dark',.063,.469,.178,.053,.005,8)
    g.hit(.005,.227,0,.846,.455,.716)


def _cycle(g,r):
    # Step-through frame and wire basket. Tilt toward the facade about both
    # tire contact patches. The two rims remain at the same lean angle.
    m=r.choice(['green','blue','indigo','rust'])
    def p(y,z,x=0): return (y*.132+x,y,z)
    for z in (-.528,.528):
        for j in range(24):
            def arc(i,radius,dx):
                a=i*tau/24
                return p(.316+radius*math.sin(a),z+radius*math.cos(a),dx)
            for dx in (-.019,.019):
                a,b,c,d=arc(j,.316,dx),arc(j+1,.316,dx),arc(j+1,.286,dx),arc(j,.286,dx)
                if dx<0:a,b,c,d=d,c,b,a
                g.quad('black',a,b,c,d)
            for radius,col in ((.316,'black'),(.286,'tin')):
                g.quad(col,arc(j,radius,-.019),arc(j+1,radius,-.019),
                       arc(j+1,radius,.019),arc(j,radius,.019))
            if j%2==0:
                g.beam('tin',p(.316,z),arc(j,.292,0),.005)
        g.box('tin',.042,.316,z,.104,.056,.052)
    for a,b,w in [((.316,-.528),(.314,-.095),.029),((.316,-.528),(.732,-.199),.023),
                  ((.314,-.095),(.837,-.224),.032),((.314,-.095),(.413,.152),.038),
                  ((.413,.152),(.739,.358),.035),((.316,.528),(.896,.297),.031),
                  ((.527,-.158),(.588,.235),.024)]:
        g.beam(m,p(*a),p(*b),w)
    g.beam('tin',p(.883,.299),p(1.031,.271),.024)
    g.beam('tin',p(1.031,.271,-.256),p(1.031,.271,.256),.021)
    g.ell('dark',.113,.867,-.207,.114,.047,.151)
    g.box('black',.041,.303,-.098,.112,.113,.113)
    for s in (-1,1):
        g.beam('black',p(1.031,.271,.243*s),p(1.029,.136,.259*s),.032)
        g.box('tin',.056+.072*s,.31,-.098+s*.064,.024,.018,.147)
        g.box('black',.043+.111*s,.31,-.098+s*.129,.095,.021,.053)
        g.beam('tin',p(.71,-.668,.057*s),p(.316,-.528,.049*s),.011)
    g.box('tin',.094,.711,-.545,.14,.023,.381)
    g.box('red',.094,.699,-.752,.062,.048,.029)
    g.beam('tin',p(.286,-.39),(-.192,.007,-.563),.015)
    for i in range(3):
        for s in (-1,1):
            g.box('tin',.107+s*.158,.737+i*.096,.557,.012,.013,.291)
            g.box('tin',.107,.737+i*.096,.557+s*.141,.322,.013,.011)
    for i in range(5):
        for s in (-1,1):
            g.box('tin',.107+s*.158,.836,.557+(i-2)*.066,.009,.208,.009)
            g.box('tin',.107+(i-2)*.074,.836,.557+s*.141,.009,.208,.009)
    g.box('black',.107,.733,.557,.318,.021,.28)
    g.box('white',.107,.658,.68,.059,.059,.064)
    g.hit(.055,.388,0,.327,.772,1.661)

def _stop(g):
    # Round enameled stop flag and the framed service sheet.
    g.cyl('concrete',0,.061,0,.212,.181,12)
    g.cyl('tin',0,1.119,0,.033,2.157,9)
    g.hit(0,1.017,0,.133,2.033,.153)
    for i in range(20):
        def point(k,x,rad):
            a=tau*k/20
            return (x,2.09+rad*math.sin(a),rad*math.cos(a))
        a,b=point(i,-.039,.287),point(i+1,-.039,.287)
        g.quad('red',a,b,point(i+1,.039,.287),point(i,.039,.287))
        for s in (-1,1):
            a,b=point(i,-s*.04,.287),point(i+1,-s*.04,.287)
            c,d=point(i,-s*.04,.248),point(i+1,-s*.04,.248)
            if s<0:a,b,c,d=b,a,d,c
            g.quad('tomato',a,b,d,c)
            g.quad('white',(s*-.04,2.09,0),c,d,d)
    for s in (-1,1):
        # Tiny bus pictogram, large enough to read from a passing vehicle.
        g.box('indigo',s*.043,2.103,0,.007,.228,.327)
        g.box('white',s*.049,2.133,0,.007,.117,.26)
        for k in (-1,1):
            g.box('black',s*.048,1.974,k*.107,.007,.068,.046)
            g.box('white',s*.05,2.034,k*.103,.007,.03,.036)
    g.box('tin',-.039,1.234,0,.073,.674,.437)
    g.box('paper',-.077,1.234,0,.014,.632,.402)
    g.box('indigo',-.086,1.501,0,.007,.064,.397)
    for i in range(11):
        g.box('blue',-.086,1.445-i*.044,0,.006,.006,.37)
    for j in (-1,0,1):
        g.box('black',-.086,1.221,j*.11,.006,.459,.004)
    for j in range(7):
        g.box('black',-.087,1.426-j*.044,-.143,.007,.012,.032)


def _bench(g):
    for i in range(5):
        g.box('wood',-.218+i*.105,.433,0,.097,.055,1.878)
    for i in range(3):
        g.box('cedar',.241+i*.021,.577+i*.106,0,.044,.088,1.878,0,0,-10)
    for s in (-1,1):
        g.box('tin',0,.375,s*.648,.502,.06,.061)
        g.box('tin',.24,.625,s*.648,.053,.506,.053,0,0,-10)
        for j in (-1,1):
            g.box('tin',.164*j,.157,s*.648,.064,.427,.058)
            g.box('concrete',.164*j,.022,s*.648,.124,.116,.13)
    g.hit(0,.241,0,.526,.482,1.877)


def _bins(g,r):
    # Enclosed collection station, netted wire doors, sorted sacks, lid latch.
    g.box('concrete',0,.042,0,.775,.159,1.735)
    g.box('tin',.307,.554,0,.053,.923,1.616)
    g.box('tin',0,.99,0,.708,.051,1.703)
    for s in (-1,1):
        g.box('tin',0,.54,.791*s,.62,.874,.04)
        g.box('black',-.316,.554,s*.76,.046,.87,.053)
        for j in range(3):
            pz=.125*s+j*.239*s
            g.ell(r.choice(['cloth','white','blue']),0,.392,pz,.309,.294,.226,7)
            g.ell('paper',0,.642,pz,.09,.079,.062,6)
    for i in range(20):
        g.box('green',-.319,.541,-.719+i*.076,.014,.841,.012)
    for i in range(10):
        g.box('green',-.32,.185+i*.079,0,.014,.012,1.562)
    g.box('tin',-.345,.577,0,.031,.788,.039)
    g.box('black',-.361,.884,0,.038,.059,.145)
    g.box('white',-.349,.692,.338,.018,.239,.314)
    for j in range(5):
        g.box('blue' if j else 'red',-.363,.763-j*.034,.339,.011,.014,.223)
    g.hit(0,.497,0,.682,.999,1.65)


def _utilities(g,road,grade):
    prev=None
    for i,z in enumerate((-137,-113,-80,-56,-32,-8,16,52,79,112,135)):
        x=road(z)+4.671
        y=grade(z)
        g.frame(x,y,z)
        g.cyl('concrete',0,4.416,0,.124,9.161,10)
        g.cyl('black',0,.722,0,.134,.81,10)
        for j in range(4):
            g.cyl('lemon',0,.387+.191*j,0,.139,.056,10)
        g.hit(0,2.015,0,.259,4.03,.259)
        for j in range(5):
            g.box('tin',(-1)**j*.179,2.585+.53*j,0,.209,.025,.025)
        for h in (6.132,7.759,8.704):
            g.cyl('tin',0,h,0,.136,.089,8)
        g.box('tin',0,8.69,0,1.736,.077,.082)
        g.box('tin',-.285,6.131,0,.673,.069,.079)
        for t in (-1,1):
            g.beam('tin',(0,8.155,0),(.651*t,8.692,0),.037)
        anchors=[]
        for dx,h in ((-.754,8.891),(-.267,8.891),(.648,8.891),(-.521,6.272)):
            g.cyl('white',dx,h-.092,0,.051,.185,6)
            anchors.append((x+dx,y+h,z))
        if i%3==1:
            g.box('tin',.405,7.108,0,.885,.122,.173)
            g.cyl('tin',.521,7.498,0,.233,.694,9)
            for h in (7.218,7.813):
                g.cyl('black',.521,h,0,.244,.045,9)
            g.beam('black',(.495,7.815,0),(.648,8.891,0),.022)
        if prev is not None:
            g.frame(0,0,0)
            for j,(start,end) in enumerate(zip(prev,anchors)):
                pt=start
                for n in range(1,8):
                    f=n/7
                    x1,y1,z1=[a+(b-a)*f for a,b in zip(start,end)]
                    q=(x1,y1-(2.044 if j<3 else 1.478)*f*(1-f),z1)
                    g.beam('black',pt,q,.016 if j<3 else .024)
                    pt=q
        prev=anchors


def _cover(g,road,grade,z):
    # Flush to the crowned asphalt and its longitudinal grade, including bends.
    g.frame(0,0,0)
    def pt(i,rad,h):
        a=tau*i/24
        dx=-.867+math.cos(a)*rad
        pz=z+math.sin(a)*rad
        return (road(pz)+dx,grade(pz)+.121+.049*dx/3.23+h,pz)
    for i in range(24):
        g.quad('black',pt(i,.353,.0015),pt(i,.307,.0015),pt(i+1,.307,.0015),pt(i+1,.353,.0015))
        g.quad('tin',pt(i,.307,.0009),pt(i,.283,.0009),pt(i+1,.283,.0009),pt(i+1,.307,.0009))
        g.quad('black',pt(i,.283,.0009),pt(i,0,.0009),pt(i+1,.283,.0009),pt(i+1,.283,.0009))
        if i%2==0:
            g.quad('tin',pt(i,.245,.0021),pt(i,.121,.0021),pt(i+1,.121,.0021),pt(i+1,.245,.0021))


def dress(S,road,grade,edo):
    """Emit roadside furnishing without modifying terrain, roads or buildings."""
    r=random.Random(921701)
    def place(g,side,z,offset=5.262,old=False):
        fn=edo if old else road
        yaw=math.degrees(math.atan(fn(z+.5)-fn(z-.5)))+(180 if side<0 else 0)
        g.frame(fn(z)+side*offset,grade(z)+(6 if old else 0),z,yaw)
    g=Geo(S,'Street_Utilities')
    _utilities(g,road,grade)
    for z in (-141,-116,-87,-54,-19,11,63,90,127):
        _cover(g,road,grade,z)
    g.finish()
    g=Geo(S,'Street_LakesideStop')
    place(g,1,45.4,5.132)
    _stop(g)
    place(g,-1,47.10,4.76)
    _stop(g)
    place(g,1,47.7,5.471)
    _bench(g)
    place(g,1,49.22,5.414)
    _garden(g,r)
    g.finish()

    # Negative-side clearway for the breakfast stalls. The approach to each
    # store is reserved by the 3.44 m separation from its centre line.
    items={'flower':lambda: _garden(g,r),'cycle':lambda: _cycle(g,r),
           'rack':lambda: _tools(g,r),'crate':lambda: _crate(g,r),
           'wall':lambda: _wall(g,r,False),'pump':lambda: _water(g,r,True),
           'bins':lambda: _bins(g,r)}
    specials={-141:'wall',-129:'bins',-93:'cycle',-81:'pump',-69:'crate',
              -57:'cycle',-45:'rack',-33:'crate',-21:'pump',-9:'cycle',
              3:'wall',15:'rack',27:'crate',63:'cycle',87:'bins',111:'pump',135:'wall'}
    for a in range(-144,145,48):
        g=Geo(S,'Street_Fronts_'+str(a))
        for lot in range(a,min(a+48,145),12):
            if lot in (-108,36):continue
            for side in (1,-1):
                if side<0 and -96<=lot<=24:continue
                if side>0 and lot==48:continue
                for end in (-1,1):
                    pz=lot+3.44*end
                    if abs(pz+104)<7.5 or abs(pz-36)<7.3:continue
                    if side>0 and end>0 and lot+3 in specials:
                        name=specials[lot+3]
                    else:
                        name=r.choice(['flower','flower','flower','rack','crate','wall',None])
                    if not name:continue
                    place(g,side,pz,5.435 if name!='cycle' else 5.401)
                    items[name]()
                    if name in ('flower','crate') and r.random()<.727:
                        place(g,side,pz+.681*end,5.288)
                        _garden(g,r)
        g.finish()

    # Only wood, stone, earthenware and bamboo on the old route.
    for a in (-36,12,60,108):
        g=Geo(S,'Edo_Gardens_'+str(a))
        for z in range(a,min(a+48,141),16):
            for side in (1,-1):
                for direction in (-1,1):
                    pz=z+4.27*direction
                    if min(abs(pz-36),abs(pz+16),abs(pz-84))<6:continue
                    place(g,side,pz,5.893,True)
                    choice=r.randrange(6)
                    if choice==0:_water(g,r,False)
                    elif choice==1:_tools(g,r)
                    elif choice==2:_crate(g,r,True)
                    elif choice==3:_garden(g,r,True)
                    else:_wall(g,r,choice==4)
        g.finish()
