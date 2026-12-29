"""Compare rendered RGB8 pairs, not albedo files. No tone adjustment or synthetic image."""
from pathlib import Path
from PIL import Image
import json,numpy as np,hashlib
d=Path(__file__).resolve().parents[2]
p=d/'Shots/Close06B'
manifest=json.loads((d/'Tools/Footing06/bake.json').read_text())
assert hashlib.sha256((d/'World/Assets/Hida/Maps/roomContact.png').read_bytes()).hexdigest()==manifest['sha256']
result={'mask':manifest['sha256'],'units':'display 8-bit RGB. Two matched camera shots, weight 0 and 1. Warmup per frame. Other animation may change, so differences outside the floor are possible.','views':{}}
def load(s):
 img=Image.open(p/f'Close06B_{s}.png')
 assert img.size==(1600,900)
 return np.array(img.convert('RGB'),dtype=np.int16)
for key in ('soba60','craft64','cafe68','cafe92'):
 a=load('FootBare_'+key);b=load('Foot_'+key)
 diff=a-b;v=np.max(np.abs(diff),axis=2);mask=np.any(diff!=0,axis=2)
 shade=np.mean(diff,axis=2)
 r={'n':int(v.size),'changed':int(mask.sum()),'darker_gt_1':int((shade>1).sum()),'lighter_gt_1':int((shade< -1).sum()),
    'rgb_MAE':round(float(np.abs(diff).mean()),5),'top':int(mask[:360].sum()),'lower':int(mask[360:].sum()),'max':int(v.max()),'p99':float(np.percentile(v,99))}
 print(key,r);result['views'][key]=r
assert all(v['darker_gt_1']>1500 for v in result['views'].values())
out=d/'Reports/Footing06.json';out.write_text(json.dumps(result,indent=1))
