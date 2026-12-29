"""Continuous off-map slopes. Keep all 3000 shoreline reflection edges."""
from math import atan2, cos, sin, sqrt, tau, hypot

N = 1000


def _ridge(i, j):
    # Same expression, order and segment count as the Edition03 crests.
    t = tau*i/N
    r = 790+j*340+88*sin(7*t+1.7*j)
    h = (248+88*j+54*sin(5*t+j*3)+27*cos(11*t+4*j)+14*sin(23*t+5*j)
         +6*sin(57*t+2*j)+3*sin(119*t+3*j)+1.8*sin(227*t+j))-58
    return cos(t)*r, h, sin(t)*r


def _slope(a, b, t, i, j):
    # A concave longitudinal profile stays beneath the chord joining
    # the old ridge silhouettes. Branching gullies follow each catchment.
    x, y, z = a
    dx, dy, dz = (b[0]-x, b[1]-y, b[2]-z)
    span = hypot(dx, dz)
    bend = tau*i/N + (.017*sin(11*tau*i/N+3*j)+.008*cos(23*tau*i/N-5*j))*t
    phase = 2.63*j
    tributary = abs(sin(22*bend+phase+.82*sin(9*bend-phase)))
    ravine = (1-tributary)**2
    runnel = .5+.5*cos(91*bend+.9*sin(29*bend+phase)+3.7*t)
    crown = .5+.5*sin(183*bend+phase+2*t)*cos(74*bend+phase)
    cut = (.24+.56*ravine+.18*runnel+.07*crown)
    depth = min(.25*span, 84+12*j)
    if j == 0:
        # Gentle alluvial fans behind the lake, steeper headwaters.
        depth *= .56+.44*min(1, max(0, y/112))
    h = y+t*dy - sin(.5*tau*t)*depth*cut
    return x+t*dx, h, z+t*dz


def _light(rows, k, i):
    # Shared smooth normals in the radial and azimuthal directions, not
    # the flat per-face normals of the district stream. UV0 carries two
    # irradiance weights for the fixed sun and moon in Mizunose.LightRig.
    row = rows[k]
    a, b = row[i-1], row[(i+1)%N]
    p, q = rows[max(k-1,0)][i], rows[min(k+1,len(rows)-1)][i]
    x,y,z = b[0]-a[0], b[1]-a[1], b[2]-a[2]
    u,v,w = q[0]-p[0], q[1]-p[1], q[2]-p[2]
    nx,ny,nz = y*w-z*v, z*u-x*w, x*v-y*u
    inv = 1/max(.00001,sqrt(nx*nx+ny*ny+nz*nz))
    nx,ny,nz = nx*inv,ny*inv,nz*inv
    x,y,z = row[i]
    shade = max(-1,min(1,(y-.5*(row[i-6][1]+row[(i+6)%N][1]))/20))
    stand = .04*sin(x*.037+z*.022)+.038*cos(z*.054-x*.066)+.025*sin(.18*x+.14*z)
    ambient = .09+.25*ny+.144*shade+stand
    day = .47*nx+.62*ny-.72*nz
    night = -.02526*nx+.48022*ny-.87679*nz
    return tuple(min(1,max(.035,ambient+.62*max(0,l))) for l in (day,night))


def build(group, samples, landY):
    # Use the original boundary vertices exactly. The south and north edges
    # are non-uniform around roads and channels. Connect them with triangles
    # to the first radial strip, so even an aerial view cannot see under it.
    border = samples(-500) + samples(500)
    border += [(x,landY(x,z),z) for x in (-500,500) for z in range(-496,500,4)]
    rim = sorted((atan2(z,x)%tau,(x,y,z)) for x,y,z in border)
    rim.append((tau,rim[0][1]))
    base = []
    for i in range(N):
        angle = tau*i/N
        c,s = cos(angle),sin(angle)
        r = 500/max(abs(c),abs(s))
        base.append((r*c,landY(r*c,r*s),r*s))
    rows, crests = [base], set()
    for j, count in enumerate((7,5,4)):
        start = rows[-1]
        end = [_ridge(i,j) for i in range(N)]
        for k in range(1,count):
            rows.append([_slope(start[i],end[i],k/count,i,j) for i in range(N)])
        rows.append(end)
        crests.add(len(rows)-1)
    from BanksV5 import headwater
    headwater(group,rows,rim)
    light = [[_light(rows,k,i) for i in range(N)] for k in range(len(rows))]
    slope, ridge = group('Distant_Hida_slopes'), group('Distant_Hida_ridges')
    # For the perimeter zipper preserve the same winding as a terrain quad.
    def inside(i):
        angle, xyz = rim[i]
        return xyz, light[0][round(angle*N/tau)%N]
    def outside(j):
        return rows[1][j%N], light[1][j%N]
    i = j = 0
    while i+1 < len(rim) or j < N:
        a, c = inside(i), outside(j)
        if j == N or (i+1 < len(rim) and rim[i+1][0] <= tau*(j+1)/N):
            i += 1
            b = inside(i)
        else:
            j += 1
            b = outside(j)
        slope.face('hill',(a[0],b[0],c[0],c[0]),(a[1],b[1],c[1],c[1]))
    for k in range(2,len(rows)):
        # ReflectionsV3 reads just the (c,d) edges of Distant_Hida_ridges.
        target = ridge if k in crests else slope
        lo,hi = rows[k-1],rows[k]
        a,b = light[k-1],light[k]
        for i in range(N):
            n = (i+1)%N
            target.face('hill',(lo[i],lo[n],hi[n],hi[i]),(a[i],a[n],b[n],b[i]))
    slope.finish()
    ridge.finish()
