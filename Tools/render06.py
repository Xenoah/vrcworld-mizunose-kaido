"""Render saved Mizunose06 in Cycles. Run from a day OR night master only."""
from pathlib import Path
import bpy, os,sys, json
root=Path(__file__).resolve().parents[1]
s=bpy.context.scene
assert s['HidaEdition']==6
isnight='Yoru' in Path(bpy.data.filepath).name
night=set(s['DuskCameras'].split(','))
assert s.render.engine=='CYCLES'
s.render.resolution_percentage=int(os.getenv('HIDA_SCALE','100'))
s.cycles.samples=int(os.getenv('HIDA_SAMPLES','20'))
s.cycles.adaptive_threshold=.022 if isnight else .017
keep=os.getenv('HIDA_CONTINUE','0')=='1'
s.render.use_persistent_data=True
args=sys.argv[sys.argv.index('--')+1:]
assert args
for i,k in enumerate(args):
 assert k in bpy.data.cameras and (k in night)==isnight,k
 cam=next(o for o in bpy.data.collections['Cameras'].objects if o.type=='CAMERA' and o.data.name==k)
 assert cam.type=='CAMERA'
 s.camera=cam
 dest=root/'Shots'/('Blender06_'+os.getenv('HIDA_SUFFIX','')+k+'.png')
 if keep and dest.exists():continue
 if dest.exists():raise RuntimeError('Choose an unused output label '+str(dest))
 isroom=k.startswith(('Store','Room','Exit','Foot'))
 s.view_settings.exposure=1.08 if isnight else (1.26 if isroom else (.83 if k.startswith('Host_') else (.55 if 'Valley' in k else .45)))
 if 'Valley' in k:s.world.mist_settings.start=370;s.world.mist_settings.depth=1700
 else:s.world.mist_settings.start=8;s.world.mist_settings.depth=940
 s.render.filepath=str(dest)
 print('CYCLES06',i,k,'night',isnight,'samples',s.cycles.samples,'scale',s.render.resolution_percentage,flush=True)
 bpy.ops.render.render(write_still=True)
 assert dest.exists() and dest.stat().st_size>25000,k
print('RENDER OK',len(args),flush=True)
