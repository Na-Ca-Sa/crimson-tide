Shader "Custom/PixelWater2D"
{
    Properties
    {
        _MainTex ("Texture (Khong can chon anh)", 2D) = "white" {}
        _PixelSize ("Pixel Size", Range(0, 32)) = 8
        _Speed ("Speed", Range(0.0, 2.0)) = 0.25
        _Scale ("Wave Scale", Range(0.5, 100.0)) = 4.0
        _Turbulence ("Turbulence", Range(0.0, 2.0)) = 0.4
        _DeepColor ("Deep Water Color", Color) = (0.14, 0.36, 0.62, 1)
        _ShallowColor ("Shallow Water Color", Color) = (0.24, 0.52, 0.78, 1)
        _FoamColor ("Foam Line Color", Color) = (0.78, 0.90, 0.98, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            float _PixelSize;
            float _Speed;
            float _Scale;
            float _Turbulence;
            float4 _DeepColor;
            float4 _ShallowColor;
            float4 _FoamColor;

            // Hàm tạo nhiễu ngẫu nhiên (Noise) cho vân nước
            float2 hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            float voronoi(float2 x, float timeOffset)
            {
                float2 n = floor(x);
                float2 f = frac(x);
                float m = 8.0;
                for (int j = -1; j <= 1; j++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2(float(i), float(j));
                        float2 o = hash2(n + g);
                        o = 0.5 + 0.5 * sin(timeOffset + 6.2831 * o);
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < m) m = d;
                    }
                }
                return sqrt(m);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Chia lưới UV thành các ô vuông lớn để tạo hiệu ứng Pixel Art
                float res = 256.0 / _PixelSize;
                float2 pixelUV = floor(i.uv * res) / res;

                float t = _Time.y * _Speed * 4.0;
                
                // Tạo độ uốn lượn (Turbulence)
                float2 warp = float2(
                    sin(pixelUV.y * _Scale * 2.0 + t),
                    cos(pixelUV.x * _Scale * 2.0 + t)
                ) * _Turbulence * 0.15;

                float2 uv = (pixelUV + warp) * _Scale;
                
                // Tính toán các vòng gợn sóng (Voronoi)
                float v1 = voronoi(uv + float2(t * 0.2, t * 0.1), t);
                float v2 = voronoi(uv * 1.5 - float2(t * 0.15, -t * 0.2), t * 0.8);
                float wave = lerp(v1, v2, 0.4);

                // Phân tầng màu sắc nước và viền bọt trắng
                fixed4 col = _DeepColor;
                if (wave > 0.45) col = _ShallowColor;
                if (wave > 0.68 && wave < 0.75) col = _FoamColor;

                return col;
            }
            ENDCG
        }
    }
}