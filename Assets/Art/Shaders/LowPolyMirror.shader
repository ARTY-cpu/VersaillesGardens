// Antique Versailles mirror shader for the 17 mirrored arcades of the Galerie des Glaces.
// Combines PBR ReflectionProbe reflections with a sunlit garden/sky mirror reflection gradient
// and subtle bevel-grid seams evoking the 357 individual Venetian glass panes.
Shader "LowPoly/Mirror"
{
    Properties
    {
        _Color ("Mirror Tint", Color) = (0.86, 0.90, 0.92, 1)
        _BevelColor ("Bevel Seam Color", Color) = (0.64, 0.58, 0.44, 1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.96
        _Metallic ("Metallic", Range(0,1)) = 0.56
        _PaneWidth ("Pane Width (m)", Float) = 0.55
        _PaneHeight ("Pane Height (m)", Float) = 0.68
        _SeamWidth ("Seam Thickness", Range(0.005, 0.08)) = 0.025
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        struct Input
        {
            float3 worldPos;
            float3 viewDir;
            float3 worldRefl;
        };

        fixed4 _Color;
        fixed4 _BevelColor;
        half _Glossiness;
        half _Metallic;
        float _PaneWidth;
        float _PaneHeight;
        float _SeamWidth;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float gx = abs(frac(IN.worldPos.x / max(_PaneWidth, 0.1)) - 0.5) * 2.0;
            float gy = abs(frac(IN.worldPos.y / max(_PaneHeight, 0.1)) - 0.5) * 2.0;
            float seam = max(smoothstep(1.0 - _SeamWidth, 1.0, gx), smoothstep(1.0 - _SeamWidth, 1.0, gy));

            // Subtle antique hand-silvered variation per mirror pane
            float paneHash = frac(sin(floor(IN.worldPos.x / _PaneWidth) * 12.9898 + floor(IN.worldPos.y / _PaneHeight) * 78.233) * 43758.5453);
            fixed3 paneTint = _Color.rgb * lerp(0.95, 1.04, paneHash);

            // Reflected garden/sky luminosity gradient so mirrors gleam naturally toward the opposite windows
            float3 r = normalize(IN.worldRefl);
            float h = saturate(r.y * 0.6 + 0.45);
            fixed3 gardenBounce = lerp(fixed3(0.54, 0.52, 0.44), fixed3(0.76, 0.85, 0.94), smoothstep(0.25, 0.78, h));
            // Subtle warm chandelier glint bands
            float glint = pow(saturate(sin(IN.worldPos.x * 0.78 + r.x * 3.0) * 0.5 + 0.5), 6.0) * 0.20;
            fixed3 mirrorSheen = gardenBounce * 0.52 + fixed3(1.0, 0.90, 0.68) * glint;

            float fresnel = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), 2.5);

            o.Albedo = lerp(paneTint, _BevelColor.rgb, seam);
            o.Metallic = lerp(_Metallic, 0.35, seam);
            o.Smoothness = lerp(_Glossiness, 0.45, seam);
            o.Emission = lerp(mirrorSheen * (0.72 + fresnel * 0.35), fixed3(0, 0, 0), seam);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
