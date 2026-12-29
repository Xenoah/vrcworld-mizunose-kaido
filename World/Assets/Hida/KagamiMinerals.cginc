// Source: Xenoah / Kagami, Assets/Kagami/Landscape.shader on the owner's
// machine. Local source SHA-256 3BAE61353A0C07B3E33E1A2E2D2168EE7B837D6882120837A8DA9EB91921926D.
// Hida variation: lower crowns, dark binder and a less saturated silicate mix.
#ifndef HIDA_KAGAMI_GRAINS
#define HIDA_KAGAMI_GRAINS
uint kMix(uint v){
 v^=v>>16;v*=0x7feb352du;v^=v>>15;v*=0x846ca68bu;return v^(v>>16);
}
uint kCell(int2 c,uint salt){return kMix((uint)c.x*0x8da6b343u ^ (uint)c.y*0xd8163841u ^ salt);}
float kUnit(uint h){return float(h&65535u)*(1.0/65536.0);}
float3 kField(int2 origin,float2 uv,int rate,uint seed){
 float2 xy=uv*float(rate);int2 id=origin*rate+int2(floor(xy));
 float2 f=frac(xy);float2 t=f*f*(3.-2.*f);float2 df=6.*f*(1.-f);
 float a=kUnit(kCell(id,seed)),b=kUnit(kCell(id+int2(1,0),seed));
 float c=kUnit(kCell(id+int2(0,1),seed)),d=kUnit(kCell(id+int2(1,1),seed));
 float2 slope=float2(lerp(b-a,d-c,t.y),lerp(c-a,d-b,t.x))*df;
 return float3(lerp(lerp(a,b,t.x),lerp(c,d,t.x),t.y),slope);
}
struct KSkin{float3 tint;float2 slope;float rough;float cavity;};
// Project the eye and oblique key-light rays into sheared ellipsoid space.
// A 3x3 search covers particles crossing the boundary of their source cell.
float kMinerals(inout KSkin skin,int2 origin,float2 uv,int rate,uint seed,
               float2 viewSlope,float2 lightSlope,float weight,float density,
               float wet,float footprint){
 float2 f=uv*float(rate);int2 center=origin*rate+int2(floor(f));f=frac(f)-.5;
 // Keep ellipsoids as a conservative envelope. Project an inset, sheared
 // cut stone within each envelope. Carry only its winning face to shading.
 float best=0.,shade=0.,fleck=.5;
 float4 shape=float4(1.,0.,1.,.1),cut=0.;
 float aa=clamp(footprint*rate,.017,.28);
 [loop]for(int i=-1;i<=1;i++)
 [unroll]for(int j=-1;j<=1;j++){
  int2 delta=int2(j,i);uint bits=kCell(center+delta,seed);uint more=kMix(bits+0x75319u);
  float active=step(float(more>>24)*(1./256.),density);
  float2 jitter=float2(bits&255u,(bits>>8)&255u)*(.79/255.)-.395;
  float2 d=f-(float2(delta)+jitter);
  float r=.30+.423*float((bits>>16)&255u)*(1./255.);
  float shear=float((bits>>24)&255u)*(.94/255.)-.47;
  // Keep both the hit and projected contact inside 1.5-.395 cells.
  float st=.80+.60*float((more>>8)&255u)*(1./255.);
  float flat=.057+.177*float(more&255u)*(1./255.);
  float2 q=float2(d.x+shear*d.y,st*d.y);
  float2 w=float2(viewSlope.x+shear*viewSlope.y,st*viewSlope.y)*flat;
  float2 l=float2(lightSlope.x+shear*lightSlope.y,st*lightSlope.y)*flat;
  float a=1.+dot(w,w),b=dot(w,q),qq=dot(q,q);
  float det=b*b-a*(qq-r*r);
  float h=min((sqrt(max(det,0.))-b)/a,.55*r);
  // One clamped projection onto the broken crown. The asymmetric cuts stay
  // attached to their cell, including at negative world coordinates.
  float turn=float((more>>12)&255u)*(1.30/255.)-.65;
  float2 n=q+w*h;
  float2 p=n+turn*float2(n.y,-n.x)+r*.45*float2(shear,st-1.);
  float2 u=abs(p);
  float edge=max(max(u.x,u.y),dot(u,float2(.63+.52*shear,.42+.4*st)));
  float lip=r*(.848+.39*turn*turn)-edge;
  // A missed envelope has det <= 0, and cannot win. Taper to zero on
  // both the original envelope and the new fractures for footprint AA.
  float z=min(min(h,2.24*lip),2.6*det)*flat*active;
  // A short contact shadow on the binder. Reduce the oblique ray distance
  // analytically rather than evaluating the closest 3D point twice.
  float block=min(0.,dot(q,l));
  float shadowDist=qq-block*block/(1.+dot(l,l));
  shade=max(shade,active*saturate(1.68-1.48*shadowDist/(r*r)));
  if(z>best){
   best=z;shape=float4(r,shear,st,flat);cut=float4(p,turn,lip);
   fleck=float((more>>16)&255u)*(1./255.);
  }
 }
 float r=shape.x,shear=shape.y,st=shape.z,flat=shape.w;
 float2 p=cut.xy/r,u=abs(p);float turn=cut.z;
 float2 bevel=u.x>u.y?float2(1.,0.):float2(0.,1.);
 float2 diagonal=float2(.63+.52*shear,.42+.4*st);
 bevel=dot(u,diagonal)>max(u.x,u.y)?diagonal:bevel;
 bevel*=sign(p);
 // A shallow split across the polished face and a steeper, worn bevel.
 float2 axis=float2(.87-.35*turn,turn-.4*shear);
 float split=clamp((dot(p,axis)+.26*shear)*r/(aa+.012),-1.,1.);
 float2 roof=float2(.52*(st-1.)+.25*turn,.65*shear)+.25*split*axis;
 float rim=1.-smoothstep(.034*r,.175*r+aa,cut.w);
 float2 g=lerp(roof,.94*bevel,rim);
 g+=turn*float2(-g.y,g.x);
 float2 normal=float2(g.x,shear*g.x+st*g.y)*(.20+flat);
 float cover=smoothstep(0.,aa*1.67*flat,best);
 float a=weight*cover;
 float exposure=lerp(.63,.87,smoothstep(.006,.135,best));
 float3 mineral=lerp(float3(.31,.32,.34),float3(1.96,1.89,1.76),fleck);
 mineral+=smoothstep(.81,.995,fleck)*float3(.59,.65,.78);
 float mica=saturate(1.-abs(fleck-.53)*6.);
 mineral*=lerp(float3(1.,1.,1.),float3(1.07,.92,.81),mica);
 skin.tint=lerp(skin.tint,mineral*exposure,a);
 skin.slope=lerp(skin.slope,normal+.28*skin.slope,a);
 skin.cavity*=1.-weight*.45*shade*(1.-.42*cover);
 float rough=.84-.25*flat-.16*step(.88,fleck);
 skin.rough=lerp(skin.rough,rough-.16*wet,a);
 return a;
}
#endif

