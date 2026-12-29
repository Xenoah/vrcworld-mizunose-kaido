"""Hida street kit. metres, +Y up, road on -Z. No state is shared between lots."""
import math
import random

def house(g, seed, width, depth, kind):
    """Emit one lot. Stable primary silhouettes across all three detail levels."""
    # All public lots use the same accessible 9 x 12 m layout.
    if kind in ('shop','soba','cafe','craft','ryokan','inn'):
        return shell(g,seed,kind)
    if kind in ('gassho','yose'):
        return _thatched(g,seed,width,depth,kind=='gassho')
    plan = random.Random(seed)
    r = random.Random(str(seed) + '_joinery')
    choose = plan.choice
    near, far = (g.lod == 0, g.lod >= 2)
    kura,farm=kind=='kura',kind=='farm'
    w,d = float(width),float(depth)
    a,b = w/2,d/2
    post = choose(['dark','wood','dark','cedar'])
    siding = choose(['board','wood','cedar','board'])
    roof = choose(['tile','tile','tile','tin','rust' if farm else 'tile'])
    if kura: roof,post,siding = 'tile','dark','dark'
    upper = 'plaster' if kura or farm or plan.random()<.43 else choose([siding,'wood','board'])
    short = not kura and plan.random() < (.39 if farm else .16)
    floor = plan.uniform(2.72,3.14)
    e = floor + (plan.uniform(.44,.95) if short else plan.uniform(2.12,2.64))
    if kura: e = plan.uniform(4.48,5.57)
    pitch = plan.uniform(.31,.45) if not farm else plan.uniform(.48,.62)
    ridge = e + b*pitch
    ext = plan.uniform(.94,1.38) if not kura else .58
    side = plan.uniform(.18,.31)
    rw = w+2*side
    bays = min(7,max(2, round(w/plan.uniform(1.65,2.38))))
    span = (w-.20)/bays
    xs = [-a+.10+i*span for i in range(bays+1)]
    centers = [x+span*.5 for x in xs[:-1]]
    entrance = plan.randrange(bays)
    door = centers[entrance]
    panes = choose(['paper','glass','glass','glass'])
    latt = choose(['dark',post,post,'cedar'])
    mailbox = choose(['rust','tin','dark','tin','dark'])
    window = choose(['paper','glass','glass','dark'])
    veranda = (not (short or kura) and plan.random()<.21)
    door_side = 1 if door<0 else -1
    prop = centers[0 if door_side<0 else -1]
    high_sill = plan.uniform(.41,.71)
    inset = choose([.095,.16,.19])
    offsets = [choose([0,0,0,1,2]) for _ in centers]
    screen = choose([.068, .078, .096, .115])
    # A solid core and two gable ends remain visible from uphill and the alleys.
    box,beam,cyl,quad = g.box,g.beam,g.cyl,g.quad
    def bar(m,x,y,z,sx,sy=.083,sz=.10):
        box(m,x,y,z,sx,sy,sz)
    box('stone',0,-.66,b,w+.055,1.88,d+.042)
    box('plaster' if kura else siding,0,(floor+.25)/2,b,w,floor-.25,d)
    box(upper,0,(e+floor)/2,b,w,e-floor,d)
    for s in (-1,1):
        x=s*(a-.002)
        za,zb=(d,0) if s>0 else (0,d)
        quad(upper,(x,e-.003,za),(x,e-.003,zb),(x,ridge,b-s*.03),(x,ridge,b+s*.03))
    # The eave extensions are measured horizontally, not along the roof plane.
    angle = math.degrees(math.atan(pitch))
    slope = math.hypot(1,pitch)
    for s,extn in ((-1,ext),(1,.75)):
        run = b+extn
        z = b+s*run*.5
        y = ridge-pitch*run*.5+.071
        box(roof,0,y,z,rw,.182,run*slope+.05,s*angle)
        if not far:
            box('dark',0,y-.108,z,rw-.047,.105,run*slope+.021,s*angle)
            bar(post,0,e-pitch*extn-.095,b+s*(run-.037),rw,.186,.109)
            if near:
                for k in (-1,1):
                    box(post,k*(rw*.5-.022),y-.022,z,.071,.216,run*slope+.095,s*angle)
                # Raised seams, ribs cast a narrow shadow across the roof.
                n=min(28,round(rw/(.305 if roof=='tile' else .43)))
                for i in range(n+1):
                    x=(i/n-.5)*(rw-.13)
                    box(roof,x,y+.102,z,.056 if roof=='tile' else .028,.053,run*slope,s*angle)
    bar(roof,0,ridge+.153,b,rw+.077,.213,.285)
    if not short and not kura:
        # Lower rain hood at the eaves. A thin, dark underside reads in shadow.
        hood = 1.28 if veranda else min(1.32, ext+.015)
        box(roof,0,floor-.051,-hood/2,w+.18,.137,hood*1.052,-16)
        if not far:
            bar('dark',0,floor-.293,-hood+.022,w+.177,.158,.115)
            bar(post,0,floor+.174,-.053,w+.037,.196,.179)
    if kura:
        box(siding,0,.994,-.054,w,1.49,.11)
        for k in (-1,1): box(siding,k*(a+.043),.982,b,.09,1.49,d)
        door = 0
        bar('dark',0,1.38,-.163,2.35,2.53,.28)
        bar('dark',0,e-.916,-.058,1.16,1.12,.146)
        box('tile',0,2.75,-.499,2.91,.14,1.15,-18)
        if far: return
        for k in (-1,1):
            bar('plaster',k*1.16,1.43,-.224,.196,2.56,.298)
            bar('wood',k*.482,1.364,-.323,.94,2.316,.082)
            bar('plaster',k*.594,e-.916,-.129,.178,1.226,.204)
            bar('dark',k*.776,e-.91,-.176,.326,1.07,.084)
            for yy in (.562,1.349,2.19):
                bar('black',k*.772,yy,-.379,.417,.065,.04)
            if near:
                for n in range(7):
                    bar('dark',k*(.07+n*.139),1.362,-.37,.027,2.3,.048)
                bar('brass',k*.088,1.145,-.425,.071,.219,.066)
        bar('stone',0,.032,-.409,2.64,.212,.823)
        for n in range(-3,4): bar('black',n*.136,e-.92,-.149,.037,1,.064)
        for yy in (e-1.493,e-.334): bar('plaster',0,yy,-.146,1.42,.15,.238)
        box('tile',0,e-.217,-.29,1.71,.089,.62,-18)
        if near:
            for x in (1.21,-1.21): beam(post,(x,2.316,-.273),(x,2.56,-.829),.11)
            # Slatted, ventilated base and iron fire-door hinges.
            for k in (-1,1):
                for i in range(max(0,int((a-1.33)/.165))):
                    bar('board',k*(1.33+i*.165),1.02,-.126,.042,1.417,.044)
                for i in range(min(40,int(d/.285))):
                    box('board',k*(a+.101),1.01,.154+i*.285,.045,1.421,.044)
                box('dark',k*(a+.031),1.737,b,.164,.154,d+.186)
                box('dark',k*(a+.059),e-.053,b,.17,.184,d+.144)
            bar('dark',0,1.738,-.126,w+.112,.149,.12)
    else:
        # Long horizontal bands survive at distance and prevent the core from
        # showing through between the closer projecting lattice panels.
        bar('dark',0,1.395,-.04,w-.108,1.986,.085)
        if not short: bar(window,0,floor+.975,-.023,w-.351,1.277,.055)
        bar(post,0,floor-.541,-.103,w+.06,.223,.199)
        bar(siding,door,1.29,-.089,span-.103,2.222,.052)
        if far: return
        for x in xs:
            bar(post,x,(e+.17)/2,-.079,.148,e-.17,.178)
        bar(post,0,.338,-.092,w+.034,.131,.17)
        bar('dark',0,e-.132,-.075,w+.148,.222,.262)
        bar(post,0,2.15,-.117,w+.044,.106,.13)
        if not short:
            bar(post,0,floor+.377,-.115,w+.011,.122,.145)
            bar(post,0,floor+1.61,-.096,w+.044,.116,.15)
        bar('stone',door,-.059,-.279,span+.108,.356,.598)
        bar('stone',door,.081,-.149,span-.011,.22,.302)
        for i,x in enumerate(centers):
            ww=span-.144
            if i==entrance:
                # Recessed pair of sliding leaves.
                for k in (-1,1):
                    q=door+k*ww*.244
                    bar(panes,q,1.354,-.13,ww*.45,1.364,.044)
                    bar(latt,door+k*.029,1.134,-.167,.055,1.934,.086)
                    if near:
                        for yy in (.571,1.08,1.928):
                            bar(latt,q,yy,-.171,ww*.483,.059,.083)
                        for n in range(1,8):
                            bar(latt,door+k*(ww*n/16),1.287,-.165,.029,1.389,.051)
                        bar('brass',door+k*.088,1.086,-.225,.034,.194,.033)
            else:
                sill = high_sill if offsets[i]!=1 else .352
                height = 2.098-sill
                shutter = offsets[i]==2
                z=-inset-.073
                bar(siding if shutter else panes,x,sill+height*.5,z,ww,height,.105)
                bar(post,x,sill-.05,z-.019,ww+.065,.104,.266)
                bar(latt,x,1.094,z-.085,ww,.063,.098)
                bar(latt,x,sill+.5*height,z-.069,.055,height,.082)
                if near:
                    for k in (-1,1):
                        bar(post,x+k*ww*.487,sill+.5*height,z-.05,.059,height,.148)
                    bar(post,x,2.061,z-.08,ww,.083,.127)
                    if sill>.40: bar(siding,x,(sill+.29)/2,z,ww,sill-.291,.104)
                    count=max(4,min(76//(bays-1),round(ww/(.205 if shutter else screen))))
                    for n in range(1,count):
                        cut = (.23 if n%3 and offsets[i]==1 else 0)
                        bar(latt,x+(n/count-.5)*ww,sill+(height-cut)*.5,z-.085,.031,height-cut,.046)
                    for yy in (sill+.14,1.81): bar(post,x,yy,z-.068,ww,.044,.075)
            if not short:
                bar(post,x,floor+.998,-.071,.062,1.135,.088)
                if near:
                    for k in (-1,1):
                        bar(latt,x+k*ww*.28,floor+.998,-.081,.047,1.124,.092)
                    bar(latt,x,floor+1.269,-.098,ww,.047,.049)
                    if offsets[i]==2:
                        bar(siding,x+ww*.32,floor+.994,-.119,ww*.349,1.084,.116)
        # Projecting bracket arms under the hood.
        for x in xs:
            if not short:
                box(post,x,floor-.223,-.538,.109,.111,1.13,-16)
                if near:
                    beam(post,(x,floor-.496,-.134),(x,floor-.285,-.642),.099)
        if veranda:
            bar('wood',0,floor+.352,-.439,w+.061,.138,.89)
            bar(post,0,floor+1.177,-.816,w+.103,.111,.118)
            bar(post,0,floor+.536,-.816,w+.047,.085,.084)
            for x in xs: bar('dark',x,floor+.776,-.817,.095,.812,.095)
            if near:
                n=min(36,int(w/.16))
                for j in range(n): bar(post,(j+.5-n/2)*w/n,floor+.842,-.811,.046,.622,.053)
    # Gable trusses, water goods, and service lanes.
    for s in (-1,1):
        x=s*(a+.038)
        box(post,x,e-.091,b,.126,.175,d+.14)
        if not kura:
            box(post,x,floor-.13,b,.125,.169,d+.154)
            box(post,x,(e+.206)*.5,d-.076,.11,e-.206,.173)
            box(post,x,(e+.206)*.5,b,.116,e-.206,.171)
            box('glass',s*(a+.024),1.47,d*.68,.061,.89,min(1.23,d*.25))
            if near:
                for yy in (.99,1.919):
                    box(post,x,yy,d*.68,.162,.096,min(1.37,d*.25+.116))
                for j in (-1,0,1):
                    box(post,x,1.456,d*.68+j*min(.591,d*.123),.125,.92,.058)
                for j in (-1,1):
                    box(post,x,(e+.206)*.5,b+j*b*.499,.101,e-.206,.124)
        if near:
            for j in (-1,0,1):
                rise=b*pitch*(1-abs(j)*.5)
                box(post,x,e+.5*rise,b+j*b*.5,.104,rise,.104)
            for j in (-1,1):
                box(post,x,e+b*pitch*.5-.085,b+j*b*.5,.12,.156,b*slope,j*angle)
    if not kura:
        bar(post,0,floor-.123,d+.023,w+.042,.132,.119)
        bar('glass',0,1.584,d+.037,w*.48,1.039,.107)
        if near:
            for j in range(-3,4):
                bar(post,j*w*.08,1.586,d+.107,.076,1.122,.097)
            for yy in (1.06,2.11): bar(post,0,yy,d+.116,w*.50,.097,.112)
    if not near: return
    for k in (-1,1):
        bar('dark',k*(rw*.5-.061),ridge+.222,b,.157,.325,.332)
    gutter_y = e-ext*pitch-.073
    pipe = 'rust' if roof=='rust' else 'tin'
    bar(pipe,0,gutter_y,-ext-.064,rw+.057,.088,.117)
    x=door_side*(a-.088)
    z=-.323
    cyl(pipe,x,(gutter_y-.223)*.5,z,.044,gutter_y-.223,8)
    beam(pipe,(x,gutter_y-.234,z),(x,gutter_y,-ext-.041),.086)
    for yy in (.437,1.86,gutter_y-.425): cyl('black',x,yy,z,.055,.042,8)
    n=min(28,round(w/.379))
    for j in range(n+1):
        box(post,(j/n-.5)*(w-.101),e-.176-pitch*ext*.5,-ext*.5,.074,.097,ext*slope,-angle)
    if kura: return
    # Local objects are kept within the rain shadow. Avoid an identical item
    # outside every lot and leave the entrance and neighboring alley clear.
    if r.random() < .59:
        # An outdoor condenser on concrete feet behind a simple timber screen.
        bar('concrete',prop,.451,-.499,.814,.592,.386)
        bar('dark',prop,.46,-.703,.467,.458,.024)
        for j in range(8):
            bar('tin',prop,.259+j*.058,-.726,.467,.022,.032)
        for k in (-1,1):
            bar('stone',prop+k*.281,.073,-.49,.105,.176,.431)
        bar('tin',prop+.318,.456,-.701,.051,.546,.03)
    elif farm:
        for j in range(5):
            for k in range(3):
                beam(['wood','cedar','board'][(j+k)%3],(prop+(k-1)*.182,.122+j*.167,-.316),
                     (prop+(k-1)*.182,.122+j*.167,-r.uniform(.731,.844)),.168)
    else:
        # A pot and a spray of blade leaves. Two-sided faces also work in
        # single-sided material sets when the camera looks back up the street.
        for k in (-1,1):
            q=prop+k*.216
            cyl('rust' if k==-1 else 'stone',q,.122,-.591,.142,.293,9)
            cyl('dark',q,.273,-.591,.149,.042,9)
            for j in range(6):
                t=j*2.4+k
                h=r.uniform(.16,.403)
                dx,dz=math.cos(t)*.161,math.sin(t)*.161
                p1=(q,.275,-.591)
                p2=(q+dx*.54-dz*.225,.305+h*.695,-.591+dz*.54+dx*.225)
                p3=(q+dx,.271+h,-.591+dz)
                p4=(q+dx*.54+dz*.225,.305+h*.695,-.591+dz*.54-dx*.225)
                quad('green',p1,p2,p3,p4)
                quad('green',p4,p3,p2,p1)
    # A plain, weathered residential letterbox beside the sliding doors.
    q=door+door_side*span*.509
    bar(mailbox,q,1.237,-.307,.294,.248,.195)
    bar('black',q,1.281,-.411,.242,.027,.025)
    bar('tin',q,1.375,-.332,.333,.031,.246)
    if r.random()<.57:
        q=-door_side*(a-.112)
        bar('tin',q,1.976,-.305,.227,.307,.142)
        bar('black',q,2.001,-.385,.157,.105,.022)
        bar('tin',q,1.103,-.337,.039,1.554,.043)
        # Small TV aerial on an uphill roof pitch, with transverse elements.
        q=a*.519
        cyl('tin',q,ridge+.455,b+.684,.021,1.832,6)
        bar('tin',q,ridge+1.375,b+.684,1.27,.027,.034)
        for j in range(-2,3):
            bar('tin',q+j*.266,ridge+1.39,b+.684,.027,.022,.617-j*.064)

def shell(g,seed,kind):
    """Walk-in frontage, 9 x 12 m. Furniture and shop signs are separate."""
    kind = {'shop':'craft','ryokan':'inn'}.get(kind,kind)
    p=random.Random(str(seed)+'_shell')
    near,far=g.lod==0,g.lod>=2
    post = 'dark' if kind in ('inn','soba') else 'wood'
    wall = 'plaster' if kind in ('inn','cafe') else 'board'
    roof = 'rust' if kind=='craft' else 'tile'
    glass = 'paper' if kind=='inn' else 'glass'
    b=g.box
    def block(mat,x,y,z,w,h,d):
        b(mat,x,y,z,w,h,d)
        if near: g.hit(x,y,z,w,h,d)
    b('stone',0,-.89,6,9,1.58,12)
    # The floor and the walls are collider primitives. All trim is cosmetic.
    block('wood',0,.0,6,9,.20,12)
    block('dark',0,3.30,6,9,.20,12)
    b('plaster',0,1.65,11.86,8.40,3.10,.28)
    # Include the closed shoji in the back wall and pillar trim in both side walls.
    if near:g.hit(0,1.65,11.7505,8.40,3.10,.499)
    block(post,0,2.81,.19,2.1,.78,.38)
    for s in (-1,1):
        x=s*4.35
        if near:
            g.hit(s*4.286,1.65,6,.428,3.1,12)
            g.hit(s*2.625,1.65,.19,3.15,3.10,.38)
        for lo,hi in ((.38,2.20),(4.40,7.50),(9.70,12)):
            b('plaster',x,1.65,(lo+hi)*.5,.30,3.10,hi-lo)
        for z in (3.3,8.6):
            b('plaster',x,.55,z,.30,.9,2.2)
            b('plaster',x,2.85,z,.30,.70,2.2)
            for yy in (.993,2.505): b(post,x,yy,z,.39,.105,2.39)
            for j in (-1,0,1): b(post,x,1.75,z+1.08*j,.345,1.51,.095)
            if near:
                for j in range(-6,7):
                    if not j: continue
                    b('wood',x,1.75,z+j*.152,.089,1.46,.036)
                for yy in (1.37,2.14): b(post,x,yy,z,.13,.041,2.19)
        b('board',s*2.625,.45,.19,3.15,.70,.38)
        b(wall,s*2.625,2.74,.19,3.15,.92,.38)
        for xx,ww in ((1.20,.30),(4.21,.58)): b(post,s*xx,1.54,.19,ww,1.48,.38)
        for yy in (.792,2.282): b(post,s*2.635,yy,.15,2.77,.12,.499)
        b(post,s*1.15,1.65,.152,.20,3.10,.484)
        b(post,s*4.37,1.65,.125,.207,3.10,.51)
        n=26 if near else 8
        for j in range(1,n):
            b(post,s*(1.35+2.57*j/n),1.54,.029,.034 if near else .06,1.423,.105)
        for yy in (1.104,1.864): b(post,s*2.635,yy,.087,2.57,.047,.071)
        if near:
            for z in (.46,2.14,4.46,6.,7.436,9.764,11.65):
                b(post,s*4.264,1.65,z,.174,3.1,.13)
            for yy in (.234,2.863):
                b(post,s*4.266,yy,6,.17,.146,11.31)
                b(post,s*2.625,yy,.263,3.15,.181,.288)
            for j in range(17):
                b('cedar',s*(1.2+j*.194),.436,-.025,.043,.656,.06)
    b(post,0,2.484,-.049,9.088,.122,.217)
    b(post,0,2.915,-.084,9.088,.142,.204)
    if near:
        for x in (-3.95,-2.075,0,2.075,3.95): b(post,x,1.65,11.756,.157,3.1,.156)
        for yy in (.225,2.90): b(post,0,yy,11.735,8.4,.151,.13)
        for j in range(1,10): b('wood',0,3.224,j*1.18,8.423,.062,.142)
    # Deep drip roof and upper storey.
    e=p.uniform(5.625,6.419)
    pitch=p.uniform(.302,.413)
    ridge=e+6*pitch
    b(wall,0,(e+3.4)/2,6,9,e-3.4,12)
    b(roof,0,3.066,-.687,9.36,.134,1.493,-14)
    b(post,0,2.802,-1.343,9.346,.141,.141)
    b(post,0,3.355,-.065,9.116,.223,.157)
    b(glass,0,4.375,-.047,8.526,1.391,.109)
    for i in (-1,1):
        x=i*4.50
        za,zb=(12.,0.) if i>0 else (0.,12.)
        g.quad(wall,(x,e,za),(x,e,zb),(x,ridge,6-i*.03),(x,ridge,6+i*.03))
        run=7.22 if i<0 else 6.74
        angle=math.degrees(math.atan(pitch))*i
        z=6+i*run*.5
        y=ridge-run*pitch*.5
        b(roof,0,y+.071,z,9.472,.205,run*math.hypot(1,pitch)+.05,angle)
        b(post,0,ridge-run*pitch-.074,6+i*run,9.46,.168,.134)
        if near:
            for j in range(-15,16):
                b(roof,j*.304,y+.187,z,.062,.057,run*math.hypot(1,pitch),angle)
            b(post,x,e,6,.136,.182,12.27)
            b(post,x,e+3*pitch,6,.14,6*pitch,.183)
            b(post,x,4.609,6,.143,2.524,.18)
            b(post,x,3.381,6,.151,.211,12.29)
    b(roof,0,ridge+.188,6,9.568,.197,.271)
    for yy in (3.693,5.084,e-.102):
        b(post,0,yy,-.1,9.069,.126,.215)
    for j in range(-3,4):
        b(post,j*1.435,(3.411+e)*.5,-.12,.137,e-3.411,.171)
        b(post,j*1.435,2.991,-.719,.117,.123,1.388,-14)
    if near:
        n = 47 if kind=='craft' else 37
        for j in range(1,n):
            b(post,(j/n-.5)*8.522,4.374,-.127,.055,1.317,.089)
        b(post,0,4.667,-.127,8.522,.047,.105)
        for j in range(-13,14):
            b(post,j*.33,e-.16-pitch*.597,-.589,.081,.112,1.25,-math.degrees(math.atan(pitch)))
            b(roof,j*.33,3.138,-.687,.051,.043,1.462,-14)
        if kind=='inn':
            b('wood',0,3.529,-.484,9,.126,.978)
            for yy in (3.737,4.488): b('dark',0,yy,-.91,9.058,.095,.095)
            for j in range(-26,27): b(post,j*.17,4.081,-.91,.052,.854,.057)

def _thatched(g, seed, w,d, gassho):
    """Two different roof constructions. Ridge along z, entry at z=0."""
    p=random.Random(str(seed)+'_thatch')
    r=random.Random(str(seed)+'_straw')
    b,quad,beam=g.box,g.quad,g.beam
    a,c=w*.5,d*.5
    near,far=g.lod==0,g.lod>=2
    wood=p.choice(['wood','dark','wood','cedar'])
    board=p.choice(['board','cedar','board'])
    clay=p.choice(['plaster','board','plaster'])
    weather=random.Random(str(seed)+'_weather')
    pitch=p.uniform(1.19,1.46) if gassho else p.uniform(.591,.923)
    side=p.uniform(.78,1.04)
    A=a+side
    C=c+.932
    E=p.uniform(2.49,2.76)     # centre of cut bundles at the drip line
    H=E+side*pitch-.32 if gassho else E-.028
    R=E+A*pitch
    h=C*weather.uniform(.203,.463)
    ridge_start,ridge_end=(-.932,d+.932) if gassho else (c-h,c+h)
    front=p.choice(['paper','glass','glass'])
    door=p.choice([-1,0,1])
    # Heavy foundation course and dark lower siding.
    b('stone',0,-.634,c,w+.08,1.932,d+.102)
    b(clay,0,(.285+H)/2,c,w,H-.285,d)
    b(board,0,.738,c,w+.055,.85,d+.05)
    b('dark',0,1.483,-.051,w-.526,1.351,.117)
    b(wood,0,2.198,-.108,w+.144,.198,.189)
    b(wood,0,H-.096,-.074,w+.182,.196,.209)
    span=(w-.321)/5
    b(board,door*span,1.182,-.156,span-.047,1.958,.114)
    if not far:
        b('stone',door*span,.014,-.397,span+.14,.273,.874)
        for j in range(-2,3):
            x=j*span
            if j==door:
                b('dark',x,1.369,-.217,span-.18,1.211,.045)
                b(wood,x,1.224,-.269,.084,1.85,.094)
                if near:
                    for u in range(1,15): b(wood,x+span*(u/15-.5),1.362,-.248,.038,1.218,.068)
                    for yy in (.728,1.089,1.998): b(wood,x,yy,-.252,span-.10,.069,.086)
                    b('brass',x+.097,1.024,-.313,.058,.248,.046)
            else:
                b(front,x,1.487,-.122,span-.135,1.187,.062)
                b(wood,x,1.494,-.167,.075,1.251,.104)
                b(wood,x,.843,-.174,span,.115,.202)
                if near:
                    for u in range(1,12):
                        b(wood,x+span*(u/12-.5),1.494,-.174,.027,1.172,.056)
                    for yy in (1.162,1.967): b(wood,x,yy,-.163,span,.053,.067)
        for j in range(6):
            x=(j-2.5)*span
            b(wood,x,(H+.28)/2,-.126,.171,H-.28,.194)
            if near:
                b(wood,x,(H+.28)/2,d+.085,.171,H-.28,.194)
                b(wood,x,H-.127,-.366,.156,.143,.808)
        if near:
            b(wood,0,H-.124,d+.068,w+.16,.193,.198)
            b('glass',0,1.49,d+.046,w*.61,1.16,.135)
            b(wood,0,2.127,d+.087,w+.163,.167,.223)
        for s in (-1,1):
            x=s*(a+.042)
            b(wood,x,H-.127,c,.177,.226,d+.213)
            b('dark',x,1.464,c,.073,1.136,d*.739)
            b(wood,x,2.094,c,.196,.166,d+.176)
            b(wood,x,.845,c,.231,.122,d+.234)
            for j in range(6):
                z=.123+j*(d-.246)/5
                b(wood,x,(H+.27)*.5,z,.176,H-.27,.166)
                if near:
                    b(wood,s*(a+side*.429),H-.14,z,side*.921,.152,.158)
                    if j in (1,2,3):
                        b(front,s*(a+.084),1.499,z+d*.1,.073,1.062,d*.186)
                        for k in range(1,7):
                            b(wood,s*(a+.134),1.49,z+d*.2*k/7,.072,1.109,.044)
                        b(wood,s*(a+.143),1.384,z+d*.1,.08,.063,d*.196)
    if gassho:
        # The steep rafter pair meets at the occupied loft. Both gables
        # show distinct timber trusses, sill courses and silkworm lofts.
        angle=math.degrees(math.atan(pitch))
        length=A*math.hypot(1,pitch)
        cs=1/math.hypot(1,pitch)
        sn=cs*pitch
        for s in (-1,1):
            z=c+s*(c+.003)
            quad(board,(-s*a,H-.013,z),(s*a,H-.013,z),(s*.043,R,z),(-s*.043,R,z))
            b('thatch',s*A*.5,(E+R)/2,c,.001+length+.044,.704,2*C,-0.,0,-s*angle)
            if not far:
                b('straw',s*(A+.017*cs),E-.017*sn,c,.106,.666,2*C+.015,0,0,-s*angle)
                b(wood,0,H+.021,z+s*.074,w+.24,.243,.174)
                b(wood,0,(H+R-.427)/2,z+s*.042,.167,R-H-.427,.167)
                for j in (-1,1):
                    beam(wood,(j*a,H+.062,z+s*.087),(0,R-.426,z+s*.087),.169,.155)
                for level in (0,1):
                    y=H+1.136+level*2.012
                    avail=(R-y-.75)/pitch
                    if avail<.87: continue
                    x0=min(1.53,avail*.47)
                    ww=min(1.736,.77*avail)
                    b(wood,0,y-.651,z+s*.091,2*(R-y+.117)/pitch,.154,.174)
                    for k in (-1,1):
                        x=k*x0
                        b('black',x,y,z+s*.051,ww,1.156,.124)
                        b(wood,x,y,z+s*.119,.082,1.191,.085)
                        if near:
                            for u in range(-3,4):
                                if u: b(wood,x+u*ww/6,y,z+s*.132,.055,1.163,.086)
                            b(wood,x,y+.612,z+s*.119,ww+.123,.118,.124)
                            b(wood,x,y+.112,z+s*.123,ww,.044,.098)
            if near:
                # Raised courses overlap by a few centimetres. Shifted sections
                # expose the lighter ends on both gables without flat decals.
                for j in range(1,10):
                    t=(j-.5)/9
                    normal=.345+r.uniform(.001,.031)
                    b('thatch',s*(A*t+sn*normal),R-(R-E)*t+cs*normal,c,
                      length/9+.038,.057,2*C+r.uniform(.024,.142),0,0,-s*angle)
                for j in range(25):
                    z=c-C+(j+.5)*2*C/25
                    lengthen=r.uniform(.04,.19)
                    b(r.choice(['thatch','straw','straw']),s*(A+cs*lengthen*.49),
                      E-sn*lengthen*.49,z,lengthen,.625+r.uniform(-.046,.039),
                      2*C/25-.008,0,0,-s*angle)
                for j in range(11):
                    t=r.uniform(.24,.976)
                    z=r.uniform(0,d)
                    b(r.choice(['thatch','thatch','moss']),s*(A*t+sn*.409),
                      R-(R-E)*t+cs*.409,z,r.uniform(.131,.46),.043,r.uniform(.334,1.16),0,0,-s*angle)
                for j in range(11):
                    z=-.625+j*(d+1.25)/10
                    b(wood,s*(A-.43),E-.137,z,1.078,.124,.135,0,0,-s*angle)
    else:
        # Yosémune. Broad hipped roof with a sag between the corner rafters.
        # Each face shares its hip lines with its neighbours. UVs follow the
        # fall of the reed, including on the two narrowing end faces.
        age=weather.random()
        style=weather.randrange(3)       # weatherboards, tied ridge, grass cap
        flare=weather.uniform(.085,.217)
        sag=weather.uniform(.07,.206)
        thick=weather.uniform(.565,.723)
        phase=weather.uniform(0,6.28)
        if far:flare=0
        fibre='straw' if age<.24 else 'thatch'
        if far:
            b(fibre,0,E,c,A*2,thick,C*2)
        else:
            # Make a recessed dark soffit. The projecting tips, not this
            # box, form the visible cut face of the eave.
            b('dark',0,E+.017,c,A*2-.71,.438,C*2-.71)
        for s in (-1,1):
            for end in (True,False):
                span=A if end else C
                run=C-h if end else A
                length=math.hypot(run,R-E)
                tx=weather.uniform(.27,1.55)
                ty=weather.uniform(.21,1.31)
                tilt=.13*math.sin(3*tx)
                def panel(t,k):
                    w=A*(1-t)+.024*t
                    d=C*(1-t)+h*t
                    # Corner fan and small variations where each bundle
                    # was trimmed. Jitter goes to zero at every shared hip.
                    e=(1-k*k)*(1-t)
                    ripple=e*(.024*math.sin(19*k+tx)+.017*math.sin(39*k+ty))
                    y=E+thick*.5+(R-E)*t-sag*math.sin(math.pi*t)
                    y+=flare*k**4*(1-t)+ripple
                    if end:return -s*k*w,y,c+s*(d+ripple*.84)
                    return s*(w+ripple*.84),y,c+s*k*d
                def reed(t,k):
                    x,y,z=panel(t,k)
                    return (x,y,z), (tx+(x if end else z-c)/2.63,
                                     ty+t*length/3.42+tilt*k+.018*math.sin(8*k+ty))
                def edge(k):
                    x,y,z=panel(0,k)
                    dx,dz=x/A,(z-c)/C
                    wave=(1-k*k)*(.048*math.sin(14*k+phase)+.025*math.sin(32*k+tx))
                    # A rolled, overhanging lip, a sun bleached cut and a
                    # ragged wedge of fibres below, tapering into the shade.
                    return [(x+dx*q,y-v,z+dz*q) for q,v in (
                            (0,0),(.081,thick*.275),(-.074+wave,thick+wave),
                            (-.55,thick-.089+wave*.38))]
                split=1 if far else (int(span*3.55) if near else 6)
                layers=(0,.21,.59,1) if near else ((0,1) if far else (0,.425,1))
                for j in range(split):
                    l=-1+2*j/split
                    u=-1+2*(j+1)/split
                    for t0,t1 in zip(layers,layers[1:]):
                        pos,uv=zip(reed(t0,l),reed(t1,l),reed(t1,u),reed(t0,u))
                        g.face(fibre,pos,uv)
                    if far:continue
                    left,right=edge(l),edge(u)
                    tint='straw' if age<.34 or math.sin(5*l+tx)+math.cos(7*l+phase)>.78 else 'thatch'
                    for i,m in enumerate((fibre,tint,'thatch')):
                        # Upper to lower cut faces have outward normals.
                        pos=(left[i+1],left[i],right[i],right[i+1])
                        a0,a1=tx+l*span/2.28,tx+u*span/2.28
                        uv=((a0,.739-.159*i),(a0,.898-.159*i),
                            (a1,.898-.159*i),(a1,.739-.159*i))
                        g.face(m,pos,uv)
                    if near and (j+s)%3==1 and min(left[2][2],right[2][2])>d*.26:
                        # Individual loose wisps extend below the main cut.
                        x,y,z=left[2]
                        dx,dz=(x/A)*.13,((z-c)/C)*.13
                        a0=((right[2][0]-x)*.37,(right[2][2]-z)*.37)
                        quad(tint,(x+dx,y-.062,z+dz),(x+dx*.42,y+.145,z+dz*.42),
                             (x+a0[0]+dx*.42,y+.124,z+a0[1]+dz*.42),
                             (x+a0[0]*.56+dx,y-.031,z+a0[1]*.56+dz))
                if not far:
                    # Streaks of moss collect in the wet lee of a hip.
                    # Offset irregular tufts above the sloping reed surface.
                    for j in range(int((1+age*5)*(1 if near else .52))):
                        k=(.53+.35*r.random())*r.choice((-1,1))
                        t0=r.uniform(.09,.73)
                        width=r.uniform(.058,.151)
                        height=r.uniform(.042,.129)
                        def tuft(a0,b0):
                            x,y,z=panel(t0+height*a0,k+width*b0)
                            return x,y+.046,z
                        quad('moss',tuft(.1,-.52),tuft(.89,-.48),
                             tuft(1,.38),tuft(.34,.59))
                        if near:
                            quad('moss',tuft(-.23,-.12),tuft(.25,-.39),
                                 tuft(.38,.44),tuft(.04,.18))
                if not end and not far:
                    # The hip roll is made of bundles tied over the diagonal
                    # rafter and follows the same sag as the roof.
                    for k in (-1,1):
                        for t0,t1 in zip(layers,layers[1:]):
                            beam(fibre,panel(t0,k),panel(t1,k),.119,.146)
        # Three traditional ridge silhouettes. Size and style are retained
        # at distance, while the small pegs and lashings drop out first.
        cap=R+thick*.5+.093
        span=2*h
        b(fibre,0,cap,c,.824,.413,span+.326)
        if style==0:
            for s in (-1,1):
                b('dark',s*.259,cap+.255,c,.617,.098,span+.65,0,0,-s*23)
            if not far:b('wood',0,cap+.383,c,.149,.152,span+.742)
        elif style==1:
            b('straw',0,cap+.245,c,.591,.219,span+.205)
            if not far:
                for s in (-1,1):
                    b('bamboo',s*.31,cap+.239,c,.086,.094,span+.484)
        else:
            b('moss',0,cap+.229,c,.92,.152,span+.27)
            if not far:
                for s in (-1,1):
                    b('dark',s*.458,cap+.141,c,.067,.198,span+.392)
            if near:
                for i in range(9):
                    b('moss',r.uniform(-.22,.22),cap+.31,r.uniform(c-h,c+h),
                      r.uniform(.19,.39),r.uniform(.07,.175),r.uniform(.255,.56),0,r.uniform(-19,19))
        if not far:
            n=max(2,round(span/(.93 if style==1 else 1.43)))
            for j in range(n+1):
                z=c-h+j*span/n
                if (j==0 or j==n) and style!=2:
                    for s in (-1,1):
                        beam(wood,(s*.574,cap-.144,z),(-s*.193,cap+.612,z),.081)
                elif near:
                    b('bamboo' if style==1 else 'dark',0,cap+(.37 if style==1 else .34),
                      z,.79,.068,.077)
                    for s in (-1,1):
                        beam('dark',(s*.548,cap-.251,z),(s*.325,cap+.343,z),.052)
        return
    cap=R+.431
    b('thatch',0,cap,c,.815,.481,ridge_end-ridge_start+.287)
    if not far:
        b('wood',0,cap+.227,c,.609,.143,ridge_end-ridge_start+.417)
        n=8
        for i in range(n+1):
            z=ridge_start+(ridge_end-ridge_start)*i/n
            b('dark',0,cap+.323,z,.861,.094,.103)
            if near:
                for s in (-1,1):
                    beam('wood',(s*.643,cap-.404,z),(-s*.232,cap+.487,z),.077)

