// Filtro retro de «La Última Mentira»: posterizado + tramado Bayer 4x4 + sepia + viñeta.
Shader "LUM/PantallaRetro"
{
    Properties
    {
        [PerRendererData] _MainTex ("Imagen", 2D) = "white" {}
        _Niveles ("Niveles de color", Float) = 14
        _Dither ("Tramado", Range(0, 2)) = 0.75
        _Tinte ("Tinte", Color) = (1, 0.86, 0.74, 1)
        _Saturacion ("Saturación", Range(0, 1.5)) = 0.6
        _Brillo ("Brillo", Float) = 2.1
        _Contraste ("Contraste", Float) = 1.12
        _Vineta ("Viñeta", Range(0, 2)) = 0.7
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "False" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Niveles, _Dither, _Saturacion, _Brillo, _Contraste, _Vineta;
            float4 _Tinte;

            static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 col = tex2D(_MainTex, i.uv).rgb * _Brillo;
                float lum = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(lum.xxx, col, _Saturacion) * _Tinte.rgb;
                col = (col - 0.5) * _Contraste + 0.5;
                float2 d = i.uv - 0.5;
                col *= saturate(1.0 - dot(d, d) * _Vineta * 1.6);

                float2 px = floor(i.uv * _MainTex_TexelSize.zw);
                int idx = (int)fmod(px.x, 4.0) + (int)fmod(px.y, 4.0) * 4;
                float t = (bayer[idx] / 16.0 - 0.5) * _Dither;
                col = floor(saturate(col) * _Niveles + 0.5 + t) / _Niveles;
                return float4(saturate(col), 1);
            }
            ENDCG
        }
    }
}
