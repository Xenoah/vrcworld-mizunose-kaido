"""Import an offline Mizunose scene snapshot, or verify it without Blender.

    sys.path.insert(0, str(root/'Tools'))
    from PoseV4 import pose
    pose.load(root/'Source'/'People04.bin.gz', s)

    python -B Tools/PoseV4/pose.py Source/People04.bin.gz --audit Reports/Unity-geometry-integrity.csv

HIDAPO04 little-endian layout: 8 magic bytes, u16 object count. Per mesh:
u8 role, three UTF-8 strings prefixed by u16 byte lengths, 12 f32 world
matrix entries (row-major), u16 vertices, i32 triangles, u16 swatches.
Each swatch is 2 f32 UVs, RGBA8 sRGB, u8 metallic and u8 roughness.
Then contiguous local XYZ f32, normal XYZ snorm16, delta-coded triangle
indices u16 and one u16 swatch index per face. Gzip supplies the CRC.
"""
from pathlib import Path
import argparse
import csv
import gzip
import io
import json
import math
import struct
from collections import Counter
from types import SimpleNamespace

GROUPS = ('Walkers', 'Shopkeepers', 'Market sellers', 'Horse and groom', 'Vehicles')
CARS = ('ValleyPickup','YamabatoSedan','LakesideBus')
PARTS = ('Coachwork','Tire0','Tire1','Tire2','Tire3')
DEFAULT = Path(__file__).resolve().parents[2]/'Source'/'People04.bin.gz'


def _check(ok,reason):
    if not ok:
        raise ValueError('People04: '+reason)


def _parse(data):
    raw = io.BytesIO(data)
    def take(n):
        part = raw.read(n)
        _check(len(part) == n, 'truncated stream')
        return part
    def unpack(fmt):
        code = '<'+fmt
        return struct.unpack(code,take(struct.calcsize(code)))
    def label():
        n, = unpack('H')
        _check(0<n<=512, 'invalid label length')
        return take(n).decode('utf-8')
    _check(take(8) == b'HIDAPO04', 'bad signature')
    _check(unpack('H') == (39,), 'expected 39 renderers')
    records = []
    for _ in range(39):
        role, = unpack('B')
        actor,part,mesh = label(),label(),label()
        world = unpack('12f')
        nv,nt,nc = unpack('HiH')
        _check(role < len(GROUPS) and nv>2 and 0<nt<=500000 and 0<nc<=4096, actor)
        _check(all(map(math.isfinite,world)), 'bad world matrix '+actor)
        a,b,c,_,d,e,f,_,g,h,i,_ = world
        _check(abs(a*(e*i-f*h)-b*(d*i-f*g)+c*(d*h-e*g)) > 1e-8, 'singular transform '+actor)
        palette = [unpack('ff6B') for _ in range(nc)]
        _check(all(0<=s[0]<=1 and 0<=s[1]<=1 for s in palette),'bad UV '+mesh)
        pos,norm,delta,slots = take(12*nv),take(6*nv),take(6*nt),take(2*nt)
        _check(all(math.isfinite(x) for x, in struct.iter_unpack('<f',pos)), 'non-finite '+mesh)
        last = 0
        for step, in struct.iter_unpack('<H',delta):
            last = (last+step)&65535
            _check(last<nv, 'index out of range '+mesh)
        _check(max(j for j, in struct.iter_unpack('<H',slots)) < nc,'bad swatch '+mesh)
        if role in (1,2):
            _check(part=='Near' and mesh.endswith('_L0'),'expected LOD0 '+actor)
        if role == 4 and part == 'Coachwork':
            _check(any(0<s[5]<255 for s in palette),'windshield missing '+actor)
        records.append(SimpleNamespace(role=role,actor=actor,part=part,mesh=mesh,world=world,
                                      nv=nv,nt=nt,palette=palette,pos=pos,norm=norm,
                                      delta=delta,slots=slots))
    _check(raw.read(1)==b'', 'unexpected trailer')
    _check(Counter(r.role for r in records)==dict(enumerate((9,8,6,1,15))),'role counts')
    _check(len({r.actor for r in records if r.role!=4})==24,'duplicate skinned actor')
    _check({(r.actor,r.part) for r in records if r.role==4} ==
           {(c,p) for c in CARS for p in PARTS},'vehicle parts')
    return records


def read(path=DEFAULT):
    limit = 24*1024*1024
    with gzip.open(path,'rb') as f:
        data = f.read(limit+1)
    _check(len(data)<=limit,'unexpected payload size')
    return _parse(data)


def _summary(rows):
    return dict(objects=len(rows),vertices=sum(r.nv for r in rows),
                triangles=sum(r.nt for r in rows),
                groups=dict(Counter(GROUPS[r.role] for r in rows)))


def verify(path=DEFAULT,audit=None):
    rows = read(path)
    report = _summary(rows)
    report['bytes'] = Path(path).stat().st_size
    if audit:
        with Path(audit).open(encoding='utf-8-sig',newline='') as f:
            by_name = {line[0]:line[1:3] for line in csv.reader(f) if len(line)>=3}
        for r in rows:
            _check(r.mesh in by_name,'missing audit record '+r.mesh)
            _check(tuple(map(int,by_name[r.mesh])) == (r.nv,3*r.nt),
                   'vertex/index count mismatch: '+r.mesh)
        report['audited_renderers'] = len(rows)
    return report


def _material(bpy,key):
    r,g,b,alpha,metal,rough = key
    def linear(c):
        v = c/255.0
        return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
    color = (linear(r),linear(g),linear(b),alpha/255.)
    name = 'Pose04 #%02x%02x%02x %d-%d-%d' % key
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.diffuse_color = color
    mat.metallic,mat.roughness = metal/255.,rough/255.
    tree = mat.node_tree
    bsdf = next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = color
    bsdf.inputs['Metallic'].default_value = mat.metallic
    bsdf.inputs['Roughness'].default_value = mat.roughness
    if alpha < 255:
        # Unity Standard Fade on the already double-wound window panes.
        # Cull the opposite winding in Eevee and mask it in Cycles too.
        mat.use_backface_culling = True
        if hasattr(mat,'surface_render_method'):
            mat.surface_render_method = 'DITHERED'
        geo = tree.nodes.new('ShaderNodeNewGeometry')
        geo.location = (-700,-300)
        opacity = tree.nodes.new('ShaderNodeMath')
        opacity.operation = 'SUBTRACT'
        opacity.location = (-410,-300)
        opacity.inputs[0].default_value = color[3]
        opacity.use_clamp = True
        tree.links.new(geo.outputs['Backfacing'],opacity.inputs[1])
        tree.links.new(opacity.outputs[0],bsdf.inputs['Alpha'])
    return mat


def load(path=DEFAULT,scene=None):
    """Add one editable snapshot to a clean Blender scene and return its collection."""
    import bpy
    import numpy as np
    from mathutils import Matrix
    rows = read(path)
    scene = scene or bpy.context.scene
    name = 'Mizunose | People04'
    _check(scene.collection.children.get(name) is None,'pose already present')
    root = bpy.data.collections.new(name)
    scene.collection.children.link(root)
    groups = []
    for label in GROUPS:
        group = bpy.data.collections.new('Pose04 | '+label)
        root.children.link(group)
        groups.append(group)
    # Exchange axes both in local geometry and at the world transform.
    # This is a reflection: reverse triangle order, never invert the normals.
    perm = Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
    def transform(r):
        m = Matrix((r.world[:4],r.world[4:8],r.world[8:],(0,0,0,1)))
        return perm @ m @ perm
    cars = {}
    for r in rows:
        if r.role==4 and r.part=='Coachwork':
            parent = bpy.data.objects.new(r.actor,None)
            groups[4].objects.link(parent)
            parent.empty_display_type = 'PLAIN_AXES'
            parent.empty_display_size = .34
            matrix = transform(r)
            parent.matrix_world = matrix
            cars[r.actor] = (parent,matrix.inverted())
    materials = {}
    for r in rows:
        label = r.actor if r.role!=4 else r.actor+' | '+r.part
        mesh = bpy.data.meshes.new(label)
        # Keep the original welded indices and split normals. Each swatch
        # becomes an editable constant material. Preserve the palette UV too.
        for paint in r.palette:
            key = paint[2:]
            if key not in materials:
                materials[key] = _material(bpy,key)
            mesh.materials.append(materials[key])
        pos = np.frombuffer(r.pos,dtype='<f4').reshape(-1,3)[:,[0,2,1]].copy()
        normals = np.frombuffer(r.norm,dtype='<i2').reshape(-1,3)[:,[0,2,1]].astype(np.float32)
        normals /= np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1.e-9)
        idx = np.cumsum(np.frombuffer(r.delta,dtype='<u2'),dtype=np.uint16)
        idx = idx.reshape(-1,3)[:,[0,2,1]].astype(np.int32)
        slots = np.frombuffer(r.slots,dtype='<u2').astype(np.int32)
        mesh.vertices.add(r.nv)
        mesh.vertices.foreach_set('co',pos.ravel())
        mesh.loops.add(3*r.nt)
        mesh.loops.foreach_set('vertex_index',idx.ravel())
        mesh.polygons.add(r.nt)
        mesh.polygons.foreach_set('loop_start',np.arange(0,3*r.nt,3,dtype=np.int32))
        mesh.polygons.foreach_set('material_index',slots)
        mesh.polygons.foreach_set('use_smooth',np.ones(r.nt,dtype=np.bool_))
        mesh.update(calc_edges=True)
        xy = np.asarray([s[:2] for s in r.palette],dtype=np.float32)
        layer = mesh.uv_layers.new(name='Unity palette')
        layer.data.foreach_set('uv',np.repeat(xy[slots],3,axis=0).ravel())
        mesh.normals_split_custom_set_from_vertices(normals.tolist())
        mesh.update()
        _check(len(mesh.vertices)==r.nv and len(mesh.polygons)==r.nt,'mesh count '+label)
        obj = bpy.data.objects.new(label,mesh)
        groups[r.role].objects.link(obj)
        obj['UnityMesh'] = r.mesh
        obj['UnityPart'] = r.part
        obj['Pose04'] = True
        world = transform(r)
        if r.role==4:
            parent,inv = cars[r.actor]
            obj.parent = parent
            obj.matrix_basis = inv @ world
        else:
            obj.matrix_world = world
    report = _summary(rows)
    root['Triangles'] = report['triangles']
    root['Renderers'] = report['objects']
    print('People04 imported',json.dumps(report))
    return root


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description='Check People04 without opening Blender')
    parser.add_argument('path',nargs='?',default=DEFAULT,type=Path)
    parser.add_argument('--audit',type=Path,help='Unity-geometry-integrity.csv')
    args = parser.parse_args()
    print(json.dumps(verify(args.path,args.audit),indent=2))
