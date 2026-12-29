Shader "Hida/Valley surface"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        [Normal][NoScaleOffset] _BumpMap ("Tangent normal", 2D) = "bump" {}
        [NoScaleOffset] _ARH ("AO / roughness / height", 2D) = "white" {}
        [NoScaleOffset] _ShopContact ("Furniture footprint", 2D) = "white" {}
        _FloorWeight ("Floor contact", Range(0,1)) = 1
        _NormalStrength ("Detail strength", Range(0,1.5)) = .75
        _ParallaxDepth ("Relief in UV", Range(0,.016)) = .002
        _Variation ("Broad tonal variation", Range(0,1)) = .18
        _GroundMix ("Second ground frequency", Range(0,1)) = 0
        _Metal ("Metal fraction", Range(0,1)) = 0
        [HideInInspector] _SignCells ("Sign cells per axis", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Culling", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull [_Cull]
        CGPROGRAM
        #pragma target 3.5
        #pragma surface surf Standard fullforwardshadows addshadow vertex:shadeVertex
        #pragma shader_feature_local _ HIDA_PBR HIDA_SIGN
        #pragma shader_feature_local _ HIDA_FLOOR
        #include "UnityCG.cginc"

        sampler2D _MainTex, _BumpMap, _ARH;
        half _NormalStrength,_ParallaxDepth,_Variation,_GroundMix,_Metal;
        float4 _MainTex_TexelSize;
        #if defined(HIDA_FLOOR)
        sampler2D _ShopContact;
        half _FloorWeight;
        #endif
        float _SignCells;
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 viewDir;
            float4 color : COLOR;
            float facing : VFACE;
            half2 shelterTone;
        };
        void shadeVertex(inout appdata_full v,out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.shelterTone=half2(v.texcoord3.x,.5h);
            #if defined(HIDA_FLOOR)
            o.shelterTone=v.texcoord3.xy;
            #else
            #if defined(HIDA_PBR)
                // Slow weathering across adjacent panels. Never magnify fibre
                // ridges or tile joints into bands on a second 25 m scale.
                if(_GroundMix<.001h){
                    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                    float2 phase=float2(dot(p,float3(.731,.513,1.157)),
                                       dot(p,float3(-1.313,.937,.619)));
                    o.shelterTone.y+=dot(sin(phase),float2(.157,.113));
                }
            #endif
            #endif
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Mesh COLOR is authored as sRGB bytes, independent of TextureImporter.
            half3 tint=IN.color.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            tint=GammaToLinearSpace(tint);
            #endif
            half side=IN.facing>=0?1:-1;
            o.Alpha=1;
            o.Metallic=0;
            o.Smoothness=.238;
            o.Occlusion=1;
            o.Emission=half3(0,0,0);
            o.Normal=half3(0,0,side);
            #if defined(HIDA_PBR)
                float2 uv=IN.uv_MainTex;
                float dist=distance(_WorldSpaceCameraPos,IN.worldPos);
                // Keep the undistorted texture footprint across steep height changes.
                float2 dx=ddx(uv),dy=ddy(uv);
                float footprint=max(length(dx),length(dy));
                float relief=(1-smoothstep(2.4,11,dist))*
                    (1-smoothstep(_ParallaxDepth,3*_ParallaxDepth+.00001,footprint));
                half3 channels=tex2D(_ARH,uv).rgb;
                float2 corrected=uv;
                UNITY_BRANCH if(relief>.001)
                {
                    float3 tv=normalize(IN.viewDir+float3(0,0,.00001));
                    corrected+=tv.xy*(channels.b-.5)*_ParallaxDepth*relief/(.43+abs(tv.z));
                    // The corrected location drives occlusion and roughness too.
                    channels=tex2Dgrad(_ARH,corrected,dx,dy).rgb;
                }
                half3 albedo=tex2Dgrad(_MainTex,corrected,dx,dy).rgb;
                // Keep ground blending unchanged. Fade the already mip-filtered
                // fibre normal out before bypassing its fetch on distant facades.
                half normalWeight=_GroundMix>.001 ? 1 : 1-smoothstep(74,115,dist);
                half3 n=half3(0,0,1);
                UNITY_BRANCH if(normalWeight>0)
                    n=UnpackNormal(tex2Dgrad(_BumpMap,corrected,dx,dy));
                #if defined(HIDA_FLOOR)
                half wave=.5h;
                #else
                half wave=IN.shelterTone.y;
                #endif
                float2 macro=(IN.worldPos.xz+IN.worldPos.y*float2(.57,-.328))*.0391;
                float2 mdx=ddx(macro),mdy=ddy(macro);
                UNITY_BRANCH
                if(_GroundMix>.001)
                {
                    wave=tex2Dgrad(_ARH,macro+float2(.173,.627),mdx,mdy).b;
                    // A second, rotated sample breaks long lines of repeated soil.
                    float2x2 rot=float2x2(.8,-.6,.6,.8)*.413;
                    float2 rotated=mul(rot,corrected)+float2(.234,.579);
                    float2 rx=mul(rot,dx),ry=mul(rot,dy);
                    half mixWeight=_GroundMix*smoothstep(.22,.736,wave);
                    half3 large=tex2Dgrad(_MainTex,rotated,rx,ry).rgb;
                    half3 largeN=UnpackNormal(tex2Dgrad(_BumpMap,rotated,rx,ry));
                    half2 largeAR=tex2Dgrad(_ARH,rotated,rx,ry).rg;
                    channels.rg=lerp(channels.rg,largeAR,mixWeight);
                    largeN.xy=half2(.8*largeN.x+.6*largeN.y,-.6*largeN.x+.8*largeN.y);
                    albedo=lerp(albedo,large,mixWeight);
                    n=normalize(lerp(n,largeN,mixWeight));
                }
                half lift=1+(wave-.5)*_Variation;
                half distant=smoothstep(10,87,dist);
                // Vertex alpha 244..250 is a lightly burnished floor. Straw
                // remains 224, unmarked PBR surfaces remain 255.
                half polish=step(.945,IN.color.a)*saturate((254-IN.color.a*255)*.1);
                half strength=_NormalStrength*normalWeight*lerp(1,.24,distant)*(1-.24*polish);
                half3 detail=normalize(half3(n.xy*strength,max(.184,n.z)));
                // Derivative-based specular antialiasing for roofs and fibres.
                half3 nx=ddx(detail),ny=ddy(detail);
                half variance=min(.198,.24*(dot(nx,nx)+dot(ny,ny)));
                half baseRough=max(.165h,channels.g-.058h*polish*(1-distant));
                half rough=clamp(sqrt(baseRough*baseRough+variance),.165,1);
                half straw=1-step(.945,IN.color.a);
                o.Albedo=saturate(albedo*tint*lift*(1+.617*straw));
                o.Normal=half3(detail.xy,detail.z*side);
                o.Smoothness=(1-rough)*(1-distant*.31);
                o.Occlusion=lerp(.142+.103*polish,1,channels.r);
                o.Metallic=_Metal;
            #elif defined(HIDA_SIGN)
                // Mirror each price card within its own atlas cell on the back.
                // Preserve the original derivatives at the inset to avoid edge bleed.
                float2 uv=IN.uv_MainTex;
                float2 dx=ddx(uv),dy=ddy(uv);
                float cells=max(1.,_SignCells);
                float2 corner=min(floor(saturate(uv)*cells),cells-1)/cells;
                if(side<0){uv.x=2*corner.x+1/cells-uv.x;dx.x=-dx.x;dy.x=-dy.x;}
                float2 inset=min(.23/cells,max(.5*_MainTex_TexelSize.xy,abs(dx)+abs(dy)));
                uv=clamp(uv,corner+inset,corner+1/cells-inset);
                o.Albedo=tex2Dgrad(_MainTex,uv,dx,dy).rgb*tint;
                o.Smoothness=.193;
            #else
                // One solid material across all props. Alpha selects a response,
                // not transparency. The mesh writer duplicates colour per face.
                half code=IN.color.a;
                half glass=1-step(.228,code);
                half tin=step(.228,code)*(1-step(.444,code));
                half brass=step(.444,code)*(1-step(.674,code));
                half warm=step(.674,code)*(1-step(.89,code));
                o.Albedo=tint;
                o.Metallic=.132*glass+.597*tin+.871*brass;
                o.Smoothness=.231+.394*glass+.188*tin+.291*brass;
                // Trilight changes with the local switch, even when no probe
                // was baked. Restrict the warm night response to lamp and glass.
                half dusk=1-smoothstep(.06,.43,unity_AmbientSky.g);
                half occupancy=smoothstep(-.48,.64,sin(dot(IN.worldPos.xz,float2(.157,.281))));
                o.Emission=tint*warm*lerp(1.13,1.44,dusk)
                    +half3(.112,.047,.012)*glass*dusk*lerp(.112,1,occupancy);
            #endif
            // Diffuse accessibility is stored independently from albedo.
            #if defined(HIDA_FLOOR)
                // Projected static furniture only. The Standard direct pass
                // uses an unshadowed wash light, so attenuate it gently as well.
                half lost=(1.0h-tex2D(_ShopContact,IN.shelterTone.xy).r)*_FloorWeight;
                o.Occlusion *= (1.0h-.76h*lost)*(1.0h-.134h*frac(2*IN.shelterTone.y));
                o.Albedo *= 1.0h-.445h*lost;
                o.Smoothness *= 1.0h-.21h*lost;
            #else
                o.Occlusion *= 1.0h - saturate(IN.shelterTone.x);
            #endif
        }
        ENDCG
    }
    FallBack "Standard"
}

