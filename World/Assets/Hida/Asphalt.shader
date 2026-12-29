Shader "Hida/Kaido Asphalt" {
 Properties{
  _MainTex("Asphalt",2D)="white"{}
  [Normal]_BumpMap("Road bed",2D)="bump"{}
  _ARH("AO / roughness / height",2D)="white"{}
  _MicroRelief("Granulate",Range(0,1))=1
  _Wet("Moisture",Range(0,1))=.18
 }
 SubShader{
  Tags{"RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 4.5
  #pragma surface surf Standard fullforwardshadows addshadow
  #include "UnityCG.cginc"
  #include "KagamiMinerals.cginc"
  sampler2D _MainTex,_BumpMap,_ARH;float _Wet,_MicroRelief;
  struct Input{float2 uv_MainTex;float3 worldPos;float3 viewDir;};
  void surf(Input i,inout SurfaceOutputStandard o){
   float2 p=i.worldPos.xz;
   float fp=max(length(ddx(p)),length(ddy(p)));
   float dist=distance(_WorldSpaceCameraPos,i.worldPos);
   float2 uv=p*.25;
   float3 map=tex2D(_ARH,uv).rgb;
   float3 road=tex2D(_MainTex,uv).rgb;
   float3 N=UnpackNormal(tex2D(_BumpMap,uv));
   float3 V=normalize(_WorldSpaceCameraPos-i.worldPos);
   // Additional forward lights are positions. Evaluate their local direction
   // at the asphalt surface rather than treating them as directional lights.
   float3 L=normalize(UnityWorldSpaceLightDir(i.worldPos)+float3(.0001,.0001,0));
   int2 cell=int2(floor(p));float2 d=frac(p);
   float3 tide=kField(cell,d,1,225u);
   float seam=abs(frac(p.x*.228+.015*tide.x)-.5);
   float patchMask=(1-smoothstep(.104,.113+fp,seam))*smoothstep(.59,.64+fp,kField(cell,d,1,56u).x);
   float wet=saturate(_Wet*(.1+1.9*smoothstep(.24,.76,tide.x))+.24*patchMask);
   float m=_MicroRelief*(1-smoothstep(3.,10.,dist))*(1-smoothstep(.004,.013,fp));
   KSkin s;s.tint=1;s.rough=lerp(.86,map.g,.65);s.slope=0;s.cavity=map.r;
   UNITY_BRANCH if(m>.001){
    float2 w=V.xz/max(.29,V.y);float2 l=L.xz/max(.34,L.y);
    float3 b=kField(cell,d,66,523u);s.tint=1+m*(b.x-.5)*.52;s.slope=m*.15*b.yz;
    float exposed=kMinerals(s,cell,d,106,627u,w,l,m,.81,wet,fp);
    // Binder and abraded faces share the very finest grit. It fades out
    // before fine aggregate and uses no additional texture lookup.
    float grit=m*(1.-smoothstep(.00016,.00036,fp));
    UNITY_BRANCH if(grit>.001){
     float3 fines=kField(cell,d,1961,10631u);
     s.tint*=1.+grit*.46*(fines.x-.5);
     s.slope-=grit*.18*fines.yz;
    }
    float f=m*(1-smoothstep(.0007,.0028,fp))*(1-smoothstep(.8,2.8,dist));
    // Fine grains settle preferentially between larger pieces.
    UNITY_BRANCH if(f>.001)kMinerals(s,cell,d,372,397u,w,l,f*(.78-.39*exposed),.58,wet,fp);
    // Repairs show slightly less exposed mineral. Leave distant asphalt alone.
    s.tint=lerp(1.,s.tint,1.-.24*patchMask*m);
   }
   o.Albedo=road*(1-.34*wet-.27*patchMask)*lerp(1,s.tint,.78)*(.89+tide.x*.19);
   o.Occlusion=max(.32,s.cavity);o.Normal=normalize(float3(N.xy*.82+s.slope*.72,1));
   // Damp grazing sparkles from wet facets as they shrink below a pixel.
   float3 nx=ddx(o.Normal),ny=ddy(o.Normal);
   float variance=min(.144,.19*(dot(nx,nx)+dot(ny,ny)));
   float rough=saturate(s.rough-.47*wet-.04*patchMask);
   o.Smoothness=1-saturate(sqrt(rough*rough+variance));
   o.Metallic=.011;o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Standard"
}
