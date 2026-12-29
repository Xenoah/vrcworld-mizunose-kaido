"""Five original, periodic, mono Foley loops for Mizunose. No samples or music.

python3 -B Tools/TrafficAudio05/make.py
Requires numpy + scipy. Outputs under this folder only, identical reruns are safe.
"""
from pathlib import Path
import hashlib
import io
import json
import math
import os
import wave

os.environ['OPENBLAS_NUM_THREADS']='1'
os.environ['OMP_NUM_THREADS']='1'
import numpy as np
from scipy import signal

ROOT=Path(__file__).resolve().parent
FS=24000
STEP=1.18
SPECS=(
    # name, seconds, four-stroke cycles, cylinder power ratios, resonant cavities
    ('kei_engine',5.28,54,(1.,.84,.94),
     ((71,1.28,.85),(113,2.35,1.),(193,1.82,.62),(312,1.8,.24),(484,1.76,.12))),
    ('saloon_engine',5.68,51,(.99,.88,.95,.94),
     ((63,1.16,1.),(96,1.82,.89),(145,2.18,.56),(229,1.48,.27),(372,1.65,.07))),
    ('bus_engine',6.08,46,(1.,.79,.97,.86),
     ((54,1.08,.98),(87,2.1,1.),(167,2.6,.48),(284,2.4,.42),(556,1.86,.16))),
)


def rms(x):
    return float(np.sqrt(np.mean(x*x)))


def level(x):
    return round(20*math.log10(max(1.e-15,float(x))),3)


def unit(x):
    return x/max(rms(x),1.e-10)


def spectral(x,lo,hi,order=2):
    """Circular, real zero-phase band shaping. No startup or tail truncation."""
    hz=np.fft.rfftfreq(len(x),1/FS)
    high=1/np.sqrt(1+(lo/np.maximum(hz,.0001))**(2*order)) if lo else 1
    low=1/np.sqrt(1+(hz/hi)**(2*order))
    H=low*high
    H[0]=0
    return np.fft.irfft(np.fft.rfft(x)*H,n=len(x))


def noise(rng,n,lo,hi,order=2):
    return unit(spectral(rng.standard_normal(n),lo,hi,order))


def impulses(n,indices,weights):
    """Distribute sub-sample contact times over neighbours including the seam."""
    q=np.floor(indices).astype(int)
    frac=indices-q
    out=np.zeros(n)
    np.add.at(out,q%n,weights*(1-frac))
    np.add.at(out,(q+1)%n,weights*frac)
    return out


def ring(x,modes):
    # Damped resonators acting on short impulses, via circular convolution.
    # Relative amplitudes are specified at each resonance.
    hz=np.fft.rfftfreq(len(x),1/FS)
    H=np.zeros(len(hz),complex)
    for freq,q,level_ in modes:
        ratio=hz/freq
        H+=level_*(1j*ratio/q)/(1-ratio*ratio+1j*ratio/q)
    return np.fft.irfft(np.fft.rfft(x)*H,n=len(x))


def gate(n,indices,weights,tau):
    # Attack and decay within each combustion stroke. The filter wraps at N.
    u=np.arange(n)/FS
    k=(1-np.exp(-u/.00084))*np.exp(-u/tau)
    y=np.fft.irfft(np.fft.rfft(impulses(n,indices,weights))*np.fft.rfft(k),n=n)
    return y/max(y.max(),1e-9)


def engine(index):
    _,length,cycles,pattern,modes=SPECS[index]
    rng=np.random.default_rng(57412+index)
    n=round(length*FS)
    events=cycles*len(pattern)
    period=n/events
    phase=np.arange(events)*period+.384*period
    wander=noise(rng,n,.15,1.3,4)[phase.astype(int)]
    ripple=noise(rng,n,1.7,4.9,3)[phase.astype(int)]
    fire=phase+period*(.061*wander+.013*ripple+rng.normal(0,(.008,.006,.014)[index],events))
    power=np.tile(np.array(pattern),cycles)*(1+rng.normal(0,(.076,.043,.101)[index],events))
    power*=np.clip(1+.049*wander-.038*ripple,.77,1.23)
    # Exhaust-valve opening followed by a smaller, slower manifold reflection.
    shots=impulses(n,fire,power)
    shots+=impulses(n,fire+FS*(.0032,.0047,.0056)[index],power*.407)
    shots+=impulses(n,fire+.55*period,power*.105)
    shell=unit(spectral(ring(shots,modes),34,(525,369,602)[index],3))
    inlet=gate(n,fire,power,.014)
    steady=1+.095*np.tanh(noise(rng,n,.3,1.64,4))
    air=noise(rng,n,84,406,3)*(.51+.70*inlet)*steady
    fan=noise(rng,n,354,1180,2)*(.69+.33*inlet)
    body=noise(rng,n,31,95,3)*steady
    lash=gate(n,fire+.16*period,power,.0027)
    tick=noise(rng,n,705,2720,3)*lash
    x=(.86*shell+(.61,.57,.62)[index]*air+.26*body+
       (.158,.10,.164)[index]*fan+(.27,.15,.41)[index]*tick)
    # The small pickup rattles very slightly. The bus has an isolated rear
    # engine and softer but longer combustion noise. Avoid tonal beeps.
    if index==0:
        x+=.074*noise(rng,n,1370,2010,4)*gate(n,fire+.674*period,power,.009)
    if index==2:
        x+=.101*noise(rng,n,435,675,4)*gate(n,fire,power,.018)
    return np.tanh(x*.67)


def tyre():
    rng=np.random.default_rng(463801)
    n=round(FS*4.4)
    coarse=1+.24*np.tanh(noise(rng,n,.41,2.3,3))
    rough=1+.26*np.tanh(noise(rng,n,2.7,22,3))
    bed=coarse*(.61*noise(rng,n,60,203,3)+.49*noise(rng,n,181,521,3))
    grit=rough*(.22*noise(rng,n,634,1650)+.067*noise(rng,n,1488,4490))
    pos=np.sort(rng.random(22))*n
    amp=rng.uniform(.27,1.,len(pos))
    # Very soft aggregate under successive patches, no isolated loud cracks.
    marks=.52*noise(rng,n,214,2380)*gate(n,pos,amp,.013)
    marks+=.16*noise(rng,n,110,580)*gate(n,pos+.21*FS,amp,.025)
    return np.tanh(.66*(bed+grit+marks))


def add(dst,offset,source):
    i=round(offset*FS)
    dst[(i+np.arange(len(source)))%len(dst)]+=source


def pulse(t,attack,decay):
    return -np.expm1(-t/attack)*np.exp(-t/decay)


def horse():
    # HidaHorse.Walk uses phase=t+.5*(j%2)-(.222 if front else 0).
    # Contact at wrap-to-zero: hind L, fore L, hind R, fore R.
    # Four-beat walking on firm gravel with a loose pack, not a two-beat trot.
    rng=np.random.default_rng(765361)
    n=round(8*STEP*FS)
    out=np.zeros(n)
    log=[]
    for cycle in range(8):
        strength=rng.uniform(.923,1.062)
        for k,base in enumerate((0,.222,.5,.722)):
            # Intentional sub-frame irregularity. The first strike lies
            # across the file boundary, not an envelope reset or fade.
            contact=(cycle+base)*STEP+rng.uniform(-.0045,.0045)
            front=k%2
            amp=(.61,1.,.68,.88)[k]*rng.uniform(.861,1.094)*strength
            length=round(.256*FS)
            t=np.arange(length)/FS
            heel=np.zeros_like(t)
            modes=((128,.44,.029),(231,.587,.024),(398,.507,.017),(705,.325,.011),(1172,.153,.007))
            for freq,gain,tau in modes:
                f=freq*rng.uniform(.895,1.104)*(1.083 if front else .94)
                drift=.075*f*.006*(1-np.exp(-t/.006))
                heel+=gain*pulse(t,.00075,tau*rng.uniform(.8,1.22))*np.sin(2*np.pi*(f*t+drift))
            dust=noise(rng,length,217,991,3)*pulse(t,.0018,.025)
            snap=noise(rng,length,933,4824,3)*pulse(t,.0003,.0052)
            body=noise(rng,length,73,282,3)*pulse(t,.0013,.037)
            add(out,contact,amp*(.91*heel+.305*dust+.323*snap+.284*body))
            # Delayed toe and a small granular roll as the hoof takes weight.
            dt=rng.uniform(.018,.038)
            grit=noise(rng,length,672,3380,3)*pulse(t,.003,.021)
            toe=noise(rng,length,182,546,3)*pulse(t,.0006,.014)
            add(out,contact+dt,amp*rng.uniform(.76,1.12)*(.355*toe+.276*grit))
            # Leather rub and a buckle moving against rope are intentionally
            # quiet. Vary these separately from the impacts; no bells.
            cloth=noise(rng,length,306,2061,3)*pulse(t,.022,.043)
            add(out,contact+rng.uniform(.062,.113),rng.uniform(.188,.272)*cloth)
            if k in (0,2) and rng.random()<.72:
                tack=noise(rng,length,1412,3419,4)*pulse(t,.0007,.008)
                tack+=.281*noise(rng,length,639,1142,4)*pulse(t,.0019,.018)
                origin=contact+rng.uniform(.101,.159)
                add(out,origin,.187*tack)
                add(out,origin+rng.uniform(.014,.037),.041*tack)
            # Loose grains scatter under the heel. Smaller high ticks spread
            # after the forefoot plants, below the first impact's peak.
            rasp=noise(rng,length,1180,5730,3)
            envelope=np.zeros(length)
            for _ in range(rng.integers(3,9)):
                delay=rng.uniform(.008,.094)
                dtick=np.maximum(t-delay,0)
                envelope+=rng.uniform(.022,.116)*pulse(dtick,.0008,rng.uniform(.002,.008))
            add(out,contact,rasp*envelope)
            if front:
                # Leather pulls very briefly against cloth under load.
                u=t/.196
                creak=noise(rng,length,628,1017,4)*np.exp(-((u-.39)/.177)**2)
                add(out,contact+.059,creak*rng.uniform(.022,.063))
            log.append(round((contact-(cycle+base)*STEP)*1000,3))
    # Quiet early scatter from hard-packed earth and the weathered frontage.
    reflected=spectral(out,110,2040,2)
    for ms,gain in ((6.8,.103),(21.2,-.119),(41.5,.091),(68.7,.077),(92.1,.038)):
        out+=gain*np.roll(reflected,round(FS*ms*.001))
    return np.tanh(.91*out),log

def encode(x,target):
    # Preserve continuous waveforms at the join. Use the quietest short
    # transition near frame 0 for non-synchronised tyre/engine textures.
    x=unit(spectral(x,31,7790,5))
    if target>-24:
        d=np.diff(x,prepend=x[-1])
        def energy(values):
            return sum(np.roll(values,k)**2 for k in range(-3,4))
        seam=energy(x)+.95*energy(d)/max(1e-8,rms(d)**2)
        idx=np.argmin(seam[:len(x)//11])
        x=np.roll(x,-int(idx))
    x*=min(10**(target/20),.768/abs(x).max())
    data=np.rint(x*32767.).astype('<i2')
    buf=io.BytesIO()
    with wave.open(buf,'wb') as w:
        w.setnchannels(1)
        w.setframerate(FS)
        w.setsampwidth(2)
        w.writeframes(data.tobytes())
    return buf.getvalue()


def inspect(blob):
    with wave.open(io.BytesIO(blob),'rb') as w:
        assert (w.getframerate(),w.getnchannels(),w.getsampwidth())==(FS,1,2)
        data=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768.
    d=data-np.roll(data,1)
    peak=signal.resample_poly(data,4,1,window=('kaiser',8),padtype='wrap')
    result=dict(sha256=hashlib.sha256(blob).hexdigest(),bytes=len(blob),samples=len(data),
                seconds=len(data)/FS,peak_dbfs=level(abs(data).max()),true_peak_4x_dbfs=level(abs(peak).max()),
                rms_dbfs=level(rms(data)),dc_offset=round(float(data.mean()),9),
                wrap_delta=round(float(abs(d[0])),7),typical_delta_rms=round(rms(d),7),
                wrap_vs_delta_p99=round(float(abs(d[0])/np.percentile(abs(d),99)),3),
                clip_samples=int((abs(data)>=.999969).sum()))
    assert result['true_peak_4x_dbfs'] < -.9 and not result['clip_samples']
    assert result['wrap_vs_delta_p99']<1
    return result


def produce():
    files={}
    for j,spec in enumerate(SPECS):
        files[spec[0]]=encode(engine(j),(-19.5,-20.8,-18.8)[j])
    files['road_tyre']=encode(tyre(),-21.8)
    steps,offsets=horse()
    files['kaido_hooves']=encode(steps,-25.)
    info={k:inspect(v) for k,v in files.items()}
    size=sum(map(len,files.values()))
    assert size<=1500000
    return files,dict(format='mono PCM16',sample_rate=FS,total_bytes=size,clips=info,
        horse=dict(stride_seconds=STEP,cycles=8,contacts_per_stride=4,
        order=['LH','LF','RH','RF'],phase=[0,.222,.5,.722],jitter_ms=offsets),
        method='Original procedural effects. Periodic filters, wrapped pulse trains and deterministic noise. No recordings or music.')


def save():
    files,stats=produce()
    folder=ROOT/'Wav'
    if folder.is_symlink():
        raise RuntimeError('Refusing symlink')
    folder.mkdir(exist_ok=True)
    outputs={folder/(name+'.wav'):blob for name,blob in files.items()}
    outputs[ROOT/'metrics.json']=(json.dumps(stats,indent=2,allow_nan=False)+'\n').encode()
    for p,blob in outputs.items():
        if p.is_symlink() or (p.exists() and p.read_bytes()!=blob):
            raise FileExistsError('Changed output. Retain existing version and use a separate source copy '+str(p))
    for p,blob in outputs.items():
        if not p.exists():
            with p.open('xb') as f:
                f.write(blob)
    print(json.dumps(stats,indent=2))


if __name__=='__main__':
    save()
