"""Editable night pass for Mizunose. Call apply(scene, data) after saving daylight.
World coordinates mirror Unity (x, z, y). All geometry and shaders are generated here.
No dependency on the valley geometry writer or external files.
"""
import bpy
from math import sin,cos,radians,pi,exp
from mathutils import Vector,noise
from random import Random

def road(z):return 6.8*sin(z/47)+4.4*sin(z/27)-.015*z
def grade(z):return 8.8+.024*z+.42*sin(z/37)
def _node(tree,kind,x,y,label=''):
    node=tree.nodes.new('ShaderNode'+kind)
    node.location=(x,y)
    if label:node.label=label
    return node
def _set(tree,pin,a):
    if isinstance(a,bpy.types.NodeSocket):tree.links.new(a,pin)
    else:pin.default_value=a

def _night_sky(scene):
    # The actual background is reflected by glossy rays. Emitters on earth receive
    # ambient fill from its broad blue gradient, not a noisy handful of bright stars.
    world=scene.world.copy() if scene.world else bpy.data.worlds.new('Mizunose sky')
    world.name='Mizunose | Milky Way'
    scene.world=world
    world.use_nodes=True
    if hasattr(world,'cycles'):
        # Small map is sufficient for the smooth ambient gradient. The direct moon
        # has its own sun lamp. Fine stars are kept on camera and reflection rays.
        world.cycles.sampling_method='MANUAL'
        world.cycles.sample_map_resolution=128
    t=world.node_tree;t.nodes.clear()
    def node(kind,x,y,label=''):return _node(t,kind,x,y,label)
    def calc(op,a,b,x,y,vec=False):
        n=node('VectorMath' if vec else 'Math',x,y);n.operation=op
        _set(t,n.inputs[0],a);_set(t,n.inputs[1],b)
        return n.outputs[1 if vec and op in ('DISTANCE','DOT_PRODUCT') else 0]
    def mix(a,b,f,x,y,blend='MIX',label=''):
        n=node('MixRGB',x,y,label);n.blend_type=blend;n.use_clamp=False
        for k,v in enumerate((f,a,b)):_set(t,n.inputs[k],v)
        return n.outputs[0]
    def scale(a,x0,x1,y0,y1,x,y,label=''):
        n=node('MapRange',x,y,label);n.clamp=True
        for k,v in enumerate((a,x0,x1,y0,y1)):_set(t,n.inputs[k],v)
        return n.outputs[0]
    ray=node('TexCoord',-2150,430).outputs['Generated']
    up=calc('DOT_PRODUCT',ray,(0,0,1),-1900,680,True)
    gradient=scale(up,.03,.91,0,1,-1690,740)
    col=mix((.067,.123,.204,1),(.0013,.0042,.021,1),gradient,-1430,710,label='Blue hour haze')
    # Faint fractured stripe of interstellar dust, with a dark lane through its core.
    dust=node('TexNoise',-1880,315,'Milky Way dust')
    dust.inputs['Scale'].default_value=6.4;dust.inputs['Detail'].default_value=8
    dust.inputs['Roughness'].default_value=.67;dust.inputs['Distortion'].default_value=.23
    t.links.new(ray,dust.inputs[0])
    band=calc('DOT_PRODUCT',ray,(.783,.020,.571),-1890,0,True)
    wobble=scale(dust.outputs[0],0,1,-.19,.19,-1660,310)
    band=calc('ADD',band,wobble,-1430,180)
    band=calc('ABSOLUTE',band,0,-1220,180)
    edge=scale(band,.035,.32,1,0,-1030,260)
    core=scale(band,.005,.059,.18,1,-1030,-20)
    strength=scale(dust.outputs[0],.31,.75,0,1.4,-1190,510)
    factor=calc('MULTIPLY',calc('MULTIPLY',edge,core,-820,190),strength,-630,330)
    col=mix(col,(.091,.078,.116,1),factor,-410,650,'ADD','Silver river')
    fill=col
    # Voronoi features sampled in direction space avoid a pole or a seam.
    for i,(freq,radius,power,tint) in enumerate([
            (94,.093,1.95,(.76,.855,1.,1)),(43,.068,4.7,(1.,.82,.68,1)),(23,.066,9.,(.68,.8,1.,1))]):
        x=-1610+i*545; y=-460
        stars=node('TexVoronoi',x,y,'Star population %02d'%(i+1))
        stars.voronoi_dimensions='3D';stars.feature='F1';stars.distance='EUCLIDEAN'
        t.links.new(ray,stars.inputs['Vector']);stars.inputs['Scale'].default_value=freq
        ramp=scale(stars.outputs['Distance'],.006,radius,1,0,x+185,y)
        falloff=calc('POWER',ramp,1.72,x+370,y)
        intensity=calc('MULTIPLY',falloff,power,x+370,y-180)
        # Multiplying the tint before the add avoids MixRGB factor clamping at 1.
        col=mix(col,calc('MULTIPLY',intensity,tint[:3],x+380,y-365,True),1,10+i*220,600,'ADD','Starlight')
    az=radians(-1.65);el=radians(28.7)
    moon=(sin(az)*cos(el),-cos(az)*cos(el),sin(el))
    angle=calc('DISTANCE',ray,moon,215,-190,True)
    halo=scale(angle,0,.22,1,0,415,-135)
    halo=calc('POWER',halo,4.3,630,-135)
    disk=scale(angle,.022,.0235,1,0,420,-404)
    lunar=node('TexNoise',240,-690,'Lunar seas')
    lunar.inputs['Scale'].default_value=85;lunar.inputs['Detail'].default_value=4.7
    t.links.new(ray,lunar.inputs['Vector'])
    maria=scale(lunar.outputs[0],.30,.71,.31,1.,490,-700)
    surface=mix((2.5,2.74,3.01,1),(7.,6.85,6.05,1),maria,730,-590)
    col=mix(col,(.45,.62,.91,1),halo,823,490,'ADD','Aureole')
    col=mix(col,surface,disk,1050,500,label='Moon')
    light=node('LightPath',880,-130)
    show=calc('MAXIMUM',light.outputs['Is Camera Ray'],light.outputs['Is Glossy Ray'],1120,-90)
    visible=mix(fill,col,show,1320,460,label='Ambient fill')
    bg=node('Background',1540,470);t.links.new(visible,bg.inputs['Color'])
    out=node('OutputWorld',1750,460)
    t.links.new(bg.outputs[0],out.inputs['Surface'])
    # A broad, low-intensity moon key also shapes silhouettes on the mountain.
    sun=bpy.data.objects.get('Morning')
    if sun:
        sun.data=sun.data.copy()
        sun.data.energy=.41;sun.data.angle=.053;sun.data.color=(.49,.64,1.)
        sun.rotation_euler=(-Vector(moon)).to_track_quat('-Z','Y').to_euler()
    return moon

def _simple(name,color,emission=None,power=0):
    m=bpy.data.materials.new('Night | '+name)
    m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*color,1)
    b.inputs['Roughness'].default_value=.67
    if emission:
        b.inputs['Emission Color'].default_value=(*emission,1)
        b.inputs['Emission Strength'].default_value=power
        if hasattr(m,'cycles') and hasattr(m.cycles,'emission_sampling'):
            m.cycles.emission_sampling='NONE'
    return m

def _light(coll,name,pos,watts,color,radius):
    l=bpy.data.lights.new(name,'POINT')
    l.energy=watts;l.color=color;l.shadow_soft_size=radius
    l.use_custom_distance=True;l.cutoff_distance=9.5
    o=bpy.data.objects.new(name,l);o.location=pos;coll.objects.link(o)
    return o

def _lanterns(coll,plan):
    rng=Random(11447)
    vertices=[];faces=[];groups=[]
    mats=[_simple('Cedar hoops',(.102,.031,.01),(.19,.046,.008),.36),
          _simple('Washi',(.68,.41,.21),(1.,.328,.071),2.95),
          _simple('Hearth glow',(.72,.43,.17),(1.,.486,.127),5.8),
          _simple('Inner flame',(.81,.74,.45),(1.,.648,.231),16.),
          _simple('Vermilion',(.68,.12,.025),(1.,.139,.028),2.45),
          _simple('Rice paper',(.81,.64,.36),(1.,.519,.211),2.18)]
    def loft(pos,profile,mat,n=16,theta=0):
        x,y,h=pos
        start=len(vertices)
        for j,(z,r,dx) in enumerate(profile):
            for i in range(n):
                a=2*pi*i/n+theta
                vertices.append((x+r*cos(a)+dx,y+r*sin(a),h+z))
                if j:
                    a=start+(j-1)*n+i;b=start+(j-1)*n+(i+1)%n
                    faces.append((a,b,b+n,a+n));groups.append(mat)
    def rod(p,a,b,r,mat):
        loft(p,[(a,r,0),(b,r,0)],mat,6)
    def vessel(x,z,h,k,style):
        # Two drifting washi colours, thin reed rims, a cutaway surrounding a flame.
        p=(x,z,h)
        for a,b,r in [(.031,.046,.152),(.277,.295,.177),(.433,.452,.153)]:
            loft(p,[(a*k,r*k,0),(b*k,r*k,0)],0)
        loft(p,[(.039*k,.148*k,0),(.115*k,.173*k,0),(.28*k,.174*k,0)],style)
        loft(p,[(.286*k,.171*k,0),(.439*k,.15*k,0)],style)
        for i in range(4):
            a=pi/2*i
            rod((x+.168*k*cos(a),z+.168*k*sin(a),h),.031*k,.447*k,.005*k,0)
        # Candle suspended below an open lantern mouth. The flame silhouette remains
        # visible even when the light ray passes behind a glowing paper wall.
        loft(p,[(-.094*k,.001*k,0),(-.094*k,.066*k,0),(-.068*k,.067*k,0),(-.068*k,.001*k,0)],0)
        loft(p,[(-.069*k,.021*k,0),(-.036*k,.036*k,0),(.002*k,.022*k,.005*k),(.039*k,.001*k,.019*k)],3,9)
        for sign in (-1,1):
            rod((x+sign*.051*k,z,h),-.085*k,.042*k,.005*k,0)
        for j in range(7):
            a=(.111+j*.038)*k
            r=(.175 if j<=4 else .170)*k
            loft(p,[(a,r,0),(a+.0037*k,r,0)],2)
    # Match the C# seeded .NET sequence and vertex shader at one chosen
    # time. Cycles uses actual paper surfaces and warm point lights.
    from bisect import bisect_left
    from math import floor,ceil
    from struct import pack,unpack
    def f(x):return unpack('f',pack('f',x))[0]
    def next_double(seed):
        n=2147483647
        a=[0]*56
        mj=161803398-abs(seed);a[55]=mj;mk=1
        for i in range(1,55):
            j=i*21%55
            a[j]=mk;mk=(mj-mk)%n;mj=a[j]
        for r in range(4):
            for i in range(1,56):a[i]=(a[i]-a[1+(i+30)%55])%n
        i,j=0,21
        while True:
            i=i%55+1;j=j%55+1
            a[i]=(a[i]-a[j])%n
            yield f(a[i]/n)
    def fade(lo,hi,t):
        d=max(0,min(1,(t-lo)/(hi-lo)))
        return d*d*(3-2*d)
    tsec=13.4
    samples=next_double(1691)
    profile=next(r['points'] for r in plan['route'] if r['name']=='modern')
    path=sorted((v['p'][2],v['p'][0]) for v in profile)
    stations=[r[0] for r in path]
    for j in range(floor(stations[0]/12),ceil(stations[-1]/12)+1):
        for ix in range(3):
            z=j*12+3.4+2.55*ix+.28*next(samples)
            if z<max(-151,stations[0]) or z>min(266,stations[-1]) or abs(z-36)<5:continue
            i=max(1,bisect_left(stations,z))
            z0,x0=path[i-1];z1,x1=path[i]
            x=x0+(x1-x0)*(z-z0)/(z1-z0)+3.626
            ph=f(f(f(.3248*ix)+f(.198*j))+f(.1*next(samples)))%1
            seed=f(ph*187.367)%1
            t=(ph+tsec*(.018+seed*.0031))%1
            a=fade(0,.049,t)*(1-fade(.818,1,t))
            if a<.1:continue
            lift=(18.8+10.9*seed)*t**3+1.11*t+.032*sin(ph*19.42+tsec*1.1)
            sweep=fade(.53,3.5,lift);wind=fade(6,23,lift)
            h=grade(z)-.091+lift+.11
            x+=.059*sin(ph*35+tsec*.61)+sweep*(-2.31+.42*sin(ph*31+tsec*.52))+wind*(-1.47+5.8*sin(ph*269+tsec*.084))
            z+=.155*sin(ph*17+tsec*.35)+wind*(1.87+3.29*sin(ph*123+tsec*.095))
            k=(.9+.18*seed)*(.79+.21*a)
            vessel(x,z,h,k,[1,4,5,1][(j+ix)%4])
            _light(coll,'Wick %02d.%d'%(j+14,ix),(x,z,h+.11),17*k*a,(1.,.329,.096),.284)
    mesh=bpy.data.meshes.new('Washi and cedar')
    mesh.from_pydata(vertices,[],faces);mesh.update()
    for m in mats:mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',groups)
    obj=bpy.data.objects.new('Floating lanterns | Kaido millrace',mesh)
    obj.visible_shadow=False;coll.objects.link(obj)
    # Soft pools under the market canopies. Small lights by the gable fronts are
    # intentionally irregular in spacing to avoid a perfectly uniform streetscape.
    for j,z in enumerate((-89,-81,-73,-65,-58,-51,-43,-35,-24,-14,-4,7,16,24)):
        _light(coll,'Evening stall %02d'%j,(road(z)-2.48,z,grade(z)+1.98),rng.uniform(12,27),(1.,.504,.191),.49)
    for j,z in enumerate(range(-144,151,12)):
        if z==36:continue
        _light(coll,'Under eaves %02d'%j,(road(z)+5.5,z+.63,grade(z)+2.27),rng.uniform(18,34),(1.,.456,.162),.41)

def _water():
    for name,rough,depth,metal in [('lake',.039,.007,.84),('flow',.123,.026,.54),('brook',.071,.019,.76)]:
        m=bpy.data.materials.get(name)
        if not m or not m.use_nodes:continue
        t=m.node_tree;b=t.nodes.get('Principled BSDF')
        if not b:continue
        b.inputs['Base Color'].default_value=(.45,.6,.735,1)
        b.inputs['Roughness'].default_value=rough
        b.inputs['Metallic'].default_value=metal
        for node in list(t.nodes):
            if node.type=='BUMP':
                node.inputs['Distance'].default_value=depth
                node.inputs['Strength'].default_value=.137 if name=='lake' else .26
            if node.type=='TEX_NOISE' and name=='lake':
                node.inputs['Scale'].default_value=3.65
                node.inputs['Detail'].default_value=2.6
                if node.inputs['Vector'].is_linked:
                    src=node.inputs['Vector'].links[0].from_socket
                    waves=_node(t,'VectorMath',-560,240,'Wind')
                    waves.operation='MULTIPLY'
                    t.links.new(src,waves.inputs[0]);waves.inputs[1].default_value=(.32,1.36,.2)
                    t.links.new(waves.outputs[0],node.inputs['Vector'])
    for name,power in [('cedarTree',0),('oakTree',0),('leafTree',0),('reed',0),('amber',4.4),('glass',.124),('paper',.061)]:
        m=bpy.data.materials.get(name)
        if not m or not m.use_nodes:continue
        b=m.node_tree.nodes.get('Principled BSDF')
        if not b:continue
        if name in ('glass','paper'):b.inputs['Emission Color'].default_value=(1,.416,.126,1)
        b.inputs['Emission Strength'].default_value=power
        if hasattr(m,'cycles') and hasattr(m.cycles,'emission_sampling'):m.cycles.emission_sampling='NONE'

def _clouds(coll):
    # A sculpted sea of billows. Only its upper side is rendered, so that the
    # valley floor retains a clear view of the stars and their water reflection.
    # No volume grid and no extra shadow bounces are required in Cycles.
    pts=[];faces=[];n=217
    def puff(x,y,scale):
        return noise.noise(Vector((x/scale,y/scale,5.174)),noise_basis='PERLIN_NEW')
    for j in range(n):
        for i in range(n):
            x=(i-(n-1)*.5)*6.2;y=(j-(n-1)*.5)*6.2
            body=puff(x,y,108)
            fold=puff(x+12*body,y-24*body,51)
            fleecy=puff(x,y,23)
            h=54+9.3*body+5.6*fold+3.6*fleecy+1.6*puff(x,y,10)
            pts.append((x,y,max(45,min(65,h))))
            if i*j:
                k=j*n+i
                faces.append((k-n-1,k-n,k,k-1))
    mesh=bpy.data.meshes.new('Cloud banks')
    mesh.from_pydata(pts,[],faces);mesh.update()
    for poly in mesh.polygons:poly.use_smooth=True
    ob=bpy.data.objects.new('Unkai | 45-65 m',mesh);coll.objects.link(ob)
    ob.visible_shadow=False;ob.visible_diffuse=False;ob.visible_glossy=False
    m=_simple('Moonlit mist',(.38,.5,.645))
    mesh.materials.append(m)
    t=m.node_tree;out=t.nodes.get('Material Output');b=t.nodes.get('Principled BSDF')
    def node(kind,x,y):return _node(t,kind,x,y)
    uv=node('TexCoord',-1290,150)
    cloud=node('TexNoise',-1070,180)
    cloud.inputs['Scale'].default_value=.037;cloud.inputs['Detail'].default_value=7
    cloud.inputs['Roughness'].default_value=.62;cloud.inputs['Distortion'].default_value=.69
    t.links.new(uv.outputs['Object'],cloud.inputs[0])
    col=node('ValToRGB',-835,280);ramp=col.color_ramp
    ramp.elements[0].position=.247;ramp.elements[0].color=(.118,.187,.296,1)
    ramp.elements[1].position=.734;ramp.elements[1].color=(.618,.715,.818,1)
    t.links.new(cloud.outputs[0],col.inputs[0])
    t.links.new(col.outputs[0],b.inputs['Base Color'])
    t.links.new(col.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=.043
    bump=node('Bump',-460,-170)
    bump.inputs['Distance'].default_value=3.4;bump.inputs['Strength'].default_value=.61
    t.links.new(cloud.outputs[0],bump.inputs['Height']);t.links.new(bump.outputs[0],b.inputs['Normal'])
    # Keep the underside invisible on upward camera rays.
    visibility=node('NewGeometry',-485,-480)
    transp=node('BsdfTransparent',-80,-230)
    mix=node('MixShader',270,-6)
    # At low altitude folded banks can show their upper side through the
    # underside. Match the runtime effect with a camera-height fade as well.
    view=node('VectorTransform',-1080,-610)
    view.vector_type='POINT';view.convert_from='CAMERA';view.convert_to='WORLD'
    view.inputs['Vector'].default_value=(0,0,0)
    altitude=node('SeparateXYZ',-870,-610)
    t.links.new(view.outputs['Vector'],altitude.inputs[0])
    factor=node('MapRange',-655,-640)
    factor.clamp=True;factor.interpolation_type='SMOOTHSTEP'
    for j,v in enumerate((64.,78.,1.,0.)):factor.inputs[j+1].default_value=v
    t.links.new(altitude.outputs['Z'],factor.inputs[0])
    hidden=node('Math',-280,-510);hidden.operation='MAXIMUM'
    t.links.new(visibility.outputs['Backfacing'],hidden.inputs[0])
    t.links.new(factor.outputs[0],hidden.inputs[1])
    t.links.new(hidden.outputs[0],mix.inputs[0])
    t.links.new(b.outputs[0],mix.inputs[1])
    t.links.new(transp.outputs[0],mix.inputs[2]);t.links.new(mix.outputs[0],out.inputs['Surface'])
    out.location=(500,0)

def _distance_haze():
    # Atmospheric perspective distinguishes far ridges, without fogging shop details.
    for name in ('hill','rock','grass','cedarTree','oakTree','leafTree'):
        m=bpy.data.materials.get(name)
        if not m or not m.use_nodes:continue
        t=m.node_tree;b=t.nodes.get('Principled BSDF')
        if not b:continue
        camera=_node(t,'CameraData',-1000,-760)
        fog=_node(t,'MapRange',-755,-730,'Mountain air')
        for k,v in enumerate((80.,1600.,0.,.69)):fog.inputs[k+1].default_value=v
        t.links.new(camera.outputs['View Distance'],fog.inputs[0])
        b.inputs['Emission Color'].default_value=(.059,.101,.174,1)
        t.links.new(fog.outputs[0],b.inputs['Emission Strength'])
        if hasattr(m,'cycles') and hasattr(m.cycles,'emission_sampling'):m.cycles.emission_sampling='NONE'

def apply(scene,data):
    """Build the night state in the loaded project. Does not save, render or move cameras."""
    coll=bpy.data.collections.new('Night | Mountain lights')
    scene.collection.children.link(coll)
    for i,rec in enumerate(data.get('lamps',())):
        ob=bpy.data.objects.get('Wash_%02d'%i)
        if ob and ob.type=='LIGHT':
            ob.data.energy=20.5*rec.get('intensity',1.)
            ob.data.color=(1.,.459,.168)
            ob.data.use_custom_distance=True;ob.data.cutoff_distance=8.5
    _night_sky(scene)
    _water()
    _distance_haze()
    _clouds(coll)
    _lanterns(coll,data)
    print('Mizunose night | procedural sky, clouds, water and lanterns ready',flush=True)

