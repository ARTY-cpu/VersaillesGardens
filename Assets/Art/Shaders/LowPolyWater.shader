// Transparent low poly water: vertex colour tint, high smoothness so it reflects the sky,
// plus a gentle vertex wave so the flat facets catch the light differently over time.
Shader "LowPoly/Water"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,0.85)
        _Glossiness ("Smoothness", Range(0,1)) = 0.93
        _WaveAmp ("Wave amplitude", Float) = 0.05
        _WaveFreq ("Wave frequency", Float) = 0.7
        _WaveSpeed ("Wave speed", Float) = 1.1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard alpha:fade vertex:vert
        #pragma target 3.0

        struct Input { float4 color : COLOR; };

        fixed4 _Color;
        half _Glossiness;
        float _WaveAmp, _WaveFreq, _WaveSpeed;

        void vert (inout appdata_full v)
        {
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y * _WaveSpeed;
            float a = wp.x * _WaveFreq + t;
            float b = wp.z * _WaveFreq * 1.3 + t * 0.8;
            // only displace roughly horizontal faces (water surfaces), not jet columns
            float up = saturate(v.normal.y);
            v.vertex.y += _WaveAmp * up * (sin(a) + cos(b));
            // tilt the normal with the wave derivative so facets shimmer
            float3 n = v.normal + up * float3(-cos(a), 0, sin(b)) * _WaveAmp * _WaveFreq * 4;
            v.normal = normalize(n);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = IN.color * _Color;
            o.Albedo = c.rgb;
            o.Metallic = 0;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
