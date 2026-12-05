using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Versailles.Tests
{
    /// <summary>
    /// End-to-end checks of the visit: the scene loads, the visitor can walk from the terrace down the
    /// Latona stairs, the reticle detects a valve, activating it starts the fountain, and all five
    /// fountains can be run. Also captures in-game images (with the HUD) into Docs/img.
    /// </summary>
    public class GardenPlayTests
    {
        static string ImgDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "img"));

        FirstPersonController player;
        PlayerInteractor interactor;
        Camera cam;

        IEnumerator Load()
        {
            GameUI.ForceActive = true;
            SceneManager.LoadScene("VersaillesGardens");
            for (int i = 0; i < 10; i++) yield return null;
            player = Object.FindAnyObjectByType<FirstPersonController>();
            interactor = Object.FindAnyObjectByType<PlayerInteractor>();
            cam = interactor.viewCamera;
            player.InputEnabled = false; // input is driven by the test, gravity still applies
        }

        [TearDown] public void TearDown() => GameUI.ForceActive = false;

        IEnumerator WalkTo(Vector3 target, float speed = 8f, float maxSeconds = 60f)
        {
            var cc = player.GetComponent<CharacterController>();
            float t = 0;
            while (t < maxSeconds)
            {
                Vector3 d = target - player.transform.position; d.y = 0;
                if (d.magnitude < 0.5f) yield break;
                float dt = 1f / 30f;
                cc.Move(d.normalized * Mathf.Min(speed * dt, d.magnitude));
                t += dt;
                yield return null;
            }
        }

        IEnumerator Face(Vector3 worldPoint)
        {
            Vector3 eye = cam.transform.position;
            Vector3 d = worldPoint - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            player.Teleport(player.transform.position, yaw);
            player.cameraPivot.localRotation = Quaternion.Euler(pitch, 0, 0);
            // FirstPersonController resets pitch from its own state; override after its Update
            for (int i = 0; i < 3; i++) { yield return null; player.cameraPivot.localRotation = Quaternion.Euler(pitch, 0, 0); }
            player.enabled = false;
            yield return null; yield return null;
        }

        void Capture(string name)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var overlay = canvas.transform.Find("Overlay").GetComponent<CanvasGroup>();
            overlay.alpha = 0;
            var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 0.5f;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(ImgDir);
            File.WriteAllBytes(Path.Combine(ImgDir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [UnityTest]
        public IEnumerator VisitWalkActivateAll()
        {
            yield return Load();
            Assert.AreEqual(5, GrandesEauxManager.Total, "five fountains registered");
            Assert.AreEqual(0, GrandesEauxManager.Running);

            // gravity settles the visitor on the terrace
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(player.transform.position.y, Is.EqualTo(0).Within(0.3f), "standing on the terrace");

            // ---- walk down the central alley and the Latona stairs
            yield return WalkTo(new Vector3(0, 0, 88));
            Assert.That(player.transform.position.z, Is.GreaterThan(87), "central alley is not blocked");
            yield return WalkTo(new Vector3(0, 0, 122), 5f);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(player.transform.position.z, Is.GreaterThan(121), "stairs are walkable");
            Assert.That(player.transform.position.y, Is.EqualTo(-6).Within(0.4f), "reached the lower level");

            // ---- the pool rims block the visitor (cannot walk into the water)
            player.Teleport(new Vector3(30, 0.05f, 14), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return WalkTo(new Vector3(30, 0, 40), 8f, 3f);
            Assert.That(player.transform.position.z, Is.LessThan(19.2f), "pool rim blocks the way");

            // ---- interaction: aim at the Latona valve and activate it
            var valves = Object.FindObjectsByType<FountainValve>();
            Assert.AreEqual(5, valves.Length);
            FountainValve latona = null;
            foreach (var v in valves) if (v.fountain.displayName.Contains("Latona")) latona = v;
            Assert.IsNotNull(latona);
            player.Teleport(latona.transform.position + new Vector3(0, 0.05f, -2.6f), 0);
            for (int i = 0; i < 10; i++) yield return null;
            yield return Face(latona.transform.position + Vector3.up * 0.9f);
            Assert.AreSame(latona, interactor.Current, "reticle detects the valve");
            Assert.AreEqual("Open the valve", latona.ActionLabel);
            Capture("play_prompt_valve");

            interactor.Current.Interact();
            yield return new WaitForSeconds(4.5f);
            Assert.IsTrue(latona.fountain.IsRunning, "fountain runs after activation");
            Assert.AreEqual(1, GrandesEauxManager.Running);
            Assert.That(latona.fountain.jets[0].Level, Is.GreaterThan(0.9f), "jets reached full height");
            Assert.IsFalse(latona.floatingMarker.activeSelf, "marker hidden once opened");
            Assert.AreEqual("Close the valve", latona.ActionLabel);

            // view of the running Latona fountain
            player.enabled = true;
            player.Teleport(new Vector3(16, -5.95f, 120), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Face(new Vector3(0, -2, 150));
            Capture("play_latona_running");

            // ---- activate the others
            foreach (var v in valves) if (!v.IsOpen) v.Interact();
            yield return new WaitForSeconds(4.5f);
            Assert.AreEqual(5, GrandesEauxManager.Running, "all Grandes Eaux running");

            player.enabled = true;
            player.Teleport(new Vector3(-4, 0.05f, 16), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Face(new Vector3(-30, 2, 45));
            Capture("play_parterre_running");

            player.enabled = true;
            player.Teleport(new Vector3(18, -5.95f, 190), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Face(new Vector3(30, -4, 210));
            Capture("play_lizard_running");

            // ---- toggling off works too
            latona.Interact();
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(latona.fountain.IsRunning);
            Assert.AreEqual(4, GrandesEauxManager.Running);
        }
    }
}
