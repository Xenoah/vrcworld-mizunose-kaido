"""Lookout shoulder above the lake. Call inside landY's west-side branch,
after fitting the mountain footpath and before applying the stream or lake masks.
All XZ plan distances in metres, Unity Y vertical, Z north.
"""
from math import sin, cos, hypot

def _ease(lo, hi, x):
    u=max(0.,min(1.,(x-lo)/(hi-lo)))
    return u*u*(3-2*u)

def carve(x,z,a,y,h):
    """Feather the natural high ridge into a descending shoulder below the deck.
    h is the existing ridge height fitted to the walk, y the unmodified surface.
    """
    if a >= 0 or x < -497 or x > -55 or z < -483 or z > -15:
        return y
    opening=(_ease(-497,-353,x)*_ease(-55,-154,x)*
             _ease(-483,-345,z)*_ease(-15,-100,z))
    if opening <= 0:
        return y
    # Preserve the ridge and its retaining wall. South of the last path edge,
    # roll into a midslope hollow, easing back into the original lower catchment.
    south=max(0.,-z-106.)
    grade=south*.455/(1+(south/117.)**2)
    texture=(1.92*sin(.073*x+.028*z)+1.36*cos(.092*z-.041*x)
             +.81*sin(.17*x-.048*z)+.53*cos(.106*x+.135*z))
    shelf=h-grade+texture*_ease(8,62,south)
    # Dissolve into the shore without excavating secondary pits below the lake.
    floor=4.2+.92*sin(.058*x+.013*z)
    shelf=.5*(shelf+floor+hypot(shelf-floor,3.4))
    # Soft minimum keeps the existing gully where it already falls below the cut.
    # Keep the original height unchanged on the actual walking strip.
    low=.5*(shelf+y-hypot(shelf-y,.72))
    effect=max(_ease(1.75,3.7,abs(z+104)),_ease(-335.1,-338.2,x))
    return y+(low-y)*opening*effect

def exclude_tree(x,z):
    """Thin a small, irregular glade below the viewer, leaving framing cedars."""
    dx=x+329.5
    south=-113.6-z
    if dx < -18 or south < -11:
        return False
    if dx < 20 and south < 27:
        return True
    distance=hypot(dx,south)
    return (distance < 106+7*sin(.18*x)+6*cos(.12*z) and
            south > .11*dx-12 and south < 1.92*dx+17)

