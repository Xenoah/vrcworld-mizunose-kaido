Shader "Hida/Valley foliage"
{
    Properties
    {
        _MainTex ("Foliage cutout", 2D) = "white" {}
        _Cutoff ("Alpha threshold", Range(.15,.85)) = .426
        [HideInInspector] _LeafCells ("Twig atlas cells per axis", Float) = 1
        _Wind ("Sway, metres", Range(0,.2)) = .048
        _Scatter ("Leaf transmission", Range(0,.65)) = .19
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" "DisableBatching"="True" }
        LOD 250
        Cull Off
        ZWrite On
        AlphaToMask On
        CGPROGRAM
        #pragma target 3.5
        #pragma surface surf Standard vertex:vert alphatest:_Cutoff addshadow fullforwardshadows keepalpha
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        half _Wind,_Scatter;
        float _LeafCells;
        float bladeHeight(float v) {
            // Atlas V starts at the root of each twig, independent of its row.
            return _LeafCells>1.5 ? saturate((frac(v*_LeafCells)-.045)*1.07) : saturate(v);
        }
        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
            float3 worldPos;
        };
        void vert(inout appdata_full v)
        {
            float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
            half h=bladeHeight(v.texcoord.y);
            float phase=dot(p.xz,float2(.187,.129));
            float sway=sin(phase+_Time.y*1.137)+.324*sin(.61*phase+_Time.y*2.09);
            float3 wind=float3(1,.042,.381)*sway*_Wind*h*h;
            v.vertex.xyz+=mul((float3x3)unity_WorldToObject,wind);
            // Crossed cards share an upward-biased lighting normal. This avoids
            // a hard seam when the sun moves from one side of a crown to another.
            float3 canopy=normalize(float3(.183*sin(phase),.839+.126*h,.23*cos(phase)));
            v.normal=normalize(mul(canopy,(float3x3)unity_ObjectToWorld));
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half4 c=tex2D(_MainTex,IN.uv_MainTex);
            // The generated cutout shadow pass uses the same threshold as colour.
            // Keep the source alpha for MSAA alpha-to-coverage and mip preservation.
            half3 tint=IN.color.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            tint=GammaToLinearSpace(tint);
            #endif
            half top=bladeHeight(IN.uv_MainTex.y);
            half variation=.949+.091*sin(dot(IN.worldPos.xz,float2(.313,.191)));
            half3 leaf=c.rgb*tint*variation*lerp(.738,1.076,top);
            o.Albedo=leaf;
            o.Smoothness=.099;
            o.Metallic=0;
            o.Occlusion=lerp(.591,.992,top);
            // Ambient-driven transmission stays subdued after sunset.
            o.Emission=leaf*max(half3(0,0,0),UNITY_LIGHTMODEL_AMBIENT.rgb)*_Scatter;
            // Follow the importer coverage threshold while restoring the
            // edge transition of a single pixel on distant cutout leaves.
            o.Alpha=saturate(.42+(c.a-.42)/max(fwidth(c.a),.115));
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}

