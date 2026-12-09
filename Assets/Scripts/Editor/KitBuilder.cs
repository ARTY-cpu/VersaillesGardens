using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Generates the whole modular kit of the project: materials, low poly meshes and prefabs.
    /// Everything is authored here from code (no third-party models).
    /// Base module: 2 m x 2 m. Floors come in 10 m x 10 m tiles (5 x 5 base modules).
    /// Menu: Versailles > 1. Build prefab kit
    /// </summary>
    public static class KitBuilder
    {
        public const string MeshDir = "Assets/Art/Meshes";
        public const string MatDir = "Assets/Art/Materials";
        public const string KitDir = "Assets/Prefabs/Kit";
        public const string PropDir = "Assets/Prefabs/Props";
        public const string InterDir = "Assets/Prefabs/Interactive";
        public const int MinimapLayer = 8;
        public const int PalaceRoofLayer = 9;

        // ----------------------------------------------------------------- palette (alpha = smoothness)
        public static readonly Color GravelA = new Color(0.75f, 0.68f, 0.53f, 0.0f);
        public static readonly Color GravelB = new Color(0.70f, 0.63f, 0.48f, 0.0f);
        public static readonly Color Paving1 = new Color(0.81f, 0.78f, 0.71f, 0.06f);
        public static readonly Color Paving2 = new Color(0.72f, 0.69f, 0.62f, 0.05f);
        public static readonly Color Lawn1 = new Color(0.39f, 0.62f, 0.25f, 0.05f);
        public static readonly Color Lawn2 = new Color(0.46f, 0.69f, 0.29f, 0.05f);
        public static readonly Color Hedge = new Color(0.16f, 0.36f, 0.18f, 0.06f);
        public static readonly Color HedgeLight = new Color(0.22f, 0.45f, 0.21f, 0.06f);
        public static readonly Color Yew = new Color(0.14f, 0.32f, 0.17f, 0.06f);
        public static readonly Color Leaf1 = new Color(0.24f, 0.47f, 0.21f, 0.06f);
        public static readonly Color Leaf2 = new Color(0.33f, 0.56f, 0.25f, 0.06f);
        public static readonly Color Leaf3 = new Color(0.19f, 0.39f, 0.19f, 0.06f);
        public static readonly Color Trunk = new Color(0.39f, 0.28f, 0.18f, 0.05f);
        public static readonly Color Stone = new Color(0.86f, 0.81f, 0.71f, 0.09f);
        public static readonly Color StoneDark = new Color(0.72f, 0.66f, 0.56f, 0.07f);
        public static readonly Color Facade = new Color(0.89f, 0.81f, 0.66f, 0.08f);
        public static readonly Color FacadeDark = new Color(0.83f, 0.75f, 0.61f, 0.10f);
        public static readonly Color Marble = new Color(0.92f, 0.90f, 0.87f, 0.45f);
        public static readonly Color MarbleDark = new Color(0.24f, 0.25f, 0.27f, 0.52f);
        public static readonly Color MarbleRed = new Color(0.56f, 0.29f, 0.26f, 0.48f);
        public static readonly Color MarbleGreen = new Color(0.24f, 0.36f, 0.30f, 0.46f);
        public static readonly Color ParquetLight = new Color(0.68f, 0.48f, 0.26f, 0.42f);
        public static readonly Color ParquetDark = new Color(0.52f, 0.35f, 0.18f, 0.38f);
        public static readonly Color CrimsonVelvet = new Color(0.58f, 0.11f, 0.14f, 0.08f);
        public static readonly Color RoyalBlue = new Color(0.18f, 0.30f, 0.52f, 0.12f);
        public static readonly Color FrescoCream = new Color(0.88f, 0.83f, 0.72f, 0.10f);
        public static readonly Color FrescoOchre = new Color(0.82f, 0.66f, 0.42f, 0.12f);
        public static readonly Color Bronze = new Color(0.36f, 0.31f, 0.21f, 0.58f);
        public static readonly Color Gold = new Color(0.92f, 0.74f, 0.28f, 0.78f);
        public static readonly Color WaterCol = new Color(0.28f, 0.52f, 0.64f, 0.82f);
        public static readonly Color JetCol = new Color(0.88f, 0.95f, 1f, 0.78f);
        public static readonly Color PoolBed = new Color(0.14f, 0.27f, 0.33f, 0.12f);
        public static readonly Color Glass = new Color(0.20f, 0.28f, 0.38f, 0.92f);
        public static readonly Color Frame = new Color(0.94f, 0.92f, 0.87f, 0.22f);
        public static readonly Color Slate = new Color(0.36f, 0.40f, 0.46f, 0.32f);
        public static readonly Color Iron = new Color(0.12f, 0.13f, 0.15f, 0.45f);
        public static readonly Color BoxGreen = new Color(0.17f, 0.35f, 0.27f, 0.25f);
        public static readonly Color Orange = new Color(0.96f, 0.55f, 0.12f, 0.35f);
        public static readonly Color Forest = new Color(0.23f, 0.33f, 0.18f, 0.03f);
        public static readonly Color White = new Color(1, 1, 1, 0.92f);

        // ----------------------------------------------------------------- materials
        public static Material MatFlat, MatWater, MatHighlight, MatDrop, MatIcon, MatMarker, MatSky;
        public static Material MatMirror, MatGlass, MatChandelierGlow;
        public static Mesh DropMesh, JetColumnMesh;

        [MenuItem("Versailles/1. Build prefab kit", priority = 1)]
        public static void BuildKit()
        {
            EnsureFolders();
            BuildMaterials();
            BuildFloors();
            BuildWallsAndOpenings();
            BuildStairs();
            BuildWater();
            BuildFacade();
            BuildPlants();
            BuildStatuary();
            BuildInteractive();
            BuildVista();
            GardenExpansionKit.Build();
            PalaceInteriorBuilder.BuildKit();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Versailles] Prefab kit built (core + garden expansions + palace interior).");
        }

        static void EnsureFolders()
        {
            foreach (var d in new[] { MeshDir, MatDir, KitDir, PropDir, InterDir, "Assets/Scenes" })
                if (!AssetDatabase.IsValidFolder(d))
                {
                    var parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
                }
        }

        // ================================================================= MATERIALS

        static Material SaveMat(string name, Shader shader, System.Action<Material> setup)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(shader) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            setup(mat);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildMaterials()
        {
            var flat = Shader.Find("LowPoly/Flat");
            var water = Shader.Find("LowPoly/Water");
            MatFlat = SaveMat("M_LowPoly", flat, m =>
            {
                m.SetColor("_Color", Color.white);
                m.SetFloat("_Glossiness", 1f);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_AOStrength", 0.85f);
                m.SetFloat("_RimStrength", 0.06f);
                m.SetColor("_Emission", Color.clear);
            });
            MatHighlight = SaveMat("M_LowPoly_Highlight", flat, m => { m.SetColor("_Color", new Color(1f, 0.92f, 0.7f)); m.SetFloat("_Glossiness", 1f); m.SetColor("_Emission", new Color(0.35f, 0.25f, 0.05f, 0.45f)); });
            MatMarker = SaveMat("M_Marker_Glow", flat, m => { m.SetColor("_Color", Color.white); m.SetFloat("_Glossiness", 1f); m.SetColor("_Emission", new Color(0.45f, 0.33f, 0.06f, 0.65f)); });
            MatIcon = SaveMat("M_MinimapIcon", flat, m => { m.SetColor("_Color", Color.white); m.SetFloat("_Glossiness", 0f); m.SetFloat("_AOStrength", 0f); m.SetFloat("_RimStrength", 0f); m.SetColor("_Emission", new Color(0, 0, 0, 1f)); });
            MatDrop = SaveMat("M_WaterDrop", Shader.Find("LowPoly/Spray"), m => { m.SetColor("_Color", new Color(0.90f, 0.96f, 1f)); m.SetFloat("_SelfIllum", 0.5f); });
            MatWater = SaveMat("M_Water", water, m =>
            {
                m.SetColor("_Color", new Color(0.20f, 0.44f, 0.56f, 0.86f));
                m.SetColor("_ShallowColor", new Color(0.62f, 0.80f, 0.90f, 0.94f));
                m.SetColor("_FoamColor", new Color(0.95f, 0.98f, 1.0f, 1.0f));
                m.SetFloat("_Glossiness", 0.97f);
                m.SetFloat("_FresnelPower", 2.8f);
                m.SetFloat("_WaveAmp", 0.028f);
                m.SetFloat("_WaveFreq", 0.55f);
                m.SetFloat("_WaveSpeed", 1.05f);
                m.SetFloat("_Sparkle", 0.22f);
            });
            MatMirror = SaveMat("M_Mirror", Shader.Find("LowPoly/Mirror"), m =>
            {
                m.SetColor("_Color", new Color(0.86f, 0.90f, 0.92f, 1f));
                m.SetColor("_BevelColor", new Color(0.64f, 0.58f, 0.44f, 1f));
                m.SetFloat("_Glossiness", 0.96f);
                m.SetFloat("_Metallic", 0.56f);
                m.SetFloat("_PaneWidth", 0.55f);
                m.SetFloat("_PaneHeight", 0.68f);
                m.SetFloat("_SeamWidth", 0.025f);
            });
            MatGlass = SaveMat("M_Glass", Shader.Find("LowPoly/Glass"), m =>
            {
                m.SetColor("_Color", new Color(0.78f, 0.88f, 0.94f, 0.16f));
                m.SetColor("_RimColor", new Color(0.96f, 0.97f, 1f, 0.52f));
                m.SetFloat("_Glossiness", 0.96f);
            });
            MatChandelierGlow = SaveMat("M_ChandelierGlow", flat, m =>
            {
                m.SetColor("_Color", new Color(1.0f, 0.94f, 0.76f, 1f));
                m.SetFloat("_Glossiness", 0.9f);
                m.SetFloat("_AOStrength", 0f);
                m.SetColor("_Emission", new Color(1.4f, 1.12f, 0.65f, 0.4f));
            });
            MatSky = SaveMat("M_Sky", Shader.Find("Skybox/Procedural"), m =>
            {
                m.SetFloat("_SunSize", 0.04f);
                m.SetFloat("_SunSizeConvergence", 5.5f);
                m.SetFloat("_AtmosphereThickness", 0.95f);
                m.SetColor("_SkyTint", new Color(0.48f, 0.61f, 0.80f));
                m.SetColor("_GroundColor", new Color(0.46f, 0.47f, 0.41f));
                m.SetFloat("_Exposure", 1.28f);
            });
        }

        // ================================================================= SAVE HELPERS

        public static Mesh SaveMesh(Mesh mesh)
        {
            string path = $"{MeshDir}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = mesh.name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Creates a GameObject with a mesh renderer (does not save it).</summary>
        public static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject SavePrefab(GameObject go, string dir)
        {
            string path = $"{dir}/{go.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var b = go.AddComponent<BoxCollider>();
            b.center = center; b.size = size;
        }

        public static void AddBoxMinMax(GameObject go, Vector3 min, Vector3 max) => AddBox(go, (min + max) * 0.5f, max - min);

        /// <summary>One-mesh prefab: build mesh with `draw`, add colliders with `colliders`.</summary>
        public static GameObject Simple(string name, string dir, int seed, System.Action<LowPolyMeshBuilder> draw, System.Action<GameObject> colliders = null, float jitter = 0.035f)
        {
            var b = new LowPolyMeshBuilder(seed) { jitter = jitter };
            draw(b);
            var mesh = SaveMesh(b.ToMesh(name));
            var go = MeshObject(name, mesh, MatFlat);
            colliders?.Invoke(go);
            return SavePrefab(go, dir);
        }

        // ================================================================= FLOORS

        static void Skirt(LowPolyMeshBuilder b, float half, float top, float bottom, Color col)
        {
            b.Quad(new Vector3(-half, bottom, half), new Vector3(half, bottom, half), new Vector3(half, top, half), new Vector3(-half, top, half), Vector3.forward, col);
            b.Quad(new Vector3(-half, bottom, -half), new Vector3(half, bottom, -half), new Vector3(half, top, -half), new Vector3(-half, top, -half), Vector3.back, col);
            b.Quad(new Vector3(half, bottom, -half), new Vector3(half, bottom, half), new Vector3(half, top, half), new Vector3(half, top, -half), Vector3.right, col);
            b.Quad(new Vector3(-half, bottom, -half), new Vector3(-half, bottom, half), new Vector3(-half, top, half), new Vector3(-half, top, -half), Vector3.left, col);
        }

        static void BuildFloors()
        {
            // Gravel walk (the sand-coloured "allées")
            Simple("Floor_Gravel_10x10", KitDir, 11, b =>
            {
                var r = new System.Random(5);
                b.Grid(Vector3.zero, 10, 10, 5, 5, (x, z) => r.NextDouble() > 0.5 ? GravelA : GravelB);
                Skirt(b, 5, 0, -0.6f, GravelB);
            }, go => AddBox(go, new Vector3(0, -0.3f, 0), new Vector3(10, 0.6f, 10)), 0.03f);

            // Stone paving of the palace terrace (2 m flags, checker)
            Simple("Floor_Paving_10x10", KitDir, 12, b =>
            {
                b.Grid(Vector3.zero, 10, 10, 5, 5, (x, z) => (x + z) % 2 == 0 ? Paving1 : Paving2);
                Skirt(b, 5, 0, -0.6f, Paving2);
            }, go => AddBox(go, new Vector3(0, -0.3f, 0), new Vector3(10, 0.6f, 10)), 0.02f);

            // Lawn (mowed stripes), slightly raised
            Simple("Floor_Lawn_10x10", KitDir, 13, b =>
            {
                b.Grid(new Vector3(0, 0.1f, 0), 10, 10, 5, 5, (x, z) => x % 2 == 0 ? Lawn1 : Lawn2);
                Skirt(b, 5, 0.1f, -0.05f, Lawn1 * 0.85f);
            }, go => AddBox(go, new Vector3(0, -0.2f, 0), new Vector3(10, 0.6f, 10)), 0.02f);

            // Woodland floor (outside the visitable area)
            Simple("Floor_Forest_10x10", KitDir, 14, b =>
            {
                var r = new System.Random(9);
                b.Grid(Vector3.zero, 10, 10, 5, 5, (x, z) => Forest * (0.9f + 0.2f * (float)r.NextDouble()));
            }, go => AddBox(go, new Vector3(0, -0.3f, 0), new Vector3(10, 0.6f, 10)), 0.04f);
        }

        // ================================================================= WALLS, OPENINGS, DOORS

        static void BuildWallsAndOpenings()
        {
            // Retaining wall of the terrace: 2 m wide, 6 m high, front face at z = 0 facing +Z.
            Simple("Wall_Retaining_2m", KitDir, 21, b =>
            {
                b.BoxMinMax(new Vector3(-1, 0, -1), new Vector3(1, 6, 0), Stone);
                // rusticated courses (every other course protrudes)
                for (int i = 0; i < 9; i++)
                    if (i % 2 == 0) b.BoxMinMax(new Vector3(-1, 0.4f + i * 0.55f, -0.1f), new Vector3(1, 0.4f + i * 0.55f + 0.5f, 0.05f), StoneDark);
                b.BoxMinMax(new Vector3(-1, 0, -0.2f), new Vector3(1, 0.4f, 0.12f), StoneDark); // plinth
                b.BoxMinMax(new Vector3(-1, 5.6f, -1), new Vector3(1, 6.0f, 0.22f), Stone);    // cornice
            }, go => AddBoxMinMax(go, new Vector3(-1, 0, -1), new Vector3(1, 6, 0)));

            // Balustrade: the outdoor "wall with openings"
            Simple("Balustrade_2m", KitDir, 22, b =>
            {
                b.BoxMinMax(new Vector3(-1, 0, -0.25f), new Vector3(1, 0.25f, 0.25f), StoneDark);
                b.BoxMinMax(new Vector3(-1, 0.9f, -0.28f), new Vector3(1, 1.05f, 0.28f), Stone);
                foreach (float x in new[] { -0.75f, -0.25f, 0.25f, 0.75f }) Baluster(b, new Vector3(x, 0.25f, 0), 1f);
            }, go => AddBox(go, new Vector3(0, 0.75f, 0), new Vector3(2, 1.5f, 0.5f)));

            Simple("Balustrade_Post", KitDir, 23, b =>
            {
                b.BoxMinMax(new Vector3(-0.32f, 0, -0.32f), new Vector3(0.32f, 1.1f, 0.32f), Stone);
                b.BoxMinMax(new Vector3(-0.38f, 1.1f, -0.38f), new Vector3(0.38f, 1.22f, 0.38f), StoneDark);
                Urn(b, new Vector3(0, 1.22f, 0), 0.8f, Stone);
            }, go => AddBox(go, new Vector3(0, 0.9f, 0), new Vector3(0.7f, 1.8f, 0.7f)));

            // Tall hedge (charmille): the boundary "wall" of the garden
            Simple("Hedge_Tall_2m", KitDir, 24, b =>
            {
                b.jitter = 0.08f;
                var r = new System.Random(3);
                for (int x = 0; x < 2; x++)
                    for (int y = 0; y < 3; y++)
                    {
                        Color c = r.NextDouble() > 0.5 ? Hedge : HedgeLight;
                        b.Quad(new Vector3(-1 + x, y, 0.7f), new Vector3(x, y, 0.7f), new Vector3(x, y + 1, 0.7f), new Vector3(-1 + x, y + 1, 0.7f), Vector3.forward, c);
                        c = r.NextDouble() > 0.5 ? Hedge : HedgeLight;
                        b.Quad(new Vector3(-1 + x, y, -0.7f), new Vector3(x, y, -0.7f), new Vector3(x, y + 1, -0.7f), new Vector3(-1 + x, y + 1, -0.7f), Vector3.back, c);
                    }
                b.Quad(new Vector3(-1, 3, -0.7f), new Vector3(-1, 3, 0.7f), new Vector3(1, 3, 0.7f), new Vector3(1, 3, -0.7f), Vector3.up, HedgeLight);
                b.Quad(new Vector3(1, 0, -0.7f), new Vector3(1, 0, 0.7f), new Vector3(1, 3, 0.7f), new Vector3(1, 3, -0.7f), Vector3.right, Hedge);
                b.Quad(new Vector3(-1, 0, -0.7f), new Vector3(-1, 0, 0.7f), new Vector3(-1, 3, 0.7f), new Vector3(-1, 3, -0.7f), Vector3.left, Hedge);
            }, go => AddBox(go, new Vector3(0, 1.5f, 0), new Vector3(2, 3, 1.4f)));

            // Hedge with an arched opening (4 m = 2 modules): "wall with opening"
            Simple("Hedge_Arch_4m", KitDir, 25, b =>
            {
                b.jitter = 0.08f;
                b.BoxMinMax(new Vector3(-2, 0, -0.7f), new Vector3(-1, 3.4f, 0.7f), Hedge);
                b.BoxMinMax(new Vector3(1, 0, -0.7f), new Vector3(2, 3.4f, 0.7f), Hedge);
                b.BoxMinMax(new Vector3(-1, 2.5f, -0.7f), new Vector3(1, 3.4f, 0.7f), HedgeLight);
                b.Ico(new Vector3(-1.5f, 3.9f, 0), Vector3.one * 0.5f, HedgeLight);
                b.Ico(new Vector3(1.5f, 3.9f, 0), Vector3.one * 0.5f, HedgeLight);
            }, go =>
            {
                AddBoxMinMax(go, new Vector3(-2, 0, -0.7f), new Vector3(-1, 3.4f, 0.7f));
                AddBoxMinMax(go, new Vector3(1, 0, -0.7f), new Vector3(2, 3.4f, 0.7f));
                AddBoxMinMax(go, new Vector3(-1, 2.5f, -0.7f), new Vector3(1, 3.4f, 0.7f));
            });

            // Wrought-iron gate leaf (the "door" module, 2 m), gilded spear tips
            Simple("Gate_Iron_2m", KitDir, 26, b =>
            {
                b.BoxMinMax(new Vector3(-1, 0.05f, -0.03f), new Vector3(1, 0.15f, 0.03f), Iron);
                b.BoxMinMax(new Vector3(-1, 1.1f, -0.03f), new Vector3(1, 1.18f, 0.03f), Iron);
                b.BoxMinMax(new Vector3(-1, 2.2f, -0.03f), new Vector3(1, 2.3f, 0.03f), Iron);
                b.BoxMinMax(new Vector3(-1, 0, -0.06f), new Vector3(-0.9f, 2.5f, 0.06f), Iron);
                b.BoxMinMax(new Vector3(0.9f, 0, -0.06f), new Vector3(1, 2.5f, 0.06f), Iron);
                for (float x = -0.8f; x <= 0.81f; x += 0.2f)
                {
                    b.BoxMinMax(new Vector3(x - 0.02f, 0.05f, -0.02f), new Vector3(x + 0.02f, 2.35f, 0.02f), Iron);
                    b.Cone(new Vector3(x, 2.35f, 0), 0.05f, 0.16f, 4, Gold);
                }
                b.Ico(new Vector3(0, 1.65f, 0), new Vector3(0.22f, 0.22f, 0.06f), Gold);
                b.Ico(new Vector3(0, 0.62f, 0), new Vector3(0.16f, 0.16f, 0.05f), Gold);
            }, go => AddBox(go, new Vector3(0, 1.25f, 0), new Vector3(2, 2.5f, 0.2f)));

            // Low box hedge (buis) bordering the lawns
            Simple("Hedge_Low_2m", KitDir, 27, b =>
            {
                b.jitter = 0.07f;
                b.BoxMinMax(new Vector3(-1, 0, -0.25f), new Vector3(0, 0.55f, 0.25f), Hedge);
                b.BoxMinMax(new Vector3(0, 0, -0.25f), new Vector3(1, 0.55f, 0.25f), HedgeLight);
            }, go => AddBox(go, new Vector3(0, 0.4f, 0), new Vector3(2, 0.8f, 0.5f)));
        }

        public static void Baluster(LowPolyMeshBuilder b, Vector3 basePos, float s)
        {
            b.Prism(basePos, 0.09f * s, 0.09f * s, 0.09f * s, 0.09f * s, 0.08f * s, 8, Stone);
            b.Prism(basePos + Vector3.up * 0.08f * s, 0.09f * s, 0.09f * s, 0.14f * s, 0.14f * s, 0.22f * s, 8, Stone, 0, false);
            b.Prism(basePos + Vector3.up * 0.30f * s, 0.14f * s, 0.14f * s, 0.06f * s, 0.06f * s, 0.25f * s, 8, Stone, 0, false);
            b.Prism(basePos + Vector3.up * 0.55f * s, 0.06f * s, 0.06f * s, 0.1f * s, 0.1f * s, 0.1f * s, 8, Stone);
        }

        public static void Urn(LowPolyMeshBuilder b, Vector3 p, float s, Color c)
        {
            b.Prism(p, 0.14f * s, 0.14f * s, 0.12f * s, 0.12f * s, 0.12f * s, 8, c);
            b.Prism(p + Vector3.up * 0.12f * s, 0.08f * s, 0.08f * s, 0.3f * s, 0.3f * s, 0.28f * s, 8, c, 0, false);
            b.Prism(p + Vector3.up * 0.40f * s, 0.3f * s, 0.3f * s, 0.2f * s, 0.2f * s, 0.2f * s, 8, c, 0, false);
            b.Prism(p + Vector3.up * 0.60f * s, 0.24f * s, 0.24f * s, 0.26f * s, 0.26f * s, 0.07f * s, 8, c);
            b.Ico(p + Vector3.up * 0.72f * s, Vector3.one * 0.09f * s, c);
        }

        // ================================================================= STAIRS

        static void BuildStairs()
        {
            // One 2 m wide flight of the Latona stairs: 20 risers of 0.30 m, treads of 0.90 m,
            // from the terrace (y = 0, z = 0) down to the lower level (y = -6, z = 18).
            const int risers = 20; const float rise = 0.3f, tread = 0.9f, depth = 6f;
            var b = new LowPolyMeshBuilder(31) { jitter = 0.02f };
            for (int i = 0; i < risers - 1; i++)
            {
                float top = -rise * (i + 1);
                b.BoxMinMax(new Vector3(-1, -depth, tread * i), new Vector3(1, top, tread * (i + 1)), i % 2 == 0 ? Stone : StoneDark);
            }
            var mesh = SaveMesh(b.ToMesh("Stair_Flight_2m"));
            var go = MeshObject("Stair_Flight_2m", mesh, MatFlat);
            for (int i = 0; i < risers - 1; i++)
            {
                float top = -rise * (i + 1);
                AddBoxMinMax(go, new Vector3(-1, -depth, tread * i), new Vector3(1, top, tread * (i + 1)));
            }
            // smooth invisible ramp over the nosings so walking down feels like a slope
            var ramp = new GameObject("RampCollider");
            ramp.transform.SetParent(go.transform, false);
            float len = Mathf.Sqrt((risers * tread) * (risers * tread) + depth * depth);
            float angle = Mathf.Atan2(depth, risers * tread) * Mathf.Rad2Deg;
            Vector3 normal = new Vector3(0, Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            ramp.transform.localPosition = new Vector3(0, -depth / 2, risers * tread / 2) - normal * 0.05f;
            ramp.transform.localRotation = Quaternion.Euler(angle, 0, 0);
            var rc = ramp.AddComponent<BoxCollider>();
            rc.size = new Vector3(2, 0.1f, len);
            SavePrefab(go, KitDir);
        }

        // ================================================================= WATER / BASINS

        static void BuildWater()
        {
            // Pool rim (2 m), inner water edge at z = 0, rim on the -Z side. Goes 0.6 m below ground (pool wall).
            Simple("PoolRim_2m", KitDir, 41, b =>
            {
                b.BoxMinMax(new Vector3(-1, -0.6f, -1), new Vector3(1, 0.4f, 0), StoneDark);
                b.BoxMinMax(new Vector3(-1, 0.4f, -1.06f), new Vector3(1, 0.52f, 0.06f), Stone);
            }, go => AddBoxMinMax(go, new Vector3(-1, -0.6f, -1), new Vector3(1, 1.3f, 0)));

            Simple("PoolRim_Corner", KitDir, 42, b =>
            {
                b.BoxMinMax(new Vector3(-1, -0.6f, -1), new Vector3(0, 0.4f, 0), StoneDark);
                b.BoxMinMax(new Vector3(-1.06f, 0.4f, -1.06f), new Vector3(0.06f, 0.52f, 0.06f), Stone);
            }, go => AddBoxMinMax(go, new Vector3(-1, -0.6f, -1), new Vector3(0, 1.3f, 0)));

            // Water tile: dark pool bed + transparent animated surface (child)
            {
                var bed = new LowPolyMeshBuilder(43) { jitter = 0.05f };
                bed.Grid(new Vector3(0, -0.55f, 0), 10, 10, 5, 5, (x, z) => PoolBed);
                var surf = new LowPolyMeshBuilder(44) { jitter = 0.03f };
                surf.Grid(new Vector3(0, 0.3f, 0), 10, 10, 10, 10, (x, z) => WaterCol);
                var go = MeshObject("Water_10x10", SaveMesh(bed.ToMesh("Water_10x10_Bed")), MatFlat);
                var s = MeshObject("Surface", SaveMesh(surf.ToMesh("Water_10x10_Surface")), MatWater, go.transform);
                s.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                AddBox(go, new Vector3(0, -0.75f, 0), new Vector3(10, 0.4f, 10));
                SavePrefab(go, KitDir);
            }

            // shared meshes for jets
            var drop = new LowPolyMeshBuilder(45) { jitter = 0.1f };
            drop.Ico(Vector3.zero, Vector3.one * 0.5f, White);
            DropMesh = SaveMesh(drop.ToMesh("Jet_Drop"));
            var col = new LowPolyMeshBuilder(46) { jitter = 0.06f };
            col.Prism(Vector3.zero, 1f, 1f, 0.5f, 0.5f, 1f, 6, JetCol);
            JetColumnMesh = SaveMesh(col.ToMesh("Jet_Column"));

            // Jet prefabs
            {
                var go = new GameObject("Fountain_Jet_Vertical");
                var nozzle = new LowPolyMeshBuilder(47);
                nozzle.Prism(new Vector3(0, -0.2f, 0), 0.25f, 0.25f, 0.12f, 0.12f, 0.45f, 8, Bronze);
                MeshObject("Nozzle", SaveMesh(nozzle.ToMesh("Jet_Nozzle")), MatFlat, go.transform);
                var column = MeshObject("Column", JetColumnMesh, MatWater, go.transform);
                column.SetActive(false);
                column.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var jet = go.AddComponent<FountainJet>();
                jet.kind = JetKind.Vertical; jet.column = column.transform; jet.dropMesh = DropMesh; jet.dropMaterial = MatDrop;
                SavePrefab(go, InterDir);
            }
            {
                var go = new GameObject("Fountain_Jet_Arc");
                var jet = go.AddComponent<FountainJet>();
                jet.kind = JetKind.Arc; jet.strength = 8; jet.dropMesh = DropMesh; jet.dropMaterial = MatDrop; jet.dropSize = 0.2f; jet.rate = 40;
                SavePrefab(go, InterDir);
            }
        }

        // ================================================================= PALACE FACADE (windows & doors)

        static void BuildFacade()
        {
            BuildFacadeBay("Facade_Bay_Window_4m", false, 51);
            BuildFacadeBay("Facade_Bay_Door_4m", true, 52);

            Simple("Palace_Body", KitDir, 53, b =>
            {
                // unit block, scaled in the scene: flat lead roof behind the balustrade
                b.BoxMinMax(new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 1, 0.5f), FacadeDark);
                b.Quad(new Vector3(-0.5f, 1.001f, -0.5f), new Vector3(-0.5f, 1.001f, 0.5f), new Vector3(0.5f, 1.001f, 0.5f), new Vector3(0.5f, 1.001f, -0.5f), Vector3.up, Slate);
            });
        }

        static void WindowOpening(LowPolyMeshBuilder b, float x0, float x1, float y0, float y1, float arch, float depth, bool mullions)
        {
            // glass pane set back by `depth`
            b.Quad(new Vector3(x0, y0, -depth), new Vector3(x1, y0, -depth), new Vector3(x1, y1, -depth), new Vector3(x0, y1, -depth), Vector3.forward, Glass);
            float cx = (x0 + x1) / 2, r = (x1 - x0) / 2;
            if (arch > 0)
            {
                const int seg = 6;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                    Vector3 p0 = new Vector3(cx + Mathf.Cos(a0) * r, y1 + Mathf.Sin(a0) * r, 0), p1 = new Vector3(cx + Mathf.Cos(a1) * r, y1 + Mathf.Sin(a1) * r, 0);
                    b.Tri(new Vector3(cx, y1, -depth), p0 + Vector3.back * depth, p1 + Vector3.back * depth, Vector3.forward, Glass);
                    // spandrel up to the square top of the opening
                    float top = y1 + r;
                    b.Quad(p0, p1, new Vector3(p1.x, top, 0), new Vector3(p0.x, top, 0), Vector3.forward, Facade);
                    // soffit (reveal) of the arch
                    b.Quad(p0, p1, p1 + Vector3.back * depth, p0 + Vector3.back * depth, new Vector3(cx, y1, 0) - (p0 + p1) * 0.5f, FacadeDark);
                }
                b.BoxMinMax(new Vector3(cx - 0.18f, y1 + r - 0.35f, -0.02f), new Vector3(cx + 0.18f, y1 + r + 0.05f, 0.08f), Stone); // keystone
            }
            if (mullions)
            {
                b.BoxMinMax(new Vector3(cx - 0.04f, y0, -depth), new Vector3(cx + 0.04f, y1 + (arch > 0 ? r : 0), -depth + 0.05f), Frame);
                for (float y = y0 + 1.1f; y < y1 - 0.2f; y += 1.1f)
                    b.BoxMinMax(new Vector3(x0, y - 0.03f, -depth), new Vector3(x1, y + 0.03f, -depth + 0.05f), Frame);
            }
        }

        static void BuildFacadeBay(string name, bool door, int seed)
        {
            const float T = 1.2f; // wall thickness
            Simple(name, KitDir, seed, b =>
            {
                b.jitter = 0.02f;
                // ---- ground floor (rusticated), arched opening
                float gx = 0.9f, gy0 = door ? 0f : 0.8f, gy1 = 4.6f; // arch springs at gy1, top at gy1 + gx
                b.BoxMinMax(new Vector3(-2, 0, -T), new Vector3(-gx, 6, 0), Facade);
                b.BoxMinMax(new Vector3(gx, 0, -T), new Vector3(2, 6, 0), Facade);
                if (!door) b.BoxMinMax(new Vector3(-gx, 0, -T), new Vector3(gx, gy0, 0), Facade);
                b.BoxMinMax(new Vector3(-gx, gy1 + gx, -T), new Vector3(gx, 6, 0), Facade);
                for (int i = 0; i < 12; i += 2)
                {
                    float y = i * 0.5f;
                    b.BoxMinMax(new Vector3(-2, y, 0), new Vector3(-gx - 0.05f, y + 0.44f, 0.05f), FacadeDark);
                    b.BoxMinMax(new Vector3(gx + 0.05f, y, 0), new Vector3(2, y + 0.44f, 0.05f), FacadeDark);
                }
                WindowOpening(b, -gx, gx, gy0, gy1, 1, 0.35f, true);
                if (door) b.BoxMinMax(new Vector3(-1.2f, 0, 0), new Vector3(1.2f, 0.15f, 0.5f), Stone);
                // belt course
                b.BoxMinMax(new Vector3(-2, 6, -T), new Vector3(2, 6.35f, 0.18f), Stone);

                // ---- first floor (piano nobile): tall window between pilasters
                float fx = 0.8f, fy0 = 7.0f, fy1 = 12.0f;
                b.BoxMinMax(new Vector3(-2, 6.35f, -T), new Vector3(-fx, 13, 0), Facade);
                b.BoxMinMax(new Vector3(fx, 6.35f, -T), new Vector3(2, 13, 0), Facade);
                b.BoxMinMax(new Vector3(-fx, 6.35f, -T), new Vector3(fx, fy0, 0), Facade);
                b.BoxMinMax(new Vector3(-fx, fy1, -T), new Vector3(fx, 13, 0), Facade);
                WindowOpening(b, -fx, fx, fy0, fy1, 0, 0.3f, true);
                // window surround + cornice
                b.BoxMinMax(new Vector3(-fx - 0.14f, fy0 - 0.1f, 0), new Vector3(-fx, fy1, 0.06f), Stone);
                b.BoxMinMax(new Vector3(fx, fy0 - 0.1f, 0), new Vector3(fx + 0.14f, fy1, 0.06f), Stone);
                b.BoxMinMax(new Vector3(-fx - 0.25f, fy1, 0), new Vector3(fx + 0.25f, fy1 + 0.25f, 0.18f), Stone);
                b.BoxMinMax(new Vector3(-fx - 0.2f, fy0 - 0.2f, 0), new Vector3(fx + 0.2f, fy0, 0.15f), Stone); // balcony sill
                // half pilasters (neighbouring bays complete them)
                b.BoxMinMax(new Vector3(-2, 6.35f, 0), new Vector3(-1.72f, 13, 0.16f), Stone);
                b.BoxMinMax(new Vector3(1.72f, 6.35f, 0), new Vector3(2, 13, 0.16f), Stone);
                // entablature
                b.BoxMinMax(new Vector3(-2, 13, -T), new Vector3(2, 13.9f, 0.22f), Stone);

                // ---- attic floor
                float ax = 0.55f, ay0 = 14.5f, ay1 = 16.3f;
                b.BoxMinMax(new Vector3(-2, 13.9f, -T), new Vector3(-ax, 17, 0), Facade);
                b.BoxMinMax(new Vector3(ax, 13.9f, -T), new Vector3(2, 17, 0), Facade);
                b.BoxMinMax(new Vector3(-ax, 13.9f, -T), new Vector3(ax, ay0, 0), Facade);
                b.BoxMinMax(new Vector3(-ax, ay1, -T), new Vector3(ax, 17, 0), Facade);
                WindowOpening(b, -ax, ax, ay0, ay1, 0, 0.25f, false);
                b.BoxMinMax(new Vector3(-2, 13.9f, 0), new Vector3(-1.75f, 17, 0.12f), Stone);
                b.BoxMinMax(new Vector3(1.75f, 13.9f, 0), new Vector3(2, 17, 0.12f), Stone);
                // cornice
                b.BoxMinMax(new Vector3(-2, 17, -T), new Vector3(2, 17.45f, 0.38f), Stone);

                // ---- roof balustrade with a vase over the left pilaster
                b.BoxMinMax(new Vector3(-2, 17.45f, -0.5f), new Vector3(2, 17.65f, 0.1f), Stone);
                b.BoxMinMax(new Vector3(-2, 18.45f, -0.5f), new Vector3(2, 18.6f, 0.1f), Stone);
                for (float x = -1.5f; x <= 1.51f; x += 0.5f) Baluster(b, new Vector3(x, 17.65f, -0.2f), 1f);
                b.BoxMinMax(new Vector3(-2, 17.45f, -0.55f), new Vector3(-1.6f, 18.7f, 0.15f), Stone);
                Urn(b, new Vector3(-1.8f, 18.7f, -0.2f), 1.3f, Stone);
            }, go => AddBoxMinMax(go, new Vector3(-2, 0, -T), new Vector3(2, 18.6f, 0)));
        }

        // ================================================================= PLANTS

        static void BuildPlants()
        {
            // Yews clipped in cones (topiary), two variants
            Simple("Yew_Cone_A", PropDir, 61, b =>
            {
                b.Cylinder(Vector3.zero, 0.15f, 0.4f, 5, Trunk);
                b.Prism(new Vector3(0, 0.3f, 0), 1.15f, 1.15f, 0.0f, 0.0f, 3.9f, 8, Yew, 10);
                b.Ico(new Vector3(0, 4.35f, 0), Vector3.one * 0.3f, Yew);
            }, go => AddBox(go, new Vector3(0, 1.5f, 0), new Vector3(1.2f, 3f, 1.2f)), 0.07f);

            Simple("Yew_Cone_B", PropDir, 62, b =>
            {
                b.Cylinder(Vector3.zero, 0.15f, 0.4f, 5, Trunk);
                b.Ico(new Vector3(0, 1.1f, 0), new Vector3(0.95f, 0.8f, 0.95f), Yew, 1);
                b.Prism(new Vector3(0, 1.7f, 0), 0.85f, 0.85f, 0f, 0f, 2.6f, 8, Yew, 20);
                b.Ico(new Vector3(0, 4.45f, 0), Vector3.one * 0.25f, Yew);
            }, go => AddBox(go, new Vector3(0, 1.2f, 0), new Vector3(1.4f, 2.4f, 1.4f)), 0.07f);

            // Round-headed trees for the bosquets (three variants)
            for (int v = 0; v < 3; v++)
            {
                int seed = 70 + v;
                Simple("Tree_Round_" + (char)('A' + v), PropDir, seed, b =>
                {
                    float h = 4.2f + v * 0.6f;
                    b.Limb(Vector3.zero, new Vector3(0.1f * v, h, 0), 0.32f, 0.2f, Trunk, 6);
                    Color[] leaves = { Leaf1, Leaf2, Leaf3 };
                    b.Ico(new Vector3(0, h + 2.4f, 0), new Vector3(3.2f, 2.8f, 3.2f), leaves[v % 3], 1, 0.08f);
                    b.Ico(new Vector3(1.6f, h + 1.6f, 0.8f), new Vector3(2.0f, 1.8f, 2.0f), leaves[(v + 1) % 3], 1, 0.1f);
                    b.Ico(new Vector3(-1.4f, h + 1.9f, -0.9f), new Vector3(2.2f, 2.0f, 2.2f), leaves[(v + 2) % 3], 0, 0.1f);
                }, go => AddBox(go, new Vector3(0, 2, 0), new Vector3(0.8f, 4, 0.8f)), 0.07f);
            }

            // Orange tree in its Versailles box
            Simple("OrangeTree_Box", PropDir, 64, b =>
            {
                b.BoxMinMax(new Vector3(-0.6f, 0, -0.6f), new Vector3(0.6f, 1.1f, 0.6f), BoxGreen);
                foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                {
                    Vector3 p = new Vector3(c.x * 0.6f, 0, c.y * 0.6f);
                    b.BoxMinMax(p + new Vector3(-0.07f, 0, -0.07f), p + new Vector3(0.07f, 1.2f, 0.07f), BoxGreen * 0.8f);
                    b.Ico(p + Vector3.up * 1.27f, Vector3.one * 0.08f, Gold);
                }
                b.BoxMinMax(new Vector3(-0.55f, 1.0f, -0.55f), new Vector3(0.55f, 1.08f, 0.55f), Trunk);
                b.Limb(new Vector3(0, 1.08f, 0), new Vector3(0, 2.4f, 0), 0.08f, 0.06f, Trunk);
                b.Ico(new Vector3(0, 3.0f, 0), new Vector3(0.95f, 0.85f, 0.95f), Leaf3, 1, 0.06f);
                var r = new System.Random(4);
                for (int i = 0; i < 9; i++)
                {
                    float a = (float)r.NextDouble() * Mathf.PI * 2, e = (float)r.NextDouble() * 1.2f - 0.4f;
                    Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
                    b.Ico(new Vector3(0, 3.0f, 0) + Vector3.Scale(d, new Vector3(0.95f, 0.85f, 0.95f)), Vector3.one * 0.09f, Orange);
                }
            }, go => AddBox(go, new Vector3(0, 0.7f, 0), new Vector3(1.3f, 1.4f, 1.3f)));
        }

        // ================================================================= STATUARY

        /// <summary>Stylised low poly human figure standing on `p` (feet), height ~1.8*s.</summary>
        public static void Figure(LowPolyMeshBuilder b, Vector3 p, float s, Color c, int pose, float yaw = 0)
        {
            var saved = b.M;
            b.M = saved * Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one * s);
            // legs / drapery
            if (pose % 2 == 0)
            {
                b.Prism(Vector3.zero, 0.3f, 0.22f, 0.2f, 0.15f, 0.95f, 7, c, 0, false); // draped skirt
            }
            else
            {
                b.Limb(new Vector3(-0.1f, 0, 0), new Vector3(-0.1f, 0.95f, 0), 0.07f, 0.1f, c);
                b.Limb(new Vector3(0.12f, 0, 0.05f), new Vector3(0.1f, 0.95f, 0), 0.07f, 0.1f, c);
            }
            // torso, head
            b.Prism(new Vector3(0, 0.9f, 0), 0.19f, 0.13f, 0.24f, 0.14f, 0.55f, 7, c);
            b.Limb(new Vector3(0, 1.45f, 0), new Vector3(0, 1.55f, 0), 0.06f, 0.06f, c);
            b.Ico(new Vector3(0, 1.67f, 0.01f), new Vector3(0.12f, 0.14f, 0.13f), c);
            // arms
            Vector3 ls = new Vector3(-0.26f, 1.4f, 0), rs = new Vector3(0.26f, 1.4f, 0);
            switch (pose % 3)
            {
                case 0: // one arm raised
                    b.Limb(rs, rs + new Vector3(0.18f, 0.55f, 0.05f), 0.05f, 0.04f, c);
                    b.Limb(ls, ls + new Vector3(-0.08f, -0.55f, 0.1f), 0.05f, 0.04f, c);
                    break;
                case 1: // arms forward (holding)
                    b.Limb(rs, rs + new Vector3(-0.05f, -0.3f, 0.35f), 0.05f, 0.04f, c);
                    b.Limb(ls, ls + new Vector3(0.05f, -0.3f, 0.35f), 0.05f, 0.04f, c);
                    b.Ico(new Vector3(0, 1.1f, 0.42f), new Vector3(0.2f, 0.14f, 0.12f), c);
                    break;
                default: // both raised (imploring)
                    b.Limb(rs, rs + new Vector3(0.25f, 0.5f, 0.1f), 0.05f, 0.04f, c);
                    b.Limb(ls, ls + new Vector3(-0.25f, 0.5f, 0.1f), 0.05f, 0.04f, c);
                    break;
            }
            b.M = saved;
        }

        static void Reclining(LowPolyMeshBuilder b, Vector3 p, Color c)
        {
            // river god reclining along X, leaning on an urn that pours water
            b.Ico(p + new Vector3(0.1f, 0.25f, 0), new Vector3(0.75f, 0.25f, 0.32f), c, 0);
            b.Prism(p + new Vector3(-0.45f, 0.3f, 0), 0.2f, 0.14f, 0.22f, 0.14f, 0.55f, 7, c);
            b.Ico(p + new Vector3(-0.42f, 1.0f, 0), new Vector3(0.13f, 0.15f, 0.13f), c);
            b.Limb(p + new Vector3(-0.6f, 0.75f, 0), p + new Vector3(-0.75f, 0.35f, 0.1f), 0.05f, 0.05f, c);
            b.Limb(p + new Vector3(-0.3f, 0.75f, 0), p + new Vector3(0.2f, 0.9f, 0.15f), 0.05f, 0.04f, c);
            b.Prism(p + new Vector3(-0.85f, 0.15f, 0.15f), 0.1f, 0.1f, 0.2f, 0.2f, 0.3f, 7, c);
        }

        public static void Pedestal(LowPolyMeshBuilder b, Vector3 p, float w, float d, float h)
        {
            b.BoxMinMax(p + new Vector3(-w / 2 - 0.06f, 0, -d / 2 - 0.06f), p + new Vector3(w / 2 + 0.06f, 0.15f, d / 2 + 0.06f), StoneDark);
            b.BoxMinMax(p + new Vector3(-w / 2, 0.15f, -d / 2), p + new Vector3(w / 2, h - 0.12f, d / 2), Stone);
            b.BoxMinMax(p + new Vector3(-w / 2 - 0.06f, h - 0.12f, -d / 2 - 0.06f), p + new Vector3(w / 2 + 0.06f, h, d / 2 + 0.06f), StoneDark);
        }

        static void BuildStatuary()
        {
            // Bronze statues of the Parterre d'Eau (rivers, nymphs, children) - generic, stylised
            Simple("Statue_Bronze_River", PropDir, 81, b =>
            {
                Pedestal(b, Vector3.zero, 1.9f, 0.85f, 0.7f);
                Reclining(b, new Vector3(0.1f, 0.7f, 0), Bronze);
            }, go => AddBox(go, new Vector3(0, 0.9f, 0), new Vector3(2, 1.8f, 0.95f)));

            Simple("Statue_Bronze_Nymph", PropDir, 82, b =>
            {
                Pedestal(b, Vector3.zero, 0.9f, 0.9f, 0.9f);
                Figure(b, new Vector3(0, 0.9f, 0), 1.05f, Bronze, 0, 15);
            }, go => AddBox(go, new Vector3(0, 1.4f, 0), new Vector3(0.95f, 2.8f, 0.95f)));

            Simple("Statue_Bronze_Children", PropDir, 83, b =>
            {
                Pedestal(b, Vector3.zero, 1.0f, 0.9f, 0.9f);
                Figure(b, new Vector3(-0.22f, 0.9f, 0), 0.62f, Bronze, 1, 20);
                Figure(b, new Vector3(0.25f, 0.9f, 0.05f), 0.55f, Bronze, 2, -30);
                b.Prism(new Vector3(0, 0.9f, 0.25f), 0.15f, 0.15f, 0.24f, 0.24f, 0.25f, 7, Bronze);
            }, go => AddBox(go, new Vector3(0, 1.0f, 0), new Vector3(1.1f, 2.0f, 0.95f)));

            Simple("Vase_Urn", PropDir, 84, b =>
            {
                Pedestal(b, Vector3.zero, 0.75f, 0.75f, 1.0f);
                Urn(b, new Vector3(0, 1.0f, 0), 1.6f, Marble);
            }, go => AddBox(go, new Vector3(0, 1.0f, 0), new Vector3(0.85f, 2.0f, 0.85f)));

            Simple("Bench_Stone", PropDir, 85, b =>
            {
                b.BoxMinMax(new Vector3(-0.9f, 0, -0.2f), new Vector3(-0.6f, 0.4f, 0.2f), StoneDark);
                b.BoxMinMax(new Vector3(0.6f, 0, -0.2f), new Vector3(0.9f, 0.4f, 0.2f), StoneDark);
                b.BoxMinMax(new Vector3(-1.05f, 0.4f, -0.3f), new Vector3(1.05f, 0.52f, 0.3f), Stone);
            }, go => AddBox(go, new Vector3(0, 0.26f, 0), new Vector3(2.1f, 0.52f, 0.6f)));
        }

        static void Frog(LowPolyMeshBuilder b, Vector3 p, float yawDeg, float s, Color c)
        {
            var saved = b.M;
            b.M = saved * Matrix4x4.TRS(p, Quaternion.Euler(0, yawDeg, 0), Vector3.one * s);
            b.Ico(new Vector3(0, 0.2f, 0), new Vector3(0.32f, 0.2f, 0.4f), c);
            b.Ico(new Vector3(0, 0.38f, 0.28f), new Vector3(0.22f, 0.16f, 0.2f), c);
            b.Ico(new Vector3(-0.1f, 0.5f, 0.3f), Vector3.one * 0.06f, c);
            b.Ico(new Vector3(0.1f, 0.5f, 0.3f), Vector3.one * 0.06f, c);
            b.M = saved;
        }

        // ================================================================= INTERACTIVE: FOUNTAINS & VALVES

        public static GameObject LatonaPrefab, LizardPrefab, ValvePrefab;

        /// <summary>Launch speed so that a jet leaving `from` at `angle` lands on `to`.</summary>
        public static float ArcSpeed(Vector3 from, Vector3 to, float angleDeg)
        {
            float g = 9.81f;
            Vector3 flat = to - from; float dy = flat.y; flat.y = 0;
            float d = flat.magnitude, th = angleDeg * Mathf.Deg2Rad;
            float denom = 2 * Mathf.Cos(th) * Mathf.Cos(th) * (d * Mathf.Tan(th) - dy);
            return denom <= 0.01f ? 8f : Mathf.Sqrt(g * d * d / denom);
        }

        public static void AddArcJet(GameObject parent, GameObject arcPrefab, Vector3 from, Vector3 to, float angleDeg)
        {
            var jet = (GameObject)PrefabUtility.InstantiatePrefab(arcPrefab, parent.transform);
            Vector3 flat = to - from; flat.y = 0;
            jet.transform.localPosition = from;
            jet.transform.localRotation = Quaternion.LookRotation(flat.normalized) * Quaternion.Euler(-angleDeg, 0, 0);
            jet.GetComponent<FountainJet>().strength = ArcSpeed(from, to, angleDeg);
        }

        public static GameObject AddVerticalJet(GameObject parent, GameObject vertPrefab, Vector3 pos, float height, float radius)
        {
            var jet = (GameObject)PrefabUtility.InstantiatePrefab(vertPrefab, parent.transform);
            jet.transform.localPosition = pos;
            var fj = jet.GetComponent<FountainJet>();
            fj.strength = height; fj.columnRadius = radius;
            return jet;
        }

        public static Mesh RingCollider(string name, float rxOut, float rzOut, float rxIn, float rzIn, float h)
        {
            var b = new LowPolyMeshBuilder(1);
            b.Ring(Vector3.zero, rxOut, rzOut, rxIn, rzIn, h, 32, Color.white, true, -0.6f);
            return SaveMesh(b.ToMesh(name));
        }

        static void BuildInteractive()
        {
            var vert = AssetDatabase.LoadAssetAtPath<GameObject>($"{InterDir}/Fountain_Jet_Vertical.prefab");
            var arc = AssetDatabase.LoadAssetAtPath<GameObject>($"{InterDir}/Fountain_Jet_Arc.prefab");

            // ---------------- Latona Fountain: oval basin, four marble tiers, gilded frogs, Latona on top
            {
                const float rx = 19, rz = 15;
                var b = new LowPolyMeshBuilder(91) { jitter = 0.03f };
                b.Ring(Vector3.zero, rx, rz, rx - 1, rz - 1, 0.55f, 48, Marble, true, -0.6f, Stone);
                b.Disc(new Vector3(0, -0.55f, 0), rx - 1, rz - 1, 48, PoolBed, 3);
                float[] tx = { 11f, 7.6f, 4.8f, 2.6f }, tz = { 8.4f, 5.8f, 3.7f, 2.0f };
                float y = -0.55f;
                float[] tops = new float[4];
                for (int k = 0; k < 4; k++)
                {
                    float h = k == 0 ? 1.45f : 1.1f;
                    b.Prism(new Vector3(0, y, 0), tx[k], tz[k], tx[k] * 0.97f, tz[k] * 0.97f, h, 28, Marble, 0, true, false, Stone);
                    b.Ring(new Vector3(0, y + h, 0), tx[k] * 0.98f, tz[k] * 0.98f, tx[k] * 0.9f, tz[k] * 0.9f, 0.12f, 28, Marble, false);
                    y += h; tops[k] = y;
                }
                // Latona with Apollo and Diana
                b.Prism(new Vector3(0, tops[3], 0), 1.0f, 0.8f, 0.8f, 0.65f, 0.8f, 8, Marble);
                Figure(b, new Vector3(0, tops[3] + 0.8f, 0), 1.25f, Gold, 2, 180);
                Figure(b, new Vector3(-0.55f, tops[3] + 0.8f, 0.25f), 0.6f, Gold, 1, 160);
                Figure(b, new Vector3(0.55f, tops[3] + 0.8f, 0.25f), 0.6f, Gold, 1, 200);

                var go = MeshObject("Fountain_Latona", SaveMesh(b.ToMesh("Fountain_Latona")), MatFlat);
                var water = new LowPolyMeshBuilder(92) { jitter = 0.03f };
                water.Disc(new Vector3(0, 0.3f, 0), rx - 1, rz - 1, 48, WaterCol, 5);
                var w = MeshObject("Water", SaveMesh(water.ToMesh("Fountain_Latona_Water")), MatWater, go.transform);
                w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<MeshCollider>().sharedMesh = RingCollider("Collider_LatonaRim", rx, rz, rx - 1, rz - 1, 1.4f);

                // gilded frogs (separate mesh so they can be counted/spotted), each spitting an arc jet
                var frogs = new LowPolyMeshBuilder(93) { jitter = 0.05f };
                var jets = new GameObject("Jets"); jets.transform.SetParent(go.transform, false);
                void Ring(int count, float fx, float fz, float fy, float frac, float targetY, float angle, float phase)
                {
                    for (int i = 0; i < count; i++)
                    {
                        float a = phase + 2 * Mathf.PI * i / count;
                        Vector3 p = new Vector3(Mathf.Cos(a) * fx, fy, Mathf.Sin(a) * fz);
                        Vector3 toCenter = -new Vector3(p.x, 0, p.z).normalized;
                        float yaw = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;
                        Frog(frogs, p, yaw, 1.1f, Gold);
                        Vector3 mouth = p + toCenter * 0.45f + Vector3.up * 0.45f;
                        Vector3 target = new Vector3(p.x * frac, targetY, p.z * frac);
                        AddArcJet(jets, arc, mouth, target, angle);
                    }
                }
                Ring(16, rx - 0.5f, rz - 0.5f, 0.55f, 0.5f, tops[0], 52, 0.1f);
                Ring(10, tx[0] * 0.93f, tz[0] * 0.93f, tops[0], 0.32f, tops[2], 58, 0.3f);
                Ring(8, tx[1] * 0.92f, tz[1] * 0.92f, tops[1], 0.2f, tops[3] + 0.6f, 62, 0.0f);
                var frogGo = MeshObject("Frogs", SaveMesh(frogs.ToMesh("Fountain_Latona_Frogs")), MatFlat, go.transform);
                AddVerticalJet(jets, vert, new Vector3(0, tops[3] + 3.1f, 0), 6f, 0.28f).transform.Find("Nozzle").gameObject.SetActive(false);

                var f = go.AddComponent<Fountain>();
                f.displayName = "Latona Fountain";
                f.soundVolume = 1f;
                LatonaPrefab = SavePrefab(go, InterDir);
            }

            // ---------------- Lizard basin (Bassin des Lézards)
            {
                const float r = 7f;
                var b = new LowPolyMeshBuilder(94) { jitter = 0.03f };
                b.Ring(Vector3.zero, r, r, r - 0.7f, r - 0.7f, 0.5f, 28, Marble, true, -0.6f, Stone);
                b.Disc(new Vector3(0, -0.55f, 0), r - 0.7f, r - 0.7f, 28, PoolBed, 2);
                b.Ico(new Vector3(0, 0.2f, 0), new Vector3(1.6f, 1.1f, 1.6f), StoneDark, 1, 0.12f); // rock
                Figure(b, new Vector3(0, 1.1f, 0), 1.0f, Gold, 2, 0);                             // peasant turning into a lizard
                b.Ico(new Vector3(0.9f, 0.9f, 0.6f), new Vector3(0.7f, 0.18f, 0.25f), Gold);
                b.Ico(new Vector3(-0.8f, 0.85f, -0.7f), new Vector3(0.65f, 0.16f, 0.22f), Gold);
                var go = MeshObject("Fountain_Lizard", SaveMesh(b.ToMesh("Fountain_Lizard")), MatFlat);
                var water = new LowPolyMeshBuilder(95) { jitter = 0.03f };
                water.Disc(new Vector3(0, 0.3f, 0), r - 0.7f, r - 0.7f, 28, WaterCol, 3);
                var w = MeshObject("Water", SaveMesh(water.ToMesh("Fountain_Lizard_Water")), MatWater, go.transform);
                w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<MeshCollider>().sharedMesh = RingCollider("Collider_LizardRim", r, r, r - 0.7f, r - 0.7f, 1.4f);

                var frogs = new LowPolyMeshBuilder(96) { jitter = 0.05f };
                var jets = new GameObject("Jets"); jets.transform.SetParent(go.transform, false);
                for (int i = 0; i < 6; i++)
                {
                    float a = 2 * Mathf.PI * i / 6 + 0.26f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * (r - 0.35f), 0.5f, Mathf.Sin(a) * (r - 0.35f));
                    Vector3 toC = -new Vector3(p.x, 0, p.z).normalized;
                    Frog(frogs, p, Mathf.Atan2(toC.x, toC.z) * Mathf.Rad2Deg, 0.9f, Gold);
                    AddArcJet(jets, arc, p + toC * 0.4f + Vector3.up * 0.4f, new Vector3(p.x * 0.2f, 1.2f, p.z * 0.2f), 55);
                }
                MeshObject("Frogs", SaveMesh(frogs.ToMesh("Fountain_Lizard_Frogs")), MatFlat, go.transform);
                AddVerticalJet(jets, vert, new Vector3(0, 3.05f, 0), 5f, 0.24f).transform.Find("Nozzle").gameObject.SetActive(false);
                go.AddComponent<Fountain>().displayName = "Lizard Basin";
                LizardPrefab = SavePrefab(go, InterDir);
            }

            // ---------------- Fountaineer's valve ("regard")
            {
                var house = new LowPolyMeshBuilder(97) { jitter = 0.03f };
                house.BoxMinMax(new Vector3(-0.5f, 0, -0.45f), new Vector3(0.5f, 0.8f, 0.45f), StoneDark);
                house.BoxMinMax(new Vector3(-0.56f, 0.8f, -0.51f), new Vector3(0.56f, 0.9f, 0.51f), Stone);
                house.BoxMinMax(new Vector3(-0.25f, 0.25f, 0.45f), new Vector3(0.25f, 0.6f, 0.48f), Bronze); // plaque
                house.Cylinder(new Vector3(0, 0.9f, 0), 0.07f, 0.35f, 6, Iron);
                var go = MeshObject("Valve_Regard", SaveMesh(house.ToMesh("Valve_Housing")), MatFlat);

                var wheelB = new LowPolyMeshBuilder(98) { jitter = 0.03f };
                const int seg = 10; const float wr = 0.38f;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = 2 * Mathf.PI * i / seg, a1 = 2 * Mathf.PI * (i + 1) / seg;
                    wheelB.Limb(new Vector3(Mathf.Cos(a0) * wr, 0, Mathf.Sin(a0) * wr), new Vector3(Mathf.Cos(a1) * wr, 0, Mathf.Sin(a1) * wr), 0.035f, 0.035f, Gold, 5);
                }
                for (int i = 0; i < 5; i++)
                {
                    float a = 2 * Mathf.PI * i / 5;
                    wheelB.Limb(Vector3.zero, new Vector3(Mathf.Cos(a) * wr, 0, Mathf.Sin(a) * wr), 0.025f, 0.025f, Gold, 4);
                    wheelB.Ico(new Vector3(Mathf.Cos(a) * (wr + 0.05f), 0, Mathf.Sin(a) * (wr + 0.05f)), Vector3.one * 0.045f, Gold);
                }
                wheelB.Prism(new Vector3(0, -0.05f, 0), 0.08f, 0.08f, 0.06f, 0.06f, 0.12f, 6, Gold);
                var wheel = MeshObject("Wheel", SaveMesh(wheelB.ToMesh("Valve_Wheel")), MatFlat, go.transform);
                wheel.transform.localPosition = new Vector3(0, 1.25f, 0);

                var markB = new LowPolyMeshBuilder(99) { jitter = 0.05f };
                markB.Cone(new Vector3(0, 0, 0), 0.22f, 0.3f, 4, Gold, 45);
                markB.Prism(Vector3.zero, 0.22f, 0.22f, 0, 0, -0.45f, 4, Gold, 45, false);
                var marker = MeshObject("Marker", SaveMesh(markB.ToMesh("Valve_Marker")), MatMarker, go.transform);
                marker.transform.localPosition = new Vector3(0, 2.4f, 0);
                marker.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                marker.AddComponent<Spinner>();

                var iconB = new LowPolyMeshBuilder(100) { jitter = 0f };
                iconB.Disc(Vector3.zero, 3.2f, 3.2f, 8, Color.white, 1);
                var icon = MeshObject("MinimapIcon", SaveMesh(iconB.ToMesh("Minimap_Icon")), MatIcon, go.transform);
                icon.transform.localPosition = new Vector3(0, 30f, 0);
                icon.layer = MinimapLayer;
                var ir = icon.GetComponent<MeshRenderer>();
                ir.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ir.receiveShadows = false;

                AddBox(go, new Vector3(0, 0.75f, 0), new Vector3(1.15f, 1.5f, 1.05f));
                var v = go.AddComponent<FountainValve>();
                v.displayName = "Fountaineer's valve";
                v.wheel = wheel.transform;
                v.floatingMarker = marker;
                v.minimapIcon = ir;
                v.highlightRenderers = new Renderer[] { go.GetComponent<MeshRenderer>(), wheel.GetComponent<MeshRenderer>() };
                v.highlightMaterial = MatHighlight;
                ValvePrefab = SavePrefab(go, InterDir);
            }
        }

        // ================================================================= VISTA (beyond the visitable area)

        static void BuildVista()
        {
            // Apollo Fountain seen at the far end of the Royal Walk (visual only)
            var b = new LowPolyMeshBuilder(110) { jitter = 0.03f };
            b.Ring(Vector3.zero, 45, 30, 44, 29, 0.5f, 48, Stone, true, -0.6f);
            b.Disc(new Vector3(0, -0.5f, 0), 44, 29, 48, PoolBed, 2);
            // Apollo's chariot rising from the water, four horses
            b.Ico(new Vector3(0, 0.8f, 2), new Vector3(2.2f, 1.2f, 3f), Gold);
            Figure(b, new Vector3(0, 1.6f, 2.5f), 2.2f, Gold, 0, 180);
            for (int i = 0; i < 4; i++)
            {
                float x = -3f + i * 2f;
                b.Ico(new Vector3(x, 1.4f, -3.5f), new Vector3(0.7f, 0.9f, 1.6f), Gold);
                b.Ico(new Vector3(x, 2.6f, -4.8f), new Vector3(0.4f, 0.6f, 0.7f), Gold);
            }
            var go = MeshObject("Vista_ApolloBasin", SaveMesh(b.ToMesh("Vista_ApolloBasin")), MatFlat);
            var water = new LowPolyMeshBuilder(111) { jitter = 0.03f };
            water.Disc(new Vector3(0, 0.3f, 0), 44, 29, 48, WaterCol, 4);
            MeshObject("Water", SaveMesh(water.ToMesh("Vista_ApolloBasin_Water")), MatWater, go.transform);
            SavePrefab(go, PropDir);
        }
    }
}
