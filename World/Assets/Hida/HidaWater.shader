Shader "Hida/Moving water"
{
    Properties
    {
        _Night ("Night", Range(0,1)) = 0
        _Weather ("River wind", 2D) = "gray" {}
        _Stars ("Northern sky", 2D) = "black" {}
        _SunDir ("Sun direction", Vector) = (.47,.62,-.72,0)
        _MoonDir ("Moon direction", Vector) = (-.02526,.48022,-.87679,0)
        _Flow ("Current toward -Z, metres/sec", Float) = .28
        _Wave ("Wave slope", Range(.001,.3)) = .056
        _Scale ("Ripple frequency", Float) = .127
        _Turbulence ("White water", Range(0,1)) = .12
        _Lake ("Lake", Range(0,1)) = 0
        [NoScaleOffset] _LakeHorizons ("Baked ridge and shoreline field", 2D) = "black" {}
        _Opacity ("Base opacity", Range(0,1)) = .8
    }
    SubShader
    {
        Tags {"Queue"="Transparent-42" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma shader_feature_local _ HIDA_LAKE_RIDGES
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Interp {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _Weather,_Stars;
            #if defined(HIDA_LAKE_RIDGES)
            sampler2D _LakeHorizons;
            // Bake layout is defined by Tools/ReflectionsV3/bake.py.
            // Wrap in azimuth (U), not in position. Bilinear sampling blends
            // azimuth and X simultaneously. Two reads interpolate Z.
            half4 LakeProfile(float2 lakeUV, float3 ray) {
                float2 cell=lakeUV*float2(28,20);
                float row=min(19.0,floor(cell.y));
                float angle=atan2(ray.x+1e-7,-ray.z)*.15915494309;
                float2 coord=float2(angle,(row*29+cell.x+.5)/993.0);
                half4 lo=tex2Dlod(_LakeHorizons,float4(coord,0,0));
                coord.y+=29.0/993.0;
                half4 hi=tex2Dlod(_LakeHorizons,float4(coord,0,0));
                return lerp(lo,hi,cell.y-row);
            }
            #endif
            float4 _SunDir,_MoonDir;
            float _Flow,_Wave,_Scale,_Turbulence,_Lake,_Opacity,_Night;
            Interp vert(Input v){
                Interp o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Interp,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Interp i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v=_WorldSpaceCameraPos.xyz-i.world;
                float distanceToEye=max(length(v),.01);v/=distanceToEye;
                float t=_Time.y;
                float2 p=i.world.xz;
                float2 moving=p+float2(.041*t,t*_Flow);
                float2 q=moving*_Scale;
                half4 a=tex2D(_Weather,q);
                float2 q2=float2(.796*q.x-.605*q.y,.605*q.x+.796*q.y);
                half4 b=tex2D(_Weather,1.75*q2+float2(.005*t,-.004*t));
                half4 broad=tex2D(_Weather,q*.179+float2(.41,.17));
                // Inverse-rotate the second octave's derivatives into XZ.
                half2 gb=b.gb-.5;
                half2 tilt=half2(.796*gb.x+.605*gb.y,-.605*gb.x+.796*gb.y);
                half2 gradient=(.5-a.gb)-tilt*.617+(.5-broad.gb)*.817;
                float atten=lerp(1,.263,smoothstep(11,161,distanceToEye));
                #if defined(HIDA_LAKE_RIDGES)
                float2 lakeUV=saturate((p+float2(170,500))/float2(416,304));
                float2 bankUV=(float2(.5,609.5)+lakeUV*float2(511,383))/float2(512,993);
                half4 shore=tex2Dlod(_LakeHorizons,float4(bankUV,0,0));
                float shoreMetres=shore.g*16.0;
                half shallow=1-smoothstep(.02,.71,shore.r);
                half shade=lerp(shore.b,shore.a,_Night);
                // Two oblique wind ripples, damped in the lee of the shore.
                // Reuse the existing wind field. No extra animated sampler.
                float2 heading=float2(.821,-.571);
                float sweep=dot(p,heading);
                float across=dot(p,float2(.571,.821));
                float phase=sweep*1.573+t*1.029+1.27*broad.r;
                float ripple=across*3.073-sweep*.432+t*1.43;
                half swell=sin(phase)*(1-smoothstep(.43,2.69,fwidth(phase)));
                half ruffle=sin(ripple)*(1-smoothstep(.43,2.69,fwidth(ripple)));
                gradient+=heading*.094*swell+float2(.571,.821)*.049*ruffle;
                float windGain=lerp(.64,1.13,smoothstep(.142,.791,broad.r));
                gradient*=windGain;
                atten*=lerp(.42,1.0,smoothstep(.26,7.2,shoreMetres))*(1-.22*shade);
                #endif
                float3 n=normalize(float3(gradient.x*_Wave*atten,1,gradient.y*_Wave*atten));
                float3 ray=reflect(-v,n);
                float f=1-saturate(dot(n,v));
                half fresnel=.067+.879*f*f*f*f*f;
                half horizon=exp2(-4.2*max(ray.y,0));
                half3 sky=lerp(half3(.135,.352,.562),half3(.773,.834,.858),horizon);
                half3 night=lerp(half3(.003,.005,.015),half3(.036,.048,.074),horizon);
                #if defined(HIDA_LAKE_RIDGES)
                // Sines of the outer ridge, nearer slopes, treetops and low
                // branches. Keep the outline stable under head movement.
                half4 bands=LakeProfile(lakeUV,ray);
                half ridge=max(bands.r,bands.g);
                half softness=clamp(.0058+.68*fwidth(ray.y)+.27*fwidth(ridge),.007,.047);
                half visibility=smoothstep(ridge-softness,ridge+softness,ray.y);
                #else
                // Preserve the Edition02 result when the lake bake is absent.
                half ridge=.273-.053*ray.z+.024*ray.x+.019*(broad.r-.5);
                half openSky=smoothstep(ridge-.115,ridge+.088,ray.y);
                half visibility=lerp(1,openSky,_Lake*_Night);
                night=lerp(half3(.004,.009,.017),night,visibility);
                #endif
                half3 mirror=night;
                UNITY_BRANCH if(_Night<.999) {
                    half4 probeSample=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,ray,2.1);
                    half3 probe=DecodeHDR(probeSample,unity_SpecCube0_HDR);
                    mirror=lerp(lerp(sky,probe,.61),night,_Night);
                }
                #if defined(HIDA_LAKE_RIDGES)
                half air=smoothstep(bands.g-softness,bands.g+softness,ray.y);
                half foliage=smoothstep(bands.a-softness,bands.a+softness,ray.y)
                    *(1-smoothstep(bands.b-softness,bands.b+softness,ray.y))
                    *smoothstep(.002,.024,bands.b-bands.a);
                half3 hills=lerp(half3(.068,.112,.086),half3(.004,.008,.017),_Night);
                half3 crest=lerp(half3(.228,.298,.334),half3(.009,.014,.030),_Night);
                half3 trees=lerp(half3(.024,.052,.032),half3(.0018,.0044,.009),_Night);
                // Reflection detail is for observers at the water's edge. Fade
                // out above the lake, before the separate cloud-sea layer.
                half lowEye=1-smoothstep(6.0,23.0,abs(v.y)*distanceToEye);
                half localView=lowEye*(1-smoothstep(40.0,96.0,distanceToEye));
                // Air in the reflected valley grows lighter toward the actual
                // crest. The opposite bank remains distinct in morning haze.
                half rise=saturate(ray.y/max(.075,ridge));
                half slopeAir=lerp(air,1,.18*lowEye*rise*rise);
                half3 silhouette=lerp(hills,crest,slopeAir)*lerp(.83,1.13,broad.r);
                mirror=lerp(silhouette,mirror,visibility);
                mirror=lerp(mirror,trees*(.71+.46*a.r),foliage);
                visibility*=1-foliage;
                half mist=.035*lowEye*(1-_Night)*smoothstep(.20,.86,fresnel);
                mirror=lerp(mirror,half3(.443,.535,.586),mist*(1-.55*foliage));
                #endif
                // Direction-space derivatives filter the reflected star atlas.
                // A fixed mip flickers on moving ripples and the distant shore.
                half star=0;
                #if defined(HIDA_LAKE_RIDGES)
                // Keep the swell and the broad wind, filtering only the two
                // micro-slope octaves for the subpixel stellar highlights.
                // Compute screen derivatives after filtering, before branching.
                float3 starRay=ray;
                UNITY_BRANCH if(_Night*localView>.001) {
                    float2 microSlope=((.5-a.gb)-tilt*.617)*windGain;
                    float2 starSlope=(gradient-.72*localView*microSlope)*_Wave*atten;
                    starRay=reflect(-v,normalize(float3(starSlope.x,1,starSlope.y)));
                }
                float2 skyUv=.5+.487*starRay.xz*rsqrt(1+max(0,starRay.y));
                #else
                float2 skyUv=.5+.487*ray.xz*rsqrt(1+max(0,ray.y));
                #endif
                float2 du=ddx(skyUv),dv=ddy(skyUv);
                UNITY_BRANCH if(_Night*_Lake>.001) {
                    half pin=tex2Dgrad(_Stars,skyUv,du,dv).r;
                    #if defined(HIDA_LAKE_RIDGES)
                    half shoulder=.98/(1+1.3*pin+2.5*max(0,pin-.15));
                    pin*=lerp(1.0,shoulder,localView);
                    #endif
                    star=pin*smoothstep(.015,.21,ray.y)*_Night*_Lake*visibility;
                }
                float sun=max(0,1-dot(normalize(_SunDir.xyz),ray));
                float moon=max(0,1-dot(normalize(_MoonDir.xyz),ray));
                half3 glitter=lerp(half3(1.45,1.19,.752)*(exp2(-1030*sun)+.21*exp2(-115*sun)),
                    half3(.291,.362,.516)*(exp2(-979*moon)+.168*exp2(-136*moon)),_Night);
                #if defined(HIDA_LAKE_RIDGES)
                // Both projected wind bands and their phase follow HidaSky.
                // Use explicit gradients before testing the baked horizon so
                // slopes, trees and high lookouts can skip both texture reads.
                float2 drift=float2(.00102,-.00039)*t;
                float2 cloudUV=ray.xz*(.157/(.117+max(0,ray.y)))+drift;
                float2 dx=ddx(cloudUV),dy=ddy(cloudUV);
                UNITY_BRANCH if(localView*visibility>.001) {
                    half co=tex2Dgrad(_Weather,cloudUV,dx,dy).r;
                    half fine=tex2Dgrad(_Weather,cloudUV*2.83-drift*.66,dx*2.83,dy*2.83).r;
                    // HidaSkyRig: _CloudCover is 0.463 by day and 0.234 at night.
                    half density=.779*co+.221*fine+.51*(lerp(.463,.234,_Night)-.5);
                    half cloud=smoothstep(.408,.61,density)*smoothstep(.009,.29,ray.y);
                    half veil=cloud*lerp(.953,.73,_Night)*localView;
                    half3 halo=lerp(half3(.133,.108,.074)*exp2(-8*sun),
                                    half3(.031,.042,.071)*exp2(-18*moon),_Night);
                    half3 vapor=lerp(half3(.650,.714,.751),half3(.027,.036,.060),_Night);
                    half3 reflectedSky=lerp(mirror+halo,vapor+halo*.52,cloud*lerp(.57,.46,_Night));
                    mirror=lerp(mirror,reflectedSky,visibility*localView);
                    star*=1-veil;
                    glitter*=1-.67*veil;
                }
                #endif
                half3 deep=lerp(half3(.026,.103,.108),half3(.014,.074,.091),_Lake);
                half3 body=deep*(.763+.531*broad.r);
                body=lerp(body,half3(.002,.009,.015),_Night);
                #if defined(HIDA_LAKE_RIDGES)
                // Transmit shallow water over the actual terrain and soften
                // shadows from the baked crown projections along the bank.
                half3 silt=lerp(half3(.116,.156,.102),half3(.005,.013,.017),_Night);
                body=lerp(body,silt*(.64+.52*a.r),shallow*.772);
                body*=1-.46*shade;
                visibility*=1-.82*shade;
                #endif
                half foam=smoothstep(.661,.806,(a.r+b.a+broad.r)*.333)*_Turbulence;
                half3 c=lerp(body,mirror,fresnel)+glitter*visibility+half3(.84,.922,1)*star*.615;
                c=lerp(c,lerp(half3(.722,.827,.868),half3(.051,.087,.104),_Night),foam);
                #if defined(HIDA_LAKE_RIDGES)
                // Broken shallow crests follow measured distance to the bank.
                // Filter them away as the pixel footprint exceeds one crest.
                float washPhase=shoreMetres*3.91+t*1.58+1.97*a.r;
                half wash=smoothstep(.57,.97,sin(washPhase))*(1-smoothstep(.46,2.91,fwidth(washPhase)));
                half sparkle=wash*(1-smoothstep(.25,3.3,shoreMetres))
                    *smoothstep(.23,.77,b.a)*(1-.74*shade);
                c+=lerp(half3(.17,.178,.146),half3(.009,.013,.019),_Night)*sparkle;
                #endif
                #if defined(UNITY_COLORSPACE_GAMMA)
                c=LinearToGammaSpace(c);
                #endif
                half4 result=half4(c,lerp(_Opacity,.995,saturate(fresnel+foam)));
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
    Fallback Off
}

