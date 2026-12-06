Shader "GladiatorArena/StylizedSky"
{
    Properties
    {
        _TopColor("Sky Top Color", Color) = (0.24, 0.49, 0.76, 1)
        _HorizonColor("Horizon Color", Color) = (0.95, 0.83, 0.65, 1)
        _GroundColor("Ground Color", Color) = (0.52, 0.39, 0.28, 1)
        _SunColor("Sun Disc Color", Color) = (1.0, 0.96, 0.82, 1)
        _SunSize("Sun Disc Size", Range(0.01, 0.15)) = 0.055
        _CloudColor("Stylized Cloud Color", Color) = (0.98, 0.93, 0.84, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                half _SunSize;
                half4 _CloudColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirWS);
                half y = dir.y;

                // Smooth stylized 3-stop painterly sky gradient
                half skyT = pow(saturate(y), 0.55h);
                half groundT = saturate(-y * 3.5h);
                half3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, skyT);
                col = lerp(col, _GroundColor.rgb, groundT);

                // Soft stylized horizontal cloud bands near the upper horizon
                if (y > 0.04h)
                {
                    float2 cloudUV = dir.xz / (dir.y + 0.35);
                    float wave1 = sin(cloudUV.x * 2.1 + 0.7) * cos(cloudUV.y * 1.6 - 0.4);
                    float wave2 = sin(cloudUV.x * 4.3 - cloudUV.y * 2.9);
                    float cloudVal = wave1 * 0.65 + wave2 * 0.35;
                    half cloudBand = smoothstep(0.42, 0.52, cloudVal) * smoothstep(0.05h, 0.22h, y) * smoothstep(0.75h, 0.28h, y);
                    col = lerp(col, _CloudColor.rgb, cloudBand * 0.42h);
                }

                // Stylized crisp sun disc + warm glow halo aligned with main directional sun
                float3 sunDir = normalize(_MainLightPosition.xyz);
                float sunDot = dot(dir, sunDir);
                half sunDisc = smoothstep(1.0 - _SunSize * _SunSize, 1.0 - _SunSize * _SunSize * 0.55, sunDot);
                half sunHalo = pow(saturate(sunDot), 18.0h) * 0.35h;
                col += _SunColor.rgb * (sunHalo + sunDisc * 1.15h);

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
