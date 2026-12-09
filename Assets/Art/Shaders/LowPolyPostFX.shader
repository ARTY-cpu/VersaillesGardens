// Lightweight Built-in RP post-processing shader (WebGL 2.0 safe):
// ACES Filmic Tonemapping + subtle single-pass Bloom + warm Color Grading + gentle Vignette.
Shader "Hidden/Versailles/PostFX"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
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

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            float _Exposure;
            float _BloomThreshold;
            float _BloomIntensity;
            float _Saturation;
            float _Contrast;
            float _Vignette;
            float _Warmth;

            // Narkowicz ACES Filmic approximation
            float3 ACESFilm(float3 x)
            {
                const float a = 2.51;
                const float b = 0.03;
                const float c = 2.43;
                const float d = 0.59;
                const float e = 0.14;
                return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
            }

            float3 BrightPass(float3 c)
            {
                float lum = dot(c, float3(0.2126, 0.7152, 0.0722));
                float soft = smoothstep(_BloomThreshold * 0.75, _BloomThreshold * 1.45, lum);
                return c * soft;
            }

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float3 col = tex2D(_MainTex, uv).rgb;

                // Lightweight 8-tap wide radial bloom (great perf on WebGL, zero extra render targets)
                if (_BloomIntensity > 0.001)
                {
                    float2 px = _MainTex_TexelSize.xy;
                    float3 bloom = 0;
                    bloom += BrightPass(tex2D(_MainTex, uv + float2( 2.0,  0.0) * px).rgb);
                    bloom += BrightPass(tex2D(_MainTex, uv + float2(-2.0,  0.0) * px).rgb);
                    bloom += BrightPass(tex2D(_MainTex, uv + float2( 0.0,  2.0) * px).rgb);
                    bloom += BrightPass(tex2D(_MainTex, uv + float2( 0.0, -2.0) * px).rgb);
                    bloom += BrightPass(tex2D(_MainTex, uv + float2( 4.0,  4.0) * px).rgb) * 0.75;
                    bloom += BrightPass(tex2D(_MainTex, uv + float2(-4.0,  4.0) * px).rgb) * 0.75;
                    bloom += BrightPass(tex2D(_MainTex, uv + float2( 4.0, -4.0) * px).rgb) * 0.75;
                    bloom += BrightPass(tex2D(_MainTex, uv + float2(-4.0, -4.0) * px).rgb) * 0.75;
                    col += (bloom / 7.0) * _BloomIntensity;
                }

                // Exposure & subtle Versailles golden warmth
                col *= _Exposure;
                col *= float3(1.0 + _Warmth * 0.06, 1.0 + _Warmth * 0.02, 1.0 - _Warmth * 0.05);

                // ACES Filmic tonemapping
                col = ACESFilm(col);

                // Saturation & gentle S-curve contrast
                float lum = dot(col, float3(0.2126, 0.7152, 0.0722));
                col = lerp(float3(lum, lum, lum), col, _Saturation);
                col = saturate((col - 0.5) * _Contrast + 0.5);

                // Gentle vignette framing monumental perspectives
                float2 d = uv - 0.5;
                float vig = 1.0 - dot(d, d) * _Vignette * 1.8;
                col *= saturate(vig);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
