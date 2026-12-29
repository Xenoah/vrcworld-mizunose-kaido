Shader "Hida/Cloud sea"
{
    Properties
    {
        _Night ("Night", Range(0,1))=0
        _Weather ("Wind field", 2D)="gray" {}
        _Threshold ("Cloud base", Float)=43
    }
    SubShader
    {
        Tags {"Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True"}
        ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input {
                float4 vertex:POSITION;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Interp {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float2 uv:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _Weather;
            float _Threshold,_Night;
            Interp vert(Input v) {
                Interp o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Interp,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.world.y+=sin(_Time.y*.079+o.world.x*.045+o.world.z*.029)*1.473;
                o.pos=UnityWorldToClipPos(o.world);
                o.uv=v.uv;
                return o;
            }
            half4 frag(Interp i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 viewer=_WorldSpaceCameraPos.xyz;
                float alt=smoothstep(_Threshold-2,_Threshold+29,viewer.y);
                float clearance=smoothstep(-7,17,viewer.y-i.world.y);
                float edge=1-smoothstep(.35,1,dot(i.uv,i.uv));
                float dist=distance(viewer,i.world);
                float falloff=smoothstep(13,65,dist)*(1-smoothstep(443,693,dist));
                float2 uv=i.world.xz*.00327+_Time.y*float2(.00097,-.00041);
                half4 broad=tex2D(_Weather,uv);
                half detail=tex2D(_Weather,uv*3.29+_Time.y*.00022).r;
                half light=tex2D(_Weather,uv+float2(.019,-.027)).r;
                half cloud=smoothstep(.318,.592,.74*broad.r+.26*detail);
                half density=cloud*edge*alt*clearance*falloff;
                half relief=saturate(.438+3.41*(broad.r-light)+.508*(detail-.377)+.019*(i.world.y-55));
                half3 mid=lerp(half3(.414,.518,.633),half3(.009,.015,.033),_Night);
                half3 high=lerp(half3(.973,.967,.946),half3(.098,.133,.209),_Night);
                half3 c=lerp(mid,high,relief);
                #if defined(UNITY_COLORSPACE_GAMMA)
                c=LinearToGammaSpace(c);
                #endif
                // Keep the lake legible through thin morning mist. The deeper
                // nocturnal cloud bank lies below the same lookout.
                return half4(c,density*lerp(.157,.849,_Night));
            }
            ENDCG
        }
    }
    Fallback Off
}

