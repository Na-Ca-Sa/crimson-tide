Shader "Hidden/RoofComposite"
{
    Properties
    {
        _MainTex ("Previous sections", 2D) = "black" {}
        _Tile ("Roof section", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Tile;
            float4x4 _ToTile;
            float4 _Tint;

            float4 frag(v2f_img i) : SV_Target
            {
                float4 below = tex2D(_MainTex, i.uv);
                float2 uv = mul(_ToTile, float4(i.uv, 0, 1)).xy;
                float4 tile = tex2D(_Tile, uv) * _Tint;
                if (any(uv < 0) || any(uv >= 1)) return below;
                // Sprite-Lit expects straight alpha after compositing.
                float remaining = below.a * (1 - tile.a);
                float alpha = tile.a + remaining;
                float3 rgb = (tile.rgb * tile.a + below.rgb * remaining) / max(alpha, 0.00001);
                return float4(rgb, alpha);
            }
            ENDCG
        }
    }
}
