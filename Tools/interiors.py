"""Enterable shops. All values local metres. Face -Z, walk in toward +Z.
Designed for the 9 x 12 m shell, finished floor at 0.10 m.
Only furniture and raised platforms receive additional collision solids.
"""
import math
import random


def interior(g, seed, kind):
    if g.lod >= 2:
        return
    r = random.Random('interior/' + str(seed) + kind)
    choice = r.choice
    rand = r.uniform
    near = g.lod == 0
    box, beam, cyl, ell = g.box, g.beam, g.cyl, g.ell
    floor = .10
    northern = seed >= 76
    stain = dict(soba='dark', craft='cedar', cafe='wood', inn='dark')[kind]
    cloth = dict(soba='indigo', craft='green', cafe='rust', inn='indigo')[kind]

    if northern:
        cloth = dict(soba='green', craft='indigo', cafe='indigo', inn='rust')[kind]
        stain = dict(soba='cedar', craft='wood', cafe='dark', inn='cedar')[kind]

    def block(x,z,width,depth,top,base=floor):
        g.hit(x, (base+top)*.5, z, width, top-base, depth)

    def label(mat,x,y,z,w,h):
        box('dark',x,y,z+.024,w+.064,h+.064,.045)
        g.quad(mat,(x-w/2,y-h/2,z),(x-w/2,y+h/2,z),
               (x+w/2,y+h/2,z),(x+w/2,y-h/2,z))

    def lathe(mat,x,y,z,profile,n=8):
        prev = None
        rays = [(math.cos(2*math.pi*i/n),math.sin(2*math.pi*i/n)) for i in range(n)]
        for radius,dy in profile:
            ring = [(x+cx*radius,y+dy,z+cz*radius) for cx,cz in rays]
            if prev is not None:
                for j in range(n):
                    g.quad(mat,prev[j-1],ring[j-1],ring[j],prev[j])
            prev = ring

    def cup(x,y,z,mat='paper',coffee=False):
        cyl(mat,x,y+.043,z,.046,.085,9)
        cyl('brown' if coffee else 'green',x,y+.086,z,.039,.002,9)
        if coffee:
            for dy in (.022,.069):
                box(mat,x+.056,y+dy,z,.037,.009,.009)
            box(mat,x+.073,y+.046,z,.008,.051,.01)

    def bowl(x,y,z,scale=1,mat='dark',inside='red'):
        s=scale
        cyl(mat,x,y+.011*s,z,.043*s,.022*s,9)
        lathe(mat,x,y,z,[(.036*s,.021*s),(.078*s,.058*s),(.096*s,.107*s)],9)
        lathe(inside,x,y,z,[(.096*s,.107*s),(.09*s,.107*s),(.056*s,.043*s)],9)
        cyl(inside,x,y+.042*s,z,.056*s,.004*s,9)

    def bottle(x,y,z,m='green',h=.31):
        scale = h/.31
        lathe(m,x,y,z,[(.042*scale,0),(.042*scale,h*.63),(.018*scale,h*.75),(.018*scale,h*.93)])
        cyl('paper',x,y+h*.39,z,.043*scale,.11*scale,8)
        cyl('brass',x,y+h*.954,z,.021*scale,h*.098,8)

    def ikebana(x,y,z,scale=1):
        if not near:
            cyl('indigo',x,y+.141*scale,z,.12*scale,.28*scale,6)
            ell('leaves',x,y+.514*scale,z,.25*scale,.28*scale,.16*scale,5)
            return
        s=scale
        lathe('indigo',x,y,z,[(.08*s,0),(.14*s,.13*s),(.124*s,.22*s),(.044*s,.32*s),(.055*s,.35*s)],10)
        cyl('black',x,y+.343*s,z,.048*s,.006,10)
        for i in range(5):
            dx=(i-2)*.16
            dz=rand(-.09,.09)
            dy=rand(.57,.97)
            beam('green',(x,y+.337*s,z),(x+dx*s,y+dy*s,z+dz*s),.009*s)
            for j in range(3):
                f = .38+j*.28
                px,py,pz=x+dx*s*f,y+(.339+(dy-.339)*f)*s,z+dz*s*f
                ell('leaves',px+(-1)**j*.029*s,py,pz,.064*s,.022*s,.031*s,5)
            if i%2:
                for j in range(5):
                    ell('red' if i==1 else 'cloth',x+(dx+.039*math.cos(j*1.257))*s,
                        y+(dy+.035*math.sin(j*1.257))*s,z+dz*s,.028*s,.03*s,.027*s,5)

    def register(x,y,z):
        box('black',x,y+.054,z,.371,.108,.294)
        box('tin',x,y+.11,z,.34,.014,.265)
        if near:
            box('black',x+.071,y+.16,z,.047,.126,.055)
            box('black',x+.071,y+.253,z,.237,.135,.039,12)
            box('glass',x+.071,y+.26,z-.021,.211,.10,.006,12)
            box('paper',x-.094,y+.157,z+.02,.099,.09,.119)
            box('white',x-.094,y+.228,z+.029,.076,.076,.005,27)
            box(cloth,x+.351,y+.013,z-.047,.238,.026,.169)
            for i in range(4):
                cyl('brass',x+.288+i*.036,y+.029,z-.048+rand(-.041,.041),.014,.006,8)

    # Worn floorboards with staggered end joints and small, flush inlays
    # along the much-travelled central strip.
    if near:
        for i in range(40):
            x = -4.095+i*.21
            start = .383
            for end in (2.72+(i%4)*.712,6.98+(i%4)*.712,11.718):
                plank = choice(['wood','cedar','wood','wood'] if abs(x)<1.05
                               else ['wood','wood','wood','dark','board'])
                box(plank,x,.1004,(start+end)/2,.208,.009,end-start-.003)
                if abs(x)<1.25:
                    for j in range(3):
                        box('cedar' if plank=='wood' else 'wood',x+rand(-.076,.076),.10535,
                            rand(start+.214,end-.214),rand(.002,.009),.0007,rand(.074,.392))
                start=end
        for i in range(31):
            box('wood',0,3.174,.57+i*.365,8.38,.048,.351)
    else:
        box('wood',0,.1,6.05,8.389,.009,11.32)
    # Cross beams and a pair of longitudinal girders, with exposed shoulders.
    for z in (.642,3.228,6.107,8.923,11.441):
        box(stain,0,2.984,z,8.39,.22,.222)
        for s in (-1,1):
            box(stain,s*4.094,1.50,z,.203,2.80,.195)
            if near:
                box('wood',3.978*s,2.805,z,.403,.159,.216)
                beam(stain,(s*4.083,2.184,z),(s*3.40,2.893,z),.112)
                box('brass',s*3.984,2.628,z,.021,.049,.063)
    for s in (-1,1):
        box(stain,s*1.313,2.793,6.046,.186,.18,11.308)
        box('board',4.161*s,.591,6.046,.071,.975,11.316)
        box('wood',4.119*s,1.104,6.046,.123,.081,11.315)
        box(stain,4.118*s,2.308,6.046,.133,.117,11.315)
        if near:
            for i in range(11):
                box('cedar',s*(.276+i*.358),3.108,6.046,.047,.074,11.315)
            box(stain,4.104*s,.163,6.046,.132,.117,11.315)
            for i in range(13):
                box('dark',4.091*s,.602,.935+i*.817,.052,.823,.039)
    # Closed sliding rear partitions and the high transom over them.
    box('board',0,1.48,11.659,8.382,2.753,.102)
    for i in range(4):
        x = (i-1.5)*.914
        z = 11.576-.041*(i%2)
        box('paper',x,1.172,z,.878,2.102,.044)
        box(stain,x,.296,z-.023,.892,.358,.042)
        box(stain,x-.452,1.167,z-.026,.061,2.119,.077)
        if near:
            for j in range(1,4):
                box('cedar',x-.447+j*.224,1.349,z-.044,.018,1.748,.032)
            for j in range(8):
                box('wood',x,.485+j*.229,z-.053,.863,.022,.024)
            box('black',x+.377,1.029,z-.063,.053,.131,.023)
    box(stain,1.829,1.161,11.504,.066,2.12,.078)
    box(stain,0,2.281,11.521,8.208,.138,.115)
    box('plaster',0,2.55,11.594,8.133,.42,.055)
    if near:
        for i in range(39):
            box(stain,(i-19)*.204,2.554,11.54,.027,.395,.046,0,0,22)
    label(('ryokan' if kind=='inn' else kind)+('2' if seed>=76 else ''),0,2.515,11.426,1.069,.356)
    # Top and bottom rings enclose lightweight paper shades, with independent
    # cables. Light anchors are in the centre of each shade.
    for x in (-2.55,2.55):
        for z in (2.4,5.95,9.45):
            box('black',x,2.891,z,.015,.518,.015)
            if not near:
                cyl('paper',x,2.49,z,.215,.316,8)
                continue
            cyl('dark',x,3.122,z,.081,.052,10)
            if kind == 'cafe':
                lathe('green',x,2.49,z,[(.261,-.106),(.084,.071),(.047,.131)],14)
                cyl('brass',x,2.629,z,.049,.047,12)
                ell('amber',x,2.397,z,.077,.088,.077,7)
            else:
                radius = .194 if kind=='inn' else .167
                cyl('paper',x,2.49,z,radius,.335,12)
                for y in (2.319,2.663):
                    cyl(stain,x,y,z,radius+.009,.018,12)
                for i in range(8):
                    a=i*math.pi*.25
                    box(stain,x+radius*math.sin(a),2.49,z+radius*math.cos(a),.009,.327,.009)
                cyl('amber',x,2.306,z,radius*.79,.011,12)

    def cabinet(x,z,w,d,y,side=0):
        block(x,z,w,d,y)
        box('board',x,(floor+y-.056)/2,z,w-.046,y-floor-.056,d-.038)
        box('cedar',x,y-.028,z,w,.056,d)
        if not near:
            return
        box(stain,x,.171,z,w-.034,.123,d-.019)
        n=max(2,round((d if side else w)/.542))
        for i in range(n):
            f = (i+.5)/n-.5
            if side:
                box(stain,x+side*(w/2-.019),.5*y+.133,z+d*f,.039,y-.289,d/n-.028)
                box('brass',x+side*(w/2+.024),y-.173,z+d*f,.069,.023,.107)
            else:
                box(stain,x+w*f,.5*y+.133,z-d/2+.013,w/n-.027,y-.289,.039)
                box('brass',x+w*f,y-.177,z-d/2-.025,.106,.023,.069)

    def table(x,z,w,d,y,base=floor):
        block(x,z,w,d,y,base)
        box('wood',x,y-.04,z,w,.08,d)
        if not near:
            box(stain,x,(base+y-.08)/2,z,w*.56,y-.08-base,d*.63)
            return
        for s in (-1,1):
            box(stain,x,y-.136,z+s*(d/2-.132),w-.138,.112,.041)
            for t in (-1,1):
                box(stain,x+s*(w/2-.105),(base+y-.08)/2,z+t*(d/2-.105),.099,y-.08-base,.099)

    def seat(x,z,sign=0,high=False):
        top = .722 if high else .533
        block(x,z,.391,.409,top+.395 if sign else top)
        if not near:
            box(stain,x,(floor+top)/2,z,.33,top-floor,.34)
            return
        box(stain,x,top-.057,z,.398,.059,.395)
        box(cloth,x,top-.015,z,.367,.042,.367)
        for i in (-1,1):
            box('wood',x+i*.146,.266,z,.04,.034,.347)
            for j in (-1,1):
                beam('wood',(x+i*.171,.105,z+j*.167),(x+i*.126,top-.071,z+j*.139),.042)
            if sign:
                beam(stain,(x+i*.141,top-.076,z+.161*sign),(x+i*.155,top+.438,z+.218*sign),.044)
        if sign:
            box('wood',x,top+.352,z+.207*sign,.4,.151,.044,sign*8)
            for j in range(-1,2):
                box('wood',x+.069*j,top+.138,z+.191*sign,.022,.307,.018,sign*8)

    def setting(x,y,z,coffee=False):
        if not near:
            return
        box('cloth' if coffee else 'indigo',x,y+.003,z,.424,.006,.277,0,rand(-4,4))
        if coffee:
            cyl('white',x,y+.012,z,.092,.014,12)
            cup(x,y+.02,z,'white',True)
            box('tin',x-.131,y+.011,z,.012,.009,.127)
            ell('tin',x-.131,y+.012,z+.075,.021,.005,.027,5)
        else:
            bowl(x,y+.007,z,.935)
            cyl('brown',x,y+.086,z,.078,.006,9)
            for i in range(4):
                cyl('green',x+rand(-.04,.04),y+.091,z+rand(-.04,.04),.014,.006,6)
            for i in (-1,1):
                box('bamboo',x,y+.011,z-.11+.009*i,.239,.008,.008)
            cup(x+.151,y+.006,z+.047)

    def kitchen(s):
        # Upper storage, open shelf and differentiated equipment.
        z = 4.925
        x = s*3.604
        cabinet(x,z,.67,6.35,.974,-s)
        box('tin',x,.992,z,.689,.036,6.35)
        box('tile',s*3.954,1.526,z,.063,1.118,6.43)
        for k in range(3):
            cz = 2.801+2.123*k
            box('board',s*3.786,2.208,cz,.331,.571,2.069)
            if near:
                for j in (-1,1):
                    box('wood',s*3.592,2.216,cz+j*.509,.043,.51,.996)
                    box('brass',s*3.556,2.204,cz+j*.078,.035,.112,.021)
        box('dark',s*3.765,1.579,6.572,.352,.052,2.658)
        for i in range(7):
            if near:
                bottle(s*3.728,1.61,5.471+.181*i,choice(['green','brown','amber']),rand(.175,.285))
            else:
                cyl('green',s*3.728,1.705,5.471+.181*i,.048,.202,6)
        if near:
            for i in range(3):
                for j in range(4):
                    cyl('paper',s*3.737,1.614+.027*j,6.903+i*.262,.11,.024,8)
            box('black',x,1.011,4.824,.464,.018,.728)
            box('glass',x,1.021,4.824,.407,.006,.672)
            box('tin',3.89*s,1.171,4.824,.032,.334,.033)
            box('tin',3.761*s,1.337,4.824,.288,.034,.034)
            box('tin',3.635*s,1.3,4.824,.034,.099,.033)
            box('paper',s*3.383,.844,4.01,.059,.274,.285)
        if kind=='soba':
            box('black',x,1.041,3.181,.559,.059,1.439)
            for i in range(3):
                pz=2.66+i*.518
                cyl('tin',x,1.219,pz,.194,.301,12)
                if near:
                    cyl('black',x,1.375,pz,.211,.019,12)
                    cyl('wood',x,1.404,pz,.051,.054,8)
                    for t in (-1,1):
                        box('black',x+.207*t,1.339,pz,.099,.05,.112)
            box('tin',x,1.898,3.09,.742,.151,1.847)
            box('wood',x,1.026,6.511,.459,.03,.853)
            if near:
                box('tin',x,1.046,6.433,.111,.011,.279)
                box('dark',x+.035,1.061,6.64,.039,.032,.155)
        else:
            box('tin',x,1.227,3.135,.47,.445,.92)
            box('black',x+.247,1.124,3.135,.042,.23,.848)
            box('tin',x+.293,1.399,3.135,.141,.116,.932)
            box('tin',x+.291,1.033,3.135,.131,.044,.922)
            if near:
                for j in range(3):
                    pz=2.84+.287*j
                    cyl('black',x+.291,1.33,pz,.041,.073,8)
                    box('black',x+.383,1.314,pz,.179,.031,.027)
                    cup(x+.275,1.054,pz,'white')
                    cup(x+.116,1.45,pz,'paper')
                    cyl('brass',x-.079,1.498,pz,.047,.092)
                box('black',x,1.171,2.254,.244,.318,.255)
                cyl('brown',x,1.415,2.254,.122,.18,10)
                cyl('black',x,1.509,2.254,.132,.023,10)
                for i in range(3):
                    pz = 6.011+i*.38
                    cyl('white',x,1.145,pz,.144,.265,10)
                    cyl('cedar',x,1.29,pz,.148,.024,10)
                    cyl('wood',x,1.315,pz,.045,.043,8)

    def dining(s):
        # Stools face the working counter with 1.12 m behind the cooks.
        kitchen(s)
        cabinet(2.068*s,4.912,.81,6.153,1.093,-s)
        register(s*2.024,1.093,2.501)
        if near:
            for i in range(4):
                for j in range(5):
                    z=3.018+1.212*i+.054*j
                    box(stain,1.656*s,.616,z,.036,.804,.019)
            box('wood',3.167*s,2.727,1.721,1.397,.069,.071)
            for j in range(7):
                px=s*(2.599+.186*j)
                box('paper',px,2.453,1.724,.152,.486,.019,0,0,(j%3)-1)
                for t in range(3+j%2):
                    box('black',px,2.607-.064*t,1.711,.046,.039,.006)
                box('red',px,2.263,1.711,.049,.046,.006)
            for t in (-1,1):
                box('tin',s*3.167+t*.592,2.935,1.721,.013,.422,.012)
        for i in range(5):
            pz=3.413+i*.924
            seat(1.258*s,pz,high=True)
            if i%2==0:
                setting(s*1.976,1.093,pz,kind=='cafe')
            elif near:
                bottle(s*2.23,1.093,pz,'brown',.229)
                cyl('tin',s*2.129,1.171,pz+.163,.061,.156,8)
                for j in range(6):
                    box('bamboo',s*2.129+rand(-.025,.025),1.236,pz+.161+rand(-.022,.022),.008,.285,.008,rand(-6,6))
        # Slight offset of the dining row between the soba shop and the cafe.
        if northern and kind=='soba':
            # A tatami dining room with a small well for the hearth.
            tatami(-2.52,2.51,False)
            tatami(-2.52,6.217,True)
            for j in (-1,1):
                box('dark',-2.52+1.212*j,.626,4.381,.073,1.052,.079)
            box('wood',-2.52,.582,4.38,2.421,.856,.061)
            block(-2.52,4.38,2.48,.074,1.16)
            if near:
                for j in range(18):
                    box('bamboo',-3.65+j*.132,.63,4.33,.038,.934,.04)
        if northern and kind=='cafe':
            # Two paired tables leave an 808 mm crossing to the window seats.
            for center in (2.692,5.188):table(2.67,center,1.246,1.688,.814)
            for j in range(4):
                zz=(2.288,3.093,4.786,5.591)[j]
                seat(1.698,zz)
                seat(3.62,zz)
                if j!=1:setting(2.454,.814,zz,True)
                if near:
                    cup(3.028,.814,zz+.096,'white',True)
                    if j==1:ikebana(2.68,.814,zz,.68)
            cabinet(2.65,7.152,2.305,.627,.862)
            for i in range(6):
                x=1.774+i*.358
                cyl('brown',x,1.019,7.136,.122,.307,12)
                cyl('brass',x,1.184,7.136,.124,.044,12)
                box('paper',x,1.023,7.013,.12,.137,.012)
        for i in range(0 if northern else 3):
            pz=2.087+i*2.394
            px=s*(-2.55 if kind=='soba' else -2.438)
            if kind=='soba':
                table(px,pz,1.598,.881,.834)
                for j in (-1,1):
                    table(px,pz+j*.782,1.529,.4,.531)
                    for k in (-1,1):
                        box(cloth,px+.376*k,.557,pz+j*.782,.381,.053,.352)
                if near:
                    bottle(px,.834,pz,'brown',.181)
                    box('wood',px,.914,pz+.138,.184,.162,.085)
                    box('white',px,.999,pz+.138,.152,.056,.028)
                setting(px+.414,.834,pz-.191)
                if i==0:
                    setting(px-.414,.834,pz+.191)
            else:
                cyl('wood',px,.808,pz,.627,.072,16)
                cyl('black',px,.469,pz,.064,.649,8)
                cyl('black',px,.139,pz,.308,.073,10)
                # Fit the 16-sided tea table with crossing narrow collision boxes.
                for w,d in ((.20,1.262),(.58,1.138),(.904,.904),(1.138,.58),(1.262,.20)):
                    block(px,pz,w,d,.844)
                for j in (-1,1):
                    seat(px,pz+j*.858,j)
                setting(px,.844,pz+.313,True)
                if i==1:
                    ikebana(px,.844,pz-.114,.44)
                elif near:
                    box(cloth,px,.861,pz-.186,.236,.032,.318,0,9)
                    box('paper',px,.884,pz-.186,.222,.025,.301,0,9)
        cabinet(2.956*s,10.615,1.805,1.087,.89)
        ikebana(2.975*s,.89,10.581,1.171)
        if kind=='soba':
            tatami(-2.622,9.92,False)
        else:
            reading_room(2.62,9.86)

    def tatami(x,z,hearth):
        # Raised six-mat platform. 14 cm step at its edge.
        box('wood',x,.155,z,2.648,.108,2.768)
        block(x,z,2.649,2.769,.24)
        for i in range(3):
            for j in (-1,1):
                cx=x+(i-1)*.879
                pz=z+j*.687
                box('bamboo',cx,.219,pz,.866,.042,1.357)
                for t in (-1,1):
                    box('green',cx+t*.418,.239,pz,.039,.006,1.354)
        if hearth:
            box('dark',x,.319,z,1.184,.151,1.171)
            box('stone',x,.395,z,.964,.026,.962)
            block(x,z,1.184,1.171,.407,.24)
            block(x,z,.85,.366,1.367,.407)
            if near:
                for i in (-1,1):
                    box('wood',x+.538*i,.427,z,.11,.089,1.187)
                    box('wood',x,.427,z+.538*i,.963,.089,.111)
                for j in range(13):
                    box(choice(['black','black','dark','stone']),x+rand(-.211,.211),.443,z+rand(-.206,.206),
                        rand(.057,.113),.072,.221,0,rand(0,180))
                box('bamboo',x,2.131,z,.077,1.944,.077)
                beam('wood',(x-.387,1.175,z),(x+.383,1.321,z),.099,.085)
                box('black',x,1.018,z,.021,.419,.021)
                lathe('black',x,.53,z,[(.118,0),(.17,.04),(.18,.122),(.125,.182)],12)
                cyl('tile',x,.715,z,.131,.025,12)
                cyl('black',x,.742,z,.034,.039,8)
                for s in (-1,1):
                    beam('black',(x+s*.135,.681,z),(x+s*.098,.866,z),.016)
                box('black',x,.866,z,.213,.017,.018)
        else:
            table(x,z,1.468,.925,.612,.24)
            setting(x+.359,.612,z-.203)
            setting(x-.359,.612,z+.203)
        for i in (-1,1):
            for j in (-1,1):
                box(cloth,x+.344*i,.298,z+j*.904,.573,.106,.535,0,rand(-5,5))
                if near:
                    box('dark',x+.344*i,.349,z+j*.904,.029,.009,.028)

    def reading_room(x,z):
        # Bench, coffee table, books, local journal and ceramic tea service.
        box(stain,x,.287,z+.845,2.156,.368,.649)
        block(x,z+.845,2.156,.649,1.07)
        box('green',x,.816,z+1.108,2.166,.581,.146,10)
        for i in (-1,0,1):
            box('green',x+i*.71,.527,z+.789,.684,.147,.517)
        table(x,z-.54,1.291,.688,.602)
        if near:
            for j in (-1,1):
                box(stain,x+j*1.109,.483,z+.835,.086,.755,.674)
                box(cloth,x+j*.753,.783,z+.907,.404,.395,.129,16,0,6*j)
            box('paper',x+.199,.617,z-.586,.399,.029,.251,0,-7)
            box(stain,x+.232,.638,z-.586,.276,.015,.214,0,12)
            box('cloth',x+.232,.653,z-.586,.241,.019,.188,0,12)
            cup(x-.36,.605,z-.592,'white',True)
        cabinet(x, z-1.113,2.169,.347,.783)
        if near:
            for i in range(24):
                pz=rand(-.027,.019)+z-1.113
                h=rand(.197,.326)
                box(choice(['indigo','board','green','red','cloth','white','brown']),x+(i-11.5)*.071,.784+h/2,
                    pz,.065,h,.202)
                box('paper',x+(i-11.5)*.071,.83,pz-.102,.045,.043,.004)

    def reception(x,z):
        cabinet(x,z,2.685,.792,1.076)
        register(x+.657,1.076,z-.021)
        ikebana(x-.969,1.076,z,.694)
        if near:
            box('dark',x-.021,1.099,z-.117,.514,.039,.324,0,-5)
            for i in (-1,1):
                box('white',x-.021+i*.118,1.128,z-.12+.01*i,.226,.027,.301,0,-5)
            box('black',x+.189,1.152,z-.117,.011,.012,.158,0,14)
            cyl('black',x-.423,1.09,z-.216,.071,.027,10)
            ell('brass',x-.423,1.123,z-.216,.067,.044,.067,8)
            cyl('black',x-.423,1.17,z-.216,.014,.014,7)

    def inn():
        reception(-2.574,3.077)
        cabinet(-2.563,5.246,2.651,.498,.852)
        box('board',-2.548,1.578,5.366,2.668,1.421,.191)
        box('wood',-2.548,2.311,5.269,2.697,.078,.262)
        if near:
            # Numbered key pegs and a couple of visible empty hooks.
            for i in range(8):
                px=-3.663+i*.317
                box('dark',px-.151,1.599,5.238,.031,1.361,.073)
                for j in range(3):
                    py=1.12+j*.411
                    box('paper',px,py+.22,5.263,.131,.061,.022)
                    box('brass',px,py+.115,5.204,.017,.017,.132)
                    if (i+j)%5:
                        box('brass',px,py+.069,5.149,.014,.093,.013)
                        box('cedar',px,py-.005,5.147,.051,.11,.026,0,0,rand(-9,9))
            for i in range(5):
                box('indigo',-3.577,.871+.044*i,5.109,.329,.04,.176)
        else:
            for j in range(3):
                box('dark',-2.548,1.039+j*.411,5.24,2.63,.029,.061)
        seat(-2.761,4.138,1)
        # Genkan storage and pairs of guest slippers.
        cabinet(3.656,1.971,.489,2.215,.931,-1)
        ikebana(3.598,.931,2.327,.719)
        for i in range(5):
            for s in (-1,1):
                px=1.427+i*.362+s*.066
                box('brown',px,.132,1.085,.11,.046,.262,0,rand(-4,4))
                if near:
                    box('cloth',px,.172,1.009,.115,.078,.122,8)
                    box('dark',px,.165,1.084,.091,.025,.119)
        if not northern:
            reading_room(2.619,4.688)
            tatami(2.62,9.96,True)
        else:
            # Irori in the foreground beside reception, scroll alcove to rear.
            tatami(2.48,4.65,True)
            tatami(2.52,9.61,False)
            box('dark',2.571,.236,11.285,2.841,.247,.587)
            block(2.571,11.285,2.841,.587,.36)
            box('indigo',2.405,1.495,11.498,.987,1.865,.041)
            box('paper',2.405,1.491,11.464,.772,1.511,.019)
            if near:
                for y in (.553,2.431):box('wood',2.405,y,11.469,1.092,.046,.061)
                for j in range(16):
                    yy=1.121+.048*j
                    box('black',2.405+.092*math.sin(yy*12),yy,11.45,.021,.098,.009,0,0,24*math.cos(j))
                box('red',2.601,.847,11.448,.084,.086,.009)
                ikebana(3.234,.361,11.253,.937)
        cabinet(-2.607,10.743,2.537,.806,.738)
        ikebana(-2.598,.738,10.676,1.222)
        box('wood',-2.837,1.286,7.49,2.197,2.367,.104)
        for j in range(5):
            px=-3.698+.424*j
            box('indigo',px,1.891,7.409,.414,1.152,.038)
            if near:
                box('cloth',px,1.421,7.386,.416,.032,.014)
                box('cloth',px,2.371,7.386,.416,.022,.014)
        block(-2.837,7.49,2.197,.104,2.47)

    def craft():
        reception(2.588,9.542)
        for s in (-1,1):
            # Wall racks. Keep the windows open to the shop along both sides.
            for pz in (1.457,5.964,10.561):
                if s==1 and pz>9:
                    continue
                px=s*3.678
                cabinet(px,pz,.47,1.481,.816,-s)
                for j in (-1,1):
                    box('dark',px,1.544,pz+j*.698,.423,1.482,.061)
                for k in range(3):
                    y=1.29+k*.497
                    box('wood',px,y,pz,.422,.057,1.414)
                if near:
                    for k in range(3):
                        for j in (-1,0,1):
                            y=.819+k*.498
                            cz=pz+.391*j
                            if k==0:
                                bowl(px,y,cz,1.343,'wood','bamboo')
                            elif k==1:
                                for t in range(3):
                                    box(choice(['wood','cedar','bamboo']),px,y+.032+t*.064,cz,
                                        .229,.063,.283,0,rand(-3,3))
                            else:
                                cyl('dark',px,y+.108,cz,.098,.216,9)
                                cyl('red',px,y+.226,cz,.104,.033,9)
                                cyl('brass',px,y+.257,cz,.029,.041,8)
                else:
                    for k in range(3):
                        box(('bamboo','cedar','red')[k],px,.934+k*.498,pz,.183,.187,1.223)
            for j in (0,1):
                if northern and s==1 and j==1:
                    continue
                x=s*(2.17 if northern else 1.87)
                z=3.031+j*3.811
                if northern and s==-1:z-=.294
                table(x,z,1.323,2.072,.806)
                box(cloth,x,.812,z,.676,.012,2.119)
                if near:
                    for i in (-1,1):
                        for u in range(3):
                            tx=x+.317*i
                            tz=z+(u-1)*.619
                            if s==1 and not j:
                                bowl(tx,.819,tz,1.377,'dark','red')
                                cup(tx+.216,.819,tz-.067,'indigo')
                            elif s==-1 and not j:
                                for k in range(3):
                                    box('bamboo' if k%2 else 'wood',tx,.84+k*.046,tz,.299,.043,.35,0,rand(-5,5))
                                for k in range(6):
                                    box('cedar',tx-.089+k*.037,.97,tz,.013,.013,.243,0,2)
                            elif s==1:
                                cyl('wood',tx,.962,tz,.132,.286,10)
                                cyl('dark',tx,1.115,tz,.132,.019,10)
                                for k in range(5):
                                    beam('bamboo',(tx,.972,tz),(tx+rand(-.173,.173),1.32,tz+rand(-.179,.179)),.021)
                            else:
                                box('cedar',tx,.924,tz,.413,.221,.312)
                                box('wood',tx,1.054,tz,.434,.048,.325)
                                box('brass',tx,1.038,tz-.171,.062,.066,.023)
                            label('tag_'+str(12+2*j+(s<0)),tx,.88,tz-.218,.16,.093)
                else:
                    box('cedar' if s<0 else 'dark',x,.948,z,1.048,.267,1.647)
        if not northern:
            table(-1.95,9.978,1.59,1.109,.881)
            ikebana(-1.956,.881,9.993,1.137)
        else:
            # Working joiner's bench, wood plane, stopped shavings and gouges.
            table(1.988,6.668,1.331,2.77,.869)
            box('wood',2.06,.929,6.567,.68,.117,1.788)
            box('bamboo',1.748,1.035,6.566,.136,.096,.321,0,8)
            box('tin',1.75,1.109,6.539,.096,.149,.018,25)
            box('dark',2.53,.987,7.618,.162,.243,.232)
            for j in range(5):
                x=1.57+.17*j
                box('wood',x,.891,7.701,.052,.048,.274)
                box('tin',x,.891,7.458,.023+.009*j,.021,.227)
                box('brass',x,.891,7.563,.059,.053,.035)
            if near:
                for j in range(17):
                    x=rand(1.467,1.655)
                    z=rand(5.692,7.289)
                    for k in range(4):
                        box('bamboo',x+.015*k,.874+.01*k,z+.018*math.cos(k),.028,.009,.02,0,10*j,k*21)
            for k in range(4):
                x=-2.9+k*.391
                box('board' if k%2 else 'wood',x,1.174,10.99,.334,2.206,.093,13)
            block(-2.311,10.99,1.58,.611,2.233)
            table(-2.231,9.288,1.968,.82,.816)
            for j in range(3):
                bowl(-2.844+j*.632,.816,9.281,1.47,'wood','bamboo')

    if kind=='soba':
        dining(1)
    elif kind=='cafe':
        dining(-1)
    elif kind=='inn':
        inn()
    elif kind=='craft':
        craft()
