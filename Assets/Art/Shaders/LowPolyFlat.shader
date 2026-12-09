// Flat-shaded low poly PBR surface shader (Built-in RP, WebGL 2.0 safe).
// - Vertex color RGB = albedo (multiplied by _Color)
// - Vertex color A   = per-face smoothness (stone ~0.08, marble ~0.45, bronze ~0.60, gold ~0.82)
// - UV0.x            = per-face metallic   (stone 0.0, iron 0.78, bronze 0.72, gold 0.88)
// - UV0.y            = per-vertex baked AO (1.0 = unoccluded, <1.0 = grounded / recessed contact shadow)
Shader "LowPoly/Flat"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness multiplier", Range(0,1)) = 1
        _Metallic ("Metallic override/add", Range(0,1)) = 0
        _AOStrength ("Vertex AO strength", Range(0,1)) = 0.85
        _Emission ("Emission (rgb) / self-illum (a)", Color) = (0,0,0,0)
        _RimColor ("Warm rim tint", Color) = (1, 0.94, 0.82, 1)
        _RimStrength ("Subtle rim strength", Range(0,0.4)) = 0.06
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0

        struct Input
        {
            float4 color : COLOR;
            float2 matData; // x = metallic, y = vertex AO
            float3 viewDir;
        };

        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        half _AOStrength;
        fixed4 _Emission;
        fixed4 _RimColor;
        half _RimStrength;

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.matData = v.texcoord.xy;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = IN.color * _Color;

            half met = saturate(IN.matData.x + _Metallic);
            half rawAO = IN.matData.y > 0.001 ? saturate(IN.matData.y) : 1.0;
            half ao = lerp(1.0, rawAO, _AOStrength);

            // Subtle warm grazing rim to accentuate low-poly architectural edges
            half ndv = saturate(dot(normalize(IN.viewDir), o.Normal));
            half rim = pow(1.0 - ndv, 3.5) * _RimStrength * ao;

            o.Albedo = c.rgb * lerp(0.78, 1.0, ao);
            o.Metallic = met;
            o.Smoothness = saturate(IN.color.a) * _Glossiness;
            o.Occlusion = ao;
            o.Emission = _Emission.rgb + c.rgb * _Emission.a + _RimColor.rgb * rim;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
