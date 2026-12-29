Shader "Hida/Valley sky"
{
    Properties
    {
        _Night ("Night", Range(0,1)) = 0
        _Weather ("Wind field", 2D) = "gray" {}
        _Stars ("Northern sky", 2D) = "black" {}
        _SunDir ("Sun direction", Vector) = (.47,.62,-.72,0)
        _MoonDir ("Moon direction", Vector) = (-.02526,.48022,-.87679,0)
        _CloudCover ("Cloud cover", Range(0,1)) = .49
        _Exposure ("Exposure", Range(.1,2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Interp {
                float4 pos:SV_POSITION;
                float3 ray:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _Weather, _Stars;
            float4 _SunDir,_MoonDir;
            half _Night,_Exposure,_CloudCover;
            Interp vert(Input v) {
                Interp o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Interp,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.ray=mul((float3x3)unity_ObjectToWorld,v.vertex.xyz);
                return o;
            }
            half4 frag(Interp i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d=normalize(i.ray);
                float3 sun=normalize(_SunDir.xyz), moon=normalize(_MoonDir.xyz);
                float ds=max(0,1-dot(d,sun)),dm=max(0,1-dot(d,moon));
                float elev=max(d.y,0);
                half air=exp2(-4.5*elev);
                half3 horizon=lerp(half3(.775,.845,.863),half3(.023,.037,.067),_Night);
                half3 zenith=lerp(half3(.079,.243,.471),half3(.0018,.004,.013),_Night);
                half3 c=lerp(zenith,horizon,air);
                c+=lerp(half3(.219,.173,.121)*exp2(-8*ds),half3(.035,.047,.079)*exp2(-18*dm),_Night);
                // Lambert azimuthal equal-area projection. The same star atlas
                // drives reflection rays on the reservoir without a polar seam.
                float2 skyUv=.5+.487*d.xz*rsqrt(1+elev);
                half stars=tex2D(_Stars,skyUv).r;
                // Keep the brightest pinpoints. Suppress enlarged dim wings.
                stars*=lerp(.194,.873,smoothstep(.031,.645,stars));
                half dust=tex2D(_Weather,skyUv*1.67+float2(.153,.413)).r;
                float belt=dot(d,normalize(float3(.71,.19,-.68)));
                half milky=exp2(-49*belt*belt)*saturate((dust-.27)*2.2);
                half skyVisible=smoothstep(.009,.29,d.y);
                c+=(half3(.007,.009,.019)*milky+stars*lerp(half3(1.61,1.48,1.29),half3(1.28,1.45,1.74),dust))*_Night*skyVisible;
                float discS=1-smoothstep(.000019,.000036,ds);
                float discM=1-smoothstep(.000029,.000054,dm);
                half lunar=tex2D(_Weather,d.xz*6.7).a;
                c+=(1-_Night)*half3(1,.848,.602)*(discS*8+exp2(-1180*ds)*.931+exp2(-80*ds)*.17);
                c+=_Night*half3(.82,.877,1)*(discM*(.713+.392*lunar)+.103*exp2(-826*dm));
                // Two drifting frequency bands, with a short sample toward
                // the principal light for silver lining and directional relief.
                float2 uv=d.xz/(.117+elev)*.157;
                float2 drift=float2(.00102,-.00039)*_Time.y;
                uv+=drift;
                float2 lightOffset=lerp(sun.xz,moon.xz,_Night)*.012;
                half n=tex2D(_Weather,uv).r;
                half fine=tex2D(_Weather,uv*2.83-drift*.66).r;
                half shade=tex2D(_Weather,uv+lightOffset).r;
                half cover=smoothstep(.408,.61,n*.779+fine*.221+(_CloudCover-.5)*.51);
                half detail=saturate(.57+(n-shade)*3.9-.24*cover);
                half3 lit=lerp(half3(1.06,1.015,.962),half3(.052,.065,.105),_Night);
                half3 low=lerp(half3(.414,.529,.622),half3(.012,.018,.033),_Night);
                half3 vapor=lerp(low,lit,detail);
                vapor+=lerp(.31*exp2(-12*ds),.059*exp2(-11*dm),_Night);
                c=lerp(c,vapor,cover*skyVisible*lerp(.953,.73,_Night));
                c=lerp(horizon*.73,c,smoothstep(-.235,.005,d.y));
                #if defined(UNITY_COLORSPACE_GAMMA)
                c=LinearToGammaSpace(c);
                #endif
                return half4(c*_Exposure,1);
            }
            ENDCG
        }
    }
    Fallback Off
}

