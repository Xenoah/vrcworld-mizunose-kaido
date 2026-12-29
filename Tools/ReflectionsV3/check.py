"""CPU-only profile checks. Run python -B Tools/ReflectionsV3/check.py."""
from math import asin, atan2, cos, degrees, pi, sin, sqrt, tau
from statistics import mean
from bake import district, HERE, W, H, NX, NZ, X0, Z0, WX, WZ

def far_height(rings,x,z,theta):
    # Intersect the vertical ray plane with original ridge edges exactly.
    u,v=sin(theta),-cos(theta)
    h=0.
    for (a,b,c),(d,e,f) in rings:
        dx,dz=a-x,c-z
        du,dv=d-a,f-c
        denom=du*v-dv*u
        if abs(denom)<1.e-9:continue
        t=(dz*u-dx*v)/denom
        if not 0<=t<=1:continue
        dist=(dx+t*du)*u+(dz+t*dv)*v
        if dist>0:
            h=max(h,(b+3+t*(e-b))/dist)
    assert h>0
    return h/sqrt(1+h*h)


def sample(raw,x,z,theta,ch=0):
    # Mirror the shader's bilinear over U and X, then manual Z blend.
    x=(x-X0)*(NX-1)/WX
    z=(z-Z0)*(NZ-1)/WZ
    u=(theta/tau*W-.5)%W
    ix,iz,iu=min(int(x),NX-2),min(int(z),NZ-2),int(u)
    s=0.
    for i,fx in ((ix,1+ix-x),(ix+1,x-ix)):
        for j,fz in ((iz,1+iz-z),(iz+1,z-iz)):
            for k,ft in ((iu,1+iu-u),((iu+1)%W,u-iu)):
                s+=fx*fz*ft*raw[((j*NX+i)*W+k)*4+ch]/255
    return s


def stats(v):
    return [round(k,3) for k in (mean(v),sorted(v)[int(.95*len(v))],max(v))]


if __name__=='__main__':
    raw=(HERE/'Source'/'LakeHorizons.rgba').read_bytes()
    assert len(raw)==4*W*(NX*NZ+H)
    _,rings,_,bottom=district()
    old,new=[],[]
    sites=((38,-348),(47.854,-250.9),(51,-288),(-53,-387),(131,-321),(27,-442))
    for x,z in sites:
        for j in range(96):
            a=j*tau/96
            exact=far_height(rings,x,z,a)
            # Solve y=.273+b*sqrt(1-y*y) for the former unit reflection ray.
            b=.053*cos(a)+.024*sin(a)
            former=(.273+b*sqrt(1-.273**2+b*b))/(1+b*b)
            baked=sample(raw,x,z,a)
            old.append(degrees(abs(asin(exact)-asin(former))))
            new.append(degrees(abs(asin(exact)-asin(baked))))
        for ch in range(4):
            assert abs(sample(raw,x,z,0,ch)-sample(raw,x,z,tau,ch))<1.e-7
    assert mean(new)<mean(old)
    print('Outer ring only. 6 sites x 96 rays. Mean, 95th, max absolute degrees.')
    print('Edition02 nominal directions at mean noise',stats(old))
    print('Baked outer profile',stats(new))
    layer=raw[4*W*NX*NZ:]
    for k,h in enumerate(bottom):
        assert abs(layer[k*4]-255*max(0,min(1,h/3.5)))<=.500001
        if h<=0:assert layer[4*k+1]==0
    print('Terrain depth compared to original mesh at',len(bottom),'texels')
    print('Water texels with day and night shade',*[sum(layer[4*k+c]>0 and h>0 for k,h in enumerate(bottom)) for c in (2,3)])
    print('Winding continuity and depth OK')
