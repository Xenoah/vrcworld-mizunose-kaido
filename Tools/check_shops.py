"""Measure actual interior access from each threshold. Run after district.py.
Raster is local to each floor, measured in metres. No Unity physics assumptions beyond
the same capsule parameters used by the street audit. Returns early on broken continuity.
"""
from check_routes import *
from scipy import ndimage
from PIL import Image,ImageDraw,ImageFont
PITCH=.08
def measure(sf, sid):
    x=np.arange(-51,52)*PITCH
    z=np.arange(-7,147)*PITCH
    X,Z=np.meshgrid(x,z)
    forward=np.array([sf.s[sid],0,sf.c[sid]])
    right=np.array([sf.c[sid],0,-sf.s[sid]])
    origin=sf.pos[sid]-6*forward
    origin[1]=sf.top[sid]
    Q=(origin+X[...,None]*right+Z[...,None]*forward).reshape(-1,3)
    fl,ids,block,_=sf.check(Q)
    h=(fl-origin[1]).reshape(X.shape)
    unsupported=(h > STEP) | (h<-.19)
    # Do not assume that a centre ray alone guarantees walkability near a
    # damaged floor. Test support and vertical steps at each candidate edge.
    available=~(unsupported|block.reshape(X.shape))
    inner=Z>.38
    source=(np.argmin(abs(z+.40)),np.argmin(abs(x)))
    assert available[source],sf.groups[sid]
    visited=np.zeros_like(available)
    todo=[source]
    visited[source]=True
    for a,b in todo:
        for i,j in ((a-1,b),(a,b-1),(a+1,b),(a,b+1)):
            if i<0 or j<0 or i>=len(z) or j>=len(x) or visited[i,j]:continue
            if not available[i,j] or abs(h[i,j]-h[a,b])>STEP:continue
            visited[i,j]=True
            todo.append((i,j))
    chamber=inner&visited
    accessible=round(float(chamber.sum()*PITCH**2),3)
    extent=round(float(Z[chamber].max()),3)
    # Surface sources check for terrain coming through the wood floor.
    cover=(inner & (ids.reshape(X.shape)>=0) & (h>.006))
    rec=dict(group=str(sf.groups[sid]),sampled_centres=len(Q),
             reached_m2=accessible,free_but_unreached_m2=round(float((available&inner&~visited).sum()*PITCH**2),3),
             furthest_depth_m=extent,ground_above_floor_m2=round(float(cover.sum()*PITCH**2),3),
             centre_lateral_range_m=[round(float(X[chamber].min()),2),round(float(X[chamber].max()),2)],
             entered=bool(extent>=7.5 and accessible>=11))
    canvas=np.full((*available.shape,3),[107,83,61],dtype=np.uint8)
    canvas[available]=[243,198,122]
    canvas[visited]=[80,142,128]
    canvas[chamber&(h>.09)]=[125,182,159]
    canvas[cover]=[190,66,37]
    canvas[source[0]-1:source[0]+2,source[1]-1:source[1]+2]=[255,245,206]
    return rec,Image.fromarray(canvas[::-1])
def main():
    plan=json.loads(LAYOUT.read_text())
    meta,tri,names=load()
    sf=Surface(tri,names,plan['hits'])
    planes=np.flatnonzero(np.all(np.isclose(sf.half,[4.5,.1,6]),axis=1))
    floors=[min((i for i in planes if sf.groups[i]==label),key=lambda i:sf.top[i]) for label in set(sf.groups[planes])]
    assert len(floors)==8
    path=ROOT/'Reports'
    canvas=Image.new("RGB",(1440,1280),"#f5f1e9")
    def font(size):
        choices=('C:/Windows/Fonts/yumin.ttf','/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc')
        return ImageFont.truetype(next(f for f in choices if Path(f).exists()),size)
    draw=ImageDraw.Draw(canvas)
    draw.text((54,36),'水ノ瀬街道　　店舗の歩行範囲',font=font(39),fill='#173835')
    draw.text((58,104),'道路側から入れる範囲を緑で表示。白点は入口、薄緑は小上がり、黄は分離した空き、赤は地面の露出。',font=font(20),fill='#426660')
    out=dict(method='Offline 4-neighbour support graph. Capsule centre area only, not gross floor space. Disconnected furniture voids are not visitable. Furniture uses authored proxy colliders. Runtime head, feet and props untested.',pitch_m=PITCH,
        radius_m=RADIUS,height_m=HEIGHT,step_m=STEP,sha256={p.name:digest(p) for p in (MESH,LAYOUT)},shops=[])
    labels=['蕎麦処 水音','山の木工','茶房 月白','旅籠 山の瀬','木地師 榧','手打ち 峰屋','旅宿 風音','喫茶 燈々']
    for k,sid in enumerate(sorted(floors,key=lambda i:sf.pos[i,2])):
        rec,im=measure(sf,sid);rec['title']=labels[k]
        out['shops'].append(rec);print(rec,flush=True)
        a=66+(k%4)*344;b=166+(k//4)*521
        draw.text((a,b),labels[k],font=font(26),fill='#1a3934')
        draw.text((a,b+44),'%.1f m²   奥行き %.1f m'%(rec['reached_m2'],rec['furthest_depth_m']),font=font(20),fill='#9e4b26')
        canvas.paste(im.resize((270,404),Image.Resampling.NEAREST),(a,b+88))
    draw.text((55,1219),'8 cm 間隔  ／  半径 30 cm・高さ 175 cm  ／  当たり判定データによる推定。実機の歩行範囲は未測定。',font=font(21),fill='#48605b')
    canvas.save(path/'ShopAccess.png')
    (path/'shops.json').write_text(json.dumps(out,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
    assert all(r['entered'] for r in out['shops'])
if __name__=='__main__':main()

