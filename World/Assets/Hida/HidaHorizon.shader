Shader "Hida/Forested horizon"
{
    Properties
    {
        [NoScaleOffset] _Weather ("Existing periodic forest detail", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Cull Back ZTest LEqual ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Weather;
            struct Input
            {
                float4 vertex : POSITION;
                float2 light : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Interp
            {
                float4 pos : SV_POSITION;
                float2 stand : TEXCOORD0;
                half3 air : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Interp vert(Input v)
            {
                Interp o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Interp,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                // The existing HidaLight switch updates fog colour at the same
                // time as the sky. Both linear and gamma values clear this band.
                half day=smoothstep(.19,.41,unity_FogColor.g);
                half exposure=lerp(v.light.y,v.light.x,day);
                float dist=distance(p,_WorldSpaceCameraPos);
                // Exponential visibility follows the valley fog (density .00091).
                // Lower slopes accumulate a shallow layer of morning moisture.
                half basin=1-smoothstep(17,239,p.y);
                float attenuation=max(.00122,unity_FogParams.y)*(.915+.229*basin);
                o.air=half3(exposure,day,exp2(-dist*attenuation));
                o.stand=(p.xz+p.y*float2(.132,-.083))*(1.0/197.0);
                return o;
            }
            half4 frag(Interp i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // One mip-filtered field shared with the existing cloud shader.
                // R selects mixed stands, A and GB give small crown highlights.
                half4 wood=tex2D(_Weather,i.stand)-.5h;
                half light=saturate(i.air.x+dot(wood,half4(.31,.077,-.067,.248)));
                half3 day=lerp(half3(.022,.047,.054),half3(.148,.207,.119),light);
                day+=wood.r*half3(.037,.029,-.013);
                half3 moon=lerp(half3(.0014,.0033,.0081),half3(.0073,.013,.023),light);
                half3 c=lerp(moon,day,i.air.y);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    c=LinearToGammaSpace(c);
                #endif
                return half4(lerp(unity_FogColor.rgb,c,i.air.z),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
