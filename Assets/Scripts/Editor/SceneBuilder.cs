using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Assembles the expanded Versailles scene from the procedural prefab kit (1 unit = 1 m):
    ///
    ///   Axis: +Z points west (Palace -> Parterre d'Eau -> Latona -> Tapis Vert -> Apollo -> Grand Canal).
    ///         +X points north (Parterre du Nord), -X points south (Parterre du Midi & Orangerie).
    ///   Levels:
    ///     y = +6.35 m : Palace 1st floor (Galerie des Glaces, Salon de la Guerre, Salon de la Paix)
    ///     y =  0.00 m : Palace ground floor (Galerie Basse), Terrace, Parterre d'Eau, Parterre du Nord, Parterre du Midi
    ///     y = -6.00 m : Parterre & Bassin de Latone, Bassins des Lézards
    ///     y = -10.0 m : Parterre de l'Orangerie (via Cent-Marches), Allée Royale (Tapis Vert), Bassin d'Apollon
    ///
    /// Menu: Versailles > 2. Build scene
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/VersaillesGardens.unity";
        const float Upper = 0f, Lower = -6f, Vista = -10f;

        static GameObject P(string name, string dir = KitBuilder.KitDir) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{name}.prefab");

        static GameObject Place(GameObject prefab, Vector3 pos, float yaw, Transform parent, Vector3? scale = null, bool isStatic = true)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (scale.HasValue) go.transform.localScale = scale.Value;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            return go.transform;
        }

        [MenuItem("Versailles/2. Build scene", priority = 2)]
        public static void BuildScene()
        {
            EnsureLayer(KitBuilder.MinimapLayer, "MinimapIcon");
            EnsureLayer(KitBuilder.PalaceRoofLayer, "PalaceRoof");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var env = Group("Environment");
            BuildFloors(Group("Floors", env));
            BuildTerraceEdge(Group("Terrace edge & stairs", env));
            BuildHedges(Group("Hedges & gates", env));
            BuildPalace(Group("Palace", env));

            var fountains = Group("Fountains");
            BuildParterreDEau(Group("Parterre d'Eau", env), fountains);
            BuildLatona(Group("Latona parterre", env), fountains);
            GardenExpansionScene.BuildParterreDuNord(env, fountains);
            GardenExpansionScene.BuildParterreDuMidiAndOrangerie(env, fountains);
            GardenExpansionScene.BuildAlleeRoyaleAndApollo(env, fountains);

            BuildPlanting(Group("Planting", env));
            BuildVista(Group("Vista (not walkable)", env));
            BuildZones(Group("Area zones"));
            BuildLightingAndPlayer();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Versailles] Expanded scene built (12 fountains + Palace Interior): " + ScenePath);
        }

        // ------------------------------------------------------------------ floors

        static bool IsPoolTile(float cx, float cz) => Mathf.Abs(cx) > 10 && Mathf.Abs(cx) < 50 && cz > 20 && cz < 70;
        static bool IsLawnTile(float cx, float cz) => Mathf.Abs(cx) > 20 && Mathf.Abs(cx) < 50 && ((cz > 110 && cz < 140) || (cz > 160 && cz < 190));

        static void BuildFloors(Transform parent)
        {
            var gravel = P("Floor_Gravel_10x10"); var paving = P("Floor_Paving_10x10");
            var lawn = P("Floor_Lawn_10x10"); var forest = P("Floor_Forest_10x10");

            for (float cx = -55; cx <= 55; cx += 10)
            {
                Place(paving, new Vector3(cx, Upper, 5), 0, parent);
                for (float cz = 15; cz <= 85; cz += 10)
                    if (!IsPoolTile(cx, cz)) Place(gravel, new Vector3(cx, Upper, cz), 0, parent);
                for (float cz = 95; cz <= 225; cz += 10)
                    Place(IsLawnTile(cx, cz) ? lawn : gravel, new Vector3(cx, Lower, cz), 0, parent);
            }
            // terrace in front of the recessed wings
            foreach (float cx in new[] { -55f, -45f, 45f, 55f })
                foreach (float cz in new[] { -15f, -5f })
                    Place(paving, new Vector3(cx, Upper, cz), 0, parent);

            // woodland floors strictly outside all visitable garden zones
            Place(forest, new Vector3(205, Upper - 0.05f, 35), 0, parent, new Vector3(11, 1, 12));
            Place(forest, new Vector3(-310, Vista - 1.2f, 45), 0, parent, new Vector3(18, 1, 28));
            foreach (float s in new[] { -1f, 1f })
                Place(forest, new Vector3(s * 105, Lower - 0.04f, 160.5f), 0, parent, new Vector3(9, 1, 14.1f));
        }

        // ------------------------------------------------------------------ retaining wall, balustrade, stairs

        static void BuildTerraceEdge(Transform parent)
        {
            var wall = P("Wall_Retaining_2m"); var bal = P("Balustrade_2m"); var post = P("Balustrade_Post");
            var flight = P("Stair_Flight_2m");

            bool IsStair(float x) => Mathf.Abs(x) < 10 || (Mathf.Abs(x) > 50 && Mathf.Abs(x) < 56);

            // Core Parterre d'Eau terrace edge (z = 90, x in [-59, 59]); North & South edges built by GardenExpansionScene
            for (float x = -59; x <= 59; x += 2)
            {
                if (IsStair(x)) Place(flight, new Vector3(x, Upper, 90), 0, parent);
                else
                {
                    Place(wall, new Vector3(x, Lower, 90), 0, parent);
                    Place(bal, new Vector3(x, Upper, 89.6f), 0, parent);
                }
            }

            // End of Latona lower level (z = 231): open central 12 m staircase (x in [-6, 6]) down to Allée Royale!
            for (float x = -139; x <= 139; x += 2)
            {
                if (Mathf.Abs(x) >= 6) Place(wall, new Vector3(x, Vista - 2, 231), 0, parent);
                if (Mathf.Abs(x) < 60 && Mathf.Abs(x) >= 6) Place(bal, new Vector3(x, Lower, 230.6f), 0, parent);
            }

            foreach (float x in new[] { -60f, -56f, -50f, -10f, 10f, 50f, 56f, 60f })
                Place(post, new Vector3(x, Upper, 89.6f), 0, parent);
            foreach (float x in new[] { -60f, -6.3f, 6.3f, 60f })
                Place(post, new Vector3(x, Lower, 230.6f), 0, parent);

            // stair-head vases
            var vase = P("Vase_Urn", KitBuilder.PropDir);
            foreach (float x in new[] { -12f, 12f, -48f, 48f, -58f, 58f })
                Place(vase, new Vector3(x, Upper, 87.6f), 0, parent);
            foreach (float x in new[] { -8f, 8f })
                Place(vase, new Vector3(x, Lower, 228.5f), 0, parent);
        }

        // ------------------------------------------------------------------ hedges

        static void BuildHedges(Transform parent)
        {
            var hedge = P("Hedge_Tall_2m"); var arch = P("Hedge_Arch_4m"); var gate = P("Gate_Iron_2m");
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * 60.7f;
                // Upper terrace hedges: leave wide open passages at z in [-14, 8] and z in [39, 51]
                // connecting seamlessly into Parterre du Nord (+X) and Parterre du Midi (-X)
                for (float z = -19; z <= 89; z += 2)
                {
                    if ((z >= -15 && z <= 9) || (z >= 39 && z <= 51)) continue;
                    Place(hedge, new Vector3(x, Upper, z), 90, parent);
                }
                // Lower Latona level hedges
                for (float z = 91; z <= 229; z += 2)
                {
                    if (z > 167 && z < 173) continue;
                    Place(hedge, new Vector3(x, Lower, z), 90, parent);
                }
                Place(arch, new Vector3(x, Lower, 170), 90, parent);
                Place(gate, new Vector3(x, Lower, 170), 90, parent);
            }
        }

        // ------------------------------------------------------------------ palace garden front + interior

        static void BuildPalace(Transform parent)
        {
            var win = P("Facade_Bay_Window_4m");
            var galleryBay = P("Facade_Bay_Gallery_4m");
            var entranceBay = P("Facade_Bay_Entrance_4m");
            var body = P("Palace_Body");

            // Central corps de logis garden front (z = 0, x = -38 .. +38):
            // Open entrance arches at x = ±2 + transparent glazed Galerie des Glaces windows across x = -34..+34!
            for (float x = -38; x <= 38; x += 4)
            {
                GameObject bayPrefab = Mathf.Abs(x) < 4f ? entranceBay
                    : Mathf.Abs(x) <= 34.5f ? galleryBay
                    : win;
                Place(bayPrefab, new Vector3(x, Upper, 0), 0, parent);
            }

            // Side return walls of the central projection (x = ±40, z = -2 .. -18)
            for (float z = -2; z >= -18; z -= 4)
            {
                Place(win, new Vector3(40, Upper, z), 90, parent);
                Place(win, new Vector3(-40, Upper, z), -90, parent);
            }
            // Recessed North & South wings facing Parterre du Nord and Parterre du Midi (z = -20)
            for (float x = 42; x <= 118; x += 4)
            {
                Place(win, new Vector3(x, Upper, -20), 0, parent);
                Place(win, new Vector3(-x, Upper, -20), 0, parent);
            }

            // Rear palace body sits cleanly behind z = -20.6 so it never intersects Galerie Basse or Galerie des Glaces!
            var rearBody = Place(body, new Vector3(0, Upper, -41.1f), 0, parent, new Vector3(79.2f, 17.42f, 41f));
            var northWing = Place(body, new Vector3(80, Upper, -50.5f), 0, parent, new Vector3(80f, 17.42f, 59f));
            var southWing = Place(body, new Vector3(-80, Upper, -50.5f), 0, parent, new Vector3(80f, 17.42f, 59f));
            rearBody.layer = KitBuilder.PalaceRoofLayer;
            northWing.layer = KitBuilder.PalaceRoofLayer;
            southWing.layer = KitBuilder.PalaceRoofLayer;

            // Build the full walkable Palace Interior (Galerie Basse, Imperial Staircase, Galerie des Glaces, Salons Guerre & Paix)
            PalaceInteriorBuilder.BuildPalaceInterior(parent);
        }

        // ------------------------------------------------------------------ Parterre d'Eau

        static void BuildPool(Transform parent, float x0, float x1, float z0, float z1)
        {
            var rim = P("PoolRim_2m"); var corner = P("PoolRim_Corner"); var water = P("Water_10x10");
            for (float x = x0 + 5; x < x1; x += 10)
                for (float z = z0 + 5; z < z1; z += 10)
                    Place(water, new Vector3(x, Upper, z), 0, parent);
            for (float x = x0 + 1; x < x1; x += 2)
            {
                Place(rim, new Vector3(x, Upper, z0), 0, parent);
                Place(rim, new Vector3(x, Upper, z1), 180, parent);
            }
            for (float z = z0 + 1; z < z1; z += 2)
            {
                Place(rim, new Vector3(x0, Upper, z), 90, parent);
                Place(rim, new Vector3(x1, Upper, z), -90, parent);
            }
            Place(corner, new Vector3(x0, Upper, z0), 0, parent);
            Place(corner, new Vector3(x1, Upper, z0), -90, parent);
            Place(corner, new Vector3(x1, Upper, z1), 180, parent);
            Place(corner, new Vector3(x0, Upper, z1), 90, parent);
        }

        static Fountain MakeBasinFountain(Transform parent, string name, Vector3 center)
        {
            var vert = P("Fountain_Jet_Vertical", KitBuilder.InterDir);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            float[] zs = { -14, 0, 14 }; float[] hs = { 5f, 8.5f, 5f };
            for (int i = 0; i < 3; i++)
            {
                var j = (GameObject)PrefabUtility.InstantiatePrefab(vert, root.transform);
                j.transform.localPosition = new Vector3(0, 0.3f, zs[i]);
                var fj = j.GetComponent<FountainJet>();
                fj.strength = hs[i]; fj.columnRadius = i == 1 ? 0.32f : 0.22f;
            }
            var f = root.AddComponent<Fountain>();
            f.displayName = name;
            return f;
        }

        static void PlaceValve(Transform parent, Fountain f, Vector3 pos, float yaw)
        {
            var v = Place(P("Valve_Regard", KitBuilder.InterDir), pos, yaw, parent, null, false);
            v.name = "Valve - " + f.displayName;
            var valve = v.GetComponent<FountainValve>();
            valve.fountain = f;
            valve.displayName = f.displayName + " valve";
        }

        static void BuildParterreDEau(Transform parent, Transform fountains)
        {
            var river = P("Statue_Bronze_River", KitBuilder.PropDir);
            var nymph = P("Statue_Bronze_Nymph", KitBuilder.PropDir);
            var kids = P("Statue_Bronze_Children", KitBuilder.PropDir);
            var bench = P("Bench_Stone", KitBuilder.PropDir);
            foreach (float s in new[] { 1f, -1f })
            {
                float inner = 10 * s, outer = 50 * s;
                BuildPool(parent, Mathf.Min(inner, outer), Mathf.Max(inner, outer), 20, 70);
                const float rimTop = 0.52f;
                foreach (float x in new[] { 20f, 40f })
                {
                    Place(river, new Vector3(x * s, rimTop, 19.5f), 180, parent);
                    Place(river, new Vector3(x * s, rimTop, 70.5f), 0, parent);
                }
                foreach (float z in new[] { 32f, 58f })
                {
                    Place(nymph, new Vector3((10 - 0.5f) * s, rimTop, z), -90 * s, parent);
                    Place(kids, new Vector3((50 + 0.5f) * s, rimTop, z), 90 * s, parent);
                }
                Place(bench, new Vector3(7.2f * s, Upper, 30), 90 * s, parent);
                Place(bench, new Vector3(7.2f * s, Upper, 60), 90 * s, parent);

                var f = MakeBasinFountain(fountains, s > 0 ? "North Basin" : "South Basin", new Vector3(30 * s, Upper, 45));
                PlaceValve(fountains, f, new Vector3(6.6f * s, Upper, 45), -90 * s);
            }
        }

        // ------------------------------------------------------------------ Latona parterre

        static void BuildLatona(Transform parent, Transform fountains)
        {
            var latona = Place(KitBuilder.LatonaPrefab ? KitBuilder.LatonaPrefab : P("Fountain_Latona", KitBuilder.InterDir),
                new Vector3(0, Lower, 150), 0, fountains, null, false);
            PlaceValve(fountains, latona.GetComponent<Fountain>(), new Vector3(0, Lower, 129), 180);

            var lizard = P("Fountain_Lizard", KitBuilder.InterDir);
            var yewA = P("Yew_Cone_A", KitBuilder.PropDir); var yewB = P("Yew_Cone_B", KitBuilder.PropDir);
            var low = P("Hedge_Low_2m"); var vase = P("Vase_Urn", KitBuilder.PropDir);
            foreach (float s in new[] { 1f, -1f })
            {
                var lz = Place(lizard, new Vector3(30 * s, Lower, 210), 0, fountains, null, false);
                var f = lz.GetComponent<Fountain>();
                f.displayName = s > 0 ? "North Lizard Basin" : "South Lizard Basin";
                lz.name = f.displayName;
                PlaceValve(fountains, f, new Vector3(30 * s, Lower, 197.5f), 180);
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2 / 8;
                    Vector3 p = new Vector3(30 * s + Mathf.Sin(a) * 11.5f, Lower, 210 + Mathf.Cos(a) * 11.5f);
                    if (Mathf.Cos(a) < -0.85f) continue;
                    Place(i % 2 == 0 ? yewA : yewB, p, 0, parent);
                }

                foreach (float z0 in new[] { 110f, 160f })
                {
                    float x0 = 20 * s, x1 = 50 * s;
                    float xmin = Mathf.Min(x0, x1), xmax = Mathf.Max(x0, x1);
                    for (float x = xmin + 1; x < xmax; x += 2)
                    {
                        Place(low, new Vector3(x, Lower + 0.1f, z0 + 0.3f), 0, parent);
                        Place(low, new Vector3(x, Lower + 0.1f, z0 + 30 - 0.3f), 0, parent);
                    }
                    for (float z = z0 + 1; z < z0 + 30; z += 2)
                    {
                        Place(low, new Vector3(xmin + 0.3f, Lower + 0.1f, z), 90, parent);
                        Place(low, new Vector3(xmax - 0.3f, Lower + 0.1f, z), 90, parent);
                    }
                    foreach (var c in new[] { new Vector2(xmin + 2, z0 + 2), new Vector2(xmax - 2, z0 + 2), new Vector2(xmin + 2, z0 + 28), new Vector2(xmax - 2, z0 + 28),
                                              new Vector2((xmin + xmax) / 2, z0 + 2), new Vector2((xmin + xmax) / 2, z0 + 28), new Vector2(xmin + 2, z0 + 15), new Vector2(xmax - 2, z0 + 15) })
                        Place(yewA, new Vector3(c.x, Lower + 0.1f, c.y), 0, parent);
                    Place(vase, new Vector3((xmin + xmax) / 2, Lower + 0.1f, z0 + 15), 0, parent);
                }
            }
        }

        // ------------------------------------------------------------------ planting

        static void BuildPlanting(Transform parent)
        {
            var yewA = P("Yew_Cone_A", KitBuilder.PropDir); var yewB = P("Yew_Cone_B", KitBuilder.PropDir);
            var orange = P("OrangeTree_Box", KitBuilder.PropDir);
            var trees = new[] { P("Tree_Round_A", KitBuilder.PropDir), P("Tree_Round_B", KitBuilder.PropDir), P("Tree_Round_C", KitBuilder.PropDir) };

            foreach (float s in new[] { 1f, -1f })
            {
                for (float z = 14; z <= 84; z += 10)
                {
                    if (z > 36 && z < 54) continue; // keep side parterre passages open
                    Place((int)z % 20 == 4 ? yewA : yewB, new Vector3(57.5f * s, Upper, z), 0, parent);
                }
                for (float z = 114; z <= 226; z += 10) Place((int)z % 20 == 4 ? yewA : yewB, new Vector3(57.5f * s, Lower, z), 0, parent);
                foreach (float x in new[] { 16f, 22f, 28f, 34f, 40f, 46f }) Place(orange, new Vector3(x * s, Upper, 86.5f), 0, parent);
                foreach (float x in new[] { 14f, 22f, 30f, 46f, 54f }) Place(orange, new Vector3(x * s, Upper, 12f), 0, parent);
            }

            // Bosquet woods flanking Latona parterre (z = 95..235) and outside the new North/Orangerie wings
            var rng = new System.Random(2024);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            foreach (float s in new[] { 1f, -1f })
            {
                for (float x = 66; x <= 140; x += 9)
                    for (float z = 96; z <= 232; z += 9)
                    {
                        Vector3 p = new Vector3((x + R(-2.5f, 2.5f)) * s, Lower, z + R(-2.5f, 2.5f));
                        float k = R(0.85f, 1.35f);
                        Place(trees[rng.Next(3)], p, R(0, 360), parent, new Vector3(k, k * R(0.9f, 1.15f), k));
                    }
            }
            // Northern woods behind Parterre du Nord (x > 158)
            for (float x = 158; x <= 215; x += 10)
                for (float z = -15; z <= 95; z += 10)
                {
                    float k = R(0.95f, 1.45f);
                    Place(trees[rng.Next(3)], new Vector3(x + R(-2, 2), Upper, z + R(-2, 2)), R(0, 360), parent, new Vector3(k, k, k));
                }
        }

        // ------------------------------------------------------------------ vista (beyond walkable Apollo & Grand Canal)

        static void BuildVista(Transform parent)
        {
            Place(P("Floor_Forest_10x10"), new Vector3(0, Vista - 0.06f, 1020), 0, parent, new Vector3(170, 1, 160));
            // Grand Canal (starts cleanly west of the walkable Apollo esplanade at z = 530)
            Place(P("Water_10x10"), new Vector3(0, Vista - 0.25f, 1030), 0, parent, new Vector3(6, 1, 100));
            Place(P("Water_10x10"), new Vector3(0, Vista - 0.26f, 1020), 0, parent, new Vector3(100, 1, 8));
            Place(P("PoolRim_2m"), new Vector3(30, Vista - 0.25f, 1030), -90, parent, new Vector3(500, 1, 1));
            Place(P("PoolRim_2m"), new Vector3(-30, Vista - 0.25f, 1030), 90, parent, new Vector3(500, 1, 1));

            var trees = new[] { P("Tree_Round_A", KitBuilder.PropDir), P("Tree_Round_B", KitBuilder.PropDir), P("Tree_Round_C", KitBuilder.PropDir) };
            var rng = new System.Random(7);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            foreach (float s in new[] { 1f, -1f })
            {
                // Bosquets framing the walkable Tapis Vert (outside x = ±44)
                for (float x = 47; x <= 105; x += 12)
                    for (float z = 240; z <= 385; z += 12)
                    {
                        float k = R(1.15f, 1.55f);
                        Place(trees[rng.Next(3)], new Vector3(x * s + R(-2, 2), Vista, z + R(-2, 2)), R(0, 360), parent, new Vector3(k, k, k));
                    }
                // Woods outside Apollo esplanade & along the Grand Canal
                for (float x = 68; x <= 125; x += 16)
                    for (float z = 395; z <= 515; z += 16)
                    {
                        float k = R(1.3f, 1.8f);
                        Place(trees[rng.Next(3)], new Vector3(x * s + R(-2, 2), Vista, z + R(-2, 2)), R(0, 360), parent, new Vector3(k, k, k));
                    }
                for (float x = 52; x <= 130; x += 22)
                    for (float z = 540; z <= 1450; z += 26)
                    {
                        float k = R(2f, 2.6f);
                        Place(trees[rng.Next(3)], new Vector3(x * s, Vista, z + R(-4, 4)), R(0, 360), parent, new Vector3(k, k, k));
                    }
            }
        }

        // ------------------------------------------------------------------ zones (where am I?)

        static void Zone(Transform parent, string name, string desc, Vector3 center, Vector3 size, int priority = 0)
        {
            var go = new GameObject("Zone - " + name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = size;
            var z = go.AddComponent<AreaZone>();
            z.areaName = name; z.description = desc; z.priority = priority;
        }

        static void BuildZones(Transform parent)
        {
            // Palace interior zones (higher priority so they always override terrace/garden zones cleanly)
            Zone(parent, "Galerie Basse & Escalier",
                "The vaulted marble vestibule of the Château. Climb the Imperial Staircase to reach the Hall of Mirrors.",
                new Vector3(0, 3.0f, -10.3f), new Vector3(48, 6.2f, 19.6f), 10);
            Zone(parent, "Galerie des Glaces",
                "Jules Hardouin-Mansart's 73 m Hall of Mirrors: 17 arched windows facing 17 mirrored arcades overlooking the Parterre d'Eau.",
                new Vector3(0, 11.0f, -6.2f), new Vector3(72, 10.5f, 11.4f), 20);
            Zone(parent, "Salon de la Guerre",
                "North salon framing the Hall of Mirrors, dressed in crimson marble and gilded bronze trophies.",
                new Vector3(37.8f, 11.0f, -6.2f), new Vector3(4.0f, 10.5f, 11.4f), 25);
            Zone(parent, "Salon de la Paix",
                "South salon framing the Hall of Mirrors, celebrating harmony in royal blue marble and gold.",
                new Vector3(-37.8f, 11.0f, -6.2f), new Vector3(4.0f, 10.5f, 11.4f), 25);

            // Core garden axis zones
            Zone(parent, "Terrasse du Château",
                "The garden front of the Château. Step inside the central portal for the Hall of Mirrors, or walk west along Le Nôtre's axis.",
                new Vector3(0, 2, 5), new Vector3(120, 14, 12), 1);
            Zone(parent, "Parterre d'Eau",
                "Two mirror pools reflect the façade. Their rims carry bronze statues of the rivers of France, nymphs and children.",
                new Vector3(0, 2, 48.5f), new Vector3(120, 14, 77), 1);
            Zone(parent, "Degrés de Latone",
                "The Latona stairs lead 6 m down from the terrace to the Latona parterre, facing the Royal Walk.",
                new Vector3(0, -1, 98.5f), new Vector3(120, 16, 23), 1);
            Zone(parent, "Bassin de Latone",
                "Latona shields her children Apollo and Diana; the peasants who insulted her are turned into frogs (Ovid).",
                new Vector3(0, -4, 151), new Vector3(120, 12, 82), 1);
            Zone(parent, "Parterre de Latone",
                "The Lizard Basins continue the story. Descend the central stairs to stroll down the Royal Walk.",
                new Vector3(0, -4, 211.5f), new Vector3(120, 12, 39), 1);

            // New garden expansion zones
            Zone(parent, "Parterre du Nord",
                "Formal broderie parterres beneath the North Wing, home to the Crown Basins and Girardon's Pyramid Fountain.",
                new Vector3(105, 3, 35), new Vector3(92, 16, 112), 2);
            Zone(parent, "Parterre du Midi",
                "Boxwood parterres and twin circular basins overlooking the Orangerie; descend the Cent-Marches stairs to the south.",
                new Vector3(-100, 3, 35), new Vector3(82, 16, 112), 2);
            Zone(parent, "Parterre de l'Orangerie",
                "Nestled 10 m below Mansart's vaulted Orangerie arcade: rows of Versailles orange trees around a grand circular basin.",
                new Vector3(-185, -7, 45), new Vector3(92, 16, 114), 2);
            Zone(parent, "Allée Royale (Tapis Vert)",
                "Le Nôtre's grand emerald lawn promenade framed by statues, vases and bosquets, leading to Apollo.",
                new Vector3(0, -7, 310), new Vector3(84, 14, 160), 2);
            Zone(parent, "Bassin d'Apollon",
                "Tuby's gilded Sun Chariot rises from the waves at the threshold of the Grand Canal.",
                new Vector3(0, -7, 450), new Vector3(124, 16, 122), 2);
        }

        // ------------------------------------------------------------------ lighting, player, UI

        static void BuildLightingAndPlayer()
        {
            // Warm late-morning Versailles sun angled across the Grand Axis for sculptural shadows
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.22f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            sunGo.transform.rotation = Quaternion.Euler(42, 52, 0);

            RenderSettings.skybox = KitBuilder.MatSky ? KitBuilder.MatSky : AssetDatabase.LoadAssetAtPath<Material>($"{KitBuilder.MatDir}/M_Sky.mat");
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.64f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.53f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.27f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00072f;
            RenderSettings.fogColor = new Color(0.76f, 0.83f, 0.90f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            // Outdoor ReflectionProbe over Parterre d'Eau so pools & gilded statues catch sky and palace reflections
            var probes = Group("Reflection Probes");
            PalaceInteriorBuilder.CreateProbe(probes, "Probe_Gardens", new Vector3(0, 8f, 55f), new Vector3(520, 60, 620), 256);

            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>("Assets/Scenes/VersaillesGardens_Lighting.lighting");
            if (!ls)
            {
                ls = new LightingSettings { name = "VersaillesGardens_Lighting" };
                AssetDatabase.CreateAsset(ls, "Assets/Scenes/VersaillesGardens_Lighting.lighting");
            }
            ls.bakedGI = false; ls.realtimeGI = false;
            Lightmapping.lightingSettings = ls;

            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.shadowDistance = 280;
                QualitySettings.shadowCascades = 4;
            }

            // ---- Player (saved as a prefab)
            var player = new GameObject("Player");
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f; cc.slopeLimit = 50; cc.skinWidth = 0.05f;
            var fpc = player.AddComponent<FirstPersonController>();
            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0, 1.65f, 0);
            pivot.tag = "MainCamera";
            var cam = pivot.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 1800f; cam.fieldOfView = 70;
            cam.allowHDR = true;
            cam.cullingMask = ~(1 << KitBuilder.MinimapLayer);
            cam.clearFlags = CameraClearFlags.Skybox;
            var postFx = pivot.AddComponent<LowPolyPostFX>();
            postFx.shader = Shader.Find("Hidden/Versailles/PostFX");
            pivot.AddComponent<AudioListener>();
            var inter = pivot.AddComponent<PlayerInteractor>();
            inter.viewCamera = cam;
            inter.mask = ~(1 << KitBuilder.MinimapLayer);
            fpc.cameraPivot = pivot.transform;
            var playerPrefab = PrefabUtility.SaveAsPrefabAsset(player, "Assets/Prefabs/Player.prefab");
            Object.DestroyImmediate(player);
            player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(0, Upper + 0.05f, 4), Quaternion.identity);

            // ---- Minimap camera (excludes PalaceRoofLayer so interior rooms remain visible on the map!)
            var mm = new GameObject("Minimap Camera");
            var mcam = mm.AddComponent<Camera>();
            mcam.orthographic = true; mcam.orthographicSize = 75;
            mcam.cullingMask = ~(1 << KitBuilder.PalaceRoofLayer);
            mcam.clearFlags = CameraClearFlags.SolidColor;
            mcam.backgroundColor = new Color(0.2f, 0.27f, 0.18f);
            mcam.nearClipPlane = 1; mcam.farClipPlane = 300; mcam.depth = -10;
            mcam.allowHDR = false; mcam.allowMSAA = false;
            mm.transform.SetPositionAndRotation(new Vector3(0, 120, 4), Quaternion.Euler(90, 0, 0));
            var mc = mm.AddComponent<MinimapCamera>();
            mc.target = player.transform;

            // ---- HUD
            var ui = new GameObject("HUD");
            var gui = ui.AddComponent<GameUI>();
            gui.player = player.GetComponent<FirstPersonController>();
            gui.interactor = player.GetComponentInChildren<PlayerInteractor>();
            gui.minimapCamera = mcam;
            gui.upperLevelY = Upper;
        }

        static void EnsureLayer(int index, string name)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            var sp = layers.GetArrayElementAtIndex(index);
            if (sp.stringValue != name) { sp.stringValue = name; tagManager.ApplyModifiedProperties(); }
        }
    }
}
