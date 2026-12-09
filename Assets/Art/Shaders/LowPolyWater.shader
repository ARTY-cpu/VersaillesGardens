// Upgraded low poly reflective water shader (Built-in RP, WebGL 2.0 safe).
// Tranquil royal "miroirs d'eau" look: subtle layered ripples + Fresnel sky/ReflectionProbe mirror + soft shimmer.
Shader "LowPoly/Water"
{
    Properties
    {
        _Color ("Deep Tint", Color) = (0.20, 0.44, 0.56, 0.86)
        _ShallowColor ("Shallow/Fresnel Tint", Color) = (0.62, 0.80, 0.90, 0.94)
        _FoamColor ("Foam / Shimmer Tint", Color) = (0.95, 0.98, 1.0, 1.0)
        _Glossiness ("Smoothness", Range(0,1)) = 0.97
        _FresnelPower ("Fresnel power", Range(1,6)) = 2.8
        _WaveAmp ("Wave amplitude", Float) = 0.028
        _WaveFreq ("Wave frequency", Float) = 0.55
        _WaveSpeed ("Wave speed", Float) = 1.05
        _Sparkle ("Sun sparkle", Range(0,1)) = 0.22
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard alpha:fade vertex:vert
        #pragma target 3.0

        struct Input
        {
            float4 color : COLOR;
            float3 worldPos;
            float3 viewDir;
            float waveCrest;
        };

        fixed4 _Color;
        fixed4 _ShallowColor;
        fixed4 _FoamColor;
        half _Glossiness;
        half _FresnelPower;
        float _WaveAmp, _WaveFreq, _WaveSpeed;
        half _Sparkle;

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y * _WaveSpeed;

            // Gentle non-repeating multi-directional waves so large pools stay calm and mirror-like from afar
            float a = wp.x * _WaveFreq * 0.73 + wp.z * 0.21 + t;
            float b = wp.z * _WaveFreq * 1.13 - wp.x * 0.37 + t * 0.79;
            float c = (wp.x * 0.51 + wp.z * 0.86) * (_WaveFreq * 1.65) - t * 1.15;

            float up = saturate(v.normal.y);
            float disp = (sin(a) * 0.45 + cos(b) * 0.35 + sin(c) * 0.20);
            v.vertex.y += _WaveAmp * up * disp;

            float dx = cos(a) * 0.33 + sin(b) * 0.13 + cos(c) * 0.17;
            float dz = cos(a) * 0.09 - sin(b) * 0.40 + cos(c) * 0.28;
            float3 n = v.normal + up * float3(-dx, 0, -dz) * _WaveAmp * _WaveFreq * 3.6;
            v.normal = normalize(n);

            o.waveCrest = saturate(disp * 0.5 + 0.5) * up;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float ndv = saturate(dot(normalize(IN.viewDir), o.Normal));
            float fresnel = pow(1.0 - ndv, _FresnelPower);

            fixed4 baseCol = IN.color * _Color;
            fixed3 col = lerp(baseCol.rgb, _ShallowColor.rgb, fresnel * 0.72);

            // Very delicate crest shimmer (avoids polka-dot spots from aerial views)
            float shimmer = smoothstep(0.84, 0.99, IN.waveCrest) * 0.06;
            col = lerp(col, _FoamColor.rgb, shimmer);

            o.Albedo = col;
            o.Metallic = lerp(0.06, 0.36, fresnel);
            o.Smoothness = lerp(_Glossiness * 0.94, 0.99, fresnel);
            o.Emission = _FoamColor.rgb * (shimmer * _Sparkle);
            o.Alpha = saturate(lerp(baseCol.a, 0.96, fresnel * 0.78));
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
