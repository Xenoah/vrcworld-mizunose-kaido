"""Extra shop fittings in metres, Y up. Call dress just after interiors.interior.
All additions use furniture, masonry or beams already present in the shell.
This module leaves the geometry frame, original RNG and colliders untouched.
"""
from math import sin, cos, pi
from random import Random


def dress(g, i, kind):
    if g.lod != 0 or kind not in ('soba','craft','inn','cafe'):
        return
    rng = Random('mizunose/rack/%d/%s'%(i,kind))
    pick = rng.choice
    b, c, e, bar, quad = g.box, g.cyl, g.ell, g.beam, g.quad
    north = i>=76
    base = ('cedar' if north else 'dark')
    dye = {60:'indigo',64:'green',68:'red',72:'indigo',
           76:'indigo',84:'green',88:'red',92:'indigo'}[i]
    cream='paper'

    def turn(x,y,z,profile,n=9):
        # Rings are ordered from foot to lip, then back down the inner wall.
        last=None
        for r,h,m in profile:
            ring=[(x+r*cos(j*2*pi/n),y+h,z+r*sin(j*2*pi/n)) for j in range(n)]
            if last:
                for j in range(n):
                    quad(m,last[j-1],ring[j-1],ring[j],last[j])
            last=ring

    def ceramic(x,y,z,m,s=1,tea=False):
        turn(x,y,z,[(r*s,h*s,col) for r,h,col in (
            (.032,0,m),(.034,.012,m),(.052,.039,m),(.055,.084,m),
            (.055,.089,'indigo'),(.05,.089,cream),(.044,.033,cream))],7)
        c('brown' if tea else cream,x,y+s*(.074 if tea else .034),z,s*(.049 if tea else .045),.004,8)

    def dish(x,y,z,r=.113,m='paper'):
        c(m,x,y+.007,z,.67*r,.014,9)
        turn(x,y,z,[(.64*r,.009,m),(r,.029,m),(.961*r,.029,'indigo'),
                    (.662*r,.014,m)],9)

    def kettle(x,y,z,m='black',size=1):
        s=size
        turn(x,y,z,[(r*s,h*s,col) for r,h,col in (
             (.093,0,m),(.12,.023,m),(.134,.095,m),(.128,.121,m),
             (.084,.177,m),(.091,.186,'brass'),(.026,.193,m))])
        c('brass',x,y+.205*s,z,.029*s,.031*s,8)
        for j in range(7):
            def arc(t):
                return (x+s*.12*cos(t),y+(.128+.179*sin(t))*s,z)
            bar('black',arc(pi*j/7),arc(pi*(j+1)/7),.015*s)
        bar(m,(x,y+.079*s,z-.113*s),(x,y+.143*s,z-.193*s),.049*s)
        bar(m,(x,y+.143*s,z-.193*s),(x,y+.194*s,z-.206*s),.03*s)

    def tin(x,y,z,m,h=.191,r=.067):
        c(m,x,y+.45*h,z,r,.90*h,7)
        c('brass',x,y+.94*h,z,r+.005,.12*h,7)
        b('paper',x,y+.46*h,z-r+.001,r*1.04,h*.48,.009)
        b('red',x+.297*r,y+.329*h,z-r-.005,.016,.017,.004)
        for t in range(3):
            b('dark',x-.13*r,y+(.367+t*.113)*h,z-r-.006,.018-t*.004,.007,.004)

    def hanging(s,zb,span,n,drop,style):
        # Short split shop curtains behind the first service zone. Each woven
        # border follows the actual hanging folds on both sides.
        x0=s*2.373
        y=2.766
        b('bamboo',x0,y,zb,span+.17,.033,.035)
        for t in (-1,1):
            xx=x0+t*(span*.5+.051)
            b('black',xx,2.821,zb,.023,.111,.023)
            b('brass',xx,y-.017,zb,.048,.038,.045)
        for a in range(n):
            x=x0+(a-(n-1)/2)*span/n
            w=span/n-.013
            h=drop+rng.uniform(-.019,.015)
            tabs=(style+a)%3
            fabric=cream if style==2 and a%2 else dye
            edge=dye if fabric==cream else cream
            for t in (-1,1):
                b(fabric,x+t*w*.31,y-.034,zb,.061,.092,.047)
            def pt(k,d):
                u=k/6
                return (x+(u-.5)*w+.012*d/h, y-.057-d+.011*(d/h)*sin(pi*u),
                        zb+.021*cos(k*pi*2/3+tabs)+.016*sin(u*pi+d*6))
            for k in range(6):
                for top,bot,m in ((0,h-.061,fabric),(h-.061,h-.048,edge),
                                  (h-.048,h,fabric)):
                    p,q,r,v=pt(k,bot),pt(k,top),pt(k+1,top),pt(k+1,bot)
                    quad(m,p,q,r,v)
                    quad(m,v,r,q,p)
            # Small sashiko lozenges stitched on a reinforced front patch.
            py=y-.06-.404*h
            b(fabric,x,py,zb-.021,.164,.151,.039)
            for t in (-1,1):
                for u in (-1,1):
                    bar(edge,(x,py+t*.067,zb-.043),(x+u*.066,py,zb-.043),.008)
            if (a+style)%2:
                b(edge,x,py,zb-.044,.042,.042,.006,0,0,45)
            else:
                for j in (-1,0,1):b(edge,x+j*.021,py,zb-.044,.009,.071-.028*abs(j),.006)

    def ink_panel(s,z,style):
        # Narrow plaster bay between window and post. A framed landscape made
        # from a sequence of receding hand-cut mountain and tree silhouettes.
        y=1.687
        b(base,s*4.162,y,z,.076,.907,1.184)
        b('bamboo',s*4.119,y,z,.019,.81,1.095)
        b(cream,s*4.103,y,z,.017,.743,1.025)
        for j in range(2):
            x=s*(4.092-.005*j)
            levels=[y+rng.uniform(-.015,.187)-j*.125 for _ in range(10)]
            for k in range(9):
                za=z-.495+.11*k
                m=('blue' if style else 'tile') if j==0 else 'green'
                a=(x,y-.264,za);d=(x,y-.264,za+.11)
                p=(x,levels[k],za);q=(x,levels[k+1],za+.11)
                if s==-1:quad(m,a,p,q,d)
                else:quad(m,d,q,p,a)
        for k in range(6):
            za=z-.393+.117*k+rng.uniform(-.015,.015)
            hi=y+rng.uniform(-.136,.034)
            b('dark',s*4.08,(hi+y-.283)/2,za,.005,hi-y+.283,.009)
            for j in range(3):
                b('leaves',s*(4.076-j*.002),hi-j*.045,za,.005,.043,.043+j*.033,0,0,0)
        b('red',4.079*s,y-.244,z+.416,.007,.058,.052)

    def goods_rack(x,y,z,w,style):
        # Counter-depth cabinet with comb-jointed ends and open storage.
        b(base,x,y+.344,z+.095,w,.688,.033)
        for t in (-1,1):
            px=x+t*(w/2-.027)
            b('wood',px,y+.352,z,.054,.704,.247)
            for k in range(3):
                b('brass',px,y+.053+k*.308,z-.127,.015,.015,.009)
        for j in range(3):
            b('cedar',x,y+.037+.308*j,z-.018,w-.087,.041,.229)
            b(base,x,y+.042+.308*j,z-.139,w-.087,.028,.016)
        for j in range(2):
            m=int((w-.131)/.184)
            for k in range(m):
                px=x+(k-(m-1)*.5)*.184
                py=y+.0575+j*.308
                if (k+style+2*j)%5==0:continue
                if style==0:
                    ceramic(px,py,z-.036,pick(('indigo','green','paper')),1.3)
                elif style==1:
                    tin(px,py,z-.026,pick(('green','indigo','red','black')),rng.uniform(.142,.22))
                elif style==2:
                    for t in range(3):
                        b(('indigo','cloth','green')[(t+j)%3],px,py+.031+t*.062,z-.022,.162,.062,.181)
                        b(cream,px+.037,py+.031+t*.062,z-.116,.018,.059,.008)
                else:
                    # Small unpainted turned dolls, with contrasting bands.
                    c('wood',px,py+.065,z-.032,.042,.13,8)
                    c(dye,px,py+.081,z-.032,.045,.036,8)
                    e('bamboo',px,py+.165,z-.032,.063,.065,.062,9)
                    c('black',px,py+.208,z-.032,.051,.023,8)
                    for t in (-1,1):b('dark',px+t*.017,py+.168,z-.082,.007,.009,.006)

    def tea_tray(x,y,z):
        b('dark',x,y+.013,z,.527,.026,.361)
        for t in (-1,1):
            b('red',x,y+.036,z+t*.174,.527,.021,.013)
            b('red',x+t*.257,y+.036,z,.013,.021,.334)
        kettle(x-.102,y+.026,z+.031,'black',.85)
        for t in (-1,1):ceramic(x+.123,y+.026,z+t*.081,'paper',1.1,True)

    def tea_sweets(x,y,z,style):
        dish(x,y,z,.153)
        if style:
            # Castella slices with gently browned crust.
            for k in range(3):
                px=x+(k-1)*.049
                b('bamboo',px,y+.044,z,.044,.061,.112)
                b('brown',px,y+.079,z,.044,.009,.112)
                b('paper',px,y+.031,z,.045,.014,.113)
        else:
            for k,m in enumerate(('radish','green','paper')):
                a=2*pi*k/3+.4
                px=x+.049*cos(a);pz=z+.049*sin(a)
                e(m,px,y+.049,pz,.047,.035,.045,9)
                e('lemon',px,y+.08,pz,.008,.006,.008,5)

    def order_board(s):
        x=2.068*s
        for z in (3.91,5.77,7.558):
            b(base,x,1.105,z,.47,.024,.241)
            for j in (-1,0,1):
                px=x+.138*j
                m=pick(('green','brown','indigo','dark'))
                if kind=='soba':
                    c(m,px,1.182,z,.047,.13,8)
                    c('cedar',px,1.254,z,.052,.019,8)
                    c('black',px,1.275,z,.017,.025,7)
                    if j==1:bar('dark',(px,1.222,z-.036),(px+.057,1.239,z-.071),.018)
                    b(cream,px,1.195,z-.045,.034,.069,.009)
                elif j:
                    tin(px,1.117,z,m,rng.uniform(.127,.182),.048)
                else:
                    ceramic(px,1.117,z,cream)
                    for t in range(5):
                        b('bamboo',px-.02+.01*t,1.229,z-.013+t*.006,.006,.154,.007,0,0,(t-2)*4)

    def working_wall(s):
        x=s*3.9045
        # Tool rail bolted into the tiled splashback. No part of a ladle
        # approaches the basin mixer at z=4.824.
        b('tin',x,1.789,4.051,.036,.045,1.987)
        for k in range(7):
            z=3.197+.232*k
            px=s*3.813
            b('brass',x-s*.055,1.789,z,.113,.017,.015)
            m=('bamboo' if k%2 else 'tin')
            length=(.144 if kind=='soba' else .108)+(k%3)*.039
            bar(m,(px,1.795,z),(px-s*.03,1.789-length,z+.022),.022)
            e('tin' if k%3 else 'wood',px-s*.03,1.777-length,z+.022,.028,.067,.048,8)
        for j in range(3):
            x=s*(3.707+j*.067)
            b('tin',x,1.022,5.543,.017,.024,.392)
        for j in range(5):
            z=5.395+.076*j
            b('tin',3.773*s,1.079,z,.191,.014,.015)
            for t in (-1,1):b('tin',(3.772+t*.09)*s,1.053,z,.015,.069,.014)
        # Stack of ready-to-use nested dishes.
        for j in range(4):
            dish(s*3.442,1.01+.023*j,5.526,.118,'indigo' if j%2 else 'paper')
        x=s*3.598
        if kind=='soba':
            for k in range(3):
                z=2.66+k*.518
                # Burner collars and front control knobs.
                turn(3.604,1.0705,z,[(.211,0,''),(.211,.028,'black'),(.196,.028,'black')],12)
                b('tin',s*3.294,1.045,z,.058,.063,.078)
                b('black',s*3.258,1.045,z,.019,.048,.029,0,0,0)
            for j in range(4):
                z=6.174+j*.034
                b('radish',x-.079,1.054,z,.162,.026,.024)
                bar('leaves',(x,1.054,z),(x+.156,1.066,z+.005),.021)
            # Two columns of steamers with bamboo lids.
            for k in range(2):
                z=7.231+.398*k
                for t in range(3+k):
                    c('bamboo',x,1.051+t*.082,z,.157,.082,12)
                    c('cedar',x,1.079+t*.082,z,.16,.012,12)
                for j in range(9):
                    a=(j-4)*.031
                    b('wood',x+a,1.015+(k+3)*.082,z,.019,.01,2*(.152**2-a*a)**.5)
        else:
            for j in range(3):
                tin(x,1.010,3.856+.202*j,pick(('indigo','brown','green')),.234,.079)
            for k in range(2):
                px=x+(-.139+.268*k)
                z=7.621
                c('glass',px,1.108,z,.083,.195,11)
                c('black',px,1.209,z,.101,.017,10)
                turn(px,1.217,z,[(.036,0,''),(.115,.141,'paper'),(.104,.141,'indigo'),(.041,.018,'paper')])
                c('brown',px,1.315,z,.08,.008,10)
                for t in range(3):
                    b('brass',px-.036+t*.036,1.116,z-.075,.007,.079,.012)

    def hearth(x,z):
        # Carved wooden fish on the existing adjustable pot hook.
        for t in (-1,1):
            bar('cedar',(x-.188,1.207,z-.072),(x-.342,1.185+t*.087,z-.079),.053,.027)
        e('cedar',x+.036,1.254,z-.078,.295,.091,.042,12)
        e('black',x+.197,1.273,z-.111,.015,.014,.01,7)
        for k in range(6):
            px=x-.129+.043*k
            for t in (-1,1):
                bar('wood',(px,1.246,z-.115),(px-.019,1.246+t*.023,z-.107),.009)
        # Two skewers bedded in the ash, resting against the timber rim.
        for t in (-1,1):
            z0=z+.304*t
            bar('bamboo',(x+.32,.405,z0),(x+.494,.806,z0+.049),.014)
            for k in range(3):
                e('bamboo' if k==1 else 'brown',x+.383+k*.029,.548+.067*k,z0+.019+.008*k,.044,.045,.035,8)
        b('tin',x-.398,.426,z,.023,.026,.531)
        for t in (-1,1):b('black',x-.372+t*.021,.431,z+.099,.015,.021,.591,0,3*t)
        for j in range(3):
            b('dark',x-.147+j*.132,.552,z+.551,.104,.161,.072)
            b('cedar',x-.147+j*.132,.639,z+.551,.108,.013,.079)

    def chest(x,y,z,w):
        # Shallow counter chest, small brass corner guards and dropped pulls.
        b('dark',x,y+.283,z,w,.566,.253)
        b('wood',x,y+.593,z,w+.073,.054,.287)
        for j in range(3):
            for k in range(4):
                px=x+(k-1.5)*(w-.04)/4
                py=y+.102+.18*j
                b(pick(('cedar','wood','wood','board')),px,py,z-.138,(w-.065)/4-.011,.165,.031)
                b('black',px,py+.013,z-.157,.072,.048,.013)
                for t in (-1,1):
                    b('brass',px+.042*t,py+.008,z-.171,.011,.034,.042)
                b('brass',px,py-.011,z-.189,.096,.013,.013)
        for t in (-1,1):
            b('black',x+t*(w/2-.019),y+.275,z-.158,.034,.554,.019)
            for j in range(5):b('brass',x+t*(w/2-.019),y+.038+.117*j,z-.17,.011,.011,.007)

    def clock(x,y,z):
        # Lacquered longcase clock hung by its back. Dial and brass pendulum.
        b('dark',x,y,z+.014,.448,1.025,.136)
        b('wood',x,y-.179,z-.073,.394,.586,.041)
        b('black',x,y-.179,z-.099,.257,.493,.021)
        b('brass',x,y-.163,z-.122,.013,.405,.031)
        e('brass',x,y-.312,z-.147,.084,.083,.029,14)
        for t in (-1,1):
            b('cedar',x+t*.205,y,z-.069,.042,.996,.049)
            b(base,x,y+t*.5,z,.523,.043,.158)
            b('wood',x,y+t*.535,z,.483,.03,.144)
        cy=y+.272
        b('wood',x,cy,z-.073,.378,.38,.041)
        for j in range(24):
            a=j*pi/12
            aa=(j+1)*pi/12
            p=(x+.183*sin(a),cy+.183*cos(a),z-.097)
            q=(x+.183*sin(aa),cy+.183*cos(aa),z-.097)
            quad(cream,(x,cy,z-.097),p,q,q)
            bar('brass',p,q,.021)
            if not j%2:
                bar('black',(x+.13*sin(a),cy+.13*cos(a),z-.1),(x+.164*sin(a),cy+.164*cos(a),z-.1),.009)
        for a,r in ((3.59,.111),(1.41,.154)):
            bar('dark',(x,cy,z-.112),(x+sin(a)*r,cy+cos(a)*r,z-.112),.013)
        b('brass',x,cy,z-.123,.021,.021,.009)

    def box_gifts(x,y,z,s=.25):
        # Indigo or madder cloth parcels, with crossed paper ribbons and bows.
        for k in range(2):
            px=x+(k-.5)*s*1.17
            for j in range(2+k):
                py=y+.041+j*.084
                b(pick((dye,'bamboo','green','paper')),px,py,z,s,.082,.174)
                for t in (-1,1):
                    b('cloth',px+.024*t,py,z-.091,.009,.082,.008)
                    b('cloth',px+.024*t,py+.041,z,.009,.004,.172)
            for t in (-1,1):
                bar('red',(px,py+.042,z),(px+t*.056,py+.07,z-.03),.009)
                bar('red',(px+t*.056,py+.07,z-.03),(px+.018*t,py+.042,z-.016),.009)

    def tray_of_tools(x,y,z):
        b('wood',x,y+.017,z,.461,.034,.316)
        for t in (-1,1):b(base,x,y+.044,z+t*.15,.461,.029,.017)
        for k in range(6):
            px=x-.177+k*.071
            b('tin',px,y+.042,z+.054,.017+k*.004,.018,.136)
            b('dark',px,y+.053,z-.065,.035,.037,.121)
            b('brass',px,y+.052,z,.038,.038,.023)

    def shoji(x,y,z):
        # Tabletop woodworker's sample of two interlaced diamond patterns.
        for t in (-1,1):
            b(base,x+.209*t,y+.316,z,.034,.632,.037)
            b('cedar',x,y+.31+.295*t,z,.411,.027,.035)
            b('wood',x+.209*t,y+.035,z,.064,.07,.292)
        for j in range(3):
            for k in (-1,1):
                py=y+.116+j*.19
                px=x+.096*k
                for h in (-1,1):
                    for t in (-1,1):
                        bar('bamboo',(px+.096*h,py,z),(px,py+.095*t,z),.016)
                        bar('cedar',(px+.049*h,py+.048*t,z),(px,py,z),.009)
                b(dye,px,py,z-.012,.029,.029,.014,0,0,45)

    def desk(x,y,z):
        # Indigo ledger with stitched spine, old adding frame and seal.
        b('wood',x,y+.015,z,.395,.03,.205)
        b('black',x,y+.037,z,.376,.014,.181)
        for j in range(12):
            xx=x+(j-5.5)*.029
            b('brass',xx,y+.053,z,.005,.007,.18)
            for k in range(5):
                dz=.061-.021*k if k else -.07
                b('bamboo' if k==0 else 'wood',xx,y+.053,z+dz,.022,.017,.017,0,0,12)
        b('cedar',x,y+.062,z-.044,.386,.022,.009)
        for j in range(3):
            yy=y+.016+j*.037
            b('paper',x+.381,yy,z,.242,.032,.191)
            b(dye,x+.381,yy+.018,z,.247,.005,.196)
        for j in range(5):b('cloth',x+.284,y+.111,z-.07+.035*j,.058,.007,.008)
        c('red',x-.291,y+.013,z,.057,.026,9)
        c('black',x-.291,y+.059,z,.026,.073,9)
        c('brass',x-.291,y+.099,z,.031,.013,9)

    if kind=='soba':
        hanging(1,3.228,1.689,4,.401 if north else .493,1 if north else 0)
        working_wall(1)
        order_board(1)
        ink_panel(-1,5.223,north)
        goods_rack(2.929,.890,10.995,1.687,0 if north else 1)
        tea_tray(2.375,.89,10.46)
        if north:
            hearth(-2.52,6.217)
            tea_tray(-2.833,.612,2.349)
            tea_sweets(-2.17,.612,2.707,False)
            for j in range(3):
                b('cedar',-2.52,.981-.082*j,4.2925,2.415,.023,.035)
        else:
            for j in range(3):
                pz=2.087+j*2.394
                tea_tray(-2.939,.834,pz-.21)
                dish(-2.134,.834,pz+.195,.135)
                for k in range(5):
                    e('radish' if k%2 else 'leaves',-2.191+.025*k,.87,pz+.189,.027,.023,.036,7)
        clock(-2.937,1.581,11.526)

    elif kind=='cafe':
        hanging(1,6.198,1.631,5,.352 if north else .426,2)
        working_wall(-1)
        order_board(-1)
        ink_panel(1,5.224,north)
        goods_rack(-2.962,.89,10.978,1.632,1 if north else 0)
        kettle(-2.364,.89,10.474,'tin')
        if north:
            for j in range(4):
                z=(2.288,3.093,4.786,5.591)[j]
                if j!=1:tea_sweets(2.772,.814,z-.189,j%2)
            for j in range(6):
                x=1.774+.358*j
                b('indigo',x,1.028,7.004,.041,.087,.008)
                b('paper',x,1.028,6.997,.023,.021,.009,0,0,45)
        else:
            for j in range(3):
                pz=2.087+j*2.394
                tea_sweets(2.754,.844,pz+.025,(j+1)%2)
                dish(2.103,.844,pz-.004,.103,'indigo')
                ceramic(2.103,.859,pz-.004,cream,.91,True)
        clock(3.113,1.627,11.526)

    elif kind=='craft':
        hanging(-1 if north else 1,6.198,1.66,4,.463,0 if north else 2)
        ink_panel(1,5.152,north)
        goods_rack(3.197,1.11,11.484,1.393,3 if north else 2)
        # Upper shelf samples clear the cast lamps, with the displays
        # attached to the worktops rather than projected into the aisle.
        for side in (-1,1):
            x=side*(2.17 if north else 1.87)
            z=3.031-(.294 if north and side<0 else 0)
            for j in (-1,0,1):
                px=x+(.047 if side>0 else 0)
                pz=z+j*.619+(.041 if side>0 else 0)
                if side<0:
                    tin(px,.818,pz,'indigo' if j==0 else 'red',.201,.076)
                else:
                    for k in range(3):
                        c('bamboo' if k%2 else 'cedar',px,.835+k*.034,pz,.098,.034,9)
                    ceramic(px,.92,pz,dye,1.252)
        if north:
            shoji(2.234,.9875,5.942)
            tray_of_tools(2.221,.9875,7.157)
            clock(2.148,1.656,11.526)
            for j in range(3):
                box_gifts(-2.844+j*.632,.816,9.598,.191)
        else:
            shoji(-2.476,.881,9.933)
            tray_of_tools(-1.452,.881,9.858)
            clock(-3.126,1.568,11.526)
            box_gifts(-2.933,1.264,11.389)
            b('cedar',-2.937,1.233,11.469,1.299,.062,.279)
            for t in (-1,1):
                bar('wood',(-2.937+.505*t,1.001,11.596),(-2.937+.505*t,1.231,11.376),.036)
        for k in range(4):
            x=-(2.17 if north else 1.87)
            z=6.842-(.294 if north else 0)
            py=.818+k*.056
            b('paper' if k%2 else dye,x,py+.028,z,.169,.056,.207)
            b('brass',x,py+.028,z-.107,.045,.015,.009)

    elif kind=='inn':
        hanging(1,6.198,1.643,4,.386 if north else .492,1 if north else 2)
        ink_panel(1,5.238,north)
        chest(-2.972, .952,11.464,1.624)
        box_gifts(-3.279,1.572,11.46,.214)
        desk(-2.673,.852,5.101)
        # The key pegs receive inset room marks, centred over the blank cards.
        for k in range(8):
            x=-3.663+.317*k
            for j in range(3):
                h=1.34+.411*j
                for u in range(j+1):
                    b('indigo',x-.039,h+.013*(u-j/2),5.248,.027,.006,.009)
                for t in range(3):
                    if (k+1)&(1<<t):b('red',x+.006+t*.015,h,5.247,.008,.029,.011)
        clock(3.362 if north else 3.061,1.61,11.526)
        if north:
            hearth(2.48,4.65)
            tea_tray(2.181,.612,9.411)
            box_gifts(3.617,.931,1.443,.18)
            for j in range(3):
                b('paper' if j%2 else 'indigo',1.569,.392+j*.065,11.27,.456,.065,.363)
                b('bamboo',1.694,.392+j*.065,11.084,.038,.061,.01)
        else:
            hearth(2.62,9.96)
            kettle(3.632,.931,1.367,'tin')
            tea_sweets(2.223,.602,4.315,False)
            box_gifts(3.579,.931,2.922,.17)
