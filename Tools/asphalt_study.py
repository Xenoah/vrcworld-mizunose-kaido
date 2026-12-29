"""Physical road-grain comparison in the daylight Blender scene.
Run: blender -b -t 2 --python-exit-code 1 -P Tools/asphalt_study.py
Optionally add -- --save-study for a separate, non-overwriting, linked master.

This is a Blender scale study. It uses the actual road plane, UVs, camera, sky,
lights and compositor, plus a CPU interpretation of the local Kagami cell rules.
It is not a Unity shader capture. Cycles intersects low polyhedral crowns,
rather than evaluating view/light-space cover and shader filter derivatives.
"""
import bpy
from mathutils import Vector
import numpy as np
from pathlib import Path
import json,re,sys

root=Path(__file__).resolve().parents[1]
assets=root/'World'/'Assets'/'Hida'
cg=(assets/'KagamiMinerals.cginc').read_text(encoding='utf-8-sig')
shader=(assets/'Asphalt.shader').read_text(encoding='utf-8-sig')
def number(pattern,text):
    return int(re.search(pattern,text).group(1),0)
multA=number(r'v\*=([0-9a-fx]+)u',cg)
multB=number(r'v>>15;v\*=([0-9a-fx]+)u',cg)
multX=number(r'c\.x\*([0-9a-fx]+)u',cg)
multY=number(r'c\.y\*([0-9a-fx]+)u',cg)
salt=number(r'kMix\(bits\+([0-9a-fx]+)u',cg)
groups=[(int(rate),int(seed),float(density)) for rate,seed,density in re.findall(
    r'kMinerals\(s,cell,d,(\d+),(\d+)u,w,l,[^,]+,([\d.]+),wet,fp\)',shader)]
assert len(groups)==2 and {g[0] for g in groups}=={106,372}
camdef=next(c for c in json.loads((root/'Source'/'layout.json').read_text())['shots'] if c['name']=='Road_grain')
bpy.ops.wm.open_mainfile(filepath=str(root/'Art'/'Mizunose.blend'))
s=bpy.context.scene
s.camera=cam=bpy.data.objects[camdef['name']]
s.render.engine='CYCLES'
s.render.threads_mode='FIXED';s.render.threads=2
s.render.resolution_x=960;s.render.resolution_y=540;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGB'
s.render.use_compositing=True
s.cycles.device='CPU';s.cycles.max_bounces=3;s.cycles.samples=20
s.cycles.use_adaptive_sampling=True;s.cycles.adaptive_threshold=.085;s.cycles.adaptive_min_samples=8
s.cycles.use_denoising=False;s.cycles.seed=31491
s.cycles.sample_clamp_indirect=4
s.view_settings.exposure=.48
s.world.mist_settings.start=8;s.world.mist_settings.depth=940
s.world.cycles.sampling_method='MANUAL';s.world.cycles.sample_map_resolution=128
dg=bpy.context.evaluated_depsgraph_get()
assert (cam.location-Vector([camdef['eye'][i] for i in (0,2,1)])).length<.001
axis=cam.matrix_world.to_3x3()
ok,origin,normal,index,road,_=s.ray_cast(dg,cam.location,axis@Vector((0,0,-1)))
assert ok and road.name.startswith('Kaido') and normal.z>.98
source=road.data.polygons[index]
slot=source.material_index
assert road.data.materials[slot].name=='asphalt'
print('Untouched source',road.name,'face',index,'at',origin,normal,flush=True)
def altitude(x,y):
    return origin.z-((x-origin.x)*normal.x+(y-origin.y)*normal.y)/normal.z
corners=[]
for c in cam.data.view_frame(scene=s):
    direction=axis@c
    hit=cam.location+direction*(origin-cam.location).dot(normal)/direction.dot(normal)
    corners.append(hit)
    ok,p,n,f,name,_=s.ray_cast(dg,cam.location,direction)
    assert ok and name==road and abs(p.z-hit.z)<.0001, (p,hit)
x0=min(p.x for p in corners)-.021;x1=max(p.x for p in corners)+.021
y0=min(p.y for p in corners)-.021;y1=max(p.y for p in corners)+.021
print('Grain patch limits',x0,x1,y0,y1,flush=True)

def mix32(v):
    v=v.astype(np.uint32)
    v^=v>>16;v*=multA;v^=v>>15;v*=multB
    return v^(v>>16)
def cell(x,y,seed):
    return mix32((x.astype(np.uint32)*multX)^(y.astype(np.uint32)*multY)^seed)
def smooth(a,b,v):
    v=np.clip((v-a)/(b-a),0,1);return v*v*(3.-2.*v)
def field(x,y,rate,seed):
    x=x*rate;y=y*rate
    ix,iy=np.floor(x).astype(np.int32),np.floor(y).astype(np.int32)
    u=smooth(0.,1.,x-ix);v=smooth(0.,1.,y-iy)
    def h(dx,dy):return (cell(ix+dx,iy+dy,seed)&65535)/65536.
    return (1-u)*((1-v)*h(0,0)+v*h(0,1))+u*((1-v)*h(1,0)+v*h(1,1))
def weather(x,y):
    tide=field(x,y,1,225)
    seam=abs((x*.228+.015*tide)%1-.5)
    mask=(1-smooth(.104,.113,seam))*smooth(.59,.64,field(x,y,1,56))
    wet=np.clip(.18*(.1+1.9*smooth(.24,.76,tide))+.24*mask,0,1)
    value=(1-.34*wet-.27*mask)*(.89+tide*.19)
    return value,wet,mask

def make_binder():
    # The same moisture and binder are used in both passes. Patch locations are
    # governed by world coordinates, so a repair need not lie in this closeup.
    m=road.data.materials[slot].copy()
    m.name='Kaido | damp binder'
    road.data.materials[slot]=m
    size=512
    u,v=np.meshgrid((np.arange(size)+.5)/size,(np.arange(size)+.5)/size)
    x=x0+u*(x1-x0);y=y0+v*(y1-y0)
    value,wet,mask=weather(x,y)
    print('Repair fraction %.3f, moisture %.3f to %.3f'%(mask.mean(),wet.min(),wet.max()),flush=True)
    data=np.stack([value,.47*wet+.04*mask,field(x,y,66,523),np.ones_like(u)],axis=2).astype('f')
    image=bpy.data.images.new('Patch mask | local metre coordinates',width=size,height=size,float_buffer=False)
    image.colorspace_settings.name='Non-Color'
    image.pixels.foreach_set(data.ravel());image.update();image.pack()
    t=m.node_tree;bind=t.links.new
    def node(kind,x,y):
        n=t.nodes.new('ShaderNode'+kind);n.location=(x,y);return n
    xyz=node('NewGeometry',-1800,-480)
    origin=node('VectorMath',-1620,-480);origin.operation='SUBTRACT'
    bind(xyz.outputs['Position'],origin.inputs[0]);origin.inputs[1].default_value=(x0,y0,0.)
    uv=node('VectorMath',-1430,-480);uv.operation='MULTIPLY'
    bind(origin.outputs[0],uv.inputs[0]);uv.inputs[1].default_value=(1/(x1-x0),1/(y1-y0),0.)
    tex=node('TexImage',-1250,-480);tex.image=image;tex.extension='EXTEND';bind(uv.outputs[0],tex.inputs[0])
    sep=node('SeparateColor',-955,-480);bind(tex.outputs['Color'],sep.inputs[0])
    base=t.nodes.get('Principled BSDF');base.location=(535,410)
    t.nodes.get('Material Output').location=(860,410)
    color=base.inputs['Base Color'].links[0].from_socket
    rough=base.inputs['Roughness'].links[0].from_socket
    damp=node('MixRGB',-110,655);damp.blend_type='MULTIPLY';damp.inputs[0].default_value=1.
    bind(color,damp.inputs[1]);bind(sep.outputs[0],damp.inputs[2])
    bind(damp.outputs[0],base.inputs['Base Color'])
    r=node('Math',-40,-221);r.operation='MULTIPLY_ADD'
    bind(rough,r.inputs[0]);r.inputs[1].default_value=.65;r.inputs[2].default_value=.86*.35
    wet=node('Math',190,-240);wet.operation='SUBTRACT';wet.use_clamp=True
    bind(r.outputs[0],wet.inputs[0]);bind(sep.outputs[1],wet.inputs[1])
    bind(wet.outputs[0],base.inputs['Roughness']);base.inputs['Metallic'].default_value=.011
    return m
binder=make_binder()
def render(suffix):
    s.render.filepath=str(root/'Shots'/('Blender_Aggregate'+suffix+'.png'))
    bpy.ops.render.render(write_still=True)
if '--reuse-base' not in sys.argv or not (root/'Shots'/'Blender_AggregateBase.png').exists():
    render('Base')

study=bpy.data.collections.new('Physical mineral scale | disable for base')
s.collection.children.link(study)
def rock_material():
    m=binder.copy();m.name='Mineral | fleck, exposed facets & mica'
    t=m.node_tree
    b=t.nodes.get('Principled BSDF')
    attr=t.nodes.new('ShaderNodeAttribute');attr.attribute_name='Pigment';attr.location=(-110,970)
    mult=t.nodes.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=1.;mult.location=(175,815)
    link=t.links.new
    link(b.inputs['Base Color'].links[0].from_socket,mult.inputs[1]);link(attr.outputs[0],mult.inputs[2])
    link(mult.outputs[0],b.inputs['Base Color'])
    attr=t.nodes.new('ShaderNodeAttribute');attr.attribute_name='Finish';attr.location=(220,185)
    link(attr.outputs['Fac'],b.inputs['Roughness'])
    for node in t.nodes:
        if node.type=='NORMAL_MAP':node.inputs['Strength'].default_value=.075
    return m
mineral=rock_material()

def emit(rate,seed,density):
    # Recreate the occupied world-space cells, including the signed-cell uint wrap.
    coarse=rate==106
    x,y=np.meshgrid(np.arange(int(np.floor(x0*rate)),int(np.ceil(x1*rate))),
                    np.arange(int(np.floor(y0*rate)),int(np.ceil(y1*rate))))
    bits=cell(x,y,seed)
    more=mix32(bits+salt)
    active=(more>>24)/256.<=density
    x=x[active];y=y[active];bits=bits[active];more=more[active]
    def byte(a,shift):
        return ((a>>shift)&255)/255.
    x=(x+.5+.79*byte(bits,0)-.395)/rate
    y=(y+.5+.79*byte(bits,8)-.395)/rate
    # Include grains crossing a film edge. The camera footprint is trapezoidal.
    depth=(y-cam.location.y)*(-axis[1][2])+(altitude(x,y)-cam.location.z)*(-axis[2][2])
    keep=np.abs(x-cam.location.x)<(.5*cam.data.sensor_width/cam.data.lens)*depth+.019
    x=x[keep];y=y[keep];bits=bits[keep];more=more[keep]
    r=.30+.423*byte(bits,16)
    shear=.94*byte(bits,24)-.47
    stretch=.70+.70*byte(more,8)
    flat=.074+.245*byte(more,0)
    fleck=byte(more,16)
    n=len(x)
    canonical_height=r*flat/rate
    _,wet,patch=weather(x,y)
    print('%d particles @ %.4f mm pitch, full cap heights %.3f to %.3f mm, %.2f%% in patch'%(
          n,1000/rate,canonical_height.min()*1000,canonical_height.max()*1000,100*patch.mean()),flush=True)
    # Triangulated inverse shear of the ellipsoid. The skirt extends below the
    # asphalt plane. Small variations truncate the crown and break the rim.
    rng=np.random.default_rng(seed)
    sides=8 if coarse else 6
    levels=[(1.,-.115),(.86,.51),(.529,.833)] if coarse else [(1.,-.115),(.651,.737)]
    nv=1+len(levels)*sides
    theta=(np.arange(sides)+rng.uniform(-.172,.172,(n,sides)))*(2*np.pi/sides)+rng.uniform(0,6.2832,(n,1))
    rim=rng.uniform(.926,1.067,(n,sides))
    qx=np.cos(theta)*rim
    qy=np.sin(theta)*rim
    pitch=canonical_height[:,None]
    delta=r[:,None]/rate
    pos=np.empty((n,nv,3),np.float32)
    for j,(rad,high) in enumerate(levels):
        dz=(high+(qx*shear[:,None]+qy*(stretch[:,None]-1))*.16*rad)*pitch
        dy=rad*delta*qy/stretch[:,None]
        dx=rad*delta*qx-shear[:,None]*dy
        start=j*sides
        pos[:,start:start+sides,0]=x[:,None]+dx
        pos[:,start:start+sides,1]=y[:,None]+dy
        pos[:,start:start+sides,2]=altitude(x[:,None]+dx,y[:,None]+dy)+dz
    pos[:,-1,0]=x;pos[:,-1,1]=y
    pos[:,-1,2]=altitude(x,y)+canonical_height*rng.uniform(.886,.981,n)
    template=[]
    for k in range(sides):
        p=k;q=(k+1)%sides
        for j in range(len(levels)-1):
            template += [[p,q,q+sides],[p,q+sides,p+sides]]
            p+=sides;q+=sides
        template.append([p,q,nv-1])
    tri=np.arange(n,dtype=np.int32)[:,None,None]*nv+np.array(template,dtype=np.int32)[None,:,:]
    label='Aggregate %.3f mm | %d cells'%(1000/rate,n)
    mesh=bpy.data.meshes.new(label)
    mesh.vertices.add(n*nv);mesh.vertices.foreach_set('co',pos.ravel())
    mesh.loops.add(tri.size);mesh.loops.foreach_set('vertex_index',tri.ravel())
    mesh.polygons.add(tri.size//3);mesh.polygons.foreach_set('loop_start',np.arange(0,tri.size,3,dtype=np.int32))
    mesh.materials.append(mineral);mesh.update(calc_edges=True)
    uv=mesh.uv_layers.new(name='Metres')
    uv.data.foreach_set('uv',(pos.reshape(-1,3)[tri.ravel(),:2]*.25).ravel())
    # Blender attributes carry RGB silicate, quartz and mica variation. Use
    # the same exposure ramp and moisture range as the owner's asphalt file.
    tint=np.array((.31,.32,.34))+fleck[:,None]*np.array((1.65,1.57,1.42))
    tint+=smooth(.81,.995,fleck)[:,None]*np.array((.59,.65,.78))
    tint*=1+np.clip(1-abs(fleck-.53)*6,0,1)[:,None]*np.array((.14,-.14,-.35))
    gain=.78*(1 if coarse else .78)
    tint*=np.expand_dims(.63+.41*smooth(0,.31,flat*r),1)
    tint=(1-gain)+gain*tint
    tint*=np.expand_dims(1+.22*(field(x,y,66,523)-.5),1)
    base=tint[:,None,:]*np.repeat(np.array([.59,.865,1.][:len(levels)]),sides)[None,:,None]
    pigment=np.ones((n,nv,4),dtype='f');pigment[:,:-1,:3]=base; pigm=1.028 if coarse else .993
    pigment[:,-1,:3]=tint*pigm
    col=mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
    col.data.foreach_set('color',pigment.ravel())
    rough=np.clip(.83-.22*flat-.23*(fleck>=.88)-.68*wet-.04*patch,.14,.95)
    fin=mesh.attributes.new(name='Finish',type='FLOAT',domain='POINT')
    fin.data.foreach_set('value',np.repeat(rough.astype('f'),nv))
    ob=bpy.data.objects.new(label,mesh);study.objects.link(ob)
    ob['Cells_per_m']=rate;ob['Seed']=seed;ob['Density']=density
    ob['Local_max_height_mm']=float(1000*canonical_height.max())
    ob['Study']='Geometry interpretation for scale inspection only. No Unity shader evaluation.'
    return ob
for rate,seed,density in groups:emit(rate,seed,density)
render('Relief')
if '--save-study' in sys.argv:
    path=root/'Art'/'AsphaltStudy.blend'
    if path.exists():
        print('Preserving previous AsphaltStudy.blend',flush=True)
    else:
        bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True,relative_remap=True)

