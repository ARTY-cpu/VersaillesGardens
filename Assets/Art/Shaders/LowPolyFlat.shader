// Flat-shaded low poly surface shader.
// Albedo comes from the mesh vertex colour (multiplied by _Color).
// Vertex colour alpha is used as a per-face smoothness mask (stone ~0.1, bronze ~0.5, gold ~0.7).
Shader "LowPoly/Flat"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness multiplier", Range(0,1)) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
        _Emission ("Emission (rgb) / self-illum (a)", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        struct Input { float4 color : COLOR; };

        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        fixed4 _Emission;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = IN.color * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = saturate(IN.color.a) * _Glossiness;
            o.Emission = _Emission.rgb + c.rgb * _Emission.a;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
