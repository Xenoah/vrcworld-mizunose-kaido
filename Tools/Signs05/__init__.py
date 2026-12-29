"""Wayfinding for Edition 05. No runtime font or image dependency.
Import with Tools on sys.path. The baked atlas belongs in Art/Maps.
"""
from geo import Geo

ATLAS=2048
SHOPS=(('soba60','蕎麦処 水音'),('craft64','山の木工'),('cafe68','茶房 月白'),('inn72','旅籠 山の瀬'),
       ('craft76','木地師 榧'),('soba84','手打ち 峰屋'),('inn88','旅宿 風音'),('cafe92','喫茶 燈々'))
# Z, offset from road, rotation relative to tangent, title
BOARDS=((-65.5,5.27,100,'朝市'),(31,5.30,58,'朱の橋 西詰'),(163,5.30,58,'合掌の里 入口'))
# Text and arrow as seen from the viewer, not in global coordinates.
PANELS=(('展望台','L'),('展望台','R'),('朝市','U'),('桟橋','U'),('宿場','R'),
        ('宿場','L'),('合掌の里','U'),('水ノ瀬宿',''),('朱の橋','U'))
# A northbound viewer sees the local -Z side. From the other direction both
# the lettering and the physical direction of each arrow must still agree.
POSTS=(('Climb',-100,-5.10,((0,1),(2,3))),('Pier',-152,-5.10,((2,3),)),
       ('Bridge',41,5.10,((4,5),(6,2))),('Inn',40,-5.60,((7,8),)))
def cell(kind,index):
    """Raster (left,top,width,height), with padding for the mip chain."""
    if kind=='board':return (16+1024*(index%2),16+1024*(index//2),992,716)
    if kind=='mark':return (56+256*index,778,168,190)
    if kind=='arrow':return (1040+512*(index%2),1040+192*(index//2),480,152)
    raise KeyError(kind)

def ink(g,kind,index,x,y,z,width,height,reverse=False):
    a,b,w,h=cell(kind,index)
    u,v=(a+1)/ATLAS,1-(b+h-1)/ATLAS
    U,V=(a+w-1)/ATLAS,1-(b+1)/ATLAS
    r=width*(-.5 if reverse else .5)
    bottom=y-height*.5
    top=y+height*.5
    g.face('way05',((x-r,bottom,z),(x-r,top,z),(x+r,top,z),(x+r,bottom,z)),
           ((u,v),(u,V),(U,V),(U,v)))

def kiosk(g,i):
    # Keep the footprint and roof opening of the original frame.
    g.box('dark',0,1.54,0,1.59,1.17,.134)
    ink(g,'board',i,0,1.54,-.070,1.526,1.10)
    for sign in (-1,1):
        g.box('wood',sign*.697,1,.092,.12,2.39,.137)
        g.box('stone',sign*.697,.069,.092,.188,.31,.20)
        g.box('wood',sign*.778,1.54,-.078,.029,1.154,.043)
        g.box('wood',0,1.54+sign*.562,-.078,1.575,.025,.041)
        for yy in (1.008,2.072):
            g.box('brass',sign*.778,yy,-.104,.016,.016,.015)
    g.box('tile',0,2.204,0,1.91,.078,.487,-10)
    g.hit(0,1.08,.051,1.56,2.19,.18)

def fingerpost(g,pairs):
    # One tenoned post with a tapered cap, iron shoe and separate planks.
    top=1.97 if len(pairs)>1 else 1.79
    g.box('dark',0,(top-.22)*.5,0,.129,top+.22,.075)
    g.box('stone',0,.055,0,.227,.314,.221)
    g.box('dark',0,.262,0,.145,.115,.099)
    for side in (-1,1):
        g.box('wood',.044*side,top+.038,0,.123,.029,.157,0,0,-26*side)
    for row,(front,back) in enumerate(pairs):
        y=top-.218-row*.332
        # Keep all front and back UVs and triangles out of the post itself.
        g.box('wood',0,y,0,1.014,.307,.092)
        for side,idx in ((-1,front),(1,back)):
            ink(g,'arrow',idx,0,y,side*.049,.945,.297,side>0)
            for sx in (-1,1):
                g.box('dark',.489*sx,y,.051*side,.017,.017,.015)
    g.hit(0,top*.5,0,.154,top,.125)
    g.hit(0,top-.218-(len(pairs)-1)*.166,0,1.015,.309+.332*(len(pairs)-1),.118)

def place(scene,road,grade,slope,edo):
    """Use in place of wayfinding.place() after the shops have been built."""
    for i,(z,off,yaw,_) in enumerate(BOARDS):
        g=Geo(scene,'Guide_%d'%i).frame(road(z)+off,grade(z),z,slope(z)+yaw)
        kiosk(g,i)
        if i==0:
            scene.shots.append(dict(name='15_Map',eye=g.p(0,1.67,-1.52),target=g.p(0,1.55,0),fov=48,night=False))
        g.finish()
    for name,z,off,pairs in POSTS:
        old=name=='Inn'
        x=(edo(z) if old else road(z))+off
        g=Geo(scene,'Guide_'+name).frame(x,grade(z)+(6 if old else 0),z,90 if old else slope(z))
        fingerpost(g,pairs)
        g.finish()
    # Reuse the eight actual doorway poses, avoiding hard-coded world offsets.
    # The markings sit on the outside of the left jamb, clear of the opening.
    entrances={v['name'][6:]:v['points'] for v in scene.route if v['name'].startswith('entry_')}
    for i,(key,_) in enumerate(SHOPS):
        from math import atan2,degrees
        a,b=entrances[key][0]['p'],entrances[key][-1]['p']
        yaw=degrees(atan2(b[0]-a[0],b[2]-a[2]))
        x,y,z=[u+(v-u)*5.65/9 for u,v in zip(a,b)]
        if i%4==0:g=Geo(scene,'Guide_Marks_%d'%(i//4))
        g.frame(x,y-.124,z,yaw)
        g.box('dark',-1.15,1.574,-.104,.192,.224,.032)
        ink(g,'mark',i,-1.15,1.574,-.123,.173,.196)
        if i%4==3:g.finish()
