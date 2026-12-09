using UnityEditor;
using UnityEngine;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Places the missing historic Versailles gardens and interactive fountains into the scene,
    /// seamlessly connecting to the existing Parterre d'Eau and Parterre de Latone on the 2 m / 10 m grid:
    ///   1. Parterre du Nord (x 60..150, z -20..90, y = 0): Fontaine de la Pyramide + 2 Bassins des Couronnes
    ///   2. Parterre du Midi (x -140..-60, z -20..90, y = 0): 2 Bassins du Midi + broderie parterres
    ///   3. Escaliers des Cent-Marches & Parterre de l'Orangerie (x -230..-140, z -10..100, y = -10): Orangerie arcade + Grand Bassin
    ///   4. Allée Royale (Tapis Vert) & Bassin d'Apollon (x -60..60, z 230..510, y = -10): Walkable Tapis Vert + Interactive Apollo Fountain
    /// </summary>
    public static class GardenExpansionScene
    {
        const float Upper = 0f, Lower = -6f, Deep = -10f;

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

        static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static void PlaceValve(Transform parent, Fountain f, Vector3 pos, float yaw)
        {
            var v = Place(P("Valve_Regard", KitBuilder.InterDir), pos, yaw, parent, null, false);
            v.name = "Valve - " + f.displayName;
            var valve = v.GetComponent<FountainValve>();
            valve.fountain = f;
            valve.displayName = f.displayName + " valve";
        }

        // ================================================================= 1. PARTERRE DU NORD

        public static void BuildParterreDuNord(Transform envParent, Transform fountains)
        {
            var parent = Group("Parterre du Nord", envParent);
            var gravel = P("Floor_Gravel_10x10");
            var paving = P("Floor_Paving_10x10");
            var broderie = P("Floor_Broderie_10x10");
            var hedge = P("Hedge_Tall_2m");
            var bal = P("Balustrade_2m");
            var post = P("Balustrade_Post");
            var wall = P("Wall_Retaining_2m");
            var yewA = P("Yew_Cone_A", KitBuilder.PropDir);
            var yewB = P("Yew_Cone_B", KitBuilder.PropDir);
            var vase = P("Vase_Urn", KitBuilder.PropDir);
            var bench = P("Bench_Stone", KitBuilder.PropDir);
            var nymph = P("Statue_Bronze_Nymph", KitBuilder.PropDir);

            // Floors: x in [60, 150], z in [-20, 90], y = 0
            for (float cx = 65; cx <= 145; cx += 10)
            {
                for (float cz = -15; cz <= 85; cz += 10)
                {
                    bool isTerrace = cz < 0;
                    bool isBroderie = ((cx >= 70 && cx <= 90) || (cx >= 120 && cx <= 130))
                                      && ((cz >= 10 && cz <= 30) || (cz >= 60 && cz <= 80));
                    Place(isTerrace ? paving : (isBroderie ? broderie : gravel), new Vector3(cx, Upper, cz), 0, parent);
                }
            }

            // Enclosing perimeter: North edge (x = 150.7), East edge beyond North Wing (z = -20.7, x = 120..150), West terrace edge (z = 90)
            for (float z = -19; z <= 89; z += 2)
                Place(hedge, new Vector3(150.7f, Upper, z), 90, parent);
            for (float x = 121; x <= 149; x += 2)
                Place(hedge, new Vector3(x, Upper, -20.7f), 0, parent);
            // West retaining wall + balustrade at z = 90 overlooking the Allée d'Eau / Northern woods
            for (float x = 61; x <= 149; x += 2)
            {
                Place(wall, new Vector3(x, Lower, 90), 0, parent);
                Place(bal, new Vector3(x, Upper, 89.6f), 0, parent);
            }
            foreach (float x in new[] { 60f, 90f, 120f, 150f })
                Place(post, new Vector3(x, Upper, 89.6f), 0, parent);

            // Three historic fountains: 2 Bassins des Couronnes + Fontaine de la Pyramide
            var crownPrefab = P("Fountain_Crown", KitBuilder.InterDir);
            var crownEast = Place(crownPrefab, new Vector3(105, Upper, 20), 0, fountains, null, false);
            var fCE = crownEast.GetComponent<Fountain>();
            fCE.displayName = "East Crown Basin"; crownEast.name = fCE.displayName;
            PlaceValve(fountains, fCE, new Vector3(95.5f, Upper, 20), -90);

            var crownWest = Place(crownPrefab, new Vector3(105, Upper, 70), 0, fountains, null, false);
            var fCW = crownWest.GetComponent<Fountain>();
            fCW.displayName = "West Crown Basin"; crownWest.name = fCW.displayName;
            PlaceValve(fountains, fCW, new Vector3(95.5f, Upper, 70), -90);

            var pyramid = Place(P("Fountain_Pyramid", KitBuilder.InterDir), new Vector3(138, Upper, 45), 0, fountains, null, false);
            var fPyr = pyramid.GetComponent<Fountain>();
            fPyr.displayName = "Pyramid Fountain"; pyramid.name = fPyr.displayName;
            PlaceValve(fountains, fPyr, new Vector3(127.5f, Upper, 45), -90);

            // Formal accents: yews, vases, bronze statues, benches along the central north alley (z = 45)
            foreach (float x in new[] { 72f, 88f, 105f, 118f })
            {
                Place(yewA, new Vector3(x, Upper, 38), 0, parent);
                Place(yewB, new Vector3(x, Upper, 52), 0, parent);
            }
            foreach (float z in new[] { 5f, 35f, 55f, 85f })
            {
                Place(vase, new Vector3(66f, Upper, z), 0, parent);
                Place(vase, new Vector3(147f, Upper, z), 0, parent);
            }
            Place(nymph, new Vector3(105, Upper, 45), -90, parent);
            Place(bench, new Vector3(80, Upper, 39.5f), 0, parent);
            Place(bench, new Vector3(80, Upper, 50.5f), 180, parent);
            Place(bench, new Vector3(115, Upper, 39.5f), 0, parent);
            Place(bench, new Vector3(115, Upper, 50.5f), 180, parent);
        }

        // ================================================================= 2. PARTERRE DU MIDI & ORANGERIE

        public static void BuildParterreDuMidiAndOrangerie(Transform envParent, Transform fountains)
        {
            var midi = Group("Parterre du Midi", envParent);
            var orangerie = Group("Parterre de l'Orangerie", envParent);

            var gravel = P("Floor_Gravel_10x10");
            var paving = P("Floor_Paving_10x10");
            var lawn = P("Floor_Lawn_10x10");
            var broderie = P("Floor_Broderie_10x10");
            var water = P("Water_10x10");
            var hedge = P("Hedge_Tall_2m");
            var bal = P("Balustrade_2m");
            var post = P("Balustrade_Post");
            var wall6 = P("Wall_Retaining_2m");
            var wall10 = P("Wall_Retaining_10m");
            var centMarches = P("Stair_CentMarches_2m");
            var arcade = P("Orangerie_Arcade_4m");
            var orange = P("OrangeTree_Box", KitBuilder.PropDir);
            var yewA = P("Yew_Cone_A", KitBuilder.PropDir);
            var vase = P("Vase_Urn", KitBuilder.PropDir);
            var bench = P("Bench_Stone", KitBuilder.PropDir);

            // ---- Parterre du Midi (x in [-140, -60], z in [-20, 90], y = 0)
            for (float cx = -135; cx <= -65; cx += 10)
            {
                for (float cz = -15; cz <= 85; cz += 10)
                {
                    bool isTerrace = cz < 0;
                    bool isBroderie = ((cx >= -90 && cx <= -70) || (cx >= -130 && cx <= -110))
                                      && ((cz >= 10 && cz <= 30) || (cz >= 60 && cz <= 80));
                    Place(isTerrace ? paving : (isBroderie ? broderie : gravel), new Vector3(cx, Upper, cz), 0, midi);
                }
            }

            // East boundary beyond South Wing (z = -20.7, x = -140..-120) & West retaining wall (z = 90)
            for (float x = -139; x <= -121; x += 2)
                Place(hedge, new Vector3(x, Upper, -20.7f), 0, midi);
            for (float x = -139; x <= -61; x += 2)
            {
                Place(wall6, new Vector3(x, Lower, 90), 0, midi);
                Place(bal, new Vector3(x, Upper, 89.6f), 0, midi);
            }

            // Two symmetric Parterre du Midi fountains
            var midiPrefab = P("Fountain_Midi", KitBuilder.InterDir);
            var mEast = Place(midiPrefab, new Vector3(-100, Upper, 20), 0, fountains, null, false);
            var fME = mEast.GetComponent<Fountain>();
            fME.displayName = "South Parterre East Basin"; mEast.name = fME.displayName;
            PlaceValve(fountains, fME, new Vector3(-90.5f, Upper, 20), 90);

            var mWest = Place(midiPrefab, new Vector3(-100, Upper, 70), 0, fountains, null, false);
            var fMW = mWest.GetComponent<Fountain>();
            fMW.displayName = "South Parterre West Basin"; mWest.name = fMW.displayName;
            PlaceValve(fountains, fMW, new Vector3(-90.5f, Upper, 70), 90);

            // Orange trees & vases overlooking the Orangerie along x = -137
            for (float z = 8; z <= 76; z += 8)
                Place(orange, new Vector3(-136.5f, Upper, z), 0, midi);
            Place(bench, new Vector3(-100, Upper, 40), 0, midi);
            Place(bench, new Vector3(-100, Upper, 50), 180, midi);

            // ---- Southern terrace drop (x = -140, y = 0 -> -10): Orangerie Arcade + Escaliers des Cent-Marches!
            // Balustrade along overlook (z = 4 .. 80), open at z in [-6, 4] and z in [80, 90] for the two Cent-Marches!
            for (float z = 5; z <= 79; z += 2)
                Place(bal, new Vector3(-139.6f, Upper, z), 90, midi);
            for (float z = -19; z <= -7; z += 2)
            {
                Place(bal, new Vector3(-139.6f, Upper, z), 90, midi);
                Place(wall10, new Vector3(-140, Deep, z), -90, orangerie);
            }
            foreach (float z in new[] { -6f, 4f, 42f, 80f, 90f })
                Place(post, new Vector3(-139.6f, Upper, z), 0, midi);

            // Mansart's Orangerie vaulted arcade bays under the terrace (x = -140, z = 6 .. 78, facing -X -> yaw = -90)
            for (float z = 6; z <= 78; z += 4)
                Place(arcade, new Vector3(-140, Deep, z), -90, orangerie);

            // Two grand Escaliers des Cent-Marches (10 m wide each: z in [-6, 4] and z in [80, 90], descending x = -140 -> -170, y = 0 -> -10)
            for (float z = -5; z <= 3; z += 2)
                Place(centMarches, new Vector3(-140, Upper, z), -90, orangerie);
            for (float z = 81; z <= 89; z += 2)
                Place(centMarches, new Vector3(-140, Upper, z), -90, orangerie);
            // Side retaining walls flanking the Cent-Marches
            for (float x = -169; x <= -141; x += 2)
            {
                Place(wall10, new Vector3(x, Deep, -6.5f), 180, orangerie);
                Place(wall10, new Vector3(x, Deep, 90.5f), 0, orangerie);
            }

            // ---- Parterre de l'Orangerie (x in [-230, -140], z in [-10, 100], y = -10)
            for (float cx = -225; cx <= -145; cx += 10)
            {
                for (float cz = -5; cz <= 95; cz += 10)
                {
                    bool isLawn = (cx >= -220 && cx <= -200 || cx >= -170 && cx <= -150)
                                  && ((cz >= 10 && cz <= 30) || (cz >= 60 && cz <= 80));
                    Place(isLawn ? lawn : gravel, new Vector3(cx, Deep, cz), 0, orangerie);
                }
            }

            // Grand Bassin de l'Orangerie (Ø 28 m) centered at (-188, -10, 45)
            var oran = Place(P("Fountain_Orangerie", KitBuilder.InterDir), new Vector3(-188, Deep, 45), 0, fountains, null, false);
            var fOran = oran.GetComponent<Fountain>();
            fOran.displayName = "Orangerie Basin"; oran.name = fOran.displayName;
            PlaceValve(fountains, fOran, new Vector3(-171, Deep, 45), 90);

            // Signature avenues of Versailles orange trees in green boxes!
            for (float x = -220; x <= -152; x += 8)
            {
                if (x > -205 && x < -171) continue; // keep clear around the circular basin
                Place(orange, new Vector3(x, Deep, 36), 0, orangerie);
                Place(orange, new Vector3(x, Deep, 54), 0, orangerie);
            }
            for (float z = 12; z <= 78; z += 10)
            {
                Place(orange, new Vector3(-145, Deep, z), 0, orangerie);
                Place(orange, new Vector3(-224, Deep, z), 0, orangerie);
            }
            foreach (float x in new[] { -215f, -160f })
                foreach (float z in new[] { 20f, 70f })
                {
                    Place(yewA, new Vector3(x - 6, Deep + 0.1f, z - 6), 0, orangerie);
                    Place(yewA, new Vector3(x + 6, Deep + 0.1f, z + 6), 0, orangerie);
                    Place(vase, new Vector3(x, Deep + 0.1f, z), 0, orangerie);
                }

            // Enclosing boundaries of Orangerie: East & West tall hedges, South balustrade overlooking Pièce d'Eau des Suisses vista!
            for (float x = -229; x <= -141; x += 2)
            {
                Place(hedge, new Vector3(x, Deep, -10.7f), 0, orangerie);
                Place(hedge, new Vector3(x, Deep, 100.7f), 0, orangerie);
            }
            for (float z = -9; z <= 99; z += 2)
            {
                Place(bal, new Vector3(-229.6f, Deep, z), 90, orangerie);
                Place(wall6, new Vector3(-230.2f, Deep - 6, z), -90, orangerie);
            }
            foreach (float z in new[] { -10f, 45f, 100f })
                Place(post, new Vector3(-229.6f, Deep, z), 0, orangerie);

            // Non-walkable vista of the Pièce d'Eau des Suisses beyond the Orangerie south balustrade (cleanly above forest floor)
            Place(water, new Vector3(-295, Deep - 0.35f, 45), 0, orangerie, new Vector3(9, 1, 20));
            var trees = new[] { P("Tree_Round_A", KitBuilder.PropDir), P("Tree_Round_B", KitBuilder.PropDir), P("Tree_Round_C", KitBuilder.PropDir) };
            for (float z = -55; z <= 145; z += 18)
                Place(trees[((int)Mathf.Abs(z)) % 3], new Vector3(-355, Deep - 1.1f, z), z * 11, orangerie, new Vector3(1.8f, 1.8f, 1.8f));
        }

        // ================================================================= 3. ALLÉE ROYALE & BASSIN D'APOLLON

        public static void BuildAlleeRoyaleAndApollo(Transform envParent, Transform fountains)
        {
            var parent = Group("Allée Royale & Bassin d'Apollon", envParent);
            var gravel = P("Floor_Gravel_10x10");
            var lawn = P("Floor_Lawn_10x10");
            var stair = P("Stair_Apollo_2m");
            var hedge = P("Hedge_Tall_2m");
            var lowHedge = P("Hedge_Low_2m");
            var bal = P("Balustrade_2m");
            var post = P("Balustrade_Post");
            var gate = P("Gate_Iron_2m");
            var yewA = P("Yew_Cone_A", KitBuilder.PropDir);
            var yewB = P("Yew_Cone_B", KitBuilder.PropDir);
            var vase = P("Vase_Urn", KitBuilder.PropDir);
            var bench = P("Bench_Stone", KitBuilder.PropDir);
            var nymph = P("Statue_Bronze_Nymph", KitBuilder.PropDir);
            var kids = P("Statue_Bronze_Children", KitBuilder.PropDir);

            // Grand descending staircase from Latona parterre (z = 230, y = -6) down to Allée Royale (z = 242, y = -10), 12 m wide
            for (float x = -5; x <= 5; x += 2)
                Place(stair, new Vector3(x, Lower, 230), 0, parent);

            // ---- Walkable Allée Royale / Tapis Vert (z in [230, 390], x in [-40, 40], y = -10)
            for (float cx = -35; cx <= 35; cx += 10)
                for (float cz = 235; cz <= 385; cz += 10)
                {
                    bool isCarpet = Mathf.Abs(cx) < 20 && cz >= 250 && cz <= 380;
                    Place(isCarpet ? lawn : gravel, new Vector3(cx, Deep, cz), 0, parent);
                }

            // Tall hedges framing the Tapis Vert (x = ±40.7) + connecting returns at z = 231 and z = 390
            foreach (float s in new[] { -1f, 1f })
            {
                for (float z = 231; z <= 389; z += 2)
                    Place(hedge, new Vector3(s * 40.7f, Deep, z), 90, parent);
                for (float x = 41; x <= 59; x += 2)
                    Place(hedge, new Vector3(s * x, Deep, 390f), 0, parent);
                // Low box border along the Tapis Vert emerald lawn edge
                for (float z = 251; z <= 379; z += 2)
                    Place(lowHedge, new Vector3(s * 20.2f, Deep + 0.1f, z), 90, parent);

                // Rhythmic promenade gallery: clipped yews, classical statues, vases & benches every 18 m
                for (float z = 256; z <= 376; z += 18)
                {
                    Place(((int)z % 36 == 4) ? yewA : yewB, new Vector3(s * 36.5f, Deep, z), 0, parent);
                    Place(vase, new Vector3(s * 23.0f, Deep, z), 0, parent);
                    if (((int)z) % 36 == 4) Place(nymph, new Vector3(s * 36.5f, Deep, z + 9), -90 * s, parent);
                    else Place(kids, new Vector3(s * 36.5f, Deep, z + 9), -90 * s, parent);
                    Place(bench, new Vector3(s * 35.5f, Deep, z + 4.5f), -90 * s, parent);
                }
            }

            // ---- Place & Interactive Bassin d'Apollon (z in [390, 510], x in [-60, 60], y = -10)
            for (float cx = -55; cx <= 55; cx += 10)
                for (float cz = 395; cz <= 505; cz += 10)
                    Place(gravel, new Vector3(cx, Deep, cz), 0, parent);

            // Interactive Apollo Fountain centered at (0, -10, 445)
            var apollo = Place(P("Fountain_Apollo", KitBuilder.InterDir), new Vector3(0, Deep, 445), 0, fountains, null, false);
            var fApollo = apollo.GetComponent<Fountain>();
            fApollo.displayName = "Apollo Fountain"; apollo.name = fApollo.displayName;
            PlaceValve(fountains, fApollo, new Vector3(0, Deep, 421), 180);

            // Perimeter hedges & West balustrade overlooking the Grand Canal vista at z = 509
            foreach (float s in new[] { -1f, 1f })
            {
                for (float z = 391; z <= 509; z += 2)
                    Place(hedge, new Vector3(s * 60.7f, Deep, z), 90, parent);
                for (float z = 405; z <= 495; z += 15)
                    Place(yewA, new Vector3(s * 55f, Deep, z), 0, parent);
                Place(bench, new Vector3(s * 42f, Deep, 445), -90 * s, parent);
                Place(vase, new Vector3(s * 36f, Deep, 412), 0, parent);
                Place(vase, new Vector3(s * 36f, Deep, 478), 0, parent);
            }
            for (float x = -59; x <= 59; x += 2)
                if (Mathf.Abs(x) > 3) Place(bal, new Vector3(x, Deep, 509.6f), 0, parent);
            foreach (float x in new[] { -60f, -4f, 4f, 60f })
                Place(post, new Vector3(x, Deep, 509.6f), 0, parent);
            Place(gate, new Vector3(-2, Deep, 509.6f), 0, parent);
            Place(gate, new Vector3(0, Deep, 509.6f), 0, parent);
            Place(gate, new Vector3(2, Deep, 509.6f), 0, parent);
        }
    }
}
