"""Small brush signs. Strokes are drawn in a 10 by 10 local grid from top left.
No font or texture assets required. Brush outlines are tapered at the ends.
"""
from math import hypot

# Brush paths for the handwritten menus. Vertical lines read right to left.
GLYPHS={
    'te':('8112','133484','055595','42565839'),
    'u':('032333','212918','062535','415191','717958'),
    'so':('21712484','84644536475879'),
    'ba':('2114171826','335383','61646658483746567788','7081','8091'),
    'za':('134383','3154667565','3526375878','6071','7081'),
    'ru':('21611535457586785847463748',),
    'ka':('135263666847','21352608','718394'),
    'ke':('2115171826','345483','61656759'),
    'matcha':('032333','212918','062535','426292','456585','6069','653829','657889'),
    'cha':('012191','2033','7063','502406','50648696','255575','5359','352718','657789'),
    'dan':('1119','118189','1888','235373','515766','3445'),
    'ko':('116143','43575939','155595'),
    'K':('12728288','1888'),
    'bar':('4148',),
    'H':('247281','11162787'),
    'T':('2129','24355676'),
    'S':('116181633517','566788')
}


def stroke(g,point,a,b,start,end,material):
    dx,dy=b[0]-a[0],b[1]-a[1]
    n=hypot(dx,dy)
    if n<1.e-6:
        return
    ux,uy=-dy*.5/n,dx*.5/n
    def p(q,w):
        return point(q[0]+ux*w,q[1]+uy*w)
    g.quad(material,p(a,start),p(a,-start),p(b,-end),p(b,end))


def _letter(g,x,y,z,name,size,material):
    for i,line in enumerate(GLYPHS[name]):
        points=[(int(line[k])*.1,int(line[k+1])*.1) for k in range(0,len(line),2)]
        def point(u,v):
            return x+(u-.45)*size,y+(.45-v)*size,z-.00018*i
        for j,(a,b) in enumerate(zip(points,points[1:])):
            stroke(g,point,a,b,.096 if j else .072,.051 if j==len(points)-2 else .085,material)


def board(g,i,x,y):
    # Hand-cut menu plaques under the low eaves. The paper panel is fixed
    # to a wooden board with dark bronze pins. Main name signs stay above.
    dark=i==92
    frame='wood' if dark else 'dark'
    fill='black' if dark else 'cloth'
    color='paper' if dark else 'black'
    z=-.246
    width=.531
    h=.665
    for s in (-1,1):
        g.box('wood',x+s*.184,y,-.125,.035,.448,.206)
        g.box(frame,x+s*width*.5,y,z,.037,h+.056,.062)
        g.box(frame,x,y+s*h*.5,z,width,.039,.064)
    g.box(fill,x,y,z,width,.664,.047)
    if g.lod:
        return
    for s in (-1,1):
        for t in (-1,1):
            g.box('brass',x+s*.239,y+t*.287,z-.026,.012,.014,.012)
    menus={
        60:(('te','u','so','ba'),('za','ru')),
        68:(('matcha','cha'),('dan','ko')),
        84:(('ka','ke'),('za','ru')),
        92:(('K','bar','H','bar'),('T','bar','S','T')),
    }
    for j,words in enumerate(menus[i]):
        cx=x+.113-j*.221
        size=.116 if len(words)>2 else .134
        for k,key in enumerate(words):
            _letter(g,cx,y+.218-k*size*1.166,z-.029,key,size,color)
    g.box('red',x-.183,y-.264,z-.029,.058,.058,.006)
    for s in (-1,1):
        g.box(fill,x-.183+s*.011,y-.264,z-.033,.006,.036,.003)
