"""Kitchen gardens and working yards for the seven thatched farms.
Uses geo.Geo only. No authoring-time file I/O or scene initialisation.
"""
import math
import random
from geo import Geo

TAU=2*math.pi


def _card(g,m,x,y,z,w,h,a):
    u=w*math.cos(a)
    v=w*math.sin(a)
    g.quad(m,(x-u,y,z-v),(x-u,y+h,z-v),(x+u,y+h,z+v),(x+u,y,z+v))


def _leaf(g,m,x,y,z,a,w,d,h):
    # Two faces of the same bent, tapered blade.
    u,v=math.cos(a),math.sin(a)
    b=(x,y,z)
    l=(x+u*d*.57-v*w,y+h*.83+.025,z+v*d*.57+u*w)
    t=(x+u*d,y+h,z+v*d)
    r=(x+u*d*.57+v*w,y+h*.83+.008,z+v*d*.57-u*w)
    g.quad(m,b,l,t,r)
    g.quad(m,b,r,t,l)


def _bloom(g,r,x,y,z,color):
    h=r.uniform(.34,.72)
    a=r.uniform(0,TAU)
    tx=x+.062*math.cos(a)
    tz=z+.062*math.sin(a)
    g.beam('green',(x,y,z),(tx,y+h,tz),.009)
    for i in range(4):
        _leaf(g,r.choice(('green','leaves')),x+.009*i,y+.047+i*h*.16,z,a+2.39*i,
              .039,.109,r.uniform(.03,.099))
    for i in range(6):
        _leaf(g,color,tx,y+h,tz,a+TAU*i/6,.023,.064,.009)
    g.ell('lemon' if color!='lemon' else 'carrot',tx,y+h+.018,tz,.027,.031,.027,5)


def _border(g,r,x,count,separation):
    # Rubble footing on the garden side, varying cap stones and weathering.
    length=count*separation
    g.box('stone',x,.013,0,.288,.393,length)
    for j in range(count):
        z=(j+.5)*separation-length/2
        sy=r.uniform(.136,.186)
        g.box('rock' if j%3 else 'stone',x-.031,.157,z,.331,sy,separation-.009,
              r.uniform(-6,6),r.uniform(-3,3),r.uniform(-4,4))
        if r.random()<.44:
            g.ell('moss',x-.146,.192,z+.011,.102,.081,.148,5)
        if r.random()<.74:
            _card(g,'reed',x-.207,-.084,z,.239,r.uniform(.246,.525),1.594)
    g.hit(x,.109,0,.327,.219,length)


def _fence(g,r,x,length):
    # Lashed, paired rails, with every other cane set at a slight slant.
    n=max(2,round(length/1.7))
    for i in range(n+1):
        z=length*(i/n-.5)
        g.cyl('wood',x,.395,z,.054,1.236,7)
        g.cyl('bamboo',x,1.013,z,.055,.022,7)
        for y in (.352,.812):
            g.cyl('dark',x,y,z,.071,.061,7)
    for y in (.352,.812):
        g.box('bamboo',x-.083,y,0,.063,.052,length+.155)
    for j in range(n*4):
        z=length*((j+.5)/(4*n)-.5)
        t=.047 if j%2 else -.047
        g.beam('bamboo',(x-.028,.138,z+t),(x-.028,r.uniform(.879,.967),z-t),.031)
        g.box('dark',x-.089,.817,z-.035*(1 if j%2 else -1),.075,.061,.038)
    g.hit(x-.034,.469,0,.157,.941,length)


def _plot(g,r,length,beds,trellis):
    # Local -X is the road. Raised, largely level beds sit on the sloping toe.
    half=length*.5
    g.box('earth',.023,.018,0,2.343,.343,length)
    g.hit(.031,.121,0,2.065,.281,length+.037)
    for s in (-1,1):
        g.box('board',.019,.118,s*half,2.39,.243,.066)
    _border(g,r,-1.176,round(length/.39),length/round(length/.39))
    if trellis:
        _fence(g,r,1.253,length)
    else:
        g.box('wood',1.178,.129,0,.111,.264,length+.005)
    mats=[r.choice(['carrot','lemon','white','tomato']),r.choice(['lemon','white','blue'])]
    for j in range(3):
        x=-.763+j*.748
        cultivar=beds[j]
        n=round(length/(.433 if cultivar=='head' else .374))
        g.box('field',x,.222,0,.537,.119,length-.09)
        for k in range(n):
            if r.random()<.068:continue
            px=x+r.uniform(-.087,.087)
            pz=(k+.5)*length/n-half+r.uniform(-.042,.042)
            if cultivar=='flowers':
                _bloom(g,r,px,.271,pz,r.choice(mats))
            elif cultivar=='head':
                d=r.uniform(.112,.179)
                g.ell('cabbage',px,.268+d*.66,pz,d,d*.896,d,6)
                for i in range(8):
                    _leaf(g,'green' if i%3==0 else 'leaves',px,.279,pz,
                          TAU*i/8+.2*k,.081,.217,r.uniform(.076,.185))
            else:
                for i in range(7):
                    _leaf(g,'leaves' if i%3 else 'green',px,.268,pz,2.4*i+.29*k,
                          r.uniform(.02,.051),r.uniform(.062,.189),r.uniform(.193,.478))
    if trellis:
        for s in (-1,1):
            for j in (-1,0,1):
                z=j*(half-.269)
                g.beam('bamboo',(.757+.346*s,.238,z),(.754-.047*s,1.664,z),.029)
            if s==1:g.box('bamboo',.751,1.523,0,.041,.044,length)
            for j in range(5):
                g.box('bamboo',.751+s*(.243-.041*j),.546+j*.191,0,.018,.018,length-.253)


def _woodpile(g,r):
    for s in (-1,1):
        g.box('dark',0,.605,1.152*s,.53,1.379,.085)
        g.box('wood',.219*s,.097,0,.096,.141,2.442)
    for j in range(7):
        for k in range(13-j//4):
            z=(k-6)*.168+(j//4)*.084
            y=.221+j*.143
            x=r.uniform(-.049,.032)
            g.beam(r.choice(['bark','dark','wood','board']),
                   (x-.298,y,z),(x+.314,y,z),.161,.147)
            g.box('bamboo' if (k+2*j)%3 else 'wood',x-.301,y,z,.007,.138,.139)
    g.box('tin',0,1.327,0,.905,.055,2.673,0,0,10)
    for i in range(-5,6):
        g.box('rust',0,1.359,i*.247,.903,.028,.03,0,0,10)
    g.hit(0,.648,0,.737,1.301,2.423)


def _cart(g,r):
    # Two-wheel barrow, raised shafts on legs and a slatted wooden box.
    for s in (-1,1):
        for i in range(18):
            def rim(k,rad=.36):
                return (.558*s,.364+rad*math.cos(k*TAU/18),.317+rad*math.sin(k*TAU/18))
            g.beam('black',rim(i),rim(i+1),.047,.048)
            if not i%2:g.beam('wood',rim(i),(.558*s,.364,.317),.021)
        g.box('wood',s*.274,.281,-.393,.068,.073,2.863,-7)
        g.box('dark',s*.272,.131,-1.71,.075,.084,.277,-7)
        g.box('wood',s*.289,.19,-.587,.064,.401,.071,0,0,s*5)
        for i in range(3):
            g.box('cedar',s*.438,.551+i*.101,.168,.043,.082,1.497)
            g.box('wood',0,.551+i*.101,.168+s*.744,.91,.082,.046)
        for k in (-1,1):
            g.box('dark',s*.394,.64,.168+k*.661,.071,.379,.068)
    g.box('tin',0,.369,.317,1.231,.059,.059)
    g.box('board',0,.471,.168,.919,.086,1.542)
    for j in range(4):
        g.ell('straw',r.uniform(-.084,.084),.795,-.317+j*.304,.397,.239,.236)
    for j in (-1,1):
        g.box('bamboo',0,.906,.155+j*.336,.903,.037,.041)
    g.hit(0,.453,.168,1.147,.906,1.563)
    g.hit(0,.146,-1.23,.635,.301,1.209)


def _drying(g,r):
    for j in (-1,0,1):
        for s in (-1,1):
            g.beam('wood',(.509*s,-.152,j*1.631),(-.071*s,1.898,j*1.631),.064)
        g.box('dark',0,1.671,j*1.631,.165,.108,.091)
    g.box('bamboo',0,1.725,0,.066,.065,3.684)
    for k in range(15):
        z=(k-7)*.216
        if abs(k-7)<.2:continue
        for s in (-1,1):
            for i in range(3):
                x=.097*s
                g.beam('straw' if i else 'bamboo',(x,1.699,z+(i-1)*.04),
                       (s*r.uniform(.114,.32),r.uniform(.892,1.151),z+(i-1)*.075),.056,.084)
        g.box('straw',0,1.702,z,.237,.118,.142)
        g.box('dark',0,1.554,z,.281,.027,.178)
    g.hit(0,.862,0,.874,1.734,3.521)

def _shed(g,r):
    # Pigmented cedar outbuilding, open hay bay under a long lean-to eave.
    g.box('stone',0,.057,0,3.75,.592,5.449)
    g.box('board',0,1.469,.989,3.581,2.316,3.339)
    g.box('dark',-.129,.36,-1.669,3.479,.103,1.929)
    for s in (-1,1):
        for z in (-2.557,-.698,.979,2.584):
            g.box('dark',s*1.792,1.554,z,.151,2.768,.159)
        g.box('wood',1.789*s,2.699,0,.187,.222,5.852)
        g.box('dark',0,2.741,s*2.592,3.789,.248,.191)
        for j in range(12):
            g.box('dark',1.811*s,1.511,-.483+j*.259,.062,2.131,.041)
        for h in (.512,1.841):
            g.box('wood',1.824*s,h,1,.07,.093,3.259)
    g.box('dark',0,1.557,-2.566,.137,2.51,.127)
    g.box('board',1.697,1.548,-1.617,.132,2.324,1.886)
    for i in range(10):
        g.box('wood',-.743+.156*i,1.41,-2.565,.089,2.021,.068)
    g.box('black',-1.884,1.648,.818,.066,.906,1.549)
    g.box('glass',-1.927,1.66,.817,.018,.794,1.441)
    for i in range(8):
        g.box('wood',-1.952,1.66,.14+i*.191,.031,.851,.037)
    g.box('dark',-1.957,1.63,.827,.067,.068,1.57)
    for s in (-1,1):
        g.box('board',s*1.081,3.077,0,2.314,.102,6.107,0,0,-s*19.5)
        g.box('rust',s*1.091,3.156,0,2.352,.066,6.188,0,0,-s*19.5)
        g.box('dark',s*2.173,2.71,0,.123,.199,6.148)
        for j in range(13):
            g.box('tin',1.088*s,3.199,(j-6)*.492,2.319,.028,.037,0,0,-s*19.5)
        for i in (-1,1):
            a=(i*1.815,2.758,s*2.658)
            b=(0,3.4,s*2.658)
            c=(0,2.758,s*2.658)
            if i!=s:a,b=b,a
            g.quad('board',a,b,c,c)
            g.box('wood',i*.908,3.071,2.714*s,1.927,.136,.113,0,0,-i*19.5)
    g.box('rust',0,3.55,0,.187,.121,6.251)
    for i in range(3):
        for j in range(2):
            g.box('straw',-.932,.681+.534*j,-2.151+.43*i,1.309,.53,.414)
            for s in (-1,1):
                g.box('bamboo',-1.603,.681+.534*j,-2.151+.43*i+.124*s,.026,.51,.032)
    g.hit(0,1.433,0,3.76,2.987,5.398)


def _flume(g,r):
    g.box('stone',0,.061,0,.711,.392,3.127)
    for s in (-1,1):
        g.box('stone',s*.316,.302,0,.099,.244,3.123)
        g.box('stone',0,.304,s*1.505,.547,.248,.119)
    g.box('brook',0,.341,0,.543,.02,2.937)
    g.cyl('bamboo',0,.531,1.731,.093,1.229,8)
    g.beam('bamboo',(0,1.044,1.818),(0,.836,.931),.106)
    g.box('dark',0,1.046,1.733,.204,.071,.187)
    g.cyl('flow',0,.593,.937,.019,.485,6)
    for i in range(6):
        g.ell('white',r.uniform(-.072,.072),.354,r.uniform(.887,1.023),.023,.011,.017,4)
    g.box('wood',0,.448,-.716,.851,.05,.443)
    g.cyl('wood',-.055,.637,-.731,.177,.331,11)
    for h in (.54,.731):g.cyl('black',-.055,h,-.731,.18,.015,11)
    g.cyl('dark',-.055,.806,-.731,.152,.009,11)
    g.hit(0,.215,0,.702,.438,3.128)


def _tools(g,r):
    # A tied bamboo ladder and a long-handled flat hoe resting against it.
    for s in (-1,1):
        g.beam('bamboo',(-.754,-.061,s*.256),(.054,2.879,s*.219),.049)
    for j in range(9):
        y=.245+j*.289
        x=-.671+.079*j
        g.box('wood',x,y,0,.057,.059,.621)
        for s in (-1,1):g.box('dark',x,y,s*.245,.066,.079,.067)
    g.beam('wood',(-.936,.105,-.525),(-.289,1.712,-.17),.034)
    g.box('tin',-.947,.073,-.547,.237,.022,.159,0,17,-11)
    g.hit(-.459,.746,0,.692,1.502,.631)


def _orchard(g,r):
    # Existing alpha-tested native oak cards, with exposed lower limbs.
    h=r.uniform(5.534,7.368)
    for j in range(3):
        _card(g,'oakTree',0,-.421,0,h*.434,h,j*math.pi/3)
    g.cyl('bark',0,h*.167,0,h*.019,h*.437,9)
    for i in range(6):
        a=i*2.399
        g.beam('bark',(0,h*.254,0),(1.085*math.sin(a),h*.417,1.085*math.cos(a)),.074)
    g.hit(0,1.348,0,.234,2.698,.234)
    for i in range(11):
        a=TAU*i/11
        _card(g,'reed',.431*math.sin(a),-.035,.431*math.cos(a),.369,r.uniform(.371,.829),a)


def farmsteads(S,road,grade,landY):
    """Emit eight spatial batches. No random state shared with other systems."""
    r=random.Random(174902)
    def place(side,dist,z,extra_yaw=0):
        x=road(z)+side*dist
        a=math.degrees(math.atan(road(z+.5)-road(z-.5)))+(180 if side<0 else 0)
        g.frame(x,landY(x,z),z,a+extra_yaw)

    # The foreground in the gassho approach is the working margin between
    # the houses and the road. Keep the right mill-race crossings open.
    plots=[
        ( 1,6.42,175.073,3.62,('flowers','onion','head'),False),
        (-1,6.46,175.41,4.71,('head','onion','onion'),True),
        (-1,6.36,196.3,6.44,('flowers','head','onion'),True),
        ( 1,6.38,198.04,4.93,('flowers','onion','head'),False),
        ( 1,6.55,222.0,5.85,('onion','head','head'),True),
        (-1,6.67,224.9,5.93,('onion','flowers','head'),False),
        (-1,6.31,251.36,5.34,('head','onion','flowers'),True),
        ( 1,6.48,258.5,5.71,('flowers','head','onion'),False)]
    tasks=[
        [(1,8.49,167.6,_woodpile), (1,10.6,182.71,_orchard), (1,6.545,185.75,_cart)],
        [(-1,9.71,186.35,_tools), (-1,6.921,184.971,_drying),(-1,7.52,169.74,_orchard)],
        [(-1,9.87,200.08,_orchard),(-1,8.56,196.458,_drying), (-1,6.613,202.69,_flume),(-1,9.73,213.124,_woodpile)],
        [(1,8.408,207.34,_tools), (1,6.861,209.74,_cart),(1,8.416,211.225,_woodpile)],
        [(1,11.35,219.085,_shed), (1,8.392,235.22,_tools), (1,15.739,221.677,_orchard)],
        [(-1,6.786,216.91,_cart), (-1,10.216,222.424,_orchard),(-1,7.06,235.26,_drying)],
        [(-1,9.72,249.731,_woodpile),(-1,6.287,240.09,_flume),(-1,10.387,259.726,_orchard)],
        [(1,8.432,266.147,_woodpile), (1,7.091,271.189,_drying),(1,7.88,248.97,_orchard)]]
    for i,(side,offset,z,length,bed,trellis) in enumerate(plots):
        g=Geo(S,'Hamlet_%02d'%i)
        place(side,offset,z)
        _plot(g,r,length,bed,trellis)
        for s,x,pz,detail in tasks[i]:
            place(s,x,pz)
            detail(g,r)
        for j in range(9):
            pz=z+r.uniform(-length*.469,length*.469)
            place(side,offset-r.uniform(1.435,1.697),pz)
            for k in range(3):
                _card(g,'reed',0,-.052,0,.278,r.uniform(.273,.467),k*1.047)
        # Short grasses, clover and seed heads collect on the intermittent
        # shoulder. They stop before each stone slab over the water channel.
        for j in range(72):
            pz=165+r.uniform(0,111)
            if side>0 and min(pz%12,12-pz%12)<2.46:continue
            if side<0 and 209<pz<215:continue
            place(side,r.uniform(4.64,5.19),pz)
            for k in range(3):
                a=k*1.057
                _card(g,'reed',0,-.053,0,r.uniform(.181,.392),r.uniform(.216,.485),a)
        # Offset door bays of the generated farmhouses. Riven stepping stones
        # finish below the terrain collision tolerance; no new trip edges.
        door=[(1,172,9.03),(-1,179.544,10.23),(-1,209.744,10.23),
              (1,202.344,9.03),(1,230.544,9.03),None,
              (-1,246.656,10.23),(1,263.744,9.03)][i]
        if door:
            ds,dz,front=door
            bridge=12*round(dz/12) if ds>0 else dz
            n=round((front-5.196)/.677)+1
            for j in range(n):
                p=j/(n-1)
                pz=dz+max(0,1-p*1.94)*(bridge-dz)
                place(ds,4.751+(front-5.946)*p,pz,r.uniform(-11,11))
                g.box(r.choice(['rock','stone']),0,-.024,0,r.uniform(.447,.611),.108,r.uniform(.72,.934))
        # A dense fringe in shadow behind each vegetable bed.
        t=random.Random(3814+i)
        for j in range(42):
            pz=z+t.uniform(-length*.474,length*.474)
            place(side,offset+t.uniform(1.31,1.69),pz)
            for k in (0,1):
                _card(g,'reed',0,-.045,0,t.uniform(.226,.398),t.uniform(.286,.669),k*1.56)
        # Small grass clumps bunch in the undisturbed gaps between homesteads.
        sz=[186.11,170.22,198.201,193.771,224.626,226.35,255.662,243.503][i]
        for j in range(163):
            pz=sz+t.uniform(-3.572,3.572)
            dist=t.uniform(8.697 if side<0 else 9.201,18.233)
            if i==4 and pz<222.64:continue
            if 190<pz<192.2 and side<0:continue
            place(side,dist,pz)
            for k in range(2):
                _card(g,'reed',0,-.068,0,t.uniform(.281,.539),t.uniform(.37,.811),k*1.641+.162*t.random())
        g.finish()
