Shader "Crimson Tide/Shore Swash"
{
    Properties
    {
        [NoScaleOffset] _SeaDepth ("Approved sea depth", 2D) = "white" {}
        [NoScaleOffset] _ShoreDistance ("Signed shoreline distance", 2D) = "black" {}
        [NoScaleOffset] _SurfaceDetail ("Sea surface detail", 2D) = "gray" {}
        _DepthOrigin ("Depth origin", Vector) = (0, 0, 0, 0)
        _DepthScale ("Depth scale", Float) = 1
        _ShoreBounds ("Shore origin XY and inverse extent ZW", Vector) = (0, 0, 1, 1)
        _ShoalColor ("Run-up water tint", Color) = (0.16, 0.25, 0.229, 1)
        _WaterColor ("Inner surf water tint", Color) = (0.11, 0.235, 0.255, 1)
        _FoamColor ("Water edge foam tint and strength", Color) = (0.68, 0.72, 0.68, 0.27)
        _WetSandColor ("Receding water stain tint and strength", Color) = (0.20, 0.20, 0.16, 0.19)
        _RunUp ("Landward travel (world units)", Range(0, 1.8)) = 1.35
        _Period ("Wave period (seconds)", Range(2, 7)) = 3.6
        _RunUpFraction ("Part of cycle spent advancing", Range(0.2, 0.55)) = 0.36
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SeaDepth);
            SAMPLER(sampler_SeaDepth);
            TEXTURE2D(_ShoreDistance);
            SAMPLER(sampler_ShoreDistance);
            TEXTURE2D(_SurfaceDetail);
            SAMPLER(sampler_SurfaceDetail);

            CBUFFER_START(UnityPerMaterial)
                float4 _DepthOrigin;
                float4 _ShoreBounds;
                float4 _ShoalColor;
                float4 _WaterColor;
                float4 _FoamColor;
                float4 _WetSandColor;
                float _DepthScale;
                float _RunUp;
                float _Period;
                float _RunUpFraction;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldXY : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.worldXY = world.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.worldXY;
                float2 shoreUV = (p - _ShoreBounds.xy) * _ShoreBounds.zw;
                float2 packed = SAMPLE_TEXTURE2D(_ShoreDistance, sampler_ShoreDistance, shoreUV).rg;
                float distance = dot(packed, float2(65280.0, 255.0)) * (12.0 / 65535.0) - 4.0;
                clip(min(distance + 2.1, 5.7 - distance));

                float t = _Time.y;
                float rhythm = 0.083 * sin(dot(p, float2(0.076, 0.049)))
                             + 0.027 * sin(dot(p, float2(-0.17, 0.19)));
                float phase = frac(t / _Period + rhythm);
                float rise = smoothstep(0.05, _RunUpFraction, phase);
                float retreat = 1.0 - smoothstep(_RunUpFraction, 0.94, phase);
                float shape = 0.89 + 0.09 * sin(dot(p, float2(0.38, 0.35)))
                                   + 0.05 * sin(dot(p, float2(-1.3, 0.65)));
                float furthest = _RunUp * shape;
                float waterLine = -0.12 - furthest * rise * retreat;
                float behindEdge = distance - waterLine;

                float offshoreBlend = 1.0 - smoothstep(1.55, 5.7, distance);
                float waterCoverage = smoothstep(-0.045, 0.135, behindEdge) * offshoreBlend * 0.94;
                float depth = SAMPLE_TEXTURE2D(_SeaDepth, sampler_SeaDepth,
                    (p - _DepthOrigin.xy) * _DepthScale).r;
                float detail = SAMPLE_TEXTURE2D(_SurfaceDetail, sampler_SurfaceDetail,
                    p * float2(0.112, 0.16) + float2(0.018, -0.009) * t).a;
                half3 waterColor = lerp(_ShoalColor.rgb, _WaterColor.rgb,
                    smoothstep(0.0, 0.74, saturate(distance) * depth + smoothstep(0.05, 2.1, distance) * 0.44));
                waterColor *= 0.89 + 0.18 * detail + 0.08 * sin(dot(p, float2(0.59, 0.71)) + t * 1.2);

                float brokenShape = 0.34 * detail
                    + 0.38 * (0.5 + 0.5 * sin(dot(p, float2(1.93, -1.41)) + t * 0.25))
                    + 0.28 * (0.5 + 0.5 * sin(dot(p, float2(4.26, 3.35))));
                float foamBreakup = smoothstep(0.37, 0.76, brokenShape);
                float movingFoam = smoothstep(0.005, 0.09, behindEdge)
                                 * (1.0 - smoothstep(0.11, lerp(0.18, 0.36, foamBreakup), behindEdge));
                float foamLife = smoothstep(0.09, 0.25, phase) * (1.0 - smoothstep(0.49, 0.77, phase));
                waterColor = lerp(waterColor, _FoamColor.rgb, movingFoam * foamBreakup * foamLife * _FoamColor.a);

                float wetFade = smoothstep(_RunUpFraction, _RunUpFraction + 0.10, phase)
                              * (1.0 - smoothstep(0.69, 0.99, phase));
                float wet = smoothstep(-0.17, 0.16, distance + furthest + 0.12)
                          * (1.0 - smoothstep(-0.12, 0.0, distance))
                          * (1.0 - smoothstep(-0.12, 0.015, behindEdge)) * wetFade * _WetSandColor.a;
                return half4(waterColor * waterCoverage + _WetSandColor.rgb * wet * (1.0 - waterCoverage),
                    waterCoverage + wet * (1.0 - waterCoverage));
            }
            ENDHLSL
        }
    }
}
