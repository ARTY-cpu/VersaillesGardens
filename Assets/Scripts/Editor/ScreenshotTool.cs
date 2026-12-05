using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Renders documentation images: a few eye-level views and an orthographic top view of the
    /// visitable area (10 px = 1 m) used as the background of the floor plan in the PDF.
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

            var go = new GameObject("ScreenshotCam");
            var cam = go.AddComponent<Camera>();
            cam.cullingMask = ~(1 << KitBuilder.MinimapLayer);
            cam.fieldOfView = 62; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1800;

            var views = new[]
            {
                new View("view_terrace", new Vector3(0, 1.7f, 6), new Vector3(4, 0, 0)),
                new View("view_parterre_deau", new Vector3(-8, 1.7f, 20), new Vector3(4, 35, 0)),
                new View("view_palace", new Vector3(18, 1.7f, 80), new Vector3(-8, 200, 0)),
                new View("view_latona_stairs", new Vector3(0, 1.7f, 86), new Vector3(10, 0, 0)),
                new View("view_latona", new Vector3(14, -4.3f, 118), new Vector3(2, -20, 0)),
                new View("view_lizard", new Vector3(18, -4.3f, 192), new Vector3(6, 40, 0)),
                new View("view_aerial", new Vector3(0, 60, -10), new Vector3(28, 0, 0)),
            };
            foreach (var v in views)
            {
                go.transform.SetPositionAndRotation(v.pos, Quaternion.Euler(v.euler));
                Render(cam, $"{Dir}/{v.name}.png", 1600, 900, true);
            }

            // Orthographic plan: x [-70, 70], z [-25, 240]  ->  1400 x 2650 px
            cam.orthographic = true;
            cam.orthographicSize = 265f / 2f;
            go.transform.SetPositionAndRotation(new Vector3(0, 200, (-25 + 240) / 2f), Quaternion.Euler(90, 0, 0));
            cam.farClipPlane = 400;
            Render(cam, $"{Dir}/plan_topview.png", 1400, 2650, false);

            Object.DestroyImmediate(go);
            Debug.Log("[Versailles] Documentation images written to " + Dir);
        }

        static void Render(Camera cam, string path, int w, int h, bool fog)
        {
            bool oldFog = RenderSettings.fog;
            RenderSettings.fog = fog;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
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
