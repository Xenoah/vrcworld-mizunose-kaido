"""Open a saved day/night .blend, check editable objects and all dependencies."""
import sys,bpy,json,math
from pathlib import Path
root=Path(__file__).resolve().parents[1]
scene=bpy.context.scene
night='Yoru' in Path(bpy.data.filepath).name
assert scene['HidaEdition']==6
poses=[o for o in scene.objects if o.get('Pose04')]
assert len(poses)==39 and 'SuspensionFit' in scene
npcs=sum(len(o.data.polygons) for o in poses)
assert npcs==241596,npcs
assert len([o for o in scene.objects if o.type=='CAMERA'])>=86
assert ('Floating lanterns | Kaido millrace' in scene.objects)==night
images=[im for im in bpy.data.images if im.source=='FILE' and im.filepath and im.type=='IMAGE']
for im in images:
 dest=Path(bpy.path.abspath(im.filepath)).resolve()
 assert dest.is_file() and dest.is_relative_to(root/'Art'/'Maps') and im.filepath.startswith('//'),(dest,im.filepath)
assert len(images)>=46
assert bpy.data.images.get('way05.png') and bpy.data.materials.get('HarvestSolid')
expected_harvest={0:4475,1:3687,2:5070,3:4597,6:4328,7:4875,8:4474,9:3689,10:5033,11:4601,14:4335,15:4892,16:4480,17:3691,18:5051,19:4602}
stalls={o.name:o for o in scene.objects if o.type=='MESH' and o.name.startswith('Stall_')}
assert len(stalls)==22,stalls.keys()
for i in range(22):
 me=stalls[f'Stall_{i:02}'].data
 assert ('Harvest' in me.color_attributes)==(i in expected_harvest)
 count=sum(1 for p in me.polygons if me.materials[p.material_index].name=='HarvestSolid')
 assert count==expected_harvest.get(i,0),(i,count)

assert math.isclose(scene.unit_settings.scale_length,1)
meshes=[o for o in scene.objects if o.type=='MESH']
assert all(min(o.dimensions)>=0 and math.isfinite(max(o.dimensions)) for o in meshes)
measure=dict(night=night,triangles=sum(len(o.data.loops)-2*len(o.data.polygons) for o in meshes),poses=len(poses),pose_triangles=npcs,meshes=len(meshes),cameras=len([o for o in scene.objects if o.type=='CAMERA']),textures=len(images),unit_m=scene.unit_settings.scale_length,lights=len([o for o in scene.objects if o.type=='LIGHT']),size=Path(bpy.data.filepath).stat().st_size)
print('Reopened 06 master',measure,flush=True)
(root/'Reports'/('blender06-'+('night' if night else 'day')+'.json')).write_text(json.dumps(measure,indent=1))
