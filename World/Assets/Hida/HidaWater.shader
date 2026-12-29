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
                float3 n=normalize(float3(gradient.x*_Wave*atten,1,gradient.y*_Wave*atten));
                float3 ray=reflect(-v,n);
                float f=1-saturate(dot(n,v));
                half fresnel=.067+.879*f*f*f*f*f;
                half horizon=exp2(-4.2*max(ray.y,0));
                half3 sky=lerp(half3(.135,.352,.562),half3(.773,.834,.858),horizon);
                half3 night=lerp(half3(.003,.005,.015),half3(.036,.048,.074),horizon);
                // Below the surrounding ridge the lake reflects a dark bank,
                // not the open sky. Approximate the horizon at the pier with
                // a soft angular mask. No additional camera or cubemap.
                half ridge=.273-.053*ray.z+.024*ray.x+.019*(broad.r-.5);
                half openSky=smoothstep(ridge-.115,ridge+.088,ray.y);
                half visibility=lerp(1,openSky,_Lake*_Night);
                night=lerp(half3(.004,.009,.017),night,visibility);
                half3 mirror=night;
                UNITY_BRANCH if(_Night<.999) {
                    half4 probeSample=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,ray,2.1);
                    half3 probe=DecodeHDR(probeSample,unity_SpecCube0_HDR);
                    mirror=lerp(lerp(sky,probe,.61),night,_Night);
                }
                // Direction-space derivatives filter the reflected star atlas.
                // A fixed mip flickers on moving ripples and the distant shore.
                half star=0;
                float2 skyUv=.5+.487*ray.xz*rsqrt(1+max(0,ray.y));
                float2 du=ddx(skyUv),dv=ddy(skyUv);
                UNITY_BRANCH if(_Night*_Lake>.001) {
                    half pin=tex2Dgrad(_Stars,skyUv,du,dv).r;
                    star=pin*smoothstep(.015,.21,ray.y)*_Night*_Lake*visibility;
                }
                float sun=max(0,1-dot(normalize(_SunDir.xyz),ray));
                float moon=max(0,1-dot(normalize(_MoonDir.xyz),ray));
                half3 glitter=lerp(half3(1.45,1.19,.752)*(exp2(-1030*sun)+.21*exp2(-115*sun)),
                    half3(.291,.362,.516)*(exp2(-979*moon)+.168*exp2(-136*moon)),_Night);
                half3 deep=lerp(half3(.026,.103,.108),half3(.014,.074,.091),_Lake);
                half3 body=deep*(.763+.531*broad.r);
                body=lerp(body,half3(.002,.009,.015),_Night);
                half foam=smoothstep(.661,.806,(a.r+b.a+broad.r)*.333)*_Turbulence;
                half3 c=lerp(body,mirror,fresnel)+glitter*visibility+half3(.84,.922,1)*star*.615;
                c=lerp(c,lerp(half3(.722,.827,.868),half3(.051,.087,.104),_Night),foam);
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

