// Crystal-clear architectural window glass for the Galerie des Glaces and Orangerie.
// Translucent with Fresnel sky sheen so views between interior and gardens stay crisp.
Shader "LowPoly/Glass"
{
    Properties
    {
        _Color ("Glass Tint", Color) = (0.76, 0.86, 0.92, 0.18)
        _RimColor ("Fresnel Reflection Tint", Color) = (0.95, 0.96, 1.0, 0.55)
        _Glossiness ("Smoothness", Range(0,1)) = 0.96
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        struct Input
        {
            float3 viewDir;
        };

        fixed4 _Color;
        fixed4 _RimColor;
        half _Glossiness;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float ndv = saturate(abs(dot(normalize(IN.viewDir), o.Normal)));
            float fresnel = pow(1.0 - ndv, 3.0);
            o.Albedo = lerp(_Color.rgb, _RimColor.rgb, fresnel);
            o.Metallic = 0.15;
            o.Smoothness = _Glossiness;
            o.Emission = _RimColor.rgb * (fresnel * 0.18);
            o.Alpha = saturate(lerp(_Color.a, _RimColor.a, fresnel));
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
