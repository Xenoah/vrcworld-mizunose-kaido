Shader "Hida/Canal lights"
{
    Properties
    {
        _Glow ("Glow", Range(0,3)) = 1
    }
    SubShader
    {
        Tags {"Queue"="Transparent+19" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True"}
        Blend One OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            // One combined mesh for the paper lights, soft halos and reflections.
            // UV0.xy: shape coordinates. UV1.xy: random phase and part.
            struct Input {
                float4 vertex:POSITION;
                float2 uv:TEXCOORD0;
                float2 style:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Interp {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float4 style:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half _Glow;
            Interp vert(Input v){
                Interp o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Interp,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float phase=v.style.x;
                float kind=v.style.y;
                // Drift into the centre of the road before clearing the roofs.
                // One shared phase for paper, flame, frame and water footprint.
                float seed=frac(phase*187.367);
                float t=frac(phase+_Time.y*(.018+seed*.0031));
                float fade=smoothstep(0,.049,t)*(1-smoothstep(.818,1,t));
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                float lift=(18.8+10.9*seed)*t*t*t+1.11*t+.032*sin(phase*19.42+_Time.y*1.1);
                float rising=smoothstep(.53,3.5,lift);
                float wind=smoothstep(6,23,lift);
                p.x+=.059*sin(phase*35+_Time.y*.61);
                p.z+=.155*sin(phase*17+_Time.y*.35);
                if(kind<2.5){
                    p.y+=lift;
                    p.x+=rising*(-2.31+.42*sin(phase*31+_Time.y*.52));
                    p.x+=wind*(-1.47+5.8*sin(phase*269+_Time.y*.084));
                    p.z+=wind*(1.87+3.29*sin(phase*123+_Time.y*.095));
                }
                if(kind>1.5&&kind<2.5) {
                    float3 cameraRight=UNITY_MATRIX_V[0].xyz;
                    float3 cameraUp=UNITY_MATRIX_V[1].xyz;
                    // A viewer on a crossing can stand close to the flame.
                    // Keep the halo from covering an entire eye at that range.
                    float eyeDistance=distance(p,_WorldSpaceCameraPos.xyz);
                    fade*=smoothstep(.09,.69,eyeDistance);
                    p+=(cameraRight*v.uv.x+cameraUp*v.uv.y)*((.51+.23*rising)*smoothstep(.06,1.16,eyeDistance));
                }
                if(kind>2.5)fade*=exp2(-2.57*max(lift,0));
                float distanceFactor=1-smoothstep(40,139,distance(p,_WorldSpaceCameraPos.xyz));
                o.style=float4(phase,kind,fade*distanceFactor,.921+.071*sin(phase*19+_Time.y*6.394));
                o.pos=UnityWorldToClipPos(p);o.uv=v.uv;
                return o;
            }
            half4 frag(Interp i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.uv;
                float k=i.style.y;
                float pulse=i.style.w*_Glow;
                half3 col;
                half a;
                float pixel=fwidth(uv.y);
                if(k<.5) {
                    half edge=pow(saturate(1-uv.y*uv.y),1.53);
                    half rib=1-.234*lerp(pow(abs(cos(uv.y*14.12)),12),.226,
                                        smoothstep(.055,.16,pixel));
                    half seam=smoothstep(.88,1,abs(uv.x))*(1-smoothstep(.085,.34,fwidth(uv.x)));
                    col=lerp(half3(.413,.094,.018),half3(1.37,.692,.188),edge)*rib*pulse*(1-.33*seam);
                    a=.961;
                } else if(k<1.5) {
                    col=half3(.091,.027,.009);a=.978;
                } else {
                    float radius=dot(uv,uv);
                    half glow=exp2(-radius*(k>2.5?3.3:6.58))*saturate(1-radius);
                    float ripple=sin(uv.y*49+_Time.y*4.77+i.style.x*9);
                    float glitter=k>2.5 ? .61+.38*ripple*(1-smoothstep(.022,.081,pixel)):1;
                    col=half3(.417,.165,.038)*glow*glitter*pulse;
                    a=glow*.046;
                }
                if(k<1.5)col*=a;
                return half4(col,a)*i.style.z;
            }
            ENDCG
        }
    }
    Fallback Off
}

