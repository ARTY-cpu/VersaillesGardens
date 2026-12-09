using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Renders documentation images: eye-level views across the expanded gardens and palace interior
    /// plus an orthographic top view of the full visitable estate used by Docs/make_schema_pdf.py.
    /// </summary>
    public static class ScreenshotTool
    {
        public const string Dir = "Docs/img";

        struct View { public string name; public Vector3 pos; public Vector3 euler; public View(string n, Vector3 p, Vector3 e) { name = n; pos = p; euler = e; } }

        [MenuItem("Versailles/5. Capture documentation images", priority = 5)]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            Directory.CreateDirectory(Dir);

            // Trigger realtime ReflectionProbes so mirrors and water reflections are crisp in offline screenshots
            foreach (var rp in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
                rp.RenderProbe();

            var go = new GameObject("ScreenshotCam");
            var cam = go.AddComponent<Camera>();
            cam.allowHDR = true;
            cam.cullingMask = ~(1 << KitBuilder.MinimapLayer);
            cam.fieldOfView = 62; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1800;
            var postFx = go.AddComponent<LowPolyPostFX>();
            postFx.shader = Shader.Find("Hidden/Versailles/PostFX");

            var views = new[]
            {
                new View("view_terrace", new Vector3(0, 1.7f, 6), new Vector3(4, 0, 0)),
                new View("view_parterre_deau", new Vector3(-8, 1.7f, 20), new Vector3(4, 35, 0)),
                new View("view_palace", new Vector3(18, 1.7f, 80), new Vector3(-6, 198, 0)),
                new View("view_latona_stairs", new Vector3(0, 1.7f, 86), new Vector3(10, 0, 0)),
                new View("view_latona", new Vector3(14, -4.3f, 118), new Vector3(2, -20, 0)),
                new View("view_lizard", new Vector3(18, -4.3f, 192), new Vector3(6, 40, 0)),
                new View("view_parterre_nord", new Vector3(72, 2.2f, 45), new Vector3(5, 90, 0)),
                new View("view_orangerie", new Vector3(-135, 2.2f, 45), new Vector3(14, -90, 0)),
                new View("view_apollo", new Vector3(0, -7.8f, 388), new Vector3(4, 0, 0)),
                new View("view_galerie_basse", new Vector3(0, 1.8f, -1.5f), new Vector3(-4, 180, 0)),
                new View("view_galerie_des_glaces", new Vector3(-30, 8.2f, -5.5f), new Vector3(2, 86, 0)),
                new View("view_aerial", new Vector3(-35, 95, -45), new Vector3(32, 10, 0)),
            };
            foreach (var v in views)
            {
                go.transform.SetPositionAndRotation(v.pos, Quaternion.Euler(v.euler));
                Render(cam, $"{Dir}/{v.name}.png", 1600, 900, true);
            }

            // Orthographic plan covering the full expanded estate: x [-245, 165], z [-35, 525] -> width 410 m, height 560 m
            postFx.effectEnabled = false;
            cam.orthographic = true;
            cam.cullingMask = ~((1 << KitBuilder.MinimapLayer) | (1 << KitBuilder.PalaceRoofLayer));
            cam.orthographicSize = 560f / 2f;
            go.transform.SetPositionAndRotation(new Vector3((-245f + 165f) * 0.5f, 240, (-35f + 525f) * 0.5f), Quaternion.Euler(90, 0, 0));
            cam.farClipPlane = 450;
            Render(cam, $"{Dir}/plan_topview.png", 1640, 2240, false);

            Object.DestroyImmediate(go);
            Debug.Log("[Versailles] Documentation images written to " + Dir);
        }

        static void Render(Camera cam, string path, int w, int h, bool fog)
        {
            bool oldFog = RenderSettings.fog;
            RenderSettings.fog = fog;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            RenderSettings.fog = oldFog;
        }
    }
}
