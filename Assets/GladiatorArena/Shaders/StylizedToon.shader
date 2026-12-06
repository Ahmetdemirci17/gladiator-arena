Shader "GladiatorArena/StylizedToon"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.85, 0.72, 0.55, 1)
        _ShadowColor("Shadow Tint", Color) = (0.48, 0.45, 0.56, 1)
        _MidThreshold("Mid Band Threshold", Range(-0.5, 0.9)) = 0.42
        _ShadowThreshold("Shadow Band Threshold", Range(-0.5, 0.8)) = 0.06
        _RampSmooth("Band Smoothness", Range(0.005, 0.12)) = 0.035

        _SpecColor("Specular Color", Color) = (1, 0.95, 0.82, 1)
        _SpecStrength("Specular Strength", Range(0, 1)) = 0.0
        _SpecSize("Specular Size", Range(0.5, 0.995)) = 0.92

        _RimColor("Rim Color", Color) = (1, 0.92, 0.74, 1)
        _RimStrength("Rim Strength", Range(0, 1)) = 0.26
        _RimPower("Rim Power", Range(1.5, 8.0)) = 3.6

        _SubsurfaceColor("Subsurface Warmth", Color) = (0.84, 0.35, 0.24, 1)
        _SubsurfaceStrength("Subsurface Strength", Range(0, 1)) = 0.0
        _UseVertexColor("Use Vertex Color", Range(0, 1)) = 0.0

        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 0)

        _FlatShading("Flat Facet Shading", Range(0, 1)) = 0.0
        _OutlineColor("Outline Color", Color) = (0.17, 0.145, 0.137, 1)
        _OutlineWidth("Outline Width", Range(0, 0.04)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowColor;
                half _MidThreshold;
                half _ShadowThreshold;
                half _RampSmooth;
                half4 _SpecColor;
                half _SpecStrength;
                half _SpecSize;
                half4 _RimColor;
                half _RimStrength;
                half _RimPower;
                half4 _SubsurfaceColor;
                half _SubsurfaceStrength;
                half _UseVertexColor;
                half4 _EmissionColor;
                half _FlatShading;
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
                half4  color      : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.color = half4(IN.color);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                half3 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                half3 vCol = lerp(half3(1.0h, 1.0h, 1.0h), max(IN.color.rgb, half3(0.05h, 0.05h, 0.05h)), _UseVertexColor);
                half3 albedo = texCol * _BaseColor.rgb * vCol;

                float3 smoothN = length(IN.normalWS) > 0.0001 ? normalize(IN.normalWS) : float3(0, 1, 0);
                float3 rawFlat = cross(ddy(IN.positionWS), ddx(IN.positionWS));
                float3 flatN = dot(rawFlat, rawFlat) > 1e-10 ? normalize(rawFlat) : smoothN;
                if (dot(flatN, smoothN) < 0.0)
                    flatN = -flatN;
                float3 normalWS = normalize(lerp(smoothN, flatN, _FlatShading));
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndl = dot(normalWS, mainLight.direction);
                half shadowAtten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                // Hand-painted stylized heroic shading: crisp painterly light wrap + warm terracotta subsurface terminator + sculpted shadows
                half wrapNdl = saturate((ndl + 0.22h) / 1.22h);
                half shadowMask = saturate(shadowAtten * 0.86h + 0.14h);
                half direct = smoothstep(0.04h, 0.94h, pow(wrapNdl, 1.14h)) * shadowMask;

                half3 shadowTint = albedo * (_ShadowColor.rgb * 0.78h);
                half3 litTint = albedo * clamp(mainLight.color, half3(0.86h, 0.85h, 0.82h), half3(1.12h, 1.08h, 1.00h)) * 1.10h;
                half3 color = lerp(shadowTint, litTint, direct);

                // Warm painted subsurface scatter glow right along the skin shadow terminator (Warcraft hand-painted feel!)
                if (_SubsurfaceStrength > 0.001h)
                {
                    half term = exp(-pow((ndl - 0.06h) * 2.8h, 2.0h)) * shadowMask;
                    color += _SubsurfaceColor.rgb * albedo * (term * _SubsurfaceStrength);
                }

                // Hemisphere sky fill + warm sand ground bounce
                half skyUp = saturate(normalWS.y * 0.5h + 0.5h);
                half groundDown = saturate(-normalWS.y);
                color += SampleSH(normalWS) * albedo * 0.06h + skyUp * albedo * 0.09h;
                color += groundDown * albedo * half3(0.22h, 0.16h, 0.11h);

                // Dual-lobe specular: broad satin muscle/leather sheen + crisp hammered steel glint!
                if (_SpecStrength > 0.001h)
                {
                    float3 halfVec = normalize(mainLight.direction + viewDirWS);
                    half ndh = saturate(dot(normalWS, halfVec));
                    half broadSpec = pow(ndh, 14.0h) * 0.32h;
                    half tightSpec = pow(ndh, 42.0h) * 1.15h;
                    half spec = (broadSpec + tightSpec) * direct * _SpecStrength;
                    color += _SpecColor.rgb * spec;
                }

                // Soft sunlit Fresnel rim light defining crisp heroic muscular silhouettes
                if (_RimStrength > 0.001h)
                {
                    half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower);
                    half rimMask = fresnel * saturate(ndl * 0.55h + 0.45h) * shadowMask;
                    color += _RimColor.rgb * (rimMask * _RimStrength);
                }

                color += _EmissionColor.rgb;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        // URP Shadow Caster Pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.positionCS = posCS;
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // URP DepthOnly Pass
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
