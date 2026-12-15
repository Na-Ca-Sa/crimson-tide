Shader "Hidden/LightMaskVisibility"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Distances ("Obstacle distances", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Distances;
            float4 _Distances_TexelSize;
            float4x4 _UVToOffset;
            float4 _SourceRect;
            float _InnerRadius;

            float4 frag(v2f_img i) : SV_Target
            {
                float2 offset = mul(_UVToOffset, float4(i.uv, 0, 1)).xy;
                float angle = atan2(offset.y, offset.x) / (2 * UNITY_PI);
                // Use the nearer of the two rays bracketing this pixel at wall edges.
                float stepUV = _Distances_TexelSize.x;
                float u = (floor(angle / stepUV) + 0.5) * stepUV;
                float limit = min(tex2D(_Distances, float2(u, 0.5)).r,
                                  tex2D(_Distances, float2(u + stepUV, 0.5)).r);
                float visible = step(length(offset), limit);
                float4 color = tex2D(_MainTex, _SourceRect.xy + i.uv * _SourceRect.zw);
                if (_InnerRadius >= 0)
                    color.a *= 1 - smoothstep(_InnerRadius, 1, length(i.uv * 2 - 1));
                return color * visible;
            }
            ENDCG
        }
    }
}
