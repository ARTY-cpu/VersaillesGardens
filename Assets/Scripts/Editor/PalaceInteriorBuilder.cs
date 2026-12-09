using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Procedural kit and interior scene generator for the Château de Versailles:
    ///   - Openable central terrace portal (Facade_Bay_Entrance_4m) & glazed gallery windows (Facade_Bay_Gallery_4m)
    ///   - Ground floor (y = 0): Galerie Basse / Vestibule de Marbre + Imperial Double Staircase
    ///   - First floor (y = 6.35 m): La Galerie des Glaces (72 m x 10.9 m x 10.6 m, 17 windows, 17 mirror arcades,
    ///     Versailles parquet, barrel-vaulted fresco ceiling, crystal chandeliers, ReflectionProbes)
    ///   - Flanking Salons de la Guerre (north) & de la Paix (south)
    /// </summary>
    public static class PalaceInteriorBuilder
    {
        public const float Floor1Y = 6.35f;

        // ================================================================= KIT PREFABS

        public static void BuildKit()
        {
            BuildTransparentFacadeBay("Facade_Bay_Gallery_4m", false, 301);
            BuildTransparentFacadeBay("Facade_Bay_Entrance_4m", true, 302);
            BuildChandelier();
            BuildInteriorProps();
        }

        static void BuildTransparentFacadeBay(string name, bool openEntrance, int seed)
        {
            const float T = 1.2f;
            var b = new LowPolyMeshBuilder(seed) { jitter = 0.02f };
            var g = new LowPolyMeshBuilder(seed + 50) { jitter = 0.0f, groundAO = false };

            // ---- Ground floor (rusticated, y = 0 .. 6.0)
            float gx = openEntrance ? 1.35f : 0.95f;
            float gy0 = openEntrance ? 0f : 0.75f;
            float gy1 = 4.55f;
            b.BoxMinMax(new Vector3(-2, 0, -T), new Vector3(-gx, 6, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(gx, 0, -T), new Vector3(2, 6, 0), KitBuilder.Facade);
            if (!openEntrance) b.BoxMinMax(new Vector3(-gx, 0, -T), new Vector3(gx, gy0, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(-gx, gy1 + gx, -T), new Vector3(gx, 6, 0), KitBuilder.Facade);
            for (int i = 0; i < 12; i += 2)
            {
                float y = i * 0.5f;
                b.BoxMinMax(new Vector3(-2, y, 0), new Vector3(-gx - 0.05f, y + 0.44f, 0.06f), KitBuilder.FacadeDark);
                b.BoxMinMax(new Vector3(gx + 0.05f, y, 0), new Vector3(2, y + 0.44f, 0.06f), KitBuilder.FacadeDark);
            }
            AddArchReveal(b, -gx, gx, gy1, T);
            if (openEntrance)
            {
                // Welcoming stone threshold + gilded doors swung open inward
                b.BoxMinMax(new Vector3(-1.6f, 0, -T), new Vector3(1.6f, 0.04f, 0.65f), KitBuilder.Marble);
                b.BoxMinMax(new Vector3(-gx - 0.02f, 0.04f, -T - 1.15f), new Vector3(-gx + 0.08f, 4.4f, -T + 0.05f), KitBuilder.Gold);
                b.BoxMinMax(new Vector3(gx - 0.08f, 0.04f, -T - 1.15f), new Vector3(gx + 0.02f, 4.4f, -T + 0.05f), KitBuilder.Gold);
            }
            else
            {
                AddGlazedOpening(b, g, -gx, gx, gy0, gy1, gx, -0.35f);
            }
            // Belt course
            b.BoxMinMax(new Vector3(-2, 6, -T), new Vector3(2, 6.35f, 0.18f), KitBuilder.Stone);

            // ---- First floor (Piano Nobile — Galerie des Glaces arched windows, y = 6.35 .. 13.0)
            float fx = 1.05f, fy0 = 6.55f, fy1 = 11.15f; // arch tops at 11.15 + 1.05 = 12.20
            b.BoxMinMax(new Vector3(-2, 6.35f, -T), new Vector3(-fx, 13, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(fx, 6.35f, -T), new Vector3(2, 13, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(-fx, 6.35f, -T), new Vector3(fx, fy0, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(-fx, fy1 + fx, -T), new Vector3(fx, 13, 0), KitBuilder.Facade);
            AddArchReveal(b, -fx, fx, fy1, T);
            AddGlazedOpening(b, g, -fx, fx, fy0, fy1, fx, -0.38f);
            // Exterior surround + pilasters + entablature
            b.BoxMinMax(new Vector3(-fx - 0.14f, fy0, 0), new Vector3(-fx, fy1 + fx, 0.07f), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(fx, fy0, 0), new Vector3(fx + 0.14f, fy1 + fx, 0.07f), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(-2, 6.35f, 0), new Vector3(-1.72f, 13, 0.16f), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(1.72f, 6.35f, 0), new Vector3(2, 13, 0.16f), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(-2, 13, -T), new Vector3(2, 13.9f, 0.22f), KitBuilder.Stone);

            // ---- Attic floor (y = 13.9 .. 18.6)
            float ax = 0.55f, ay0 = 14.5f, ay1 = 16.3f;
            b.BoxMinMax(new Vector3(-2, 13.9f, -T), new Vector3(-ax, 17, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(ax, 13.9f, -T), new Vector3(2, 17, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(-ax, 13.9f, -T), new Vector3(ax, ay0, 0), KitBuilder.Facade);
            b.BoxMinMax(new Vector3(-ax, ay1, -T), new Vector3(ax, 17, 0), KitBuilder.Facade);
            b.Quad(new Vector3(-ax, ay0, -0.25f), new Vector3(ax, ay0, -0.25f), new Vector3(ax, ay1, -0.25f), new Vector3(-ax, ay1, -0.25f), Vector3.forward, KitBuilder.Glass);
            b.BoxMinMax(new Vector3(-2, 13.9f, 0), new Vector3(-1.75f, 17, 0.12f), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(1.75f, 13.9f, 0), new Vector3(2, 17, 0.12f), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(-2, 17, -T), new Vector3(2, 17.45f, 0.38f), KitBuilder.Stone);
            // Roof balustrade + urn
            b.BoxMinMax(new Vector3(-2, 17.45f, -0.5f), new Vector3(2, 17.65f, 0.1f), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(-2, 18.45f, -0.5f), new Vector3(2, 18.6f, 0.1f), KitBuilder.Stone);
            for (float x = -1.5f; x <= 1.51f; x += 0.5f) KitBuilder.Baluster(b, new Vector3(x, 17.65f, -0.2f), 1f);
            b.BoxMinMax(new Vector3(-2, 17.45f, -0.55f), new Vector3(-1.6f, 18.7f, 0.15f), KitBuilder.Stone);
            KitBuilder.Urn(b, new Vector3(-1.8f, 18.7f, -0.2f), 1.3f, KitBuilder.Stone);

            var go = KitBuilder.MeshObject(name, KitBuilder.SaveMesh(b.ToMesh(name)), KitBuilder.MatFlat);
            var glassGo = KitBuilder.MeshObject("Glass", KitBuilder.SaveMesh(g.ToMesh(name + "_Glass")), KitBuilder.MatGlass, go.transform);
            glassGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            if (openEntrance)
            {
                // Split colliders so the visitor walks smoothly straight through the open ground-floor portal!
                KitBuilder.AddBoxMinMax(go, new Vector3(-2, 0, -T), new Vector3(-gx, 6, 0));
                KitBuilder.AddBoxMinMax(go, new Vector3(gx, 0, -T), new Vector3(2, 6, 0));
                KitBuilder.AddBoxMinMax(go, new Vector3(-2, 6, -T), new Vector3(2, 18.6f, 0));
            }
            else
            {
                KitBuilder.AddBoxMinMax(go, new Vector3(-2, 0, -T), new Vector3(2, 18.6f, 0));
            }
            KitBuilder.SavePrefab(go, KitBuilder.KitDir);
        }

        static void AddArchReveal(LowPolyMeshBuilder b, float x0, float x1, float springY, float thickness)
        {
            float cx = (x0 + x1) * 0.5f, r = (x1 - x0) * 0.5f, top = springY + r;
            const int seg = 6;
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                Vector3 p0 = new Vector3(cx + Mathf.Cos(a0) * r, springY + Mathf.Sin(a0) * r, 0);
                Vector3 p1 = new Vector3(cx + Mathf.Cos(a1) * r, springY + Mathf.Sin(a1) * r, 0);
                // Front & back spandrels
                b.Quad(p0, p1, new Vector3(p1.x, top, 0), new Vector3(p0.x, top, 0), Vector3.forward, KitBuilder.Facade);
                b.Quad(p0 + Vector3.back * thickness, p1 + Vector3.back * thickness, new Vector3(p1.x, top, -thickness), new Vector3(p0.x, top, -thickness), Vector3.back, KitBuilder.Marble);
                // Arch soffit (inner reveal)
                b.aoBias = 0.78f;
                b.Quad(p0, p1, p1 + Vector3.back * thickness, p0 + Vector3.back * thickness, new Vector3(cx, springY, 0) - (p0 + p1) * 0.5f, KitBuilder.FacadeDark);
                b.aoBias = 1.0f;
            }
            b.BoxMinMax(new Vector3(cx - 0.18f, top - 0.35f, -0.02f), new Vector3(cx + 0.18f, top + 0.05f, 0.1f), KitBuilder.Stone);
        }

        static void AddGlazedOpening(LowPolyMeshBuilder frame, LowPolyMeshBuilder glass, float x0, float x1, float y0, float y1, float archR, float zPlane)
        {
            float cx = (x0 + x1) * 0.5f;
            // Transparent glass pane (rectangular + arch fan)
            glass.Quad(new Vector3(x0, y0, zPlane), new Vector3(x1, y0, zPlane), new Vector3(x1, y1, zPlane), new Vector3(x0, y1, zPlane), Vector3.forward, Color.white);
            const int seg = 6;
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                Vector3 p0 = new Vector3(cx + Mathf.Cos(a0) * archR, y1 + Mathf.Sin(a0) * archR, zPlane);
                Vector3 p1 = new Vector3(cx + Mathf.Cos(a1) * archR, y1 + Mathf.Sin(a1) * archR, zPlane);
                glass.Tri(new Vector3(cx, y1, zPlane), p0, p1, Vector3.forward, Color.white);
            }
            // Slender white/gilded mullions
            frame.BoxMinMax(new Vector3(cx - 0.04f, y0, zPlane - 0.04f), new Vector3(cx + 0.04f, y1 + archR, zPlane + 0.04f), KitBuilder.Frame);
            for (float y = y0 + 1.1f; y < y1 + 0.1f; y += 1.15f)
                frame.BoxMinMax(new Vector3(x0, y - 0.03f, zPlane - 0.04f), new Vector3(x1, y + 0.03f, zPlane + 0.04f), KitBuilder.Frame);
        }

        static void BuildChandelier()
        {
            var b = new LowPolyMeshBuilder(303) { jitter = 0.03f, groundAO = false };
            var glow = new LowPolyMeshBuilder(304) { jitter = 0.02f, groundAO = false };

            // Suspension chain & gilded central stem (pivot at ceiling mount y = 0, hanging down to y = -3.6)
            b.Cylinder(new Vector3(0, -1.8f, 0), 0.04f, 1.8f, 6, KitBuilder.Gold);
            b.Prism(new Vector3(0, -3.2f, 0), 0.14f, 0.14f, 0.24f, 0.24f, 1.4f, 8, KitBuilder.Gold);
            b.Ico(new Vector3(0, -3.45f, 0), new Vector3(0.24f, 0.30f, 0.24f), KitBuilder.White);

            // Two tiers of scrolled gilded arms with glowing crystal candles
            for (int tier = 0; tier < 2; tier++)
            {
                int arms = tier == 0 ? 8 : 6;
                float rad = tier == 0 ? 1.15f : 0.72f;
                float yArm = tier == 0 ? -2.9f : -2.15f;
                for (int i = 0; i < arms; i++)
                {
                    float a = 2 * Mathf.PI * i / arms + tier * 0.35f;
                    Vector3 tip = new Vector3(Mathf.Cos(a) * rad, yArm, Mathf.Sin(a) * rad);
                    b.Limb(new Vector3(0, yArm - 0.25f, 0), tip, 0.04f, 0.03f, KitBuilder.Gold, 5);
                    b.Cylinder(tip + Vector3.up * 0.02f, 0.08f, 0.08f, 6, KitBuilder.Gold);
                    glow.Prism(tip + Vector3.up * 0.10f, 0.045f, 0.045f, 0.03f, 0.03f, 0.28f, 6, KitBuilder.White);
                    glow.Ico(tip + Vector3.up * 0.42f, new Vector3(0.06f, 0.10f, 0.06f), KitBuilder.Gold);
                    // Hanging crystal prism
                    glow.Ico(tip + Vector3.down * 0.18f, new Vector3(0.07f, 0.14f, 0.07f), KitBuilder.White);
                }
            }

            var go = KitBuilder.MeshObject("Interior_Chandelier", KitBuilder.SaveMesh(b.ToMesh("Interior_Chandelier")), KitBuilder.MatFlat);
            var gGo = KitBuilder.MeshObject("Crystals", KitBuilder.SaveMesh(glow.ToMesh("Interior_Chandelier_Glow")), KitBuilder.MatChandelierGlow, go.transform);
            gGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            KitBuilder.SavePrefab(go, KitBuilder.PropDir);
        }

        static void BuildInteriorProps()
        {
            // Gilded standing torchère / candelabrum (classic Galerie des Glaces silhouette)
            var b = new LowPolyMeshBuilder(305) { jitter = 0.03f };
            var g = new LowPolyMeshBuilder(306) { jitter = 0.02f, groundAO = false };
            b.Prism(Vector3.zero, 0.42f, 0.42f, 0.32f, 0.32f, 0.45f, 8, KitBuilder.Marble);
            b.Prism(new Vector3(0, 0.45f, 0), 0.28f, 0.28f, 0.14f, 0.14f, 1.35f, 8, KitBuilder.Gold);
            b.Prism(new Vector3(0, 1.80f, 0), 0.12f, 0.12f, 0.34f, 0.34f, 0.35f, 8, KitBuilder.Gold);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Vector3 cPos = new Vector3(Mathf.Cos(a) * 0.24f, 2.15f, Mathf.Sin(a) * 0.24f);
                g.Prism(cPos, 0.04f, 0.04f, 0.03f, 0.03f, 0.24f, 6, KitBuilder.White);
                g.Ico(cPos + Vector3.up * 0.28f, new Vector3(0.05f, 0.09f, 0.05f), KitBuilder.Gold);
            }
            var torch = KitBuilder.MeshObject("Interior_Torchere", KitBuilder.SaveMesh(b.ToMesh("Interior_Torchere")), KitBuilder.MatFlat);
            KitBuilder.MeshObject("Flames", KitBuilder.SaveMesh(g.ToMesh("Interior_Torchere_Glow")), KitBuilder.MatChandelierGlow, torch.transform)
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            KitBuilder.AddBox(torch, new Vector3(0, 1.2f, 0), new Vector3(0.75f, 2.4f, 0.75f));
            KitBuilder.SavePrefab(torch, KitBuilder.PropDir);

            // Royal crimson velvet & gilded wood banquette
            KitBuilder.Simple("Interior_Banquette", KitBuilder.PropDir, 307, mb =>
            {
                foreach (float sx in new[] { -0.95f, 0f, 0.95f })
                    foreach (float sz in new[] { -0.32f, 0.32f })
                        mb.Cylinder(new Vector3(sx, 0, sz), 0.055f, 0.42f, 6, KitBuilder.Gold);
                mb.BoxMinMax(new Vector3(-1.1f, 0.36f, -0.40f), new Vector3(1.1f, 0.46f, 0.40f), KitBuilder.Gold);
                mb.BoxMinMax(new Vector3(-1.06f, 0.46f, -0.37f), new Vector3(1.06f, 0.62f, 0.37f), KitBuilder.CrimsonVelvet);
            }, go => KitBuilder.AddBox(go, new Vector3(0, 0.32f, 0), new Vector3(2.2f, 0.64f, 0.8f)));

            // Marble bust on red-and-white marble pedestal
            KitBuilder.Simple("Interior_BustPedestal", KitBuilder.PropDir, 308, mb =>
            {
                mb.BoxMinMax(new Vector3(-0.42f, 0, -0.42f), new Vector3(0.42f, 0.18f, 0.42f), KitBuilder.MarbleDark);
                mb.BoxMinMax(new Vector3(-0.34f, 0.18f, -0.34f), new Vector3(0.34f, 1.38f, 0.34f), KitBuilder.MarbleRed);
                mb.BoxMinMax(new Vector3(-0.40f, 1.38f, -0.40f), new Vector3(0.40f, 1.50f, 0.40f), KitBuilder.Marble);
                // Classical bust
                mb.Prism(new Vector3(0, 1.50f, 0), 0.14f, 0.12f, 0.28f, 0.16f, 0.35f, 8, KitBuilder.Marble);
                mb.Cylinder(new Vector3(0, 1.85f, 0), 0.08f, 0.12f, 6, KitBuilder.Marble);
                mb.Ico(new Vector3(0, 2.08f, 0.02f), new Vector3(0.15f, 0.18f, 0.16f), KitBuilder.Marble);
            }, go => KitBuilder.AddBox(go, new Vector3(0, 1.15f, 0), new Vector3(0.85f, 2.3f, 0.85f)));
        }

        // ================================================================= SCENE ASSEMBLY

        public static void BuildPalaceInterior(Transform parent)
        {
            BuildGalerieBasseAndStair(parent);
            BuildGalerieDesGlaces(parent);
            BuildEndSalons(parent);
            BuildInteriorAtmosphere(parent);
        }

        static void BuildGalerieBasseAndStair(Transform parent)
        {
            var root = new GameObject("Galerie Basse & Escalier d'Honneur");
            root.transform.SetParent(parent, false);

            var b = new LowPolyMeshBuilder(320) { jitter = 0.02f };

            // --- Black & white marble checkerboard floor (x: -24..24, z: -20..-0.6, y = 0)
            b.groundAO = false;
            b.Grid(new Vector3(0, 0.01f, -10.3f), 48f, 19.4f, 24, 10, (ix, iz) => (ix + iz) % 2 == 0 ? KitBuilder.Marble : KitBuilder.MarbleDark);
            b.groundAO = true;

            // --- Perimeter walls of Galerie Basse (y = 0 .. 6.35)
            // North & South walls at x = ±24
            b.BoxMinMax(new Vector3(23.6f, 0, -20), new Vector3(24.4f, Floor1Y, -0.6f), KitBuilder.Marble);
            b.BoxMinMax(new Vector3(-24.4f, 0, -20), new Vector3(-23.6f, Floor1Y, -0.6f), KitBuilder.Marble);
            // East rear wall at z = -20 (extends up to y = 13.5 to enclose the grand staircase shaft!)
            b.BoxMinMax(new Vector3(-24.4f, 0, -20.6f), new Vector3(24.4f, 13.8f, -19.8f), KitBuilder.Stone);
            // Pilasters along rear wall
            for (float x = -20; x <= 20; x += 4f)
            {
                b.BoxMinMax(new Vector3(x - 0.35f, 0, -19.8f), new Vector3(x + 0.35f, 12.6f, -19.45f), KitBuilder.MarbleRed);
                b.BoxMinMax(new Vector3(x - 0.45f, 12.4f, -19.8f), new Vector3(x + 0.45f, 12.8f, -19.35f), KitBuilder.Gold);
            }
            // Royal gilded Sun emblem on the rear stair wall facing the entrance!
            b.Prism(new Vector3(0, 5.4f, -19.5f), 1.4f, 0.15f, 1.4f, 0.15f, 0.01f, 16, KitBuilder.Gold);
            b.Ico(new Vector3(0, 5.4f, -19.4f), new Vector3(1.1f, 1.1f, 0.25f), KitBuilder.Gold);
            for (int i = 0; i < 12; i++)
            {
                float a = 2 * Mathf.PI * i / 12f;
                b.Limb(new Vector3(0, 5.4f, -19.45f), new Vector3(Mathf.Cos(a) * 2.1f, 5.4f + Mathf.Sin(a) * 2.1f, -19.45f), 0.11f, 0.03f, KitBuilder.Gold, 4);
            }

            // --- Ceiling of Galerie Basse (y = 5.90 .. 6.27, cleanly below Floor1Y = 6.35 to prevent any z-fighting with parquet!)
            b.BoxMinMax(new Vector3(-24.4f, 5.90f, -11.5f), new Vector3(24.4f, Floor1Y - 0.08f, -0.6f), KitBuilder.Marble, true);
            // Vaulted ceiling ribs across Galerie Basse
            for (float x = -20; x <= 20; x += 4f)
            {
                b.BoxMinMax(new Vector3(x - 0.22f, 5.65f, -11.5f), new Vector3(x + 0.22f, 5.98f, -0.6f), KitBuilder.Stone);
                // Free-standing colonnade separating front vestibule from staircase hall at z = -11.5 (open in center x: -4..4)
                if (Mathf.Abs(x) > 4.5f)
                {
                    b.BoxMinMax(new Vector3(x - 0.45f, 0, -11.95f), new Vector3(x + 0.45f, 0.5f, -11.05f), KitBuilder.MarbleDark);
                    b.Cylinder(new Vector3(x, 0.5f, -11.5f), 0.34f, 5.0f, 10, KitBuilder.Marble);
                    b.BoxMinMax(new Vector3(x - 0.45f, 5.5f, -11.95f), new Vector3(x + 0.45f, 5.95f, -11.05f), KitBuilder.Gold);
                }
            }
            // Staircase shaft side walls above Galerie Basse (x = ±17.5, y = 6.35..13.8, z = -20..-11.5)
            b.BoxMinMax(new Vector3(16.8f, Floor1Y, -20), new Vector3(17.6f, 13.8f, -11.5f), KitBuilder.Marble);
            b.BoxMinMax(new Vector3(-17.6f, Floor1Y, -20), new Vector3(-16.8f, 13.8f, -11.5f), KitBuilder.Marble);

            // --- Imperial Double Staircase (y = 0 -> 3.175 -> 6.35)
            // Lower central flight: x ∈ [-3, 3], z from -8.5 (y = 0) to -15.5 (y = 3.175)
            const int lowSteps = 14;
            const float midY = Floor1Y * 0.5f;
            for (int i = 0; i < lowSteps; i++)
            {
                float z0 = -8.5f - i * (7f / lowSteps);
                float z1 = -8.5f - (i + 1) * (7f / lowSteps);
                float topY = (i + 1) * (midY / lowSteps);
                b.BoxMinMax(new Vector3(-3f, 0, z1), new Vector3(3f, topY, z0), i % 2 == 0 ? KitBuilder.Marble : KitBuilder.Stone);
            }
            // Side marble stringers on central flight
            foreach (float sx in new[] { -3.2f, 3.2f })
                b.BoxMinMax(new Vector3(sx - 0.22f, 0, -15.5f), new Vector3(sx + 0.22f, midY + 0.9f, -8.5f), KitBuilder.MarbleRed);

            // Mid-landing: x ∈ [-5, 5], z ∈ [-19.8, -15.5], y = 3.175
            b.BoxMinMax(new Vector3(-5f, 0, -19.8f), new Vector3(5f, midY, -15.5f), KitBuilder.Marble);

            // Two symmetric upper flights: x = ±5 (y = 3.175) -> x = ±12 (y = 6.35), z ∈ [-19.8, -15.5]
            const int hiSteps = 14;
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < hiSteps; i++)
                {
                    float xa = s * (5f + i * (7f / hiSteps));
                    float xb = s * (5f + (i + 1) * (7f / hiSteps));
                    float topY = midY + (i + 1) * (midY / hiSteps);
                    b.BoxMinMax(new Vector3(Mathf.Min(xa, xb), 0, -19.8f), new Vector3(Mathf.Max(xa, xb), topY, -15.5f), i % 2 == 0 ? KitBuilder.Marble : KitBuilder.Stone);
                }
                // Front railing on upper flight (z = -15.5)
                b.BoxMinMax(new Vector3(Mathf.Min(s * 5f, s * 12f), midY, -15.65f), new Vector3(Mathf.Max(s * 5f, s * 12f), Floor1Y + 0.95f, -15.35f), KitBuilder.MarbleRed);
                // Upper landing: x = ±12 .. ±16.8, z = -19.8 .. -11.5, y = 6.35 (connects directly into Galerie des Glaces portal at x = ±14, z = -11.5!)
                float lx0 = Mathf.Min(s * 12f, s * 16.8f), lx1 = Mathf.Max(s * 12f, s * 16.8f);
                b.BoxMinMax(new Vector3(lx0, Floor1Y - 0.45f, -19.8f), new Vector3(lx1, Floor1Y, -11.5f), KitBuilder.Marble, true);
                // Inner balustrade along the open edge of the upper landing (x = ±12, z = -15.5 .. -11.5)
                b.BoxMinMax(new Vector3(s * 12f - 0.16f, Floor1Y, -15.5f), new Vector3(s * 12f + 0.16f, Floor1Y + 1.0f, -11.5f), KitBuilder.Marble);
            }

            var meshGo = KitBuilder.MeshObject("GalerieBasse_Structure", KitBuilder.SaveMesh(b.ToMesh("GalerieBasse_Structure")), KitBuilder.MatFlat, root.transform);
            GameObjectUtility.SetStaticEditorFlags(meshGo, StaticEditorFlags.BatchingStatic);

            // --- Roof over the staircase shaft (on PalaceRoofLayer so Minimap stays clear!)
            var roofB = new LowPolyMeshBuilder(321) { jitter = 0.02f, groundAO = false };
            roofB.BoxMinMax(new Vector3(-17.6f, 13.5f, -20.6f), new Vector3(17.6f, 14.1f, -11.5f), KitBuilder.FrescoCream, true);
            var stairRoof = KitBuilder.MeshObject("Staircase_Ceiling", KitBuilder.SaveMesh(roofB.ToMesh("Staircase_Ceiling")), KitBuilder.MatFlat, root.transform);
            stairRoof.layer = KitBuilder.PalaceRoofLayer;

            // --- Colliders for Galerie Basse & smooth ramps for the Imperial Staircase
            var col = new GameObject("Colliders"); col.transform.SetParent(root.transform, false);
            KitBuilder.AddBoxMinMax(col, new Vector3(-24.4f, -0.5f, -20), new Vector3(24.4f, 0.01f, -0.4f)); // ground floor
            KitBuilder.AddBoxMinMax(col, new Vector3(23.6f, 0, -20), new Vector3(24.4f, Floor1Y, -0.6f));
            KitBuilder.AddBoxMinMax(col, new Vector3(-24.4f, 0, -20), new Vector3(-23.6f, Floor1Y, -0.6f));
            KitBuilder.AddBoxMinMax(col, new Vector3(-24.4f, 0, -20.6f), new Vector3(24.4f, 13.8f, -19.8f));
            KitBuilder.AddBoxMinMax(col, new Vector3(16.8f, Floor1Y, -20), new Vector3(17.6f, 13.8f, -11.5f));
            KitBuilder.AddBoxMinMax(col, new Vector3(-17.6f, Floor1Y, -20), new Vector3(-16.8f, 13.8f, -11.5f));
            // Mid landing & upper landings
            KitBuilder.AddBoxMinMax(col, new Vector3(-5f, 0, -19.8f), new Vector3(5f, midY, -15.5f));
            foreach (float s in new[] { -1f, 1f })
            {
                float lx0 = Mathf.Min(s * 12f, s * 16.8f), lx1 = Mathf.Max(s * 12f, s * 16.8f);
                KitBuilder.AddBoxMinMax(col, new Vector3(lx0, Floor1Y - 0.45f, -19.8f), new Vector3(lx1, Floor1Y, -11.5f));
                KitBuilder.AddBoxMinMax(col, new Vector3(s * 12f - 0.2f, Floor1Y, -15.5f), new Vector3(s * 12f + 0.2f, Floor1Y + 1.2f, -11.5f));
                // Railings along upper flight
                KitBuilder.AddBoxMinMax(col, new Vector3(Mathf.Min(s * 5f, s * 12f), midY, -15.7f), new Vector3(Mathf.Max(s * 5f, s * 12f), Floor1Y + 1.2f, -15.3f));
            }
            // Side stringers on lower flight
            foreach (float sx in new[] { -3.2f, 3.2f })
                KitBuilder.AddBoxMinMax(col, new Vector3(sx - 0.22f, 0, -15.5f), new Vector3(sx + 0.22f, midY + 1.1f, -8.5f));

            // Smooth ramp collider: lower central flight (z = -8.5 y=0 -> z = -15.5 y=midY)
            AddRampCollider(col.transform, "Ramp_Lower", new Vector3(0, 0, -8.5f), new Vector3(0, midY, -15.5f), 6.0f);
            // Smooth ramp colliders: North & South upper flights (x = ±5 y=midY -> x = ±12 y=Floor1Y)
            AddRampCollider(col.transform, "Ramp_UpperNorth", new Vector3(5f, midY, -17.65f), new Vector3(12f, Floor1Y, -17.65f), 4.3f);
            AddRampCollider(col.transform, "Ramp_UpperSouth", new Vector3(-5f, midY, -17.65f), new Vector3(-12f, Floor1Y, -17.65f), 4.3f);

            // Furnish Galerie Basse with benches & busts
            var bench = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_Banquette.prefab");
            var bust = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_BustPedestal.prefab");
            foreach (float x in new[] { -14f, -8f, 8f, 14f })
            {
                PlaceProp(bench, new Vector3(x, 0.01f, -3.5f), 0, root.transform);
                PlaceProp(bust, new Vector3(x, 0.01f, -10.3f), 0, root.transform);
            }
        }

        static void AddRampCollider(Transform parent, string name, Vector3 from, Vector3 to, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 delta = to - from;
            float len = delta.magnitude;
            Vector3 fwd = delta / len;
            Vector3 up = Vector3.Cross(Vector3.Cross(fwd, Vector3.up), fwd).normalized;
            go.transform.position = (from + to) * 0.5f - up * 0.12f;
            go.transform.rotation = Quaternion.LookRotation(fwd, up);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(width, 0.24f, len + 0.5f);
        }

        static void BuildGalerieDesGlaces(Transform parent)
        {
            var root = new GameObject("Galerie des Glaces");
            root.transform.SetParent(parent, false);

            var b = new LowPolyMeshBuilder(330) { jitter = 0.022f };
            var mirrors = new LowPolyMeshBuilder(331) { jitter = 0f, groundAO = false };

            // --- Versailles woven oak parquet floor (x: -36..36, z: -11.5..-0.6, y = Floor1Y = 6.35)
            b.groundAO = false;
            b.Grid(new Vector3(0, Floor1Y, -6.05f), 72f, 10.9f, 36, 6, (ix, iz) => (ix + iz) % 2 == 0 ? KitBuilder.ParquetLight : KitBuilder.ParquetDark);
            b.groundAO = true;

            // --- East wall (z = -11.5): 18 bays of 4 m (x = -34 .. +34) matching the 18 garden bays!
            // Bays at x = ±14 serve as grand marble portals from the Imperial Staircase landings; all other 16+ bays are mirrored arcades!
            for (int idx = 0; idx < 18; idx++)
            {
                float cx = -34f + idx * 4f;
                bool isPortal = Mathf.Abs(Mathf.Abs(cx) - 14f) < 0.5f;

                // Marble dado plinth & red Rance marble pilasters with gilded Corinthian capitals
                b.BoxMinMax(new Vector3(cx - 2f, Floor1Y, -11.8f), new Vector3(cx - 1.35f, Floor1Y + 1.1f, -11.2f), KitBuilder.Marble);
                b.BoxMinMax(new Vector3(cx + 1.35f, Floor1Y, -11.8f), new Vector3(cx + 2f, Floor1Y + 1.1f, -11.2f), KitBuilder.Marble);
                b.BoxMinMax(new Vector3(cx - 1.95f, Floor1Y + 1.1f, -11.7f), new Vector3(cx - 1.45f, Floor1Y + 5.7f, -11.22f), KitBuilder.MarbleRed);
                b.BoxMinMax(new Vector3(cx + 1.45f, Floor1Y + 1.1f, -11.7f), new Vector3(cx + 1.95f, Floor1Y + 5.7f, -11.22f), KitBuilder.MarbleRed);
                // Gilded capitals
                b.BoxMinMax(new Vector3(cx - 2.02f, Floor1Y + 5.65f, -11.75f), new Vector3(cx - 1.38f, Floor1Y + 6.08f, -11.12f), KitBuilder.Gold);
                b.BoxMinMax(new Vector3(cx + 1.38f, Floor1Y + 5.65f, -11.75f), new Vector3(cx + 2.02f, Floor1Y + 6.08f, -11.12f), KitBuilder.Gold);
                // Upper cornice & gilded frieze
                b.BoxMinMax(new Vector3(cx - 2f, Floor1Y + 6.08f, -11.9f), new Vector3(cx + 2f, Floor1Y + 6.65f, -11.05f), KitBuilder.Marble);
                b.BoxMinMax(new Vector3(cx - 2f, Floor1Y + 6.18f, -11.08f), new Vector3(cx + 2f, Floor1Y + 6.45f, -11.00f), KitBuilder.Gold);

                if (isPortal)
                {
                    // Open arched doorway connecting the upper staircase landing into the Galerie des Glaces!
                    b.BoxMinMax(new Vector3(cx - 1.45f, Floor1Y + 4.8f, -11.8f), new Vector3(cx + 1.45f, Floor1Y + 6.1f, -11.25f), KitBuilder.Marble);
                    b.BoxMinMax(new Vector3(cx - 1.2f, Floor1Y + 4.75f, -11.25f), new Vector3(cx + 1.2f, Floor1Y + 5.05f, -11.10f), KitBuilder.Gold);
                }
                else
                {
                    // Solid backing wall + gilded arcade surround + beveled mirror panels!
                    b.BoxMinMax(new Vector3(cx - 1.45f, Floor1Y, -11.9f), new Vector3(cx + 1.45f, Floor1Y + 0.55f, -11.35f), KitBuilder.Marble);
                    b.BoxMinMax(new Vector3(cx - 1.45f, Floor1Y + 0.55f, -11.95f), new Vector3(cx + 1.45f, Floor1Y + 6.08f, -11.65f), KitBuilder.Marble);
                    // Gilded arch molding around mirror
                    b.BoxMinMax(new Vector3(cx - 1.35f, Floor1Y + 0.55f, -11.65f), new Vector3(cx - 1.22f, Floor1Y + 4.9f, -11.40f), KitBuilder.Gold);
                    b.BoxMinMax(new Vector3(cx + 1.22f, Floor1Y + 0.55f, -11.65f), new Vector3(cx + 1.35f, Floor1Y + 4.9f, -11.40f), KitBuilder.Gold);
                    b.BoxMinMax(new Vector3(cx - 1.35f, Floor1Y + 4.9f, -11.65f), new Vector3(cx + 1.35f, Floor1Y + 5.25f, -11.38f), KitBuilder.Gold);
                    // Mirror surface facing +Z (towards the 17 garden windows)
                    mirrors.Quad(
                        new Vector3(cx - 1.22f, Floor1Y + 0.58f, -11.52f),
                        new Vector3(cx + 1.22f, Floor1Y + 0.58f, -11.52f),
                        new Vector3(cx + 1.22f, Floor1Y + 4.90f, -11.52f),
                        new Vector3(cx - 1.22f, Floor1Y + 4.90f, -11.52f),
                        Vector3.forward, Color.white);
                }

                // --- West wall interior trim (z = -1.2): matching marble pilasters framing the 18 garden windows!
                b.BoxMinMax(new Vector3(cx - 1.95f, Floor1Y, -1.35f), new Vector3(cx - 1.42f, Floor1Y + 5.7f, -1.15f), KitBuilder.MarbleRed);
                b.BoxMinMax(new Vector3(cx + 1.42f, Floor1Y, -1.35f), new Vector3(cx + 1.95f, Floor1Y + 5.7f, -1.15f), KitBuilder.MarbleRed);
                b.BoxMinMax(new Vector3(cx - 2.02f, Floor1Y + 5.65f, -1.42f), new Vector3(cx - 1.38f, Floor1Y + 6.08f, -1.10f), KitBuilder.Gold);
                b.BoxMinMax(new Vector3(cx + 1.38f, Floor1Y + 5.65f, -1.42f), new Vector3(cx + 2.02f, Floor1Y + 6.08f, -1.10f), KitBuilder.Gold);
                b.BoxMinMax(new Vector3(cx - 2f, Floor1Y + 6.08f, -1.45f), new Vector3(cx + 2f, Floor1Y + 6.65f, -0.95f), KitBuilder.Marble);
            }

            // --- Grand marble archways at North (x = +36) and South (x = -36) leading to Salon de la Guerre & Salon de la Paix
            foreach (float s in new[] { -1f, 1f })
            {
                float ex = s * 36f;
                b.BoxMinMax(new Vector3(ex - 0.5f, Floor1Y, -11.8f), new Vector3(ex + 0.5f, Floor1Y + 6.6f, -8.5f), KitBuilder.Marble);
                b.BoxMinMax(new Vector3(ex - 0.5f, Floor1Y, -3.6f), new Vector3(ex + 0.5f, Floor1Y + 6.6f, -0.8f), KitBuilder.Marble);
                b.BoxMinMax(new Vector3(ex - 0.5f, Floor1Y + 5.2f, -8.5f), new Vector3(ex + 0.5f, Floor1Y + 6.6f, -3.6f), KitBuilder.Marble);
                // Paired red marble columns framing the salon entrance
                foreach (float cz in new[] { -8.3f, -3.8f })
                {
                    b.Cylinder(new Vector3(ex - s * 0.65f, Floor1Y, cz), 0.34f, 5.5f, 10, KitBuilder.MarbleRed);
                    b.BoxMinMax(new Vector3(ex - s * 0.65f - 0.42f, Floor1Y + 5.5f, cz - 0.42f), new Vector3(ex - s * 0.65f + 0.42f, Floor1Y + 5.95f, cz + 0.42f), KitBuilder.Gold);
                }
            }

            var hallGo = KitBuilder.MeshObject("GalerieDesGlaces_WallsFloor", KitBuilder.SaveMesh(b.ToMesh("GalerieDesGlaces_WallsFloor")), KitBuilder.MatFlat, root.transform);
            GameObjectUtility.SetStaticEditorFlags(hallGo, StaticEditorFlags.BatchingStatic);

            var mirrorGo = KitBuilder.MeshObject("GalerieDesGlaces_Mirrors", KitBuilder.SaveMesh(mirrors.ToMesh("GalerieDesGlaces_Mirrors")), KitBuilder.MatMirror, root.transform);
            GameObjectUtility.SetStaticEditorFlags(mirrorGo, StaticEditorFlags.BatchingStatic);

            // --- Barrel-vaulted frescoed ceiling (on PalaceRoofLayer so Minimap shows the hall floor plan!)
            var vault = new LowPolyMeshBuilder(332) { jitter = 0.025f, groundAO = false };
            float springY = Floor1Y + 6.45f; // y = 12.80, neatly overlapping cornice at 13.0 so zero sky leaks!
            // Solid backing spandrel walls behind the upper cornice on both East & West sides
            vault.BoxMinMax(new Vector3(-39.6f, Floor1Y + 6.2f, -12.1f), new Vector3(39.6f, 17.35f, -11.45f), KitBuilder.Marble);
            vault.BoxMinMax(new Vector3(-39.6f, Floor1Y + 6.2f, -1.05f), new Vector3(39.6f, 17.35f, -0.45f), KitBuilder.Marble);
            for (int bay = 0; bay < 9; bay++)
            {
                float x0 = -36f + bay * 8f;
                float x1 = x0 + 8f;
                // Continuous painted Le Brun allegorical ceiling compartments (zero seam gaps)
                vault.BarrelVaultX(x0, x1, springY, -6.2f, 5.65f, 4.05f, 12, seg =>
                {
                    if (seg == 0 || seg == 11) return KitBuilder.FrescoCream;
                    if (seg == 5 || seg == 6) return (bay % 2 == 0) ? KitBuilder.RoyalBlue : KitBuilder.FrescoOchre;
                    return (seg % 2 == 0) ? KitBuilder.FrescoOchre : KitBuilder.FrescoCream;
                });
                // Protruding gilded stucco transverse arch rib (slightly inside vault radius)
                vault.BarrelVaultX(x0 - 0.14f, x0 + 0.14f, springY - 0.05f, -6.2f, 5.52f, 3.92f, 12, _ => KitBuilder.Gold);
            }
            // Coffered ceilings for Salon de la Guerre (x: 36..39.6) & Salon de la Paix (x: -39.6..-36)
            vault.Quad(new Vector3(36f, springY, -11.8f), new Vector3(39.6f, springY, -11.8f), new Vector3(39.6f, springY, -0.8f), new Vector3(36f, springY, -0.8f), Vector3.down, KitBuilder.FrescoCream);
            vault.Quad(new Vector3(-39.6f, springY, -11.8f), new Vector3(-36f, springY, -11.8f), new Vector3(-36f, springY, -0.8f), new Vector3(-39.6f, springY, -0.8f), Vector3.down, KitBuilder.FrescoCream);
            // Outer roof slab capping the gallery & end salons (flush inside x = ±39.6)
            vault.Quad(new Vector3(-39.6f, 17.35f, -12.4f), new Vector3(-39.6f, 17.35f, -0.2f), new Vector3(39.6f, 17.35f, -0.2f), new Vector3(39.6f, 17.35f, -12.4f), Vector3.up, KitBuilder.Slate);
            var vaultGo = KitBuilder.MeshObject("GalerieDesGlaces_VaultCeiling", KitBuilder.SaveMesh(vault.ToMesh("GalerieDesGlaces_VaultCeiling")), KitBuilder.MatFlat, root.transform);
            vaultGo.layer = KitBuilder.PalaceRoofLayer;
            GameObjectUtility.SetStaticEditorFlags(vaultGo, StaticEditorFlags.BatchingStatic);

            // --- Colliders for Galerie des Glaces
            var col = new GameObject("Colliders"); col.transform.SetParent(root.transform, false);
            KitBuilder.AddBoxMinMax(col, new Vector3(-39.6f, Floor1Y - 0.4f, -12f), new Vector3(39.6f, Floor1Y, -0.5f)); // gallery + salons floor
            // East mirror wall colliders (leaving the two stair portals at x = ±14, width 2.8 m open!)
            KitBuilder.AddBoxMinMax(col, new Vector3(-36f, Floor1Y, -12f), new Vector3(-15.4f, Floor1Y + 6.6f, -11.3f));
            KitBuilder.AddBoxMinMax(col, new Vector3(-12.6f, Floor1Y, -12f), new Vector3(12.6f, Floor1Y + 6.6f, -11.3f));
            KitBuilder.AddBoxMinMax(col, new Vector3(15.4f, Floor1Y, -12f), new Vector3(36f, Floor1Y + 6.6f, -11.3f));
            // End salon jamb colliders at x = ±36
            foreach (float s in new[] { -1f, 1f })
            {
                float ex = s * 36f;
                KitBuilder.AddBoxMinMax(col, new Vector3(ex - 0.5f, Floor1Y, -11.8f), new Vector3(ex + 0.5f, Floor1Y + 6.6f, -8.5f));
                KitBuilder.AddBoxMinMax(col, new Vector3(ex - 0.5f, Floor1Y, -3.6f), new Vector3(ex + 0.5f, Floor1Y + 6.6f, -0.8f));
            }

            // --- Chandeliers, torchères, crimson banquettes, marble busts
            var chandelier = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_Chandelier.prefab");
            var torchere = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_Torchere.prefab");
            var banquette = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_Banquette.prefab");
            var bust = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_BustPedestal.prefab");

            for (int i = 0; i < 9; i++)
            {
                float x = -32f + i * 8f;
                var ch = PlaceProp(chandelier, new Vector3(x, springY + 3.4f, -6.2f), 0, root.transform);
                // Warm golden point lights on alternate chandeliers (5 lights total = lush & WebGL-fast!)
                if (i % 2 == 0)
                {
                    var lg = new GameObject("ChandelierLight");
                    lg.transform.SetParent(ch.transform, false);
                    lg.transform.localPosition = new Vector3(0, -2.8f, 0);
                    var light = lg.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(1.0f, 0.84f, 0.58f);
                    light.intensity = 2.6f;
                    light.range = 24f;
                    light.shadows = LightShadows.None;
                }
            }
            for (float x = -30f; x <= 30f; x += 6f)
            {
                if (Mathf.Abs(Mathf.Abs(x) - 14f) < 2.2f) continue; // keep stair portals clear
                PlaceProp(torchere, new Vector3(x, Floor1Y, -10.5f), 0, root.transform);
                PlaceProp(torchere, new Vector3(x, Floor1Y, -2.0f), 180, root.transform);
            }
            foreach (float x in new[] { -26f, -6f, 6f, 26f })
                PlaceProp(banquette, new Vector3(x, Floor1Y, -6.2f), 0, root.transform);
            foreach (float x in new[] { -32f, -20f, 0f, 20f, 32f })
                PlaceProp(bust, new Vector3(x, Floor1Y, -10.6f), 0, root.transform);
        }

        static void BuildEndSalons(Transform parent)
        {
            var root = new GameObject("Salons de la Guerre & de la Paix");
            root.transform.SetParent(parent, false);
            var b = new LowPolyMeshBuilder(340) { jitter = 0.02f };
            var col = new GameObject("Colliders"); col.transform.SetParent(root.transform, false);

            var chandelier = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_Chandelier.prefab");
            var banquette = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.PropDir}/Interior_Banquette.prefab");

            foreach (float s in new[] { 1f, -1f })
            {
                // North (s=+1): Salon de la Guerre (deep crimson/gold marble); South (s=-1): Salon de la Paix (royal blue/gold marble)
                Color accent = s > 0 ? KitBuilder.MarbleRed : KitBuilder.RoyalBlue;
                float safeOuter = s > 0 ? 39.4f : -39.4f;
                float cx = (s * 36f + safeOuter) * 0.5f;
                float w = Mathf.Abs(safeOuter - s * 36f);

                b.groundAO = false;
                b.Grid(new Vector3(cx, Floor1Y, -6.05f), w, 10.9f, 2, 6, (ix, iz) => (ix + iz) % 2 == 0 ? KitBuilder.ParquetLight : KitBuilder.ParquetDark);
                b.groundAO = true;

                // East & outer walls (flush inside x = ±40 palace return wall)
                b.BoxMinMax(new Vector3(Mathf.Min(s * 36f, safeOuter), Floor1Y, -11.8f), new Vector3(Mathf.Max(s * 36f, safeOuter), Floor1Y + 6.6f, -11.3f), accent);
                b.BoxMinMax(new Vector3(safeOuter - 0.35f, Floor1Y, -11.8f), new Vector3(safeOuter + 0.35f, Floor1Y + 6.6f, -0.8f), accent);
                // Decorative gilded medallion on the outer wall
                b.Ico(new Vector3(safeOuter - s * 0.42f, Floor1Y + 3.4f, -6.2f), new Vector3(0.22f, 1.4f, 1.4f), KitBuilder.Gold);

                KitBuilder.AddBoxMinMax(col, new Vector3(Mathf.Min(s * 36f, safeOuter), Floor1Y, -11.8f), new Vector3(Mathf.Max(s * 36f, safeOuter), Floor1Y + 6.6f, -11.3f));
                KitBuilder.AddBoxMinMax(col, new Vector3(safeOuter - 0.4f, Floor1Y, -11.8f), new Vector3(safeOuter + 0.4f, Floor1Y + 6.6f, -0.8f));

                var ch = PlaceProp(chandelier, new Vector3(s * 37.8f, Floor1Y + 9.2f, -6.2f), 0, root.transform);
                var lg = new GameObject("SalonLight");
                lg.transform.SetParent(ch.transform, false);
                lg.transform.localPosition = new Vector3(0, -2.5f, 0);
                var light = lg.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = s > 0 ? new Color(1f, 0.78f, 0.56f) : new Color(0.84f, 0.90f, 1f);
                light.intensity = 2.2f;
                light.range = 16f;
                light.shadows = LightShadows.None;

                PlaceProp(banquette, new Vector3(s * 37.8f, Floor1Y, -6.2f), 90, root.transform);
            }

            var meshGo = KitBuilder.MeshObject("EndSalons_Structure", KitBuilder.SaveMesh(b.ToMesh("EndSalons_Structure")), KitBuilder.MatFlat, root.transform);
            GameObjectUtility.SetStaticEditorFlags(meshGo, StaticEditorFlags.BatchingStatic);
        }

        static void BuildInteriorAtmosphere(Transform parent)
        {
            var atm = new GameObject("Interior Lighting & ReflectionProbes");
            atm.transform.SetParent(parent, false);

            // Warm pendant lights in Galerie Basse & over the Imperial Staircase
            Vector3[] lowLights = { new Vector3(-12, 4.8f, -5.5f), new Vector3(0, 4.8f, -5.5f), new Vector3(12, 4.8f, -5.5f), new Vector3(0, 9.5f, -16.5f) };
            foreach (var p in lowLights)
            {
                var go = new GameObject("WarmLight");
                go.transform.SetParent(atm.transform, false);
                go.transform.position = p;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.86f, 0.66f);
                l.intensity = 2.0f;
                l.range = 20f;
                l.shadows = LightShadows.None;
            }

            // Realtime (OnAwake) ReflectionProbe inside Galerie des Glaces so the 17 mirrors genuinely reflect the hall & windows!
            CreateProbe(atm.transform, "Probe_GalerieDesGlaces", new Vector3(0, Floor1Y + 3.6f, -6.2f), new Vector3(82, 11, 13), 256);
            CreateProbe(atm.transform, "Probe_GalerieBasse", new Vector3(0, 3.0f, -8.0f), new Vector3(50, 7, 22), 128);

            // Subtle floating sunlit dust motes inside the Galerie des Glaces
            var motes = new GameObject("SunbeamMotes");
            motes.transform.SetParent(atm.transform, false);
            motes.transform.position = new Vector3(0, Floor1Y + 3.2f, -5.5f);
            var ps = motes.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new Color(1f, 0.94f, 0.72f, 0.65f);
            main.maxParticles = 160;
            var em = ps.emission;
            em.rateOverTime = 18f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(68f, 5.5f, 8.5f);
            var pr = motes.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Mesh;
            pr.mesh = KitBuilder.DropMesh ? KitBuilder.DropMesh : AssetDatabase.LoadAssetAtPath<Mesh>($"{KitBuilder.MeshDir}/Jet_Drop.asset");
            pr.sharedMaterial = KitBuilder.MatChandelierGlow ? KitBuilder.MatChandelierGlow : AssetDatabase.LoadAssetAtPath<Material>($"{KitBuilder.MatDir}/M_ChandelierGlow.mat");
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        public static void CreateProbe(Transform parent, string name, Vector3 pos, Vector3 size, int res)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            rp.boxProjection = true;
            rp.size = size;
            rp.resolution = res;
            rp.intensity = 1.15f;
            rp.farClipPlane = 400f;
            rp.cullingMask = ~(1 << KitBuilder.MinimapLayer);
        }

        static GameObject PlaceProp(GameObject prefab, Vector3 pos, float yaw, Transform parent)
        {
            if (!prefab) return new GameObject("MissingProp");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            return go;
        }
    }
}
