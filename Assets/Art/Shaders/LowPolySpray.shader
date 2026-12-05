// Water droplets of the jets (mesh particles): flat colour, slightly self-lit, ignores vertex colours.
Shader "LowPoly/Spray"
{
    Properties
    {
        _Color ("Colour", Color) = (0.88,0.95,1,1)
        _SelfIllum ("Self illumination", Range(0,1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        CGPROGRAM
        #pragma surface surf Lambert noshadow
        #pragma target 3.0
        struct Input { float3 worldPos; };
        fixed4 _Color;
        half _SelfIllum;
        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = _Color.rgb;
            o.Emission = _Color.rgb * _SelfIllum;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
