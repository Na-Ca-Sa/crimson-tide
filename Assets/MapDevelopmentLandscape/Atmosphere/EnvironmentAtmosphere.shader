Shader "Crimson Tide/Environment Atmosphere"
{
    Properties
    {
        _MistTint ("Mist tint", Color) = (0.52, 0.59, 0.63, 1)
        _ShadeTint ("Ground shade tint", Color) = (0.07, 0.10, 0.12, 1)
        _ForestDensity ("Forest mist", Range(0, 0.35)) = 0.13
        _MarshDensity ("Marsh mist", Range(0, 0.35)) = 0.19
        _PondDensity ("Pond mist", Range(0, 0.35)) = 0.10
        _ShadeDensity ("Ground shade", Range(0, 0.35)) = 0.15
        _DriftSpeed ("Mist drift", Range(0, 0.5)) = 0.10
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

            CBUFFER_START(UnityPerMaterial)
                float4 _MistTint;
                float4 _ShadeTint;
                float _ForestDensity;
                float _MarshDensity;
                float _PondDensity;
                float _ShadeDensity;
                float _DriftSpeed;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 localUV : TEXCOORD0;
                float2 kindWeight : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldXY : TEXCOORD0;
                float2 localUV : TEXCOORD1;
                float2 kindWeight : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.worldXY = world.xy;
                output.localUV = input.localUV;
                output.kindWeight = input.kindWeight;
                return output;
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f *= f * (3.0 - 2.0 * f);
                float2 baseDot = float2(64.917, 13.479);
                float x = dot(cell, baseDot);
                float4 v = frac(sin(x + float4(0.0, baseDot.x, baseDot.y, baseDot.x + baseDot.y)) * 4375.717);
                return lerp(lerp(v.x, v.y, f.x), lerp(v.z, v.w, f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 q = input.localUV * 2.0 - 1.0;
                float edge = 1.0 - smoothstep(0.20, 0.99, length(q));
                float kind = input.kindWeight.x;
                float weight = input.kindWeight.y;
                if (kind < 0.5)
                {
                    float shade = edge * weight * _ShadeDensity;
                    return half4(_ShadeTint.rgb * shade, shade);
                }

                float time = _Time.y * _DriftSpeed;
                float2 p = input.worldXY * float2(0.12, 0.23) - float2(time, time * 0.26);
                float broads = Noise(p);
                float fine = Noise(p * 2.17 + float2(3.2, 8.1));
                float cloud = smoothstep(0.28, 0.83, broads * 0.76 + fine * 0.24);
                float density = kind < 1.5 ? _ForestDensity : kind < 2.5 ? _MarshDensity : _PondDensity;
                float alpha = edge * cloud * weight * density;
                return half4(_MistTint.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
