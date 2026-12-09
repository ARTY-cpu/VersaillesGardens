using UnityEditor;
using UnityEngine;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Procedural prefabs for the missing Versailles gardens and historic fountains:
    ///   - Parterre du Nord: Fontaine de la Pyramide, Bassins des Couronnes
    ///   - Parterre du Midi & Orangerie: Bassins du Midi, Bassin de l'Orangerie, Orangerie Arcade, Cent-Marches stairs
    ///   - Allée Royale & Bassin d'Apollon: Interactive Apollo Fountain, descending stair, broderie parterre tiles
    /// </summary>
    public static class GardenExpansionKit
    {
        public static void Build()
        {
            BuildBroderieAndWalls();
            BuildExpansionStairs();
            BuildOrangerieFacade();
            BuildExpansionFountains();
        }

        // ================================================================= BRODERIE & RETAINING WALL

        static void BuildBroderieAndWalls()
        {
            // Ornate French formal parterre tile (gravel ground + scrolled boxwood / emerald lawn inlay)
            KitBuilder.Simple("Floor_Broderie_10x10", KitBuilder.KitDir, 201, b =>
            {
                b.Grid(Vector3.zero, 10, 10, 5, 5, (x, z) => (x + z) % 2 == 0 ? KitBuilder.GravelA : KitBuilder.GravelB);
                // Raised emerald diamond + scrolled corner arabesques in boxwood
                b.BoxMinMax(new Vector3(-4.3f, 0, -4.3f), new Vector3(4.3f, 0.10f, 4.3f), KitBuilder.Lawn1);
                b.BoxMinMax(new Vector3(-3.3f, 0.10f, -3.3f), new Vector3(3.3f, 0.14f, 3.3f), KitBuilder.GravelA);
                // Central diamond lawn medallion
                b.Prism(new Vector3(0, 0.12f, 0), 2.4f, 2.4f, 2.3f, 2.3f, 0.08f, 4, KitBuilder.Lawn2, 45f);
                // Boxwood border strips & corner knots
                b.BoxMinMax(new Vector3(-4.5f, 0, -4.5f), new Vector3(4.5f, 0.36f, -4.15f), KitBuilder.Hedge);
                b.BoxMinMax(new Vector3(-4.5f, 0, 4.15f), new Vector3(4.5f, 0.36f, 4.5f), KitBuilder.Hedge);
                b.BoxMinMax(new Vector3(-4.5f, 0, -4.15f), new Vector3(-4.15f, 0.36f, 4.15f), KitBuilder.HedgeLight);
                b.BoxMinMax(new Vector3(4.15f, 0, -4.15f), new Vector3(4.5f, 0.36f, 4.15f), KitBuilder.HedgeLight);
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        b.Ico(new Vector3(sx * 3.1f, 0.32f, sz * 3.1f), new Vector3(0.45f, 0.35f, 0.45f), KitBuilder.HedgeLight);
                b.Ico(new Vector3(0, 0.34f, 0), new Vector3(0.55f, 0.35f, 0.55f), KitBuilder.Hedge);
            }, go => KitBuilder.AddBox(go, new Vector3(0, -0.3f, 0), new Vector3(10, 0.6f, 10)), 0.03f);

            // 10 m tall retaining wall (Orangerie terrace drop: y = 0 down to y = -10)
            KitBuilder.Simple("Wall_Retaining_10m", KitBuilder.KitDir, 202, b =>
            {
                b.BoxMinMax(new Vector3(-1, 0, -1), new Vector3(1, 10, 0), KitBuilder.Stone);
                for (int i = 0; i < 16; i += 2)
                    b.BoxMinMax(new Vector3(-1, 0.5f + i * 0.56f, -0.1f), new Vector3(1, 0.5f + i * 0.56f + 0.48f, 0.06f), KitBuilder.StoneDark);
                b.BoxMinMax(new Vector3(-1, 0, -0.2f), new Vector3(1, 0.5f, 0.14f), KitBuilder.StoneDark);
                b.BoxMinMax(new Vector3(-1, 9.55f, -1), new Vector3(1, 10f, 0.24f), KitBuilder.Stone);
            }, go => KitBuilder.AddBoxMinMax(go, new Vector3(-1, 0, -1), new Vector3(1, 10, 0)));
        }

        // ================================================================= STAIRS

        static void BuildStairPrefab(string name, int seed, int risers, float rise, float tread)
        {
            float depth = risers * rise;
            float run = risers * tread;
            var b = new LowPolyMeshBuilder(seed) { jitter = 0.02f };
            for (int i = 0; i < risers - 1; i++)
            {
                float top = -rise * (i + 1);
                b.BoxMinMax(new Vector3(-1, -depth, tread * i), new Vector3(1, top, tread * (i + 1)), i % 2 == 0 ? KitBuilder.Stone : KitBuilder.StoneDark);
            }
            var mesh = KitBuilder.SaveMesh(b.ToMesh(name));
            var go = KitBuilder.MeshObject(name, mesh, KitBuilder.MatFlat);
            // Smooth ramp collider (and solid underside box) so CharacterController glides effortlessly
            var ramp = new GameObject("RampCollider");
            ramp.transform.SetParent(go.transform, false);
            float len = Mathf.Sqrt(run * run + depth * depth);
            float angle = Mathf.Atan2(depth, run) * Mathf.Rad2Deg;
            Vector3 normal = new Vector3(0, Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            ramp.transform.localPosition = new Vector3(0, -depth * 0.5f, run * 0.5f) - normal * 0.06f;
            ramp.transform.localRotation = Quaternion.Euler(angle, 0, 0);
            var rc = ramp.AddComponent<BoxCollider>();
            rc.size = new Vector3(2, 0.2f, len + 0.4f);
            KitBuilder.SavePrefab(go, KitBuilder.KitDir);
        }

        static void BuildExpansionStairs()
        {
            // Escaliers des Cent-Marches: 10 m drop over 30 m run (34 risers of ~0.294 m, tread 0.882 m)
            BuildStairPrefab("Stair_CentMarches_2m", 203, 34, 10f / 34f, 30f / 34f);

            // Latona -> Allée Royale (Tapis Vert) stair: 4 m drop (y = -6 to -10) over 12 m run
            BuildStairPrefab("Stair_Apollo_2m", 204, 14, 4f / 14f, 12f / 14f);
        }

        // ================================================================= ORANGERIE ARCADE

        static void BuildOrangerieFacade()
        {
            // Mansart's Orangerie gallery arcade (4 m wide, 10 m high, facing +Z in local space; rotated to face -X in scene)
            var b = new LowPolyMeshBuilder(205) { jitter = 0.02f };
            const float T = 1.4f;
            float gx = 1.15f, gy1 = 6.2f;
            // Massive rusticated stone piers & spandrel
            b.BoxMinMax(new Vector3(-2, 0, -T), new Vector3(-gx, 10, 0), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(gx, 0, -T), new Vector3(2, 10, 0), KitBuilder.Stone);
            b.BoxMinMax(new Vector3(-gx, gy1 + gx, -T), new Vector3(gx, 10, 0), KitBuilder.Stone);
            // Rusticated bands
            for (int i = 0; i < 14; i += 2)
            {
                float y = 0.4f + i * 0.62f;
                b.BoxMinMax(new Vector3(-2, y, 0), new Vector3(-gx - 0.05f, y + 0.52f, 0.08f), KitBuilder.StoneDark);
                b.BoxMinMax(new Vector3(gx + 0.05f, y, 0), new Vector3(2, y + 0.52f, 0.08f), KitBuilder.StoneDark);
            }
            // Semicircular arch reveal + keystone
            const int seg = 8;
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * gx, gy1 + Mathf.Sin(a0) * gx, 0);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * gx, gy1 + Mathf.Sin(a1) * gx, 0);
                float top = gy1 + gx;
                b.Quad(p0, p1, new Vector3(p1.x, top, 0), new Vector3(p0.x, top, 0), Vector3.forward, KitBuilder.Stone);
                b.aoBias = 0.72f;
                b.Quad(p0, p1, p1 + Vector3.back * 0.65f, p0 + Vector3.back * 0.65f, new Vector3(0, gy1, 0) - (p0 + p1) * 0.5f, KitBuilder.StoneDark);
                b.aoBias = 1.0f;
            }
            b.BoxMinMax(new Vector3(-0.22f, gy1 + gx - 0.35f, -0.02f), new Vector3(0.22f, gy1 + gx + 0.15f, 0.14f), KitBuilder.Stone);
            // Recessed dark glazed doors + white wooden mullions
            b.aoBias = 0.75f;
            b.Quad(new Vector3(-gx, 0, -0.55f), new Vector3(gx, 0, -0.55f), new Vector3(gx, gy1 + gx, -0.55f), new Vector3(-gx, gy1 + gx, -0.55f), Vector3.forward, KitBuilder.Glass);
            b.aoBias = 1.0f;
            b.BoxMinMax(new Vector3(-0.05f, 0, -0.55f), new Vector3(0.05f, gy1 + gx, -0.46f), KitBuilder.Frame);
            for (float y = 1.1f; y < gy1 + 0.2f; y += 1.15f)
                b.BoxMinMax(new Vector3(-gx, y - 0.04f, -0.55f), new Vector3(gx, y + 0.04f, -0.46f), KitBuilder.Frame);
            // Top cornice & entablature
            b.BoxMinMax(new Vector3(-2, 9.2f, -T), new Vector3(2, 10f, 0.32f), KitBuilder.Stone);

            var go = KitBuilder.MeshObject("Orangerie_Arcade_4m", KitBuilder.SaveMesh(b.ToMesh("Orangerie_Arcade_4m")), KitBuilder.MatFlat);
            KitBuilder.AddBoxMinMax(go, new Vector3(-2, 0, -T), new Vector3(2, 10, 0));
            KitBuilder.SavePrefab(go, KitBuilder.KitDir);
        }

        // ================================================================= HISTORIC FOUNTAINS

        static void BuildExpansionFountains()
        {
            var vert = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.InterDir}/Fountain_Jet_Vertical.prefab");
            var arc = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitBuilder.InterDir}/Fountain_Jet_Arc.prefab");

            BuildPyramidFountain(vert, arc);
            BuildCrownFountain(vert, arc);
            BuildMidiFountain(vert, arc);
            BuildOrangerieFountain(vert, arc);
            BuildApolloFountain(vert, arc);
        }

        /// <summary>Fontaine de la Pyramide (Parterre du Nord): Girardon's 4-tier sculpted pyramidal cascade.</summary>
        static void BuildPyramidFountain(GameObject vert, GameObject arc)
        {
            const float r = 8.0f;
            var b = new LowPolyMeshBuilder(210) { jitter = 0.03f };
            b.Ring(Vector3.zero, r, r, r - 0.75f, r - 0.75f, 0.55f, 32, KitBuilder.Marble, true, -0.6f, KitBuilder.Stone);
            b.Disc(new Vector3(0, -0.55f, 0), r - 0.75f, r - 0.75f, 32, KitBuilder.PoolBed, 3);

            // Four superimposed lead/bronze & gilded marble tazzas supported by tritons/dolphins
            float[] radii = { 3.6f, 2.5f, 1.6f, 0.9f };
            float y = -0.5f;
            float[] bowlTops = new float[4];
            for (int k = 0; k < 4; k++)
            {
                float h = k == 0 ? 1.5f : 1.15f;
                // Sculpted pedestal / supporting tritons
                b.Prism(new Vector3(0, y, 0), radii[k] * 0.42f, radii[k] * 0.42f, radii[k] * 0.35f, radii[k] * 0.35f, h * 0.78f, 8, KitBuilder.Bronze);
                for (int t = 0; t < 4; t++)
                {
                    float a = (t + k * 0.5f) * Mathf.PI * 0.5f;
                    Vector3 tp = new Vector3(Mathf.Cos(a) * radii[k] * 0.52f, y + 0.1f, Mathf.Sin(a) * radii[k] * 0.52f);
                    b.Ico(tp + Vector3.up * (h * 0.4f), new Vector3(0.28f, h * 0.36f, 0.28f), KitBuilder.Gold);
                }
                // Flared basin dish
                b.Prism(new Vector3(0, y + h * 0.72f, 0), radii[k] * 0.55f, radii[k] * 0.55f, radii[k], radii[k], h * 0.32f, 16, KitBuilder.Marble, 0, true, false, KitBuilder.WaterCol);
                b.Ring(new Vector3(0, y + h, 0), radii[k], radii[k], radii[k] * 0.88f, radii[k] * 0.88f, 0.14f, 16, KitBuilder.Gold, false);
                y += h;
                bowlTops[k] = y;
            }
            // Summit vase
            KitBuilder.Urn(b, new Vector3(0, bowlTops[3], 0), 1.2f, KitBuilder.Gold);

            var go = KitBuilder.MeshObject("Fountain_Pyramid", KitBuilder.SaveMesh(b.ToMesh("Fountain_Pyramid")), KitBuilder.MatFlat);
            var water = new LowPolyMeshBuilder(211) { jitter = 0.03f };
            water.Disc(new Vector3(0, 0.3f, 0), r - 0.75f, r - 0.75f, 32, KitBuilder.WaterCol, 4);
            var w = KitBuilder.MeshObject("Water", KitBuilder.SaveMesh(water.ToMesh("Fountain_Pyramid_Water")), KitBuilder.MatWater, go.transform);
            w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = KitBuilder.RingCollider("Collider_PyramidRim", r, r, r - 0.75f, r - 0.75f, 1.4f);

            var jets = new GameObject("Jets"); jets.transform.SetParent(go.transform, false);
            // Cascading water arcs spilling outward from tier to tier + perimeter jets
            for (int i = 0; i < 8; i++)
            {
                float a = 2 * Mathf.PI * i / 8f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                KitBuilder.AddArcJet(jets, arc, dir * (radii[1] * 0.92f) + Vector3.up * (bowlTops[1] + 0.1f), dir * (radii[0] * 0.85f) + Vector3.up * bowlTops[0], 40);
                KitBuilder.AddArcJet(jets, arc, dir * (r - 0.45f) + Vector3.up * 0.55f, dir * (radii[0] * 0.75f) + Vector3.up * (bowlTops[0] + 0.2f), 58);
            }
            KitBuilder.AddVerticalJet(jets, vert, new Vector3(0, bowlTops[3] + 0.9f, 0), 5.5f, 0.24f).transform.Find("Nozzle").gameObject.SetActive(false);

            var f = go.AddComponent<Fountain>();
            f.displayName = "Pyramid Fountain";
            f.soundVolume = 0.9f;
            KitBuilder.SavePrefab(go, KitBuilder.InterDir);
        }

        /// <summary>Bassin des Couronnes (Parterre du Nord): circular basin with gilded royal crown & sirens.</summary>
        static void BuildCrownFountain(GameObject vert, GameObject arc)
        {
            const float r = 7.0f;
            var b = new LowPolyMeshBuilder(212) { jitter = 0.03f };
            b.Ring(Vector3.zero, r, r, r - 0.7f, r - 0.7f, 0.52f, 28, KitBuilder.Marble, true, -0.6f, KitBuilder.Stone);
            b.Disc(new Vector3(0, -0.55f, 0), r - 0.7f, r - 0.7f, 28, KitBuilder.PoolBed, 2);
            // Sculpted rockery + 3 gilded sirens holding up a royal crown
            b.Ico(new Vector3(0, 0.2f, 0), new Vector3(2.2f, 1.0f, 2.2f), KitBuilder.StoneDark, 1, 0.12f);
            for (int i = 0; i < 3; i++)
            {
                float a = 2 * Mathf.PI * i / 3f;
                KitBuilder.Figure(b, new Vector3(Mathf.Cos(a) * 0.9f, 0.9f, Mathf.Sin(a) * 0.9f), 0.95f, KitBuilder.Gold, 2, -a * Mathf.Rad2Deg + 90);
            }
            b.Ring(new Vector3(0, 2.4f, 0), 1.35f, 1.35f, 1.0f, 1.0f, 0.45f, 12, KitBuilder.Gold);
            for (int i = 0; i < 6; i++)
            {
                float a = 2 * Mathf.PI * i / 6f;
                b.Cone(new Vector3(Mathf.Cos(a) * 1.18f, 2.85f, Mathf.Sin(a) * 1.18f), 0.14f, 0.45f, 4, KitBuilder.Gold);
            }

            var go = KitBuilder.MeshObject("Fountain_Crown", KitBuilder.SaveMesh(b.ToMesh("Fountain_Crown")), KitBuilder.MatFlat);
            var water = new LowPolyMeshBuilder(213) { jitter = 0.03f };
            water.Disc(new Vector3(0, 0.3f, 0), r - 0.7f, r - 0.7f, 28, KitBuilder.WaterCol, 3);
            var w = KitBuilder.MeshObject("Water", KitBuilder.SaveMesh(water.ToMesh("Fountain_Crown_Water")), KitBuilder.MatWater, go.transform);
            w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = KitBuilder.RingCollider("Collider_CrownRim", r, r, r - 0.7f, r - 0.7f, 1.4f);

            var jets = new GameObject("Jets"); jets.transform.SetParent(go.transform, false);
            for (int i = 0; i < 6; i++)
            {
                float a = 2 * Mathf.PI * i / 6f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.18f, 3.0f, Mathf.Sin(a) * 1.18f);
                KitBuilder.AddArcJet(jets, arc, p, new Vector3(Mathf.Cos(a) * 4.5f, 0.35f, Mathf.Sin(a) * 4.5f), 55);
            }
            KitBuilder.AddVerticalJet(jets, vert, new Vector3(0, 2.8f, 0), 6.5f, 0.25f).transform.Find("Nozzle").gameObject.SetActive(false);

            go.AddComponent<Fountain>().displayName = "Crown Basin";
            KitBuilder.SavePrefab(go, KitBuilder.InterDir);
        }

        /// <summary>Bassin du Parterre du Midi: circular marble basin with gilded floral sheaf jet.</summary>
        static void BuildMidiFountain(GameObject vert, GameObject arc)
        {
            const float r = 7.0f;
            var b = new LowPolyMeshBuilder(214) { jitter = 0.03f };
            b.Ring(Vector3.zero, r, r, r - 0.7f, r - 0.7f, 0.52f, 28, KitBuilder.Marble, true, -0.6f, KitBuilder.Stone);
            b.Disc(new Vector3(0, -0.55f, 0), r - 0.7f, r - 0.7f, 28, KitBuilder.PoolBed, 2);
            b.Prism(new Vector3(0, -0.55f, 0), 1.6f, 1.6f, 1.1f, 1.1f, 1.4f, 12, KitBuilder.Marble);
            KitBuilder.Urn(b, new Vector3(0, 0.85f, 0), 1.8f, KitBuilder.Bronze);
            b.Ico(new Vector3(0, 2.1f, 0), new Vector3(0.45f, 0.55f, 0.45f), KitBuilder.Gold);

            var go = KitBuilder.MeshObject("Fountain_Midi", KitBuilder.SaveMesh(b.ToMesh("Fountain_Midi")), KitBuilder.MatFlat);
            var water = new LowPolyMeshBuilder(215) { jitter = 0.03f };
            water.Disc(new Vector3(0, 0.3f, 0), r - 0.7f, r - 0.7f, 28, KitBuilder.WaterCol, 3);
            var w = KitBuilder.MeshObject("Water", KitBuilder.SaveMesh(water.ToMesh("Fountain_Midi_Water")), KitBuilder.MatWater, go.transform);
            w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = KitBuilder.RingCollider("Collider_MidiRim", r, r, r - 0.7f, r - 0.7f, 1.4f);

            var jets = new GameObject("Jets"); jets.transform.SetParent(go.transform, false);
            for (int i = 0; i < 8; i++)
            {
                float a = 2 * Mathf.PI * i / 8f;
                Vector3 p = new Vector3(Mathf.Cos(a) * (r - 0.4f), 0.55f, Mathf.Sin(a) * (r - 0.4f));
                KitBuilder.AddArcJet(jets, arc, p, new Vector3(Mathf.Cos(a) * 1.4f, 1.8f, Mathf.Sin(a) * 1.4f), 58);
            }
            KitBuilder.AddVerticalJet(jets, vert, new Vector3(0, 2.3f, 0), 7.5f, 0.28f).transform.Find("Nozzle").gameObject.SetActive(false);

            go.AddComponent<Fountain>().displayName = "Parterre du Midi Basin";
            KitBuilder.SavePrefab(go, KitBuilder.InterDir);
        }

        /// <summary>Grand Bassin de l'Orangerie (Ø 28 m circular basin with monumental central plume).</summary>
        static void BuildOrangerieFountain(GameObject vert, GameObject arc)
        {
            const float r = 14.0f;
            var b = new LowPolyMeshBuilder(216) { jitter = 0.03f };
            b.Ring(Vector3.zero, r, r, r - 0.95f, r - 0.95f, 0.58f, 44, KitBuilder.Marble, true, -0.6f, KitBuilder.Stone);
            b.Disc(new Vector3(0, -0.55f, 0), r - 0.95f, r - 0.95f, 44, KitBuilder.PoolBed, 3);
            // Central tiered octagonal bronze/marble plinth
            b.Prism(new Vector3(0, -0.55f, 0), 3.2f, 3.2f, 2.6f, 2.6f, 1.15f, 8, KitBuilder.Stone);
            b.Prism(new Vector3(0, 0.6f, 0), 1.8f, 1.8f, 1.3f, 1.3f, 0.9f, 8, KitBuilder.Marble);
            b.Prism(new Vector3(0, 1.5f, 0), 0.9f, 0.9f, 0.55f, 0.55f, 0.8f, 8, KitBuilder.Gold);

            var go = KitBuilder.MeshObject("Fountain_Orangerie", KitBuilder.SaveMesh(b.ToMesh("Fountain_Orangerie")), KitBuilder.MatFlat);
            var water = new LowPolyMeshBuilder(217) { jitter = 0.03f };
            water.Disc(new Vector3(0, 0.32f, 0), r - 0.95f, r - 0.95f, 44, KitBuilder.WaterCol, 5);
            var w = KitBuilder.MeshObject("Water", KitBuilder.SaveMesh(water.ToMesh("Fountain_Orangerie_Water")), KitBuilder.MatWater, go.transform);
            w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = KitBuilder.RingCollider("Collider_OrangerieRim", r, r, r - 0.95f, r - 0.95f, 1.4f);

            var jets = new GameObject("Jets"); jets.transform.SetParent(go.transform, false);
            for (int i = 0; i < 12; i++)
            {
                float a = 2 * Mathf.PI * i / 12f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 4.5f, 0.38f, Mathf.Sin(a) * 4.5f);
                KitBuilder.AddArcJet(jets, arc, p, new Vector3(Mathf.Cos(a) * 1.1f, 3.2f, Mathf.Sin(a) * 1.1f), 64);
            }
            KitBuilder.AddVerticalJet(jets, vert, new Vector3(0, 2.3f, 0), 11.5f, 0.42f).transform.Find("Nozzle").gameObject.SetActive(false);

            var f = go.AddComponent<Fountain>();
            f.displayName = "Orangerie Basin";
            f.soundVolume = 1.0f;
            KitBuilder.SavePrefab(go, KitBuilder.InterDir);
        }

        /// <summary>Interactive Bassin d'Apollon: 56 x 40 m basin, gilded Chariot of Apollo, 4 rearing horses, 4 tritons, monumental plumes.</summary>
        static void BuildApolloFountain(GameObject vert, GameObject arc)
        {
            const float rx = 28f, rz = 20f;
            var b = new LowPolyMeshBuilder(218) { jitter = 0.03f };
            b.Ring(Vector3.zero, rx, rz, rx - 1.2f, rz - 1.2f, 0.62f, 56, KitBuilder.Marble, true, -0.6f, KitBuilder.Stone);
            b.Disc(new Vector3(0, -0.55f, 0), rx - 1.2f, rz - 1.2f, 56, KitBuilder.PoolBed, 4);

            // Submerged sculpted reef base
            b.Ico(new Vector3(0, -0.1f, 0), new Vector3(6.5f, 1.1f, 5.5f), KitBuilder.StoneDark, 1, 0.14f);

            // Apollo's gilded chariot (facing -Z, east toward the Palace, as in history!)
            b.Prism(new Vector3(0, 0.7f, 2.2f), 2.1f, 2.4f, 2.5f, 2.7f, 1.5f, 8, KitBuilder.Gold);
            // Chariot wheels
            foreach (float sx in new[] { -2.2f, 2.2f })
                b.Ico(new Vector3(sx, 1.1f, 2.4f), new Vector3(0.32f, 1.15f, 1.15f), KitBuilder.Gold);
            // Apollo standing heroically holding the reins
            KitBuilder.Figure(b, new Vector3(0, 2.15f, 2.2f), 2.0f, KitBuilder.Gold, 0, 180);

            // Four rearing gilded horses surging from the waves
            float[] hx = { -3.6f, -1.2f, 1.2f, 3.6f };
            for (int i = 0; i < 4; i++)
            {
                float x = hx[i];
                float zOff = (i == 1 || i == 2) ? -3.4f : -2.6f;
                float tilt = (i - 1.5f) * 10f;
                b.SetTRS(new Vector3(x, 0.75f, zOff), new Vector3(0, 180 + tilt, 0));
                // Torso, neck, head, rearing forelegs
                b.Ico(new Vector3(0, 0.8f, 0), new Vector3(0.62f, 0.72f, 1.45f), KitBuilder.Gold);
                b.Limb(new Vector3(0, 1.1f, 0.9f), new Vector3(0, 2.4f, 1.6f), 0.42f, 0.28f, KitBuilder.Gold, 6);
                b.Ico(new Vector3(0, 2.55f, 1.95f), new Vector3(0.30f, 0.34f, 0.58f), KitBuilder.Gold);
                b.Limb(new Vector3(-0.35f, 0.9f, 0.9f), new Vector3(-0.45f, 1.8f, 1.8f), 0.16f, 0.11f, KitBuilder.Gold, 5);
                b.Limb(new Vector3(0.35f, 0.9f, 0.9f), new Vector3(0.45f, 1.95f, 1.75f), 0.16f, 0.11f, KitBuilder.Gold, 5);
                b.ResetTRS();
            }

            // Four tritons blowing conch shells around the chariot
            Vector3[] tritons = { new Vector3(-6.2f, 0.3f, -1.5f), new Vector3(6.2f, 0.3f, -1.5f), new Vector3(-5.2f, 0.3f, 3.8f), new Vector3(5.2f, 0.3f, 3.8f) };
            for (int i = 0; i < tritons.Length; i++)
            {
                float yaw = Mathf.Atan2(-tritons[i].x, -tritons[i].z) * Mathf.Rad2Deg;
                KitBuilder.Figure(b, tritons[i], 1.25f, KitBuilder.Gold, 2, yaw);
            }

            var go = KitBuilder.MeshObject("Fountain_Apollo", KitBuilder.SaveMesh(b.ToMesh("Fountain_Apollo")), KitBuilder.MatFlat);
            var water = new LowPolyMeshBuilder(219) { jitter = 0.03f };
            water.Disc(new Vector3(0, 0.34f, 0), rx - 1.2f, rz - 1.2f, 56, KitBuilder.WaterCol, 6);
            var w = KitBuilder.MeshObject("Water", KitBuilder.SaveMesh(water.ToMesh("Fountain_Apollo_Water")), KitBuilder.MatWater, go.transform);
            w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = KitBuilder.RingCollider("Collider_ApolloRim", rx, rz, rx - 1.2f, rz - 1.2f, 1.5f);

            var jets = new GameObject("Jets"); jets.transform.SetParent(go.transform, false);
            // Iconic triple plumes of Apollo (central 14.5 m + two flanking 10.5 m)
            KitBuilder.AddVerticalJet(jets, vert, new Vector3(0, 3.4f, 4.0f), 14.5f, 0.50f).transform.Find("Nozzle").gameObject.SetActive(false);
            KitBuilder.AddVerticalJet(jets, vert, new Vector3(-6.5f, 0.4f, 2.0f), 10.0f, 0.35f);
            KitBuilder.AddVerticalJet(jets, vert, new Vector3(6.5f, 0.4f, 2.0f), 10.0f, 0.35f);

            // Dramatic converging arc jets from the 4 tritons & horses
            foreach (var tp in tritons)
                KitBuilder.AddArcJet(jets, arc, tp + Vector3.up * 1.9f, new Vector3(tp.x * 2.1f, 0.4f, tp.z * 2.1f), 56);
            for (int i = 0; i < 4; i++)
                KitBuilder.AddArcJet(jets, arc, new Vector3(hx[i], 1.8f, -4.5f), new Vector3(hx[i] * 2.2f, 0.4f, -11.5f), 50);

            var f = go.AddComponent<Fountain>();
            f.displayName = "Apollo Fountain";
            f.soundVolume = 1.0f;
            KitBuilder.SavePrefab(go, KitBuilder.InterDir);
        }
    }
}
