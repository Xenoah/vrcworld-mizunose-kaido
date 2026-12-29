"""Offline sample, seam, patch and movie mixer test. No files are written.

Run from the project with python3 -B Tools/TrafficAudio05/check_audio.py.
Requires the original Tools/FilmV4/mix.py or that file patched with mix.patch.
"""
import csv
import hashlib
import io
import json
import math
import os
from pathlib import Path
import re
import sys
import wave

os.environ['OPENBLAS_NUM_THREADS']='1'
os.environ['OMP_NUM_THREADS']='1'
sys.dont_write_bytecode=True
import numpy as np

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
CLIPS=HERE/'Wav' if (HERE/'Wav').is_dir() else ROOT/'World/Assets/Hida/Sounds'


def apply(name):
    results={}
    for part in (HERE/name).read_text(encoding='utf8').split('--- a/')[1:]:
        key=part.splitlines()[0]
        file=ROOT/key
        if not file.resolve().is_relative_to(ROOT):
            raise ValueError('Patch path outside project')
        src=file.read_text(encoding='utf-8-sig')
        for hunk in re.split(r'^@@ .+? @@\n',part,flags=re.M)[1:]:
            lines=hunk.splitlines(True)
            old=''.join(s[1:] for s in lines if s[0]!='+')
            new=''.join(s[1:] for s in lines if s[0]!='-')
            if new in src:
                continue
            if src.count(old)!=1:
                raise ValueError('Check changed context in '+key)
            src=src.replace(old,new)
        results[file.name]=src
    return results


def clips():
    meta=json.loads((HERE/'metrics.json').read_text())
    sizes=0
    assert len(meta['clips'])==5
    for name,entry in meta['clips'].items():
        p=CLIPS/(name+'.wav')
        sizes+=p.stat().st_size
        assert hashlib.sha256(p.read_bytes()).hexdigest()==entry['sha256']
        with wave.open(str(p),'rb') as w:
            assert w.getframerate()==24000 and w.getsampwidth()==2 and w.getnchannels()==1
            x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
        assert len(x)==entry['samples'] and np.max(abs(x))<.8
        # No seam outliers in amplitude or slope.
        dx=np.diff(x,prepend=x[-1])
        for v in (dx,np.diff(dx,prepend=dx[-1])):
            assert abs(v[0])<np.percentile(abs(v),99)
        if name=='kaido_hooves':
            clocks=[]
            for j in range(8):
                for phase in (0,.222,.5,.722):
                    position=round((phase+j)*1.18*24000)
                    onset=position+np.arange(-360,880)
                    pressure=x[onset%len(x)]**2
                    peak=onset[np.argmax(np.convolve(pressure,np.ones(120),'same'))]
                    clocks.append((peak-position)/24.)
            assert len(clocks)==32 and min(clocks)>-10 and max(clocks)<31
    assert sizes==meta['total_bytes'] and sizes<=1500000
    print('WAV bytes',sizes,'hoof windows',len(clocks),'peak offsets ms',
          round(min(clocks),2),round(max(clocks),2))


def simulated_csv():
    # Deliberately new movement data. Each engine makes a stop. The last cut
    # has no near sources and must render as complete silence.
    stream=io.StringIO()
    out=csv.writer(stream)
    out.writerow('frame cut id clip volume pitch x y z near far pan distance gait_cycles'.split())
    for frame in range(840):
        cut=sum(frame>=edge for edge in (120,300,405,525,630,750))
        if cut==6:
            continue
        for j,clip in enumerate(('kei_engine','saloon_engine','bus_engine')):
            ph=(frame+101*j)/173
            r=5.8+3.9*math.sin(ph)
            pan=.8*math.sin(ph*1.37)
            speed=min(1,max(0,1.3*math.sin(2.4*ph)))
            for uid,k,vol,pitch in [(2*j,clip,.058+.11*math.sqrt(speed),.73+.48*math.sqrt(speed)),
                                    (2*j+1,'road_tyre',.126*speed,.619+.53*speed)]:
                out.writerow([frame,cut,uid,k,vol,pitch,0,0,0,1.55,11.6,pan,r,-1])
        if 405<=frame<525:
            out.writerow([frame,cut,6,'kaido_hooves',.216,1.,0,0,0,1.55,10.8,-.3,2.9,
                          12.3+frame/(30*1.18)])
    return stream.getvalue()


def movie():
    filename=ROOT/'Tools/FilmV4/mix.py'
    source=apply('mix.patch')['mix.py']
    namespace={'__file__':str(filename),'__name__':'traffic_mix_test'}
    exec(compile(source,str(filename),'exec'),namespace)
    namespace['SOUNDS']=CLIPS
    text=simulated_csv()
    class Stream:
        def open(self,**kw):
            return io.StringIO(text)
    tracks,cuts,counts=namespace['read_log'](Stream().open())
    assert len(tracks)==7 and counts.max()==7
    clock,mode=namespace['hoof_clock'](Stream())
    assert mode.startswith('recorded')
    t=np.arange(840)*1600
    assert np.max(abs(clock(t)-t-12.3*48000*1.18))<1e-5
    # Old CSVs lack gait_cycles. Nonmonotonic phases require a single anchor.
    text='frame,clip\n0,kaido_hooves\n'
    assert namespace['hoof_clock'](Stream())[0] is None
    text='frame,clip,gait_cycles\n1,kaido_hooves,10.5\n2,kaido_hooves,0.2\n'
    anchor,note=namespace['hoof_clock'](Stream())
    assert note.startswith('one gait anchor') and anchor(3200)-anchor(1600)==1600
    audio,_=namespace['render'](tracks,cuts,gait=clock)
    assert audio.shape==(1344000,2) and np.isfinite(audio).all()
    assert np.max(abs(audio[-48000:]))==0
    pcm,metrics=namespace['master'](audio)
    assert not metrics['silent'] and not metrics['clipped_samples']
    assert metrics['peak_4x_dbfs']<=-1.98
    print('Synthetic movie test',pcm.shape,mode,'RMS',metrics['rms_dbfs'],
          'peak4',metrics['peak_4x_dbfs'],'clipping',metrics['clipped_samples'])

    return namespace


def capture(path, mixer):
    """Check actual camera rows without assuming every car entered a shot."""
    print('Inspecting existing movie log',path)
    table={}
    engines={'kei_engine':(12.6,.065,.162,.741,1.287),
             'saloon_engine':(11.6,.055,.142,.730,1.190),
             'bus_engine':(15.2,.081,.184,.768,1.233)}
    # Reach identifies a tyre because its emitter has an independent id.
    tyres={11.0:(.115,1.131),10.0:(.117,1.222),13.6:(.134,.957)}
    spares=0
    with path.open(encoding='utf-8-sig',newline='') as f:
        for row in csv.DictReader(f):
            name=row['clip']
            if name not in engines and name not in ('kaido_hooves','road_tyre'):
                continue
            near,far,dist,vol,pitch=[float(row[k]) for k in ('near','far','distance','volume','pitch')]
            assert abs(near-1.55)<.001 and 0<=dist<=far+.001, row
            if name=='road_tyre':
                v1,p1=tyres[round(far,1)]
                ratio=vol/v1
                assert 0<=ratio<=1.001 and abs(.619+(p1-.619)*ratio-pitch)<.001, row
            elif name=='kaido_hooves':
                assert abs(far-10.8)<.001 and pitch==1 and vol==.216, row
            else:
                reach,v0,v1,p0,p1=engines[name]
                ratio=(vol-v0)/(v1-v0)
                if vol==0 and pitch==1: # A frame prior to first local motor update.
                    spares+=1
                else:
                    assert abs(reach-far)<.001 and -.001<=ratio<=1.001, row
                    assert abs(p0+(p1-p0)*ratio-pitch)<.001, row
            table.setdefault((name,row['id']),[]).append((vol,pitch,dist))
    if not table:
        raise ValueError('No moving-source rows found')
    for key,samples in sorted(table.items()):
        low=np.min(samples,axis=0)
        high=np.max(samples,axis=0)
        print(key,len(samples),'rows, volume/pitch/distance min',low,'max',high)
    if spares:
        print('Frames before first audible engine update',spares)
    if not any(key[0]=='kaido_hooves' for key in table):
        print('No nearby horse in the supplied shot list')
    if not any(key[0]=='bus_engine' and max(s[0] for s in points)>0 for key,points in table.items()):
        print('No audible bus in the supplied shot list')
    _,mode=mixer['hoof_clock'](path)
    print('Movie clock',mode)

if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser()
    parser.add_argument('--log',type=Path,help='Existing Unity-film-audio.csv to inspect')
    args=parser.parse_args()
    clips()
    scripts=apply('traffic.patch')
    assert len(scripts)==4
    assert 'ApplyMotorSound(j);' in scripts['HidaDrive.cs']
    assert 'gait_cycles' in scripts['HidaFootage.cs']
    assert 'InstallTrafficAudio();' in scripts['HidaSetup.cs']
    assert 'traffic.engineLoops[j]=' in scripts['Mizunose.cs']
    print('Patch contexts checked:',', '.join(scripts))
    mixer=movie()
    if args.log:
        capture(args.log,mixer)
