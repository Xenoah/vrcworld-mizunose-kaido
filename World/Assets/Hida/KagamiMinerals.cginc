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
void kMinerals(inout KSkin skin,int2 origin,float2 uv,int rate,uint seed,
               float2 viewSlope,float2 lightSlope,float weight,float density,
               float wet,float footprint){
 float2 f=uv*float(rate);int2 center=origin*rate+int2(floor(f));f=frac(f)-.5;
 float best=0.,shade=0.,cover=0.,fleck=.5;float2 normal=0.;float rough=.7;
 float aa=clamp(footprint*rate,.017,.28);
 [loop]for(int i=-1;i<=1;i++)
 [unroll]for(int j=-1;j<=1;j++){
  int2 delta=int2(j,i);uint bits=kCell(center+delta,seed);uint more=kMix(bits+0x75319u);
  float active=step(float(more>>24)*(1./256.),density);
  float2 jitter=float2(bits&255u,(bits>>8)&255u)*(.79/255.)-.395;
  float2 d=f-(float2(delta)+jitter);
  float r=.30+.423*float((bits>>16)&255u)*(1./255.);
  float shear=float((bits>>24)&255u)*(.94/255.)-.47;
  float st=.70+.70*float((more>>8)&255u)*(1./255.);
  float flat=.074+.245*float(more&255u)*(1./255.);
  float2 q=float2(d.x+shear*d.y,st*d.y);
  float2 w=float2(viewSlope.x+shear*viewSlope.y,st*viewSlope.y)*flat;
  float2 l=float2(lightSlope.x+shear*lightSlope.y,st*lightSlope.y)*flat;
  float a=1.+dot(w,w),b=dot(w,q),c=dot(q,q)-r*r;
  float det=b*b-a*c;float h=(sqrt(max(det,0.))-b)/a;float z=h*flat;
  float block=dot(q,l);float invL=rcp(1.+dot(l,l));float closest=max(0.,-block*invL);
  float shadowDist=dot(q+l*closest,q+l*closest)+closest*closest;
  float penumbra=1.-smoothstep(.74,1.36+aa*1.4,shadowDist/(r*r));
  float contact=1.-smoothstep(.74,1.78,dot(q,q)/(r*r));
  shade=max(shade,active*max(penumbra,.6*contact));
  if(z>best&&det>0.&&active>.5){
   best=z;float2 n=q+w*h;float cap=smoothstep(.61,.93,h/r);
   float2 g=float2(n.x,shear*n.x+st*n.y)*flat/max(.14,h);
   normal=lerp(g,float2(shear,st-1.)*.55,.56*cap);
   float2 planes=round((normal+float2(st,shear))*2.8)/2.8-float2(st,shear);
   normal=lerp(normal,planes,.76);
   cover=smoothstep(0.,aa*r*1.5,det)*smoothstep(0.,aa*.7,h);
   fleck=float((more>>16)&255u)*(1./255.);
   rough=.83-.22*flat-.23*step(.88,fleck);
  }
 }
 float a=weight*cover;float exposure=lerp(.63,1.04,smoothstep(0.,.31,best));
 float3 mineral=lerp(float3(.31,.32,.34),float3(1.96,1.89,1.76),fleck);
 mineral+=smoothstep(.81,.995,fleck)*float3(.59,.65,.78);
 float mica=saturate(1.-abs(fleck-.53)*6.);
 mineral*=lerp(float3(1.,1.,1.),float3(1.14,.86,.65),mica);
 skin.tint=lerp(skin.tint,mineral*exposure,a);
 skin.slope=lerp(skin.slope,normal+.065*skin.slope,a);
 skin.cavity*=1.-weight*.73*shade*(1.-smoothstep(.012,.19,best));
 skin.rough=lerp(skin.rough,rough-.21*wet,a);
}
#endif

