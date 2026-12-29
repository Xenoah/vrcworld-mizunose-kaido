"""Blender master build. Run in factory background mode. Geometry in real metres."""
import bpy,numpy as np,struct,json,math,os,sys
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene;s.unit_settings.system='METRIC';s.render.engine='CYCLES'
s.render.resolution_x=1600;s.render.resolution_y=900;s.render.resolution_percentage=int(os.getenv('HIDA_SCALE','100'));s.render.image_settings.file_format='PNG'
s.cycles.samples=int(os.getenv('HIDA_SAMPLES','10'));s.cycles.use_denoising=os.name=='nt';s.cycles.max_bounces=5;s.cycles.transparent_max_bounces=15
try:
 p=bpy.context.preferences.addons['cycles'].preferences;p.compute_device_type='OPTIX' if os.name=='nt' else 'NONE';p.get_devices()
 for dev in p.devices:dev.use=dev.type==('OPTIX' if os.name=='nt' else 'CPU')
 if any(i.use and i.type=='OPTIX' for i in p.devices):s.cycles.device='GPU'
except Exception as e:print(e)
s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
def xyz(v):return Vector((v[0],v[2],v[1]))
def color(c):return [((v/255+.055)/1.055)**2.4 for v in bytes.fromhex(c)]+[1]
colors=json.loads((root/'Source'/'colors.json').read_text())
colors.update(AmberGlass='b57031',Floor_edge='ded9d7',Floor_walk='f0edeb')
mats={}
def mat(n):
 if n in mats:return mats[n]
 m=bpy.data.materials.new(n);m.use_nodes=True;nt=m.node_tree;nodes=nt.nodes;connect=nt.links.new;b=nodes.get('Principled BSDF');c=color(colors.get(n,'ffffff'))
 m.diffuse_color=c;b.inputs['Base Color'].default_value=c;b.inputs['Roughness'].default_value=.73
 def image(f,h,space='sRGB'):
  path=root/'Art'/'Maps'/(f+'.png')
  if not path.exists():return None
  tx=nodes.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(path),check_existing=True)
  tx.image.colorspace_settings.name=space;tx.location=(-670,h);return tx
 a={'Floor_walk':'wood','Floor_edge':'wood','field':'earth','hill':'grass','cedar':'wood','dark':'wood','straw':'thatch'}.get(n,n)
 tex=image(a,440)
 if tex:
  if n in ('Floor_walk','Floor_edge','cedar','dark','straw','hill','field'):
   mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=c;mix.location=(-265,470)
   connect(tex.outputs['Color'],mix.inputs[1]);connect(mix.outputs[0],b.inputs['Base Color'])
  else:connect(tex.outputs['Color'],b.inputs['Base Color'])
  if n=='way05':
   connect(tex.outputs['Color'],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=.071
   b.inputs['Specular IOR Level'].default_value=.12
   if hasattr(m.cycles,'emission_sampling'):m.cycles.emission_sampling='NONE'
  if n in ('cedarTree','oakTree','reed','leafTree'):
   connect(tex.outputs['Alpha'],b.inputs['Alpha'])
   b.inputs['Specular IOR Level'].default_value=.07
   connect(tex.outputs['Color'],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=.11
 bump=image(a+'_n',-140,'Non-Color')
 if bump:
  nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.71;nm.location=(-255,-100)
  connect(bump.outputs['Color'],nm.inputs['Color']);connect(nm.outputs[0],b.inputs['Normal'])
 packed=image(a+'_arh',-480,'Non-Color')
 if packed:
  sp=nodes.new('ShaderNodeSeparateColor');sp.location=(-230,-360)
  connect(packed.outputs['Color'],sp.inputs[0]);connect(sp.outputs[1],b.inputs['Roughness'])
 if n in ('Floor_walk','Floor_edge'):
  out=nodes.new('ShaderNodeMath');out.operation='MULTIPLY';out.inputs[1].default_value=.63 if n=='Floor_walk' else .87
  connect(sp.outputs[1],out.inputs[0]);connect(out.outputs[0],b.inputs['Roughness'])
 if n in ('tin','brass','AmberGlass'):
  b.inputs['Metallic'].default_value=.08 if n=='AmberGlass' else .69;b.inputs['Roughness'].default_value=.29
 if n in ('brook','flow','lake','glass'):
  b.inputs['Roughness'].default_value=.12;b.inputs['Metallic'].default_value=.36
  if n!='glass':
   tx=nodes.new('ShaderNodeTexNoise');tx.inputs['Scale'].default_value=6.;tx.inputs['Detail'].default_value=4.;tx.location=(-450,200)
   uv=nodes.new('ShaderNodeTexCoord');uv.location=(-720,200);connect(uv.outputs['Object'],tx.inputs[0])
   bump=nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.028;bump.inputs['Strength'].default_value=.21;bump.location=(-200,200);connect(tx.outputs[0],bump.inputs['Height']);connect(bump.outputs[0],b.inputs['Normal'])
 if n=='amber':b.inputs['Emission Color'].default_value=c;b.inputs['Emission Strength'].default_value=3.
 mats[n]=m;return m
def num():return struct.unpack('<i',f.read(4))[0]
def txt():return f.read(num()).decode()
def getcol(name):
 c=bpy.data.collections.get(name)
 if not c:c=bpy.data.collections.new(name);s.collection.children.link(c)
 return c
def timber(arr,key,inside):
 # Port the Editor's TimberFace treatment so long rails follow wood
 # fibres in both engines. Work on quads before Blender axis conversion.
 q=arr[:,:,:3]
 a=q[:,1]-q[:,0];b=q[:,3]-q[:,0]
 u,v=np.linalg.norm(a,axis=1),np.linalg.norm(b,axis=1)
 keep=(np.minimum(u,v)>=.001)&(np.maximum(u,v)>=.24)&(np.abs((a*b).sum(1))<=.003*u*v)&(np.linalg.norm(q[:,2]-q[:,1]-b,axis=1)<=.001)
 plank=np.zeros(len(arr),dtype=bool)
 traffic=np.zeros(len(arr),dtype=np.float32)
 if inside:
  width,length=(2*np.abs(arr[:,2,3:]-arr[:,0,3:])).T
  plank=keep&(np.abs(a[:,1])<.0005)&(np.abs(b[:,1])<.0005)&(np.cross(a,b)[:,1]>0)&(np.abs(width-.208)<.0005)&(length>2.33)&(length<4.75)
  v0=np.clip((np.abs(arr[:,0,3]+arr[:,2,3])-.3)/1.55,0,1)
  traffic=1-v0*v0*(3-2*v0)
 keep&=plank|((key!='board')&(np.maximum(u,v)>=1.3*np.minimum(u,v)))
 if not keep.any():return plank,traffic
 x,y,z=np.rint((q[:,0]+q[:,2])*50).astype(np.uint32).T
 h=x*np.uint32(73856093)^z*np.uint32(19349663)^y*np.uint32(83492791)
 h^=h>>16;h*=np.uint32(0x7feb352d);h^=h>>15;h*=np.uint32(0x846ca68b);h^=h>>16
 along=.48+.04*(h>>24)/255
 start=np.stack([(h&255)/256,((h>>8)&255)/256],axis=1)
 du=np.stack([np.where(u>=v,u*along,0),np.where(u<v,u*.5,0)],axis=1)
 dv=np.stack([np.where(u<v,v*along,0),np.where(u>=v,v*.5,0)],axis=1)
 arr[keep,:,3:]=np.stack([start,start+du,start+du+dv,start+dv],axis=1)[keep]
 return plank,traffic

data=json.loads((root/'Source'/'layout.json').read_text())
anchors=np.array([l['p'] for l in data['lamps']])
def bind(name,slots,groups,key,arr):
 region=name.split('_')[0]
 j=len(slots)
 slots.append(mat(key))
 ids=np.full(len(arr),j,np.int32)
 if region in ('Interior','Town','Edo') and key in ('wood','dark','cedar','board'):
  plank,wear=timber(arr,key,region=='Interior')
  for label,select in [('Floor_edge',plank&(wear<.25)),('Floor_walk',plank&(wear>=.25))]:
   if select.any():ids[select]=len(slots);slots.append(mat(label))
 elif key=='amber':
  on=np.zeros(len(arr),dtype=bool)
  if region=='Interior' and len(anchors):
   for v in anchors:on|=((arr[:,0,:3]-v)**2).sum(1)<.09
  ids[~on]=len(slots);slots.append(mat('AmberGlass'))
 groups.extend(ids.tolist())

with (root/'Source'/'district.bin').open('rb') as f:
 while f.peek(1):
  name=txt();lod,fl,n=num(),num(),num()
  slots=[];faces=[];groups=[]
  for j in range(n):
   key=txt();cnt=num();arr=np.fromfile(f,'<f4',cnt*20).reshape(cnt,4,5)
   if not lod:bind(name,slots,groups,key,arr);faces.append(arr)
  if lod:continue
  A=np.concatenate(faces);A=A[:,[2,1,0,3]];A[np.all(A[:,0,:3]==A[:,3,:3],axis=1),3]=A[np.all(A[:,0,:3]==A[:,3,:3],axis=1),2];mask=np.ones(A.shape[:2],bool);mask[:,3]=np.any(A[:,2,:3]!=A[:,3,:3],axis=1);P=A[mask]
  counts=mask.sum(axis=1,dtype=np.int32);start=np.cumsum(counts,dtype=np.int32)-counts
  mesh=bpy.data.meshes.new(name)
  coords=P[:,[0,2,1]].copy();
  mesh.vertices.add(len(P));mesh.vertices.foreach_set('co',coords.ravel())
  mesh.loops.add(len(P));mesh.loops.foreach_set('vertex_index',np.arange(len(P),dtype=np.int32))
  mesh.polygons.add(len(A));mesh.polygons.foreach_set('loop_start',start)
  for m in slots:mesh.materials.append(m)
  mesh.polygons.foreach_set('material_index',np.array(groups,dtype=np.int32))
  mesh.update(calc_edges=True);uv=mesh.uv_layers.new(name='Metres');uv.data.foreach_set('uv',P[:,3:5].copy().ravel())
  if name.startswith('Stall_'):
   a,b=P[:,3]*128,P[:,4]*256
   painted=(a>=1)&(a<1.25)&(b>=1)&(b<1.25)
   if painted.any():
    # Dedicated named attribute on the existing object. Keep all public
    # palette materials shared and unchanged, including unpainted stalks.
    def unpack(v):
     code=((v-1)*8388608).astype(np.int32)
     return ((code[:,None]>>np.array([14,7,0]))&127).astype(np.float32)
    rgb=unpack(b[painted])*(2/255)
    col=np.ones((len(P),4),np.float32)
    col[painted,:3]=np.where(rgb<=.04045,rgb/12.92,((rgb+.055)/1.055)**2.4)
    layer=mesh.color_attributes.new(name='Harvest',type='BYTE_COLOR',domain='POINT')
    layer.data.foreach_set('color',col.ravel())
    mm=bpy.data.materials.get('HarvestSolid')
    if mm is None:
     mm=bpy.data.materials.new('HarvestSolid');mm.use_nodes=True
     tree=mm.node_tree;bs=tree.nodes.get('Principled BSDF')
     bs.inputs['Roughness'].default_value=.69
     node=tree.nodes.new('ShaderNodeVertexColor');node.layer_name='Harvest'
     tree.links.new(node.outputs['Color'],bs.inputs['Base Color'])
    mesh.materials.append(mm)
    ids=np.array(groups,dtype=np.int32)
    ids[painted[start]]=len(slots)
    mesh.polygons.foreach_set('material_index',ids)
    shade=painted&(a!=1.)
    ns=np.zeros((len(P),3),np.float32)
    ns[shade]=unpack(a[shade])[:,[0,2,1]]-64
    ns[shade]/=np.linalg.norm(ns[shade],axis=1)[:,None]
    mesh.polygons.foreach_set('use_smooth',shade[start])
    mesh.normals_split_custom_set_from_vertices(ns.tolist())
    tc=P[:,3:5].copy();tc[painted]=coords[painted,:2]*.5
    mesh.uv_layers['Metres'].data.foreach_set('uv',tc.ravel())
  obj=bpy.data.objects.new(name,mesh);getcol(name.split('_')[0]).objects.link(obj)
  if name.startswith(('Town_','Interior_','Stall_','Edo_')):
   # Editable radius break on furniture and post corners in the close-up master.
   obj['SourceUnits']='metric';obj['District']=name.split('_')[0]
  obj['Walkable']=bool(fl&1)
# Place lights at the original fixture anchors.
for i,l in enumerate(data['lamps']):
 light=bpy.data.lights.new('Wash_%02d'%i,'POINT');light.energy=140;light.color=(1,.64,.32);light.shadow_soft_size=.44
 o=bpy.data.objects.new(light.name,light);getcol('Paper lamps').objects.link(o);o.location=xyz(l['p'])-Vector((0,0,.39))
sun=bpy.data.lights.new('Morning','SUN');sun.energy=4.1;sun.angle=.052;sun.color=(1,.82,.63)
obj=bpy.data.objects.new('Morning',sun);s.collection.objects.link(obj);obj.rotation_euler=xyz((-.47,-.62,.72)).to_track_quat('-Z','Y').to_euler()
s.cycles.sample_clamp_indirect=2.3;s.cycles.sample_clamp_direct=9;s.cycles.max_bounces=4
s.world=bpy.data.worlds.new('Mizunose');s.world.use_nodes=True;nt=s.world.node_tree;bg=nt.nodes.get('Background')
bg.inputs[0].default_value=(.56,.73,1,1);bg.inputs[1].default_value=.96
s.view_layers[0].use_pass_mist=True
s.world.mist_settings.start=8;s.world.mist_settings.depth=940;s.world.mist_settings.falloff='LINEAR'
s.use_nodes=True;cn=s.node_tree;cn.nodes.clear()
rl=cn.nodes.new('CompositorNodeRLayers');rl.location=(-560,0)
tint=cn.nodes.new('CompositorNodeMixRGB');tint.inputs[2].default_value=(.62,.77,.95,1);tint.location=(-100,0)
gain=cn.nodes.new('CompositorNodeMath');gain.operation='MULTIPLY';gain.inputs[1].default_value=.82;gain.location=(-330,160)
cn.links.new(rl.outputs['Mist'],gain.inputs[0]);cn.links.new(gain.outputs[0],tint.inputs[0]);cn.links.new(rl.outputs['Image'],tint.inputs[1])
out=cn.nodes.new('CompositorNodeComposite');out.location=(180,0);cn.links.new(tint.outputs[0],out.inputs[0])
# Dawn sky is brighter near the high country horizon.
wcoord=nt.nodes.new('ShaderNodeTexCoord');wsep=nt.nodes.new('ShaderNodeSeparateXYZ');ramp=nt.nodes.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].color=(.99,.91,.75,1);ramp.color_ramp.elements[1].color=(.18,.47,1,1)
ramp.color_ramp.elements[1].position=.55
invert=nt.nodes.new('ShaderNodeMath');invert.operation='MULTIPLY';invert.inputs[1].default_value=-1
nt.links.new(wcoord.outputs['Normal'],wsep.inputs[0]);nt.links.new(wsep.outputs['Z'],invert.inputs[0]);nt.links.new(invert.outputs[0],ramp.inputs[0]);nt.links.new(ramp.outputs[0],bg.inputs[0])
# Local light portals to approximate paper-shade scatter in the preview.
for r in data['shots']:
 if r['name'].startswith('Store_'):
  pos=xyz(r['eye']);forward=(xyz(r['target'])-pos).normalized()
  light=bpy.data.lights.new(r['name']+' bounce','AREA');light.shape='DISK';light.size=3.2;light.energy=170;light.color=(1,.89,.76)
  ob=bpy.data.objects.new(light.name,light);getcol('Paper lamps').objects.link(ob);ob.location=pos+forward*2.5+Vector((0,0,1.27))

sys.path.insert(0,str(root/'Tools'))
from PoseV4 import pose
from pathlib import Path
import csv
people=pose.load(root/'Source'/'People06.bin.gz',s)
bpy.context.view_layer.update()
s['SuspensionFit']='Saved 06C wheel poses, tread-height correction already applied in Unity'
# Shade the brighter pendants where a paper reflector is near a face.
# Reintroduce a little soft skylight under the market awnings.
spatial=pose.read(root/'Source'/'People06.bin.gz')
staff=[xyz(r.world[3::4])+Vector((0,0,1.46)) for r in spatial if r.role==1]
for ob in getcol('Paper lamps').objects:
 if ob.name.startswith('Wash_'):
  distance=min((ob.location-p).length for p in staff)
  ob.data.energy*=min(1,.30+.70*max(0.,(distance-1.05)/.9))
  if distance<1.32:ob.data.shadow_soft_size=.54
for r in spatial:
 if r.role!=2:continue
 pos=xyz(r.world[3::4])+Vector((0,0,1.38))
 light=bpy.data.lights.new(r.actor+' | linen bounce','AREA')
 light.shape='RECTANGLE';light.size=2.75;light.size_y=1.8
 light.energy=56;light.color=(.92,.958,1.0)
 ob=bpy.data.objects.new(light.name,light);getcol('Paper lamps').objects.link(ob)
 ob.location=pos+Vector((1.64,-.21,.19))
 ob.rotation_euler=(pos-ob.location).to_track_quat('-Z','Y').to_euler()
night_list={'SAVE_NIGHT','10_AboveClouds','11_Lanterns','13_StarLake'}
existing={item['name'] for item in data['shots']}
with (root/'Reports'/'Unity-close06b.csv').open(encoding='utf-8-sig') as f:
 for row in csv.DictReader(f):
  label=row['name']
  if label in existing:continue
  extra={'name':label,'fov':float(row['fov'])}
  for field in ['eye','target']:extra[field]=[float(row[field+ax]) for ax in 'XYZ']
  data['shots'].append(extra)
  existing.add(label)
  if row['night']=='True':night_list.add(label)
for rec in data['shots']:
 c=bpy.data.cameras.new(rec['name']);o=bpy.data.objects.new(rec['name'],c);getcol('Cameras').objects.link(o);o.location=xyz(rec['eye']);o.rotation_euler=(xyz(rec['target'])-o.location).to_track_quat('-Z','Y').to_euler()
 c.clip_end=4800;c.clip_start=.016;c.lens=36/(2*math.tan(math.radians(rec['fov'])/2)*16/9)
s.camera=bpy.data.objects['01_MorningMarket']
s['HidaEdition']=6
s['DuskCameras']=','.join(sorted(night_list))
s['ContactShading']='Cycles path-traced lighting. roomContact.png is retained for the real-time Unity material.'
s['DistrictHash']='d23473257e8f9235b5c4edb965f7edf9e487f5d3d6dc2590ea3326e876d2173c'
s['RecordHash']='23a5c8a4ac776ee026dc0abc92b9f53da556ece8cb5e8e975f2326d7ebb53b36'
s['Coordinates']='X east, Y north, Z elevation in metres'
s['PoseCapture']='Static Unity skinned and animated geometry at authoring pose'

s.view_settings.exposure=.48
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art'/'Mizunose06.blend'),compress=True,relative_remap=True)
sequence=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['01_MorningMarket','00_Valley','Store_soba60','11_Lanterns','13_StarLake']
isnight=False
for k in sequence:
 if k in night_list and not isnight:
  sys.path.insert(0,str(root/'Tools'));import night06 as night
  night.apply(s,data);isnight=True
  tint.inputs[2].default_value=(.022,.037,.081,1);gain.inputs[1].default_value=.17
  for obj in getcol('Paper lamps').objects:
   if obj.type=='LIGHT' and obj.data.type=='AREA':obj.data.energy=8
  s.camera=bpy.data.objects['11_Lanterns']
  s.view_settings.exposure=1.08
  bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art'/'Mizunose06-Yoru.blend'),compress=True,relative_remap=True)
 if k=='SAVE_NIGHT':continue
 s.view_settings.exposure=1.08 if isnight else (1.38 if k.startswith(('Store','Room','Exit','Host_')) and not k.startswith('Host_Stall') else (.58 if 'Valley' in k else .48))
 if 'Valley' in k:s.world.mist_settings.start=370;s.world.mist_settings.depth=1700
 else:s.world.mist_settings.start=8;s.world.mist_settings.depth=940
 s.camera=next(o for o in getcol('Cameras').objects if o.type=='CAMERA' and o.data.name==k);s.render.filepath=str(root/'Shots'/('Blender06_'+k+'.png'));bpy.ops.render.render(write_still=True)

