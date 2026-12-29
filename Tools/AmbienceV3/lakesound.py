"""Procedural seamless location beds, 24 kHz mono. No musical source or recorded sample."""
from pathlib import Path
import sys,os
import wave
import numpy as np
from scipy.signal import butter,sosfilt
fs=24000
seed=np.random.default_rng(23011)
rand=seed.uniform
root=Path(__file__).resolve().parents[2]
out=Path(__file__).parent/'Sounds'
out.mkdir(exist_ok=True)
def shoal(lo,hi,n):
    v=sosfilt(butter(3,[lo,hi],fs=fs,btype='bandpass',output='sos'),seed.standard_normal(n))
    return v/v.std()
def mix(buf,source,when):
    n=len(buf)
    a=int(round(fs*when))%n
    stop=min(n,a+len(source))
    buf[a:stop]+=source[:stop-a]
    if stop-a<len(source):buf[:len(source)-stop+a]+=source[stop-a:]
def save(name,pcm):
    assert np.isfinite(pcm).all()
    # Crossfade over the last 0.4s, then loop from an interior sample.
    n=int(fs*.4);theta=np.linspace(0,np.pi*.5,n)
    pcm[-n:]=pcm[-n:]*np.cos(theta)+pcm[:n]*np.sin(theta)
    pcm=pcm[n:]
    pcm=pcm/max(pcm.std()*5.8,np.abs(pcm).max()*1.045)
    y=np.rint(pcm*32767).astype('<i2')
    assert abs(int(y[0])-int(y[-1]))<max(128,np.percentile(abs(np.diff(y.astype(float))),99.99))
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((1,2,fs,len(y),'NONE','not compressed'));f.writeframes(y.tobytes())
    print(name,round(len(y)/fs,2),round(20*np.log10(pcm.std()),2),'dBFS peak',int(abs(y).max()))
def lake():
    # Uneven set of low, overlapping wind waves under the timber pier.
    t=np.arange(round(fs*22.4))/fs;n=len(t)
    w=.032*shoal(48,430,n)+.013*shoal(320,2100,n)
    for j in range(21):
        when=j*1.03+rand(-.23,.24);amp=rand(.045,.16)
        u=np.arange(int(rand(.7,1.75)*fs))/fs
        v=u/u[-1]
        chuff=(1-np.exp(-v*24))*np.exp(-v*3.2)*np.minimum(1,(1-v)*6)
        surface=.84*shoal(110,760,len(u))+.21*shoal(1250,3900,len(u))+.33*shoal(65,310,len(u))
        mix(w,amp*chuff*surface,when)
        for k in range(seed.integers(7,38)):
            x=np.arange(2100)/fs
            f=rand(275,2110)
            q=np.sin(2*np.pi*f*x*(1+x*rand(1,5)))*np.exp(-x*rand(63,162))*(1-np.exp(-x*3500))
            mix(w,q*amp*rand(.25,1.2),when+rand(.085,.57))
    save('shore',w)
def night():
    # Separate high and low insect populations with pauses and rate drift.
    n=round(fs*27.4)
    w=.006*shoal(400,4200,n)+.019*shoal(90,870,n)
    for j in range(6):
        base=[3190,3825,3584,4760,2720,4120][j];rate=rand(9,40);p=rand(0,3.5)
        while p<27:
            length=rand(.25,2.37)
            x=np.arange(int(length*fs))/fs
            env=np.hanning(len(x))**.42
            pulses=np.sin(np.pi*(rate*x+.25*np.sin(x*6.15)))**8
            tone=np.sin(2*np.pi*base*x+rand(.8,1.7)*np.sin(90*x))
            mix(w,env*pulses*(tone+.063*shoal(base-170,base+170,len(x)))*rand(.031,.26),p)
            p+=length+rand(.3,2.9)
    save('evening',w)
def paddy():
    n=round(fs*25.4)
    w=.02*shoal(220,790,n)+.0061*shoal(1800,5400,n)
    for j in range(5):
        p=rand(.2,7);f0=rand(391,628)
        while p<25:
            count=int(seed.integers(2,6))
            for k in range(count):
                length=rand(.083,.145);x=np.arange(int(length*fs))/fs
                f=f0*rand(.953,1.047)*(1+.13*np.sin(x*25))+21*np.sin(x*233)
                phase=2*np.pi*np.cumsum(f)/fs
                y=np.sin(phase)+.41*np.sin(2.02*phase)+.17*np.sin(3*phase)
                y*=np.hanning(len(x))**.61*(.5+.5*np.sin(224*x)**2)
                mix(w,y*rand(.046,.21),p);p+=length+rand(.028,.088)
            p+=rand(2.1,7.3)
    save('paddy',w)
if __name__=='__main__':
    lake();night();paddy()
