using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Versailles.Tests
{
    /// <summary>
    /// End-to-end checks of the expanded Versailles visit:
    ///   - All 12 historic fountains register and activate cleanly
    ///   - Visitor walks into the Château (Galerie Basse) and up the Imperial Staircase to the Galerie des Glaces
    ///   - Visitor descends Latona stairs, Apollo stairs (Tapis Vert), and Cent-Marches (Orangerie)
    ///   - Pool rims block entry; valves respond to reticle + Activate; screenshots captured into Docs/img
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
            player.InputEnabled = false;
        }

        [TearDown] public void TearDown() => GameUI.ForceActive = false;

        IEnumerator SettleGravity(float maxSeconds = 1.6f)
        {
            var cc = player.GetComponent<CharacterController>();
            float t = 0f;
            while (t < maxSeconds)
            {
                yield return null;
                t += Time.deltaTime;
                if (t > 0.15f && cc.isGrounded) yield break;
            }
        }

        IEnumerator WalkTo(Vector3 target, float speed = 8f, float maxSeconds = 60f)
        {
            var cc = player.GetComponent<CharacterController>();
            float t = 0;
            while (t < maxSeconds)
            {
                Vector3 d = target - player.transform.position; d.y = 0;
                if (d.magnitude < 0.5f) yield break;
                float dt = 1f / 30f;
                cc.Move(d.normalized * Mathf.Min(speed * dt, d.magnitude) + Vector3.down * (12f * dt));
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
            for (int i = 0; i < 3; i++) { yield return null; player.cameraPivot.localRotation = Quaternion.Euler(pitch, 0, 0); }
            player.enabled = false;
            yield return null; yield return null;
        }

        void Capture(string name)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var overlay = canvas.transform.Find("Overlay").GetComponent<CanvasGroup>();
            overlay.alpha = 0;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.DefaultHDR) { antiAliasing = 4 };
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
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [UnityTest]
        public IEnumerator VisitWalkActivateAll()
        {
            yield return Load();
            Assert.AreEqual(12, GrandesEauxManager.Total, "twelve fountains registered across the estate");
            Assert.AreEqual(0, GrandesEauxManager.Running);

            // Gravity settles the visitor on the terrace
            yield return SettleGravity();
            Assert.That(player.transform.position.y, Is.EqualTo(0).Within(0.3f), "standing on the terrace");

            // ---- 1. Enter the Château through the central portal and climb to the Galerie des Glaces!
            player.Teleport(new Vector3(2, 0.05f, 3), 180);
            yield return SettleGravity(0.4f);
            yield return WalkTo(new Vector3(2, 0, -6), 6f);
            Assert.That(player.transform.position.z, Is.LessThan(-5f), "central palace portal is walkable into Galerie Basse");

            // Climb lower central flight -> mid-landing -> upper north flight -> Galerie des Glaces
            yield return WalkTo(new Vector3(0, 0, -17.5f), 5f);
            yield return SettleGravity(0.6f);
            Assert.That(player.transform.position.y, Is.EqualTo(3.175f).Within(0.5f), "reached imperial stair mid-landing");

            yield return WalkTo(new Vector3(14f, 3.2f, -17.5f), 5f);
            yield return SettleGravity(0.6f);
            Assert.That(player.transform.position.y, Is.EqualTo(6.35f).Within(0.45f), "reached palace first floor");

            yield return WalkTo(new Vector3(14f, 6.35f, -6.2f), 5f);
            Assert.That(player.transform.position.z, Is.GreaterThan(-8f), "entered Galerie des Glaces through north portal");

            yield return Face(new Vector3(-20, 8.2f, -6.2f));
            Capture("play_galerie_des_glaces");

            // ---- 2. Walk down the central alley and Latona stairs
            player.enabled = true;
            player.Teleport(new Vector3(0, 0.05f, 80), 0);
            yield return SettleGravity(0.4f);
            yield return WalkTo(new Vector3(0, 0, 122), 6f);
            yield return SettleGravity(1.2f);
            Assert.That(player.transform.position.z, Is.GreaterThan(121), "Latona stairs are walkable");
            Assert.That(player.transform.position.y, Is.EqualTo(-6).Within(0.4f), "reached Latona lower level");

            // ---- 3. Descend Apollo stairs to Allée Royale (Tapis Vert)
            player.Teleport(new Vector3(0, -5.95f, 224), 0);
            yield return SettleGravity(0.4f);
            yield return WalkTo(new Vector3(0, -6, 250), 6f);
            yield return SettleGravity(1.2f);
            Assert.That(player.transform.position.y, Is.EqualTo(-10).Within(0.45f), "reached Allée Royale / Apollo level");

            // ---- 4. Descend Escaliers des Cent-Marches from Parterre du Midi to Orangerie
            player.Teleport(new Vector3(-134, 0.05f, 85), -90);
            yield return SettleGravity(0.4f);
            yield return WalkTo(new Vector3(-176, 0, 85), 6f);
            yield return SettleGravity(1.5f);
            Assert.That(player.transform.position.y, Is.EqualTo(-10).Within(0.45f), "descended Cent-Marches to Orangerie");

            // ---- 5. Pool rims block the visitor
            player.Teleport(new Vector3(30, 0.05f, 14), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return WalkTo(new Vector3(30, 0, 40), 8f, 3f);
            Assert.That(player.transform.position.z, Is.LessThan(19.2f), "pool rim blocks the way");

            // ---- 6. Interaction: aim at Latona valve and activate
            var valves = Object.FindObjectsByType<FountainValve>(FindObjectsSortMode.None);
            Assert.AreEqual(12, valves.Length, "twelve valves placed");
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
            yield return new WaitForSeconds(4.0f);
            Assert.IsTrue(latona.fountain.IsRunning, "Latona fountain runs after activation");
            Assert.AreEqual(1, GrandesEauxManager.Running);
            Assert.That(latona.fountain.jets[0].Level, Is.GreaterThan(0.9f), "jets reached full height");
            Assert.IsFalse(latona.floatingMarker.activeSelf, "marker hidden once opened");

            // ---- 7. Activate all 12 fountains
            foreach (var v in valves) if (!v.IsOpen) v.Interact();
            yield return new WaitForSeconds(4.0f);
            Assert.AreEqual(12, GrandesEauxManager.Running, "all 12 Grandes Eaux running");

            // Capture running views (Latona, Parterre d'Eau, Apollo, Orangerie)
            player.enabled = true;
            player.Teleport(new Vector3(16, -5.95f, 120), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Face(new Vector3(0, -2, 150));
            Capture("play_latona_running");

            player.enabled = true;
            player.Teleport(new Vector3(-4, 0.05f, 16), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Face(new Vector3(-30, 2, 45));
            Capture("play_parterre_running");

            player.enabled = true;
            player.Teleport(new Vector3(0, -9.95f, 408), 0);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Face(new Vector3(0, -4, 445));
            Capture("play_apollo_running");

            // ---- 8. Toggling off works cleanly
            latona.Interact();
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(latona.fountain.IsRunning);
            Assert.AreEqual(11, GrandesEauxManager.Running);
        }
    }
}
