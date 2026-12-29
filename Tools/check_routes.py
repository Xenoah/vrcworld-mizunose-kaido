"""Read-only metric audit of the generated Mizunose source geometry.
Run with python3 -B Tools/check_routes.py. Requires numpy and scipy.
The only output file is Reports/routes.json. Never imports a scene generator.
"""
from collections import Counter,defaultdict
from pathlib import Path
import hashlib
import json
import math
import re
import struct

import numpy as np
from scipy.spatial import cKDTree

ROOT=Path(__file__).resolve().parents[1]
MESH=ROOT/'Source'/'district.bin'
LAYOUT=ROOT/'Source'/'layout.json'
OUT=ROOT/'Reports'/'routes.json'
RADIUS=.30
HEIGHT=1.75
STEP=.25
DROP=.40
GRADE=.45
MAX_SPACING=.08


def digest(path):
    with path.open('rb') as f:
        h=hashlib.sha256()
        for buf in iter(lambda:f.read(1048576),b''):
            h.update(buf)
        return h.hexdigest()


def load():
    tris=[]
    names=[]
    groups=defaultdict(Counter)
    details=defaultdict(Counter)
    by_level=Counter()
    mesh_count=Counter()
    bad=Counter()
    bounds=[]
    flags_by_name=defaultdict(Counter)
    with MESH.open('rb') as f:
        def numbers(n=1):
            return struct.unpack('<'+'i'*n,f.read(4*n))
        def label():
            return f.read(numbers()[0]).decode('utf-8')
        while f.peek(1):
            name=label()
            lod,flags,n=numbers(3)
            group=re.sub(r'-?\d+$','',name.split('_')[0])
            mesh_count[lod]+=1
            for _ in range(n):
                material=label()
                count=numbers()[0]
                faces=np.fromfile(f,'<f4',20*count).reshape(-1,4,5)[:,:,:3].astype('f8')
                if not np.isfinite(faces).all():
                    raise ValueError('Non-finite geometry '+name)
                quads=np.any(faces[:,2]!=faces[:,3],axis=1)
                arr=np.concatenate([faces[:,:3],faces[quads][:,[0,2,3]]])
                normals=np.cross(arr[:,1]-arr[:,0],arr[:,2]-arr[:,0])
                good=np.einsum('ij,ij->i',normals,normals)>1.e-20
                num=int(good.sum())
                bad[lod]+=len(good)-num
                by_level[lod]+=num
                groups[group][lod]+=num
                details[name][lod]+=num
                if lod==0 and flags&1:
                    # The geometry stream uses Unity world coordinates, Y up.
                    up=good & (normals[:,1]>1.e-10)
                    tris.append(arr[up])
                    names.extend([name]*int(up.sum()))
                    flags_by_name[group]['up']+=int(up.sum())
                    flags_by_name[group]['down']+=int((good & (normals[:,1]<-1.e-10)).sum())
                    if name.startswith('Terrace_'):
                        bounds.extend([faces.min(axis=(0,1)),faces.max(axis=(0,1))])
    lo=np.min(bounds,axis=0)
    hi=np.max(bounds,axis=0)
    meta={'terrain_min_xyz_m':lo.tolist(),'terrain_max_xyz_m':hi.tolist(),
          'terrain_dimensions_xyz_m':(hi-lo).tolist(),
          'nondegenerate_triangles_per_lod':dict(by_level),
          'degenerate_triangles_removed_per_lod':dict(bad),
          'meshes_per_lod':dict(mesh_count),'triangles_by_group_and_lod':dict(groups),
          'triangles_by_mesh_and_lod':dict(details),
          'floor_mesh_orientations':dict(flags_by_name)}
    return meta,np.concatenate(tris),np.array(names)


class Surface:
    def __init__(self,tri,labels,hits):
        self.labels=labels
        self.hits=hits
        self.a=tri[:,0]
        self.u=tri[:,1]-self.a
        self.v=tri[:,2]-self.a
        self.d=self.u[:,0]*self.v[:,2]-self.v[:,0]*self.u[:,2]
        self.horiz=tri[:,:,[0,2]]
        centres=self.horiz.mean(axis=1)
        r=np.linalg.norm(self.horiz-centres[:,None],axis=2).max(axis=1)
        self.indices=[]
        levels=np.maximum(-1,np.ceil(np.log2(np.maximum(1e-9,r))))
        for level in np.unique(levels):
            k=np.flatnonzero(levels==level)
            self.indices.append((k,2.**level+.0001,cKDTree(centres[k])))
        self.pos=np.asarray([x['pos'] for x in hits])
        self.half=np.asarray([x['size'] for x in hits])/2
        angle=np.radians([x['yaw'] for x in hits])
        self.c=np.cos(angle)
        self.s=np.sin(angle)
        self.top=self.pos[:,1]+self.half[:,1]
        self.bottom=self.pos[:,1]-self.half[:,1]
        self.ext=np.linalg.norm(self.half[:,[0,2]],axis=1)
        self.groups=np.array([x['group'] for x in hits])

    def rays(self,q):
        xz=q[:,[0,2]]
        floor=np.full(len(q),-np.inf)
        src=np.full(len(q),-1,dtype=int)
        # Radius-binned centroid trees guarantee every containing triangle is
        # tested, including long skinny stream banks and the distant uplands.
        for k,rad,tree in self.indices:
            near=tree.query_ball_point(xz,rad)
            lens=np.fromiter(map(len,near),dtype=int,count=len(q))
            if not lens.sum():
                continue
            ti=k[np.concatenate(near[lens>0])]
            pi=np.repeat(np.arange(len(q)),lens)
            dx=q[pi,0]-self.a[ti,0]
            dz=q[pi,2]-self.a[ti,2]
            h=(dx*self.v[ti,2]-dz*self.v[ti,0])/self.d[ti]
            j=(dz*self.u[ti,0]-dx*self.u[ti,2])/self.d[ti]
            inside=(h>=-1e-5)&(j>=-1e-5)&(h+j<=1.00001)
            ti=ti[inside];pi=pi[inside]
            y=self.a[ti,1]+h[inside]*self.u[ti,1]+j[inside]*self.v[ti,1]
            np.maximum.at(floor,pi,y)
            selected=y==floor[pi]
            src[pi[selected]]=ti[selected]
        return floor,src

    def check(self,q):
        floor,src=self.rays(q)
        # Cull in world coordinates before transforming to each box's local
        # frame. The capsule has vertical spine and two hemispherical caps.
        lo,hi=q.min(axis=0),q.max(axis=0)
        cand=np.flatnonzero((self.pos[:,0]+self.ext>=lo[0]-RADIUS)&
            (self.pos[:,0]-self.ext<=hi[0]+RADIUS)&
            (self.pos[:,2]+self.ext>=lo[2]-RADIUS)&
            (self.pos[:,2]-self.ext<=hi[2]+RADIUS)&
            (self.top>=lo[1]-DROP)&(self.bottom<hi[1]+HEIGHT+STEP))
        dx=q[:,None,0]-self.pos[cand,0]
        dz=q[:,None,2]-self.pos[cand,2]
        ax=np.maximum(0,np.abs(self.c[cand]*dx-self.s[cand]*dz)-self.half[cand,0])
        az=np.maximum(0,np.abs(self.s[cand]*dx+self.c[cand]*dz)-self.half[cand,2])
        d2=ax*ax+az*az
        inside=(d2<1e-12)&(self.top[cand]<=q[:,None,1]+STEP)
        ids,j=np.where(inside)
        np.maximum.at(floor,ids,self.top[cand[j]])
        tops=self.top[cand[j]]==floor[ids]
        src[ids[tops]]=-cand[j[tops]]-2
        foot=np.where(np.isfinite(floor),floor,q[:,1])[:,None]
        dy=np.maximum(0,np.maximum(foot+RADIUS-self.top[cand],
                         self.bottom[cand]-(foot+HEIGHT-RADIUS)))
        blocked=(d2+dy*dy<RADIUS**2-1e-10)&(self.top[cand]>foot+STEP+1e-6)
        return floor,src,np.any(blocked,axis=1),cand[np.any(blocked,axis=0)]

    def source(self,k):
        if k==-1:return 'none'
        if k<-1:return str(self.groups[-k-2])
        return str(self.labels[k])


def resample(P,spacing):
    pts=[]
    for a,b in zip(P,P[1:]):
        n=max(1,math.ceil(np.linalg.norm((a-b)[[0,2]])/spacing))
        pts.extend(a+(b-a)*(k/n) for k in range(n))
    return np.asarray(pts+[P[-1]])


def ranges(mask,s,q):
    edges=np.diff(np.r_[0,mask.astype(int),0])
    ret=[]
    for i,j in zip(np.where(edges==1)[0],np.where(edges==-1)[0]):
        ret.append({'from_m':round(float(s[i]),3),'to_m':round(float(s[j-1]),3),
                    'at_xyz':q[i].round(3).tolist()})
    return ret


def route(surface,r):
    P=np.array([p['p'] for p in r['points']],dtype='f8')
    q=resample(P,.032 if r['name'].startswith('entry_') else MAX_SPACING)
    dp=np.diff(q,axis=0)
    run=np.maximum(np.linalg.norm(dp[:,[0,2]],axis=1),1e-9)
    s=np.r_[0,np.cumsum(run)]
    grade=np.abs(dp[:,1])/run
    floor,src,blocked,boxes=surface.check(q)
    missing=(floor<q[:,1]-DROP)
    buried=(floor>q[:,1]+STEP)
    delta=np.diff(np.where(np.isfinite(floor),floor,q[:,1]))
    # Separate curb discontinuities (short jumps) from drawn ramp grades.
    jump=np.abs(delta)
    k=int(jump.argmax())
    valid=np.isfinite(floor)
    nominal=np.abs(floor[valid]-q[valid,1])
    edge_missing=[]
    edge_ranges=[]
    tangent=np.gradient(q[:,[0,2]],axis=0)
    side=np.stack((tangent[:,1],tangent[:,0]*0,-tangent[:,0]),axis=1)
    side/=np.maximum(np.linalg.norm(side,axis=1,keepdims=True),1.e-9)
    for t in (-1,1):
        fy,_,_,_=surface.check(q+side*.255*t)
        edge_missing.append(int((fy<q[:,1]-DROP).sum()))
        edge_ranges.append(ranges(fy<q[:,1]-DROP,s,q+side*.255*t))
    # Ramp grade is assessed over a rolling one metre baseline.
    if s[-1]>=1:
        ok=s<=s[-1]-1
        fy=np.where(np.isfinite(floor),floor,q[:,1])
        smooth=np.abs(np.interp(s[ok]+1,s,fy)-fy[ok])
        max_ramp=smooth.max()
    else:
        max_ramp=grade.max()
    flags=[]
    if missing.any():flags.append('no_support_within_drop_limit')
    if buried.any():flags.append('terrain_above_route')
    if blocked.any():flags.append('capsule_intersects_box')
    if jump.max()>STEP:flags.append('step_or_drop_too_large')
    if grade.max()>GRADE or max_ramp>GRADE:flags.append('high_grade')
    if sum(edge_missing):flags.append('insufficient_edge_support')
    result={'name':r['name'],'length_m':float(np.linalg.norm(dp,axis=1).sum()),
            'start_xyz_m':q[0].tolist(),'end_xyz_m':q[-1].tolist(),
            'max_authored_grade_at_xyz':q[int(grade.argmax())].round(3).tolist(),
            'horizontal_length_m':float(s[-1]),'rise_m':float(P[-1,1]-P[0,1]),
            'max_grade_pct':float(100*grade.max()),
            'max_support_grade_over_1m_pct':float(100*max_ramp),
            'max_sample_height_change_m':float(jump[k]),
            'maximum_change_at_xyz':q[k].round(4).tolist(),
            'maximum_change_surfaces':[surface.source(src[k]),surface.source(src[k+1])],
            'max_support_offset_m':float(nominal.max()) if len(nominal) else None,
            'samples':len(q),'missing_floor_count':int(missing.sum()),
            'edge_missing_count':edge_missing,'edge_missing_intervals':edge_ranges,'buried_count':int(buried.sum()),
            'capsule_blocked_count':int(blocked.sum()),
            'blocking_box_groups':sorted(set(map(str,surface.groups[boxes]))),
            'missing_intervals':ranges(missing,s,q),'buried_intervals':ranges(buried,s,q),
            'blocked_intervals':ranges(blocked,s,q),
            'step_intervals':ranges(jump>STEP,s,q),
            'flags':flags}
    if r['name'].startswith('entry_'):
        result['entrance']=entrance(surface,q,src,floor)
        if result['entrance']['clear_capsule_corridor_m']<2*RADIUS:
            flags.append('narrow_entry')
    return result


def entrance(sf,q,src,floor):
    d=q[-1]-q[0]
    d[1]=0
    d/=np.linalg.norm(d)
    right=np.array([d[2],0,-d[0]])
    # Find the shop slab using its measured direction and footprint, then
    # derive the local door plane from the slab's front edge.
    slabs=np.flatnonzero(np.all(np.isclose(sf.half,[4.5,.1,6]),axis=1))
    sid=slabs[np.argmin(np.linalg.norm(sf.pos[slabs]-q[-1],axis=1))]
    door=sf.pos[sid]-6*d
    h=sf.top[sid]
    dist=(q-door)@d
    x=(sf.pos-door)@right
    z=(sf.pos-door)@d
    same=(sf.groups==sf.groups[sid])
    jamb=same&(sf.bottom<h+HEIGHT)&(sf.top>h+STEP)&(np.abs(z-.19)<.25)
    lintel=same&(sf.bottom>h+HEIGHT)&(np.abs(z-.19)<.25)&(np.abs(x)<.5)
    left=(x[jamb&(x<0)]+sf.half[jamb&(x<0),0]).max()
    right_edge=(x[jamb&(x>0)]-sf.half[jamb&(x>0),0]).min()
    clear_h=sf.bottom[lintel].min()-h
    # Scan a fixed straight corridor parallel to the centreline. Its measured
    # width is a conservative lower bound at 25 mm lateral increments.
    offsets=np.arange(-1.2,1.20001,.025)
    good=[]
    for off in offsets:
        ys,_,bad,_=sf.check(q+right*off)
        good.append(not (bad.any() or np.any(ys<q[:,1]-DROP) or
                      np.any(ys>q[:,1]+STEP) or np.any(np.abs(np.diff(ys))>STEP)))
    centre=len(offsets)//2
    a=b=centre
    if good[centre]:
        while a and good[a-1]:a-=1
        while b+1<len(good) and good[b+1]:b+=1
    width=(offsets[b]-offsets[a]+2*RADIUS) if good[centre] else 0.
    lip=np.abs(np.diff(floor))
    door_step=lip[np.abs(dist[:-1])<.24].max()
    return {'group':str(sf.groups[sid]),'threshold_xyz_m':[float(door[0]),float(h),float(door[2])],
            'opening_width_m':float(right_edge-left),'headroom_m':float(clear_h),
            'threshold_step_m':float(door_step),'clear_capsule_corridor_m':float(width),
            'walkable_centre_offset_m':[float(offsets[a]),float(offsets[b])] if good[centre] else []}

def main(write=True):
    start=[digest(MESH),digest(LAYOUT)]
    layout=json.loads(LAYOUT.read_text(encoding='utf-8-sig'))
    meta,tri,names=load()
    sf=Surface(tri,names,layout['hits'])
    print('LOD totals',meta['nondegenerate_triangles_per_lod'],'terrain',meta['terrain_dimensions_xyz_m'])
    print('boxes',len(layout['hits']),'upward triangles',len(tri))
    results=[]
    for r in layout['route']:
        rec=route(sf,r)
        results.append(rec)
        print(r['name'],'%.2fm grade %.2f%% 1m %.2f%% jump %.3fm'%(
            rec['length_m'],rec['max_grade_pct'],rec['max_support_grade_over_1m_pct'],
            rec['max_sample_height_change_m']),rec['flags'],rec['blocking_box_groups'],flush=True)
        if 'entrance' in rec:print(rec['entrance'])
        if rec['flags']:
            for k in ('blocked_intervals','buried_intervals','step_intervals','missing_intervals'):
                if rec[k]:print(k,rec[k][:4])
    warnings=[r['name'] for r in results if r['flags']]
    report={
        'method':'Offline geometry sampling. No Unity, VRChat, animation or dynamic simulation.',
        'file_sha256':dict(zip(['district.bin','layout.json'],start)),
        'assumptions':{
            'units':'metres, Y up. Length follows the authored 3D polyline. Grade is rise/run.',
            'mesh':'LOD0 flags bit 1. Vertical rays against upward-facing ABC, ACD triangles. Exclude zero-area faces.',
            'support':'Highest triangle or box top below nominal plus step allowance for boxes. Higher meshes are flagged.',
            'capsule':'Vertical capsule vs yawed collision boxes. Step-height box tops counted as traversable.',
            'clearance':'Straight swept width lower estimate through the entire entry, at 25 mm lateral increments.',
            'limitations':'Sampled geometry only. Does not check moving actors, runtime transforms or player physics.',
            'capsule_radius_m':RADIUS,'capsule_height_m':HEIGHT,'max_step_m':STEP,
            'support_drop_limit_m':DROP,'max_grade_pct':100*GRADE,
            'max_horizontal_spacing_m':MAX_SPACING,'entrance_spacing_m':.032,
            'edge_ray_offset_m':.255},
        'geometry':meta,'entrance_count':sum('entrance' in r for r in results),'box_count':len(layout['hits']),'routes':results,
        'route_count':len(results),'flagged_routes':warnings}
    if start!=[digest(MESH),digest(LAYOUT)]:
        raise RuntimeError('Generated source changed during audit. Rerun after generation completes.')
    if write:OUT.write_text(json.dumps(report,indent=2,allow_nan=False)+'\n',encoding='utf-8')
    print('Flagged:',warnings)
    return report


if __name__=='__main__':
    main()
