"""Deterministic offline interpretation of HidaDrive.Update and HidaWalkers.Route.
Read-only inputs. Run python3 -B Tools/check_traffic.py (numpy required).
Use --scene-test for a read-only sign, lighting and rig audit (also needs Pillow).
Use --dry-run for a read-only vehicle simulation.
This simulates geometry and controller logic; no Unity or Udon VM is run.
"""
from pathlib import Path
import hashlib
import json
import math
import re
import struct
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
ASSETS=ROOT/'World'/'Assets'
DRIVE=ASSETS/'Hida'/'HidaDrive.cs'
MOTORS=ASSETS/'Editor'/'HidaMotors.cs'
WALK=ASSETS/'Editor'/'HidaWalkers.cs'
SETUP=ASSETS/'Editor'/'Mizunose.cs'
LAYOUT=ROOT/'Source'/'layout.json'
MESH=ROOT/'Source'/'district.bin'
REPORT=ROOT/'Reports'/'traffic.json'
KIND=('kei','sedan','bus')
WIDTH=(.74,.88,1.035)
LENGTH=(1.698,2.275,3.275)
AXLE=(.967,1.347,1.914)
TYRE=(.153,.194,.215)
NOSE=(1.7,2.29,3.28)
LANE=(1.73,1.73,1.61)
STOPS=(-112,137,45)
PERIOD=.118
HZ=60
DURATION=600
DT=1/HZ
def sha(path):
    h=hashlib.sha256()
    with path.open('rb') as f:
        for b in iter(lambda:f.read(524288),b''):h.update(b)
    return h.hexdigest()


def config():
    D=json.loads(LAYOUT.read_text())
    paths={row['name']:np.array([v['p'] for v in row['points']]) for row in D['route']}
    assert np.allclose(np.diff(paths['highway'][:,2]),2)
    inputs={p.name:sha(p) for p in (DRIVE,MOTORS,WALK,SETUP,LAYOUT,MESH)}
    cs=DRIVE.read_text()
    known=['-139f,108f,241f','2.6f,3.3f,1.9f','j==2?1.61f:1.73f',
           '1.5f+v[j]*.43f+v[j]*v[j]/7.8f','speed,dt*(pause?4.6f:1.23f)',
           'j==0?-112:j==1?137:45','Time.time+.118f','d>-101&&d<48',
           'z[j]>277||z[j]<-162','lateral<1.43f','forward>-.45f']
    if not all(s in cs.replace(' ','') for s in known):
        raise RuntimeError('HidaDrive controller has changed. Review the offline controller before rerunning.')
    if not all(s in cs for s in ('heldRange[j]=pedestrian?margin:0f','d>264.5f','d< -149.5f','z[k]>268f','z[k]< -153f')):
        raise RuntimeError('Controller interlock or brake hold has changed')
    if '.025f+.006f*(r.index%3)' not in WALK.read_text():
        raise RuntimeError('Market path changed')
    return D,paths,inputs


def paving():
    # Actual vertices at each one-metre road cross section, outside lips
    # excluded. All margins below are measured to asphalt, not to the grass.
    x={}
    with MESH.open('rb') as f:
        def words(n=1):return struct.unpack('<'+'i'*n,f.read(4*n))
        def label():return f.read(words()[0]).decode()
        while f.peek(1):
            name=label()
            lod,flags,n=words(3)
            for _ in range(n):
                m=label()
                count=words()[0]
                if not name.startswith(('Kaido','TurningBay')) or m!='asphalt' or lod:
                    f.seek(80*count,1)
                    continue
                arr=np.fromfile(f,'<f4',20*count).reshape(-1,5)
                for px,py,pz,_,_ in arr:
                    x.setdefault(float(pz),set()).add(float(px))
    z=np.array(sorted(x))
    left=np.array([min(x[t]) for t in z])
    right=np.array([max(x[t]) for t in z])
    assert len(z)>400
    return z,left,right


def walker_positions(times,road,edo=False):
    dist=np.r_[0,np.cumsum(np.linalg.norm(np.diff(road,axis=0),axis=1))]
    count=min(4 if edo else 5,max(1,int(dist[-1]/19)))
    def point(s):
        return np.stack([np.interp(s,dist,c) for c in road.T],axis=1)
    tracks=[]
    for i in range(count):
        lo=i*dist[-1]/count+1.5
        hi=(i+1)*dist[-1]/count-1.5
        length=hi-lo
        scale=(1.013,.924,.962,1.046,.986)[i]*(.96 if edo else 1.)
        strides=max(2,round(length/((1.01 if (i in (1,3) if edo else i==2) else 1.125)*scale)))
        ramp=.46
        tleg=strides*((1.102 if edo else .991)+.051*(i%3))+ramp
        hold1=2.3+.62*(i%3)+1.94
        hold2=1.45+.62*(i%3)+1.94
        period=2*tleg+hold1+hold2
        lane=(-1 if i%2==0 else 1)*((2.354+.026*(i%3)) if edo else (.025+.006*(i%3)))
        # Generate unsimplified route keys at the clip author's frame rate.
        t=np.linspace(0,tleg,math.ceil(tleg*16)+1)
        tail=tleg-t
        u=np.where(t<ramp,t*t/(2*ramp),np.where(tail<ramp,
            tleg-ramp-tail**2/(2*ramp),t-ramp*.5))/(tleg-ramp)
        s=np.r_[lo+length*u,hi-length*u,lo]
        clock=np.r_[t,t+tleg+hold1,period]
        phase=(times+period*((.118+.359*i+(.069 if edo else 0))%1))%period
        f=point(s+.8)-point(s-.8)
        f[:,1]=0
        f/=np.linalg.norm(f,axis=1)[:,None]
        p=point(s)+lane*np.stack((f[:,2],f[:,1],-f[:,0]),axis=1)
        p[:,1]+=.009-(.049*abs(lane)/2.97 if edo else 0.)
        tracks.append(np.stack([np.interp(phase,clock,c) for c in p.T],axis=1))
    return np.stack(tracks,axis=1)


def at(road,q):
    k=min(len(road)-1.001,max(0.,(q-road[0][2])*.5))
    i=int(k);r=k-i
    a,b=road[i],road[i+1]
    return a[0]+(b[0]-a[0])*r,a[1]+(b[1]-a[1])*r,a[2]+(b[2]-a[2])*r


def pose(road,j,d,sign,theta):
    px,py,pz=at(road,d)
    a,b=at(road,d+sign*2),at(road,d-sign*2)
    fx,fy,fz=(a[0]-b[0],a[1]-b[1],a[2]-b[2])
    norm=math.sqrt(fx*fx+fy*fy+fz*fz)
    fx/=norm;fy/=norm;fz/=norm
    h=math.hypot(fx,fz)
    lx,lz=-fz/h,fx/h
    c,s=math.cos(theta),math.sin(theta)
    x=px+LANE[j]*(lx*c+fx*s)
    y=py+LANE[j]*fy*s-.017
    z=pz+LANE[j]*(lz*c+fz*s)
    f=(fx*c-lx*s,fy*c,fz*c-lz*s)
    p=(x,y,z)
    nose=(x+f[0]*NOSE[j],y+f[1]*NOSE[j],z+f[2]*NOSE[j])
    return p,f,nose


def blocking(target,nose,f,margin):
    dx,dy,dz=target[0]-nose[0],target[1]-nose[1],target[2]-nose[2]
    return (abs(dy)<=2.7 and -.45<dx*f[0]+dy*f[1]+dz*f[2]<margin and
            abs(dx*f[2]-dz*f[0])<1.43)


class Car:
    def __init__(self,j,road):
        self.j=j
        self.road=road
        self.d=(-139.,108.,241.)[j]
        self.speed=(2.6,3.3,1.9)[j]
        self.sign=(1,1,-1)[j]
        self.held=self.park=self.check=self.brake=self.angle=0.
        self.last=0
        self.stops=[]
        self.turns=[]
        self.reason=''
        self.pos=pose(road,j,(-140,108,240)[j],self.sign,0)[0]

    def advance(self,t,people,others=(),player=None,dt=DT):
        j=self.j;sign=self.sign;d=self.d;angle=self.angle
        pos,f,nose=pose(self.road,j,d,sign,angle)
        if t>=self.check:
            margin=max(self.held,1.5+self.speed*.43+self.speed**2/7.8)
            reason=''
            if player is not None and blocking(player,nose,f,margin):reason='player'
            elif any(blocking(q,nose,f,margin) for q in people):reason='walker'
            elif any(k!=self and blocking(k.pos,nose,f,margin+3.9) for k in others):reason='vehicle'
            self.held=margin if reason else 0.
            if reason:
                self.brake=t+.35;self.reason=reason
            self.check=t+PERIOD
        if abs(d-STOPS[j])<1.6 and self.last!=sign:
            self.park=t+(7 if j==2 else 3)
            self.last=sign
            self.stops.append({'trigger_s':t,'approach_sign':sign,'initial_speed_mps':self.speed,
                               'trigger_z':d,'release_s':self.park,'first_stationary_s':None})
        wait_angle=angle<=0 and ((sign>0 and d>264.5) or (sign<0 and d< -149.5)) and any(
            k!=self and (sign*(k.d-d)>0 or (k.d==d and k.j<j)) and
            ((sign>0 and k.d>268) or (sign<0 and k.d< -153)) for k in others)
        pause=wait_angle or t<self.brake or t<self.park
        target=1.72 if -101<d<48 else 3.2 if j==2 else 4.04
        if d>269 or d< -151:target=min(target,1.47)
        self.speed=max(0.,self.speed-dt*4.6) if pause else max(self.speed-dt*1.23,min(target,self.speed+dt*1.23))
        travel=self.speed*dt
        if angle>0:
            self.angle+=travel/LANE[j]
            if self.angle>=math.pi:
                self.sign*=-1;self.angle=0.;self.park=t+2;self.speed=0.
                self.turns[-1]['completed_s']=t
        else:
            self.d+=sign*travel*abs(f[2])
            if self.d>277 or self.d< -162:
                self.angle=.0001;self.d=max(-162.,min(277.,self.d))
                self.turns.append({'start_s':t,'end_z':self.d,'completed_s':None})
        if self.stops and not self.speed and self.stops[-1]['first_stationary_s'] is None:
            self.stops[-1].update(first_stationary_s=t,stopped_z=d,stationary_duration_before_release_s=max(0.,self.stops[-1]['release_s']-t))
        self.pos=pos
        return (*pos,*f,d,self.speed,angle,sign,
                (1 if self.reason=='walker' else 2 if self.reason=='vehicle' else 3) if t<self.brake else 0,int(wait_angle))


def frames(track):
    p=track[:,[0,2]]
    f=track[:,[3,5]]
    right=np.stack([f[:,1],-f[:,0]],axis=1)
    right/=np.linalg.norm(right,axis=1,keepdims=True)
    return p,f,right


def runs(mask):
    d=np.diff(np.r_[0,np.asarray(mask,dtype=int),0])
    i=np.flatnonzero(d==1)
    j=np.flatnonzero(d==-1)
    return dict(events=len(i),total_s=float((j-i).sum()/HZ),
                longest_s=float(max(j-i,default=0)/HZ),first_s=float(i[0]/HZ) if len(i) else None)


def road_clear(track,j,asp):
    z,left,right=asp
    p,f,side=frames(track)
    w=WIDTH[j];l=LENGTH[j]
    buffers={}
    for key,halfwidth,depth in [('body',w,l),('tyres',w-.015*TYRE[j],AXLE[j]),
                                 ('mirrors',w+.197,l-.273)]:
        outer=np.full(len(track),np.inf)
        inner=np.full(len(track),np.inf)
        for sign in (-1,1):
            for d in ([depth] if key=='mirrors' else [-depth,depth]):
                pt=p+side*(sign*halfwidth)+f*d
                ll=np.interp(pt[:,1],z,left)
                rr=np.interp(pt[:,1],z,right)
                inner=np.minimum(inner,(.5*(ll+rr)-pt[:,0])*track[:,9])
                outer=np.minimum(outer,np.minimum(pt[:,0]-ll,rr-pt[:,0]))
        straight=track[:,8]==0
        turn=~straight
        k=int(outer.argmin())
        buffers[key]=dict(min_straight_edge_m=float(outer[straight].min()) if straight.any() else None,
            min_turn_edge_m=float(outer[turn].min()) if turn.any() else None,
            min_straight_centreline_m=float(inner[straight].min()) if straight.any() else None,
            worst_vehicle_centre_xyz=track[k,:3].tolist(),off_asphalt=runs(outer<0))
    return buffers


def pedestrian_contacts(track,j,people):
    p,f,right=frames(track)
    dx=people[:,:,[0,2]]-p[:,None,:]
    ex=np.maximum(abs(np.einsum('ijk,ik->ij',dx,right))-WIDTH[j],0)
    ez=np.maximum(abs(np.einsum('ijk,ik->ij',dx,f))-LENGTH[j],0)
    dist=np.sqrt(ex*ex+ez*ez)
    return {'walker_centre_inside_body':runs(np.any(dist==0,axis=1)),
            'walker_radius_0.25m_intersects':runs(np.any(dist<.25,axis=1)),
            'closest_walker_centre_to_body_m':float(dist.min())}


def pair(track,j,other,k):
    a,f,s=frames(track)
    b,g,r=frames(other)
    gap=np.full(len(track),-np.inf)
    dot=lambda u,v:abs(np.einsum('ij,ij->i',u,v))
    for axis in (f,s,g,r):
        span=WIDTH[j]*dot(s,axis)+LENGTH[j]*dot(f,axis)+WIDTH[k]*dot(r,axis)+LENGTH[k]*dot(g,axis)
        gap=np.maximum(gap,dot(a-b,axis)-span)
    ix=int(np.argmin(gap))
    return {'overlap':runs(gap<0),'min_separating_axis_gap_m':float(gap.min()),
            'closest_time_s':ix/HZ,'closest_xyz_m':[track[ix,:3].tolist(),other[ix,:3].tolist()],
            'closest_path_z_m':[float(track[ix,6]),float(other[ix,6])],
            'closest_bend_rad':[float(track[ix,8]),float(other[ix,8])],
            'closest_speed_mps':[float(track[ix,7]),float(other[ix,7])]}

def roadside(track,j,hits,asp):
    p,f,s=frames(track)
    coords,lo,hi=asp
    out={}
    forward=f/np.linalg.norm(f,axis=1)[:,None]
    dot=lambda a,b:abs(np.einsum('ij,ij->i',a,b))
    for item in hits:
        centre=np.array(item['pos']);size=np.array(item['size'])/2
        cx,cy,cz=centre
        if cz< -170 or cz>285:continue
        if abs(cx-np.interp(cz,coords,(lo+hi)*.5))>5.1+np.linalg.norm(size[::2]):continue
        near=np.flatnonzero((abs(p[:,1]-cz)<4.2+np.linalg.norm(size[::2])) &
              (track[:,1]+.23<cy+size[1]) & (track[:,1]+(1.8,1.49,2.84)[j]>cy-size[1]))
        if not len(near):continue
        angle=math.radians(item['yaw'])
        sx=np.broadcast_to([math.cos(angle),-math.sin(angle)],(len(near),2))
        sz=np.broadcast_to([math.sin(angle),math.cos(angle)],(len(near),2))
        dx=p[near]-centre[::2]
        m=forward[near]
        n=s[near]
        overlap=np.ones(len(near),dtype=bool)
        for axis in (m,n,sx,sz):
            overlap &= dot(dx,axis)<WIDTH[j]*dot(n,axis)+LENGTH[j]*dot(m,axis)+size[0]*dot(sx,axis)+size[2]*dot(sz,axis)
        if overlap.any():out[item['group']]=float(near[overlap][0]/HZ)
    return out


def simulate(road,asp,walkers,mode,hits):
    cars=[Car(i,road) for i in range(3)]
    ts=np.zeros((3,DURATION*HZ,12))
    people=walkers.tolist() if mode!='no_walkers' else None
    for i in range(ts.shape[1]):
        actors=() if people is None else people[i] if mode=='walking' else people[0]
        for j,car in enumerate(cars):
            ts[j,i]=car.advance(i/HZ,actors,cars)
    out={}
    for j,car in enumerate(cars):
        a=ts[j]
        rec={'distance_m':float(np.linalg.norm(np.diff(a[:,:3],axis=0),axis=1).sum()),
             'maximum_speed_mps':float(a[:,7].max()),'stationary':runs(a[:,7]==0),
             'walker_brake':runs(a[:,10]==1),'following_brake':runs(a[:,10]==2),
             'terminal_interlock':runs(a[:,11]==1),'service_stops':car.stops,'turns':car.turns,
             'road_clearance':road_clear(a,j,asp)}
        if mode=='walking':
            rec['roadside_box_intersections_first_s']=roadside(a,j,hits,asp)
            print('static',KIND[j],rec['roadside_box_intersections_first_s'])
        if mode!='no_walkers':
            rec.update(pedestrian_contacts(a,j,walkers if mode=='walking' else np.broadcast_to(walkers[0],walkers.shape)))
        out[KIND[j]]=rec
        print(mode,KIND[j],'m',round(rec['distance_m'],2),'longest stopped',rec['stationary']['longest_s'],
              'turns',len(car.turns),'stops',len(car.stops),'walker proximity',rec.get('walker_radius_0.25m_intersects',{}).get('events'),
              'body edges',rec['road_clearance']['body']['min_straight_edge_m'],
              rec['road_clearance']['body']['min_turn_edge_m'])
    pairs={}
    for j in range(3):
        for k in range(j):
            pairs[KIND[k]+'-'+KIND[j]]=pair(ts[k],k,ts[j],j)
    print('pairs',[(k,v['overlap']['events']) for k,v in pairs.items()])
    for k,v in pairs.items():
        if v['overlap']['events']:print('overlap',k,v)
    return {'vehicles':out,'pairs':pairs}


def player_test(road,j,d,hz):
    car=Car(j,road)
    dt=1/hz
    car.d=d
    car.sign=1
    car.speed=1.72 if d<48 else 3.2 if j==2 else 4.04
    initial=car.speed
    p,f,nose=pose(road,j,d,car.sign,0)
    player=tuple(nose[i]+f[i]*8 for i in range(3))
    first=halt=resumed=None
    a=[]
    for i in range(16*hz):
        t=i*dt
        line=car.advance(t,(),player=player if t<12 else None,dt=dt)
        if first is None and line[10]:first=i
        if line[7]==0 and halt is None:halt=i
        if t>=12 and line[7]>0 and resumed is None:resumed=i
        a.append(line)
    a=np.array(a)
    p,f,right=frames(a)
    dx=np.array(player)[[0,2]]-p
    gap=np.einsum('ij,ij->i',dx,f)-LENGTH[j]
    s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(a[:,:3],axis=0),axis=1))]
    report=dict(speed_mps=initial,initial_z=d,hz=hz,
        first_detection_s=first*dt if first is not None else None,
        first_standstill_s=halt*dt if halt is not None else None,
        initial_detection_to_full_stop_m=float(s[halt]-s[first]) if first is not None and halt is not None else None,
        travel_before_first_stop_m=float(s[halt]) if halt is not None else None,
        min_front_to_player_m=float(gap[:12*hz].min()),
        creep_after_first_stop_m=float(s[12*hz]-s[halt]) if halt is not None else None,
        stationary_at_11_9s=bool(a[int(11.9*hz),7]==0),
        restart_delay_s=float(resumed*dt-12) if resumed is not None else None,
        speed_after_release_plus_4s=float(a[-1,7]))
    if hz==60:print('player',KIND[j],report)
    return report


def terminal_stress(road):
    # Queue two cars 10 m apart as the leader starts its half-circle.
    trials=[]
    for sign,end in ((1,277.),(-1,-162.)):
        for i in range(3):
            for j in range(3):
                if i==j:continue
                first=Car(i,road)
                second=Car(j,road)
                first.d=end-sign*.02
                second.d=end-sign*10.0
                for car in (first,second):
                    car.sign=sign
                    car.speed=1.47
                    car.pos=pose(road,car.j,car.d,sign,0)[0]
                tracks=np.empty((2,25*HZ,12))
                for t in range(25*HZ):
                    for k,car in enumerate((first,second)):
                        tracks[k,t]=car.advance(t/HZ,(),(first,second))
                collision=pair(tracks[0],i,tracks[1],j)
                trials.append({'turn_z_m':end,'leader':KIND[i],'follower':KIND[j],
                    'interlock_duration_s':runs(tracks[1,:,11]==1)['total_s'],
                    'both_completed_turn':bool(first.sign==-sign and second.sign==-sign),
                    'overlap_s':collision['overlap']['total_s'],
                    'min_separating_axis_gap_m':collision['min_separating_axis_gap_m']})
    return trials


def main(write=True):
    layout,paths,inputs=config()
    hwy=paths['highway'].tolist()
    asp=paving()
    z,ll,rr=asp
    perp=(rr-ll)*.5/np.hypot(1,np.gradient((ll+rr)/2,z))
    walkers=walker_positions(np.arange(DURATION*HZ)/HZ,paths['modern'])
    hits=list(layout['hits'])
    switch=re.search(r'Switch\(root,path\[(\d+)\]\+new Vector3\(([-.0-9]+)f,([-.0-9]+)f,([-.0-9]+)f?\)',SETUP.read_text())
    if switch:
        index,x,y,z0=switch.groups()
        p=paths['modern'][int(index)]+np.array([float(x),float(y),float(z0)])
        hits.append({'group':'Market_sky_switch','pos':p.tolist(),'yaw':0.,'size':[1.03,.31,.07]})
    runs_by_mode={mode:simulate(hwy,asp,walkers,mode,hits)
                  for mode in ('walking','no_walkers','frozen')}
    trials={KIND[j]:[player_test(hwy,j,z,hz) for z in (160,-72) for hz in (30,60,90)]
            for j in range(3)}
    stress=terminal_stress(hwy)
    issues=[]
    for mode,recs in runs_by_mode.items():
        for ids,m in recs['pairs'].items():
            if m['overlap']['events']:issues.append(mode+' vehicle envelope intersection '+ids)
        for name,rec in recs['vehicles'].items():
            if rec['road_clearance']['body']['off_asphalt']['events']:
                issues.append(mode+' body off road '+name)
            if rec.get('walker_radius_0.25m_intersects',{}).get('events'):
                issues.append(mode+' walker proximity '+name)
            if rec.get('roadside_box_intersections_first_s'):
                issues.append(mode+' roadside conflict '+name+' '+str(list(rec['roadside_box_intersections_first_s'])))
            if rec['stationary']['longest_s']>25:issues.append(mode+' possible gridlock '+name)
    for name,samples in trials.items():
        if any(not t['stationary_at_11_9s'] or t['restart_delay_s'] is None or
               t['min_front_to_player_m']<.3 or (t['creep_after_first_stop_m'] or 0)>.01 for t in samples):
            issues.append('stop or restart failure '+name)
    if any(t['overlap_s'] or not t['both_completed_turn'] for t in stress):issues.append('terminal queue failure')
    print('stress test',len(stress),'cases, issues',issues)
    report={'scope':'Offline numerical simulation only. No Unity playback, Udon runtime, actual users or measured frame cost.',
        'file_sha256':inputs,'seconds_each_mode':DURATION,'fixed_hz':HZ,'walker_count':walkers.shape[1],
        'assumptions':['Mirrors HidaDrive sequential targets, steering, braking and stops using Python double precision.',
            'Walking uses authored HidaWalkers clip timing and offsets without key reduction. Frozen holds the first pose indefinitely as a culling stress case.',
            'Road margins are horizontal X distances from plan-view vehicle corners to authored asphalt edges. Negative values extend beyond asphalt. Mirrors are a conservative estimate near the front of each vehicle.',
            'Walker clearances are projected in XZ. A 0.25 m footprint approximates a walker. Pair separation uses rectangle separating axes.',
            'Each isolated player trial inserts an already registered, stationary player 8 m ahead of the sensor nose, removes at 12 s and runs 4 s more. No other cars or walkers in these trials.',
            'The 0.8 s player-list refresh is not a position throttle on already registered players. Newly joining players and network delay are not simulated.'],
        'road':{'pavement_z_range_m':[float(z[0]),float(z[-1])],
                'narrowest_lane_perpendicular_m':float(perp.min()),'widest_lane_perpendicular_m':float(perp[(z>-150)&(z<265)].max()),
                'turnout_max_half_width_m':float((rr-ll).max()*.5),'includes_market_switch':bool(switch)},
        'dimensions':{KIND[j]:dict(body_width_m=2*WIDTH[j],body_length_m=2*LENGTH[j],wheelbase_m=2*AXLE[j],
                nominal_lane_offset_m=LANE[j],controller_turn_radius_m=LANE[j],stop_z_m=STOPS[j]) for j in range(3)},
        'scenarios':runs_by_mode,'stationary_player_trials':trials,
        'endpoint_queue_stress':stress,'warnings':issues,
        'limitations':['Vehicle reference points follow a scripted half-circle at the lane offset. The model does not solve steering geometry or simulate real tyres.',
            'Static geometry checks use all authored collision boxes and the market switch if found. Vehicles are conservative flat plan-view body rectangles without articulated mirrors or precise bumper contours.',
            'An offline pass does not establish actual multiplayer behaviour or comfort. Test the same encounters in VRChat Build & Test.']}
    if any(sha(p)!=inputs[p.name] for p in (DRIVE,MOTORS,WALK,SETUP,LAYOUT,MESH)):
        raise RuntimeError('A source file changed during validation; rerun.')
    if write:
        REPORT.write_text(json.dumps(report,indent=2,allow_nan=False)+'\n',encoding='utf-8')
    return report


def horse_path(road,r=1.062,offset=0,edge_r=.351):
    """Replicate the authored arc-length course and lead-rope attachment points."""
    lo,hi=road[0,2]+3.73,road[-1,2]-3.73
    track=[]
    def add(z,dx):
        track.append([np.interp(z,road[:,2],road[:,0])+dx,
                      np.interp(z,road[:,2],road[:,1])-.049*np.clip(abs(dx)/2.97,0.,1.),z])
    for direction in (1,-1):
        a,b=(lo,hi) if direction>0 else (hi,lo)
        for z in np.linspace(a,b,math.ceil((hi-lo)/.25),endpoint=False):
            t=np.clip(min(z-lo,hi-z)/5.,0,1)
            edge=t*t*(3-2*t)
            add(z,offset-direction*(r+(edge_r-r)*edge))
        for t in np.arange(36)*math.pi/36:
            add(b+direction*r*math.sin(t),offset-direction*r*math.cos(t))
    add(lo,offset-r)
    track=np.array(track)
    dist=np.r_[0,np.cumsum(np.linalg.norm(np.diff(track,axis=0),axis=1))]
    length=dist[-1]
    stride_count=round(length/1.249)
    def sample(u):
        return np.stack([np.interp(u%length,dist,a) for a in track.T],axis=1)
    def facing(u):
        f=sample(u+.141)-sample(u-.141)
        return f/np.linalg.norm(f,axis=1)[:,None]
    s=(np.linspace(0,length,16385)+length*.155)%length
    f=facing(s); g=facing(s+2.041)
    right=np.stack([f[:,2],f[:,0]*0,-f[:,0]],axis=1)
    right/=np.linalg.norm(right,axis=1)[:,None]
    hp=sample(s)-.237*f
    gp=sample(s+2.041)
    nose=hp+1.281*f
    nose_to_handler=np.linalg.norm((gp-nose)[:,[0,2]],axis=1)
    flank=hp-.322*f
    croup=np.linalg.norm((gp-flank)[:,[0,2]],axis=1)
    crown=lambda p:np.interp(p[:,2],road[:,2],road[:,0])
    foot_offsets=[(hp+sx*.172*right+sz*f) for sx in (-1,1) for sz in (-.475,.456)]
    hoof_margin=min(float((2.97-abs(p[:,0]-crown(p))).min()) for p in foot_offsets)
    # Conservative envelopes: include the stride swing, shoes, rider's hat,
    # pannier edges, horse's muzzle, articulated tail and the handler.
    contact=[]
    for dx in (-1,1):
        for dz in (-1,1):
            for fore in (-.475,.456):
                contact.append(hp+dx*.172*right+(fore+dz*.404)*f)
    hoof_clear=min(float((2.97-abs(p[:,0]-crown(p))-.096).min()) for p in contact)
    gait=np.linspace(0,1,2001)
    feet=np.stack([((gait+(i%2)*.5-(.222 if i>=2 else 0))%1)<.596 for i in range(4)])
    support_min=int(feet.sum(axis=0).min())
    handler_margin=float((2.97-abs(gp[:,0]-crown(gp))-.37).min())
    shapes=[(hp-.52*f,.38),(hp,.55),(hp+.413*f,.354),(hp+1.253*f,.224),
            (hp-.89*f,.314),(gp,.37)]
    edge=min(float((2.97-abs(p[:,0]-crown(p))-radius).min()) for p,radius in shapes)
    inside=min(float((2.354-abs(p[:,0]-crown(p))-radius-.306).min()) for p,radius in shapes)
    walker=walker_positions(np.linspace(0,stride_count*1.18,len(s)),road,True)
    closest=99.
    for xyz,radius in shapes:
        diff=walker[:,:,[0,2]]-xyz[:,None,[0,2]]
        closest=min(closest,float(np.linalg.norm(diff,axis=2).min())-radius-.289)
    if min(hoof_clear,handler_margin,edge,closest)<=0 or support_min<2:
        raise ValueError(('Pack train clearance',hoof_clear,handler_margin,edge,closest,support_min))
    lateral=hp[:,0]-crown(hp)
    return {'course_length_m':float(length),'stride_count':stride_count,
            'path_duration_s':stride_count*1.18,'stride_length_m':float(length/stride_count),
            'smallest_groom_nose_xz_gap_m':float(nose_to_handler.min()),
            'smallest_groom_hindquarter_xz_gap_m':float(croup.min()),
            'neutral_hoof_centre_to_road_edge_min_m':hoof_margin,
            'swing_hoof_edge_margin_m':hoof_clear,'groom_edge_margin_m':handler_margin,
            'min_hooves_in_stance':support_min,'body_edge_margin_m':edge,
            'synchronised_pedestrian_clearance_m':closest,'lane_buffer_estimate_m':inside,
            'horse_flank_centre_x_range_m':[float(lateral.min()),float(lateral.max())],
            'path_loop_gap_m':float(np.linalg.norm(hp[0]-hp[-1]))}


def test_scene():
    """Self-contained read-only rig and day/night checks. No Unity invocation."""
    from PIL import Image
    data,paths,hashes=config()
    def source(file):return (ASSETS/file).read_text(encoding='utf-8-sig')
    def check(ok,msg):
        if not ok:raise AssertionError(msg)
    lights=source('Hida/HidaLight.cs')
    sky=source('Editor/HidaSkyRig.cs')
    scene=source('Editor/Mizunose.cs')
    palette=source('Editor/HidaPalette.cs')
    sign_shader=source('Hida/HidaSurface.shader')
    for key in ['switch','soba','craft','cafe','ryokan','market','directions']:
        file=ROOT/'Art'/'Maps'/(key+'.png')
        check(('"'+key+'"') in palette,'Unbound sign texture '+key)
        with Image.open(file) as image:
            lum=np.asarray(image.convert('L'))
        contrast=float(np.percentile(lum,99))-float(np.percentile(lum,1))
        check(contrast>32 and lum.shape[1]>=256,'Blank or low-contrast texture '+key)
    check(('if(side<0)uv.x=1-uv.x' in sign_shader or 'if(side<0){uv.x=2*corner.x+1/cells-uv.x' in sign_shader) and 'HIDA_SIGN' in sign_shader,'Reverse sign UV')
    check(scene.count('Switch(root,')==3 and 'HidaPalette.Get("switch")' in scene,'Switch count or sign')
    for field in ('sw.morning=HidaSkyRig.Day','sw.festival=HidaSkyRig.Night','sw.skyAM=HidaSkyRig.SkyDay',
                  'sw.skyPM=HidaSkyRig.SkyNight','sw.waters=water.Values.ToArray()'):
        check(field in scene,'Missing shared switch wiring '+field)
    check('Day.SetActive(true);Night.SetActive(false)' in sky,'Initial active rig')
    check('RenderSettings.skybox=SkyDay;' in sky and 'AmbientMode.Trilight' in scene,'Initial sky')
    check('LightRig(HidaSkyRig.Day,' in scene and 'LightRig(HidaSkyRig.Night,' in scene,'Directional lights')
    check('MeshObject(Night.transform,"Paper and water reflections"' in sky,'Evening lamps')
    check('morning.SetActive(!dark);festival.SetActive(dark);' in lights and
          'bool dark=!festival.activeSelf;' in lights and 'dark?skyPM:skyAM' in lights,'Day/night flip')
    for shader in ('Sky','Water','Clouds'):
        check('_Night' in source('Hida/Hida'+shader+'.shader'),'Night parameter '+shader)
    check('SetFloat("_Night",dark?1:0)' in lights,'Water switch')
    def color(s):return np.array([float(q.strip('f ')) for q in s.split(',')])
    for setting in ('fogColor','ambientSkyColor','ambientEquatorColor','ambientGroundColor'):
        m=re.search(setting+r'=dark\?new Color\((.*?)\):new Color\((.*?)\);',lights)
        n=re.search(setting+r'=new Color\((.*?)\);',scene)
        check(m and n,'Missing lighting state '+setting)
        check(np.allclose(color(m[2]),color(n[1])) and np.all(color(m[1])<color(m[2])),
              'Day restoration or night levels '+setting)
    check(len(data['lamps'])>=48 and all(i['radius']>0 and i['intensity']>0 for i in data['lamps']),'Lamp settings')
    walk=WALK.read_text()
    horse=source('Editor/HidaHorse.cs')
    for key in ('2.354f+.026f*(r.index%3)','eyes=Child(head,"Lids"','tracks.Blink(r.eyes','m_LocalScale.y',
                'AnimatorCullingMode.AlwaysAnimate','cfg.loopTime=true','animator.applyRootMotion=false'):
        check(key in walk,'Walker setup '+key)
    for bone in ('EarL','EarR','Withers','Bridle','Tail','TailFringe','Panniers','Thigh','Cannon','Pastern',
                 'Hoof','Hanten','Haunch','Shin','Waraji','Sleeve','Cuff','Lead','Halter'):
        check(horse.count('"'+bone+'"')>=2,'Missing horse/groom rig binding '+bone)
    for key in ('const float r=1.062f','-dir*Lerp(r,.351f,edge)','Clamp01(Abs(dx)/2.97f)',
                'FourBeatWalk','state.writeDefaultValues=false','settings.loopTime=true','Cycle=1.18f'):
        check(key in horse,'Pack-horse cycle '+key)
    check('travel*Mathf.Rad2Deg/radius' in DRIVE.read_text() and
          'float r=new[]{.273f,.312f,.392f}' in MOTORS.read_text(),'Wheel rolling radius')
    times=np.arange(600*24)/24
    pedestrians={}
    for name in ('modern','edo'):
        path=paths[name]
        old=name=='edo'
        traces=walker_positions(times,path,old)
        dx=np.abs(traces[:,:,0]-np.interp(traces[:,:,2],path[:,2],path[:,0]))
        margin=float(((2.97 if old else 3.23)-dx-.306).min())
        count=traces.shape[1]
        distances=np.linalg.norm(np.diff(traces,axis=0),axis=2).sum(axis=0)
        gap=min(float(np.linalg.norm(traces[:,i]-traces[:,j],axis=1).min()) for i in range(count) for j in range(i))
        check(np.isfinite(traces).all() and margin>.1 and distances.min()>300 and gap>.75,'Pedestrian lanes '+name)
        pedestrians[name]={'walkers':count,'edge_margin_m':margin,'min_centre_separation_m':gap,
                           'ten_min_distance_range_m':[float(distances.min()),float(distances.max())]}
    pack=horse_path(paths['edo'])
    check(pack['lane_buffer_estimate_m']>.1 and pack['path_loop_gap_m']<1.e-5,'Horse lane or seam')
    return {'scope':'Source checks and offline geometry only. No rendered visibility, runtime lighting or Unity physics.',
            'signs_checked':7,'day_night_switches':3,'lamp_count':len(data['lamps']),
            'walkers':pedestrians,'horse':pack,'file_sha256':hashes}


if __name__=='__main__':
    import sys
    if '--scene-test' in sys.argv:
        print(json.dumps(test_scene(),indent=2))
    else:
        main(write='--dry-run' not in sys.argv)
