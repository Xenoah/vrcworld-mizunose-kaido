"""Diffuse floor occlusion at actual furniture feet, generated from LOD0.
Run after district.py. Only the final --maps invocation writes editable Art/Maps.
The single-channel map holds attenuation, independent of daylight colour.
"""
import os,json,math,struct,io,sys,hashlib
from pathlib import Path
os.environ['OPENBLAS_NUM_THREADS']='1'
os.environ['OMP_NUM_THREADS']='1'
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
here=Path(__file__).resolve().parent
root=here.parents[1]
sys.path.insert(0,str(root/'Tools'))
from geometry05 import pieces
ids=('soba60','craft64','cafe68','inn72','craft76','soba84','inn88','cafe92')
W,H=512,1024
# Each footprint has at least 15 clear pixels of padding on each side.
unitX,unitZ=9.6,12.8
def local_blocks(data,record):
 r=io.BytesIO(data)
 def n():return struct.unpack('<i',r.read(4))[0]
 def txt():return r.read(n()).decode()
 label=txt();assert n()==0;n();nf=n()
 a=math.radians(record['yaw']);c,s=math.cos(a),math.sin(a)
 matrix=np.array([[c,0,s],[0,1,0],[-s,0,c]])
 allfaces=[]
 for _ in range(nf):
  name=txt();count=n()
  p=np.frombuffer(r.read(80*count),'<f4').reshape(-1,4,5)[:,:,:3]
  q=(p-record['pos'])@matrix
  allfaces.append(q)
 q=np.concatenate(allfaces)
 flat=(np.ptp(q[:,:,1],axis=1)<.00002)&(abs(q[:,0,1]-.1049)<.00005)&(abs(np.ptp(q[:,:,0],axis=1)-.208)<.0004)
 assert flat.sum()==120,(label,flat.sum(),q[:,:,1].min())
 return q
def clip(coords,h,above):
 # Clip the actual quad rather than rasterizing a whole slanted leg at each height.
 pts=[];a=coords[-1]
 for b in coords:
  before=bool(a[1]>=h)==above;after=bool(b[1]>=h)==above
  if before!=after:pts.append(a+(b-a)*((h-a[1])/(b[1]-a[1])))
  if after:pts.append(b)
  a=b
 return pts
def plane(faces,low,high,width,height):
 mask=Image.new('L',(width,height))
 raster=ImageDraw.Draw(mask)
 minimum=faces[:,:,1].min(axis=1)
 maximum=faces[:,:,1].max(axis=1)
 selected=(maximum>=low)&(minimum<high)
 for idx in np.flatnonzero(selected):
  q=faces[idx]
  if minimum[idx]<low:q=clip(q,low,True)
  if len(q) and maximum[idx]>=high:q=clip(q,high,False)
  if len(q)<2:continue
  poly=[(round((t[0]/unitX+.5)*width-.5),round((.5-t[2]/unitZ)*height-.5)) for t in q]
  if len(poly)>2:raster.polygon(poly,fill=255)
  else:raster.line(poly,fill=255,width=1)
 return mask
def blurred(im,sigma):
 w,h=im.size
 a=np.asarray(im,dtype=np.float32)/255.
 a=gaussian_filter(a,(sigma*h/unitZ,sigma*w/unitX),mode='constant',truncate=3.38)
 if (w,h)!=(W,H):a=np.asarray(Image.fromarray(a).resize((W,H),Image.Resampling.BILINEAR))
 return a
def bake(faces):
 loss=np.zeros((H,W),dtype=np.float32)
 fromFloor=.1049
 profiles=((.003,.067,.017,.65,2.),(.065,.185,.050,.51,1.),(.178,.34,.098,.37,.5),
        (.331,.56,.191,.31,.5),(.55,.89,.297,.35,.25),(.88,1.31,.427,.22,.25))
 def select(h0,h1,base,s):
  return plane(faces,h0+base,h1+base,int(W*s),int(H*s))
 for j,(a,b,sigma,strength,scale) in enumerate(profiles):
  mask=select(a,b,fromFloor,scale)
  soft=blurred(mask,sigma)
  if j==0:
   # Grounding penumbra and broad bounce at the sides of contact patches.
   soft=soft*.77+blurred(mask,.050)*.23
  layer=soft*strength
  loss=loss+layer*(1-loss)*.92
 # Furniture above raised flooring has an overlapping surface; the hidden wood
 # beneath may darken, but the raised surface has a separate vertex bake.
 assert np.isfinite(loss).all()
 # Fade projected objects outside the shop shell into the atlas gutter.
 yy,xx=np.ogrid[:H,:W]
 mask=np.minimum(np.minimum(xx,W-1-xx)/24.,np.minimum(yy,H-1-yy)/41.)
 blend=np.clip((mask-.22)/.78,0.,1.)
 loss*=blend*blend*(3.-2.*blend)
 return np.rint((1.-np.minimum(loss,.82))*255).astype('uint8')
def render():
 src=root/'Source'/'district.bin'
 scene=json.loads((root/'Source'/'layout.json').read_text(encoding='utf8'))
 groups=pieces(src.read_bytes())
 data=Image.new('L',(4*W,2*H),255)
 results={}
 for k,key in enumerate(ids):
  floor=min([p for p in scene['hits'] if p['group'].startswith('Town_') and p['group'][5:].replace('_','')==key and np.allclose(p['size'],[9,.2,12])],key=lambda p:p['pos'][1])
  mesh=groups['Interior_'+key+'_L0']
  pieces4=local_blocks(mesh,floor);values=bake(pieces4)
  # Python image rows run from top to bottom. Shader uses a bottom row origin.
  data.paste(Image.fromarray(values),(k%4*W,(1-k//4)*H))
  assert min(values[0,:])>225 and min(values[-1,:])>218
  results[key]=dict(sha256=hashlib.sha256(mesh).hexdigest(),min=int(values.min()),
    average=round(float(values.mean()),2),below200=int((values<200).sum()),area_m2=round(float(np.sum(values<220)*unitX*unitZ/(W*H)),2))
  assert 0.4<results[key]['area_m2']<80
  print(key,results[key]['min'],results[key]['area_m2'],flush=True)
 out=root/'Art'/'Maps'/'roomContact.png' if '--maps' in sys.argv else here/'proof.png'
 record=here/('bake.json' if '--maps' in sys.argv else 'test.json')
 blob=io.BytesIO();data.save(blob,'PNG',compress_level=7)
 h=hashlib.sha256(blob.getvalue()).hexdigest()
 if out.exists() and out.read_bytes()!=blob.getvalue():raise FileExistsError(out)
 if not out.exists():out.write_bytes(blob.getvalue())
 record.write_text(json.dumps(dict(district=hashlib.sha256(src.read_bytes()).hexdigest(),
     dimensions=data.size,sha256=h,bytes=out.stat().st_size,cells=results),indent=1))
 print(h,out.stat().st_size)
if __name__=='__main__':render()
