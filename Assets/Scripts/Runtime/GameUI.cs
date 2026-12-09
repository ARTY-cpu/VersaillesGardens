using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Versailles
{
    /// <summary>
    /// Heads-up interface. Answers the two questions of the brief:
    ///  - "Where am I?"  -> area name + description, minimap (with valve icons), coordinates and level.
    ///  - "What can I do?" -> reticle that reacts to interactables, action prompt, objective list, help panel.
    /// The whole canvas is generated from code at start-up (no third-party UI assets).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public FirstPersonController player;
        public PlayerInteractor interactor;
        public Camera minimapCamera;
        public float upperLevelY = 0f;

        static readonly Color Gold = new Color(0.86f, 0.71f, 0.33f);
        static readonly Color Ink = new Color(0.06f, 0.08f, 0.12f, 0.72f);
        static readonly Color Paper = new Color(0.97f, 0.95f, 0.9f);
        static readonly Color Water = new Color(0.45f, 0.82f, 1f);

        Font font;
        Sprite circle, ring, arrow, square;

        RectTransform root;
        Text areaTitle, areaDesc, areaLevel, coords, promptText, objectiveTitle, objectiveSub, toastText, hintText;
        Image reticle, areaBar;
        CanvasGroup areaGroup, promptGroup, toastGroup, helpGroup, overlayGroup;
        RectTransform mapArrow;
        Text overlayAction;
        readonly List<Text> objectiveLines = new List<Text>();
        readonly List<Image> objectiveDots = new List<Image>();

        AreaZone[] zones;
        AreaZone currentZone;
        float areaFlash, toastTimer;
        bool started, helpOpen, isPaused = true;

        /// <summary>Used by automated tests: behave as if the mouse were captured.</summary>
        public static bool ForceActive;
        AudioSource uiAudio;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            circle = MakeSprite(64, (x, y) => Disc(x, y, 30f, 0f));
            ring = MakeSprite(64, (x, y) => Disc(x, y, 30f, 24f));
            arrow = MakeSprite(64, Arrow);
            square = MakeSprite(4, (x, y) => 1f);
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
            BuildCanvas();
        }

        void Start()
        {
            zones = FindObjectsByType<AreaZone>();
            GrandesEauxManager.Changed += OnFountainChanged;
            RefreshObjectives();
            SetPaused(true);
        }

        void OnDestroy() => GrandesEauxManager.Changed -= OnFountainChanged;

        // ------------------------------------------------------------------ update

        void Update()
        {
            HandleCursor();
            UpdateArea();
            UpdateMap();
            UpdatePrompt();

            if (Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.F1)) helpOpen = !helpOpen;
            helpGroup.alpha = Mathf.MoveTowards(helpGroup.alpha, helpOpen && started ? 1 : 0, Time.unscaledDeltaTime * 6);

            toastTimer -= Time.deltaTime;
            toastGroup.alpha = Mathf.Clamp01(toastTimer);
            areaFlash = Mathf.MoveTowards(areaFlash, 0, Time.deltaTime * 0.6f);
            areaBar.color = Color.Lerp(Gold, Color.white, areaFlash);
            areaGroup.alpha = Mathf.MoveTowards(areaGroup.alpha, 1, Time.deltaTime * 2);
        }

        void HandleCursor()
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (Input.GetKeyDown(KeyCode.Escape) && locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                locked = false;
            }
            if (!locked && Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            bool paused = Cursor.lockState != CursorLockMode.Locked && !ForceActive;
            SetPaused(paused);
        }

        void SetPaused(bool paused)
        {
            isPaused = paused;
            if (!paused && !started)
            {
                started = true;
                Toast("Find the fountaineers' valves and open them!", 4f);
            }
            if (player) player.InputEnabled = !paused;
            if (interactor) interactor.InputEnabled = !paused;
            overlayGroup.alpha = paused ? 1 : 0;
            overlayGroup.blocksRaycasts = paused;
            overlayAction.text = started ? "CLICK TO RESUME" : "CLICK TO START";
        }

        void UpdateArea()
        {
            if (!player) return;
            Vector3 p = player.transform.position;
            AreaZone best = null;
            foreach (var z in zones)
                if (z && z.Contains(p) && (best == null || z.priority > best.priority)) best = z;
            if (best != currentZone)
            {
                currentZone = best;
                areaTitle.text = best ? best.areaName : "Gardens of Versailles";
                areaDesc.text = best ? best.description : "";
                areaFlash = 1f;
                areaGroup.alpha = 0.2f;
            }
            float alt = p.y - upperLevelY;
            string level;
            if (alt > 4.5f) level = "Palace 1st floor (Galerie des Glaces)";
            else if (alt > 0.8f) level = "Imperial Staircase";
            else if (alt > -1f) level = p.z < -0.4f ? "Palace ground floor (Galerie Basse)" : "Terrace level";
            else if (alt > -5f) level = "Terrace stairs";
            else if (alt > -7.5f) level = "Lower level (Latona parterre)";
            else level = p.x < -120f ? "Orangerie level" : "Grand Axis / Apollo level";
            areaLevel.text = $"{level}  ·  altitude {alt:+0;-0;0} m";
            coords.text = $"X {p.x:0}   Z {p.z:0}   ·   {(player.IsFast ? "fast walk" : "walk")}";
        }

        void UpdateMap()
        {
            if (!player || !mapArrow) return;
            mapArrow.localEulerAngles = new Vector3(0, 0, -player.transform.eulerAngles.y);
        }

        void UpdatePrompt()
        {
            var target = interactor ? interactor.Current : null;
            bool show = target != null && started && !isPaused;
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, show ? 1 : 0, Time.deltaTime * 8);
            if (show)
            {
                string status = target is FountainValve v ? (v.IsOpen ? "  <color=#7fd4ff>(running)</color>" : "  <color=#ffb35c>(dry)</color>") : "";
                promptText.text = target.CanInteract
                    ? $"<color=#dcb554><b>[E]</b> or <b>Click</b></color>   {target.ActionLabel}\n<size=20>{target.displayName}{status}</size>"
                    : $"<i>Turning the wheel…</i>\n<size=20>{target.displayName}</size>";
            }
            reticle.sprite = target ? ring : circle;
            reticle.rectTransform.sizeDelta = Vector2.one * (target ? 34 : 8);
            reticle.color = target ? Gold : new Color(1, 1, 1, 0.85f);
        }

        void OnFountainChanged(Fountain f)
        {
            RefreshObjectives();
            if (f == null) return;
            int running = GrandesEauxManager.Running, total = GrandesEauxManager.Total;
            if (f.IsRunning)
            {
                if (running == total)
                {
                    Toast("<b>All the Grandes Eaux are running!</b>\n<size=24>Just as the fountaineers did when Louis XIV walked by.</size>", 7f);
                    uiAudio.PlayOneShot(ProceduralAudio.BigChime, 0.8f);
                }
                else
                {
                    Toast($"{f.displayName} is running  ({running}/{total})", 3.5f);
                    uiAudio.PlayOneShot(ProceduralAudio.Chime, 0.7f);
                }
            }
            else Toast($"{f.displayName} has stopped  ({running}/{total})", 3f);
        }

        void RefreshObjectives()
        {
            var list = GrandesEauxManager.Fountains;
            objectiveTitle.text = $"THE GRANDES EAUX   <color=#dcb554>{GrandesEauxManager.Running} / {GrandesEauxManager.Total}</color>";
            if (objectiveSub) objectiveSub.text = $"Open the {GrandesEauxManager.Total} fountaineers' valves across the gardens (gold markers)";
            for (int i = 0; i < objectiveLines.Count; i++)
            {
                bool has = i < list.Count && list[i];
                objectiveLines[i].gameObject.SetActive(has);
                objectiveDots[i].gameObject.SetActive(has);
                if (!has) continue;
                bool on = list[i].IsRunning;
                objectiveLines[i].text = list[i].displayName + (on ? "  ✓" : "");
                objectiveLines[i].color = on ? Water : Paper;
                objectiveDots[i].color = on ? Water : new Color(1f, 0.55f, 0.1f);
            }
        }

        public void Toast(string message, float seconds)
        {
            toastText.text = message;
            toastTimer = seconds;
        }

        // ------------------------------------------------------------------ construction

        void BuildCanvas()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo.GetComponent<RectTransform>();

            // --- Where am I: area panel (top-left)
            var area = Panel(root, "Area", new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(600, 150));
            areaGroup = area.gameObject.AddComponent<CanvasGroup>();
            areaBar = Img(area, "Bar", square, Gold, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 0));
            areaTitle = Label(area, "Title", "", 34, Paper, TextAnchor.UpperLeft, new Vector2(24, -12), new Vector2(560, 44), FontStyle.Bold);
            areaLevel = Label(area, "Level", "", 17, Gold, TextAnchor.UpperLeft, new Vector2(24, -54), new Vector2(560, 24));
            areaDesc = Label(area, "Desc", "", 17, new Color(0.88f, 0.88f, 0.86f), TextAnchor.UpperLeft, new Vector2(24, -80), new Vector2(560, 66));

            // --- Where am I: minimap (top-right)
            var mapFrame = Panel(root, "Minimap", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(300, 340));
            var raw = new GameObject("Map", typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(mapFrame, false);
            var rt = raw.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -32); rt.sizeDelta = new Vector2(270, 270);
            if (minimapCamera)
            {
                var tex = new RenderTexture(512, 512, 16) { name = "Minimap RT", antiAliasing = 2 };
                minimapCamera.targetTexture = tex;
                raw.texture = tex;
            }
            Label(mapFrame, "West", "W  ·  towards the Grand Canal", 15, Gold, TextAnchor.MiddleCenter, new Vector2(0, -6), new Vector2(300, 22)).rectTransform.anchorMin = new Vector2(0, 1);
            var arrowImg = Img(rt, "You", arrow, Gold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            mapArrow = arrowImg.rectTransform;
            coords = Label(mapFrame, "Coords", "", 15, Paper, TextAnchor.MiddleCenter, new Vector2(0, -306), new Vector2(300, 22));
            var legend = Label(mapFrame, "Legend", "<color=#ff8c1a>orange</color> = dry valve    <color=#4dccff>blue</color> = running", 14, Paper, TextAnchor.MiddleCenter, new Vector2(0, -322), new Vector2(300, 20));
            legend.supportRichText = true;

            // --- What can I do: reticle, prompt
            reticle = Img(root, "Reticle", circle, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));
            var prompt = Panel(root, "Prompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(640, 86), new Vector2(0.5f, 0));
            promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            promptGroup.alpha = 0;
            promptText = Label(prompt, "Text", "", 26, Paper, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(640, 86));
            promptText.rectTransform.anchorMin = promptText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            promptText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // --- What can I do: objective (bottom-left, compact 2-column grid for all 12 historic fountains)
            var obj = Panel(root, "Objective", new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 30), new Vector2(560, 224), new Vector2(0, 0));
            objectiveTitle = Label(obj, "Title", "", 20, Paper, TextAnchor.UpperLeft, new Vector2(20, -12), new Vector2(520, 26), FontStyle.Bold);
            objectiveSub = Label(obj, "Sub", "Open the fountaineers' valves across the gardens (gold markers)", 14, new Color(0.8f, 0.8f, 0.78f), TextAnchor.UpperLeft, new Vector2(20, -38), new Vector2(520, 20));
            for (int i = 0; i < 14; i++)
            {
                int col = i / 7;
                int row = i % 7;
                float xOff = col * 270f;
                float yOff = -66f - row * 22f;
                objectiveDots.Add(Img(obj, "Dot" + i, circle, Color.white, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20 + xOff, yOff - 3), new Vector2(10, 10)));
                objectiveLines.Add(Label(obj, "Line" + i, "", 15, Paper, TextAnchor.UpperLeft, new Vector2(36 + xOff, yOff), new Vector2(246, 20)));
            }

            // --- Toast (feedback messages)
            var toast = new GameObject("Toast", typeof(RectTransform)).GetComponent<RectTransform>();
            toast.SetParent(root, false);
            toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1); toast.pivot = new Vector2(0.5f, 1);
            toast.anchoredPosition = new Vector2(0, -190); toast.sizeDelta = new Vector2(1100, 110);
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            toastText = Label(toast, "Text", "", 32, Paper, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1100, 110));
            toastText.rectTransform.anchorMin = toastText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            toastText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var sh = toastText.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(2, -2);

            // --- Hints (bottom-right)
            hintText = Label(root, "Hints", "<b>H</b> help    <b>Shift</b> walk faster    <b>P</b> post-FX    <b>Esc</b> pause", 17, new Color(1, 1, 1, 0.85f), TextAnchor.LowerRight, new Vector2(-30, 30), new Vector2(660, 26));
            var hr = hintText.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(1, 0); hr.pivot = new Vector2(1, 0);
            hintText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);

            // --- Help panel
            var help = Panel(root, "Help", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740, 460), new Vector2(0.5f, 0.5f));
            helpGroup = help.gameObject.AddComponent<CanvasGroup>();
            helpGroup.alpha = 0;
            Label(help, "T", "HELP", 30, Gold, TextAnchor.UpperLeft, new Vector2(34, -24), new Vector2(680, 40), FontStyle.Bold);
            Label(help, "B",
                "<b>Move</b>           W A S D  /  Z Q S D  /  arrow keys\n" +
                "<b>Look</b>            mouse\n" +
                "<b>Walk faster</b>   hold Shift\n" +
                "<b>Activate</b>       E  or  left click  (aim the reticle at a valve)\n" +
                "<b>Post-FX</b>        P  (toggle ACES / bloom)      <b>Mouse speed</b>  + / -\n" +
                "<b>Pause</b>           Esc            <b>Close help</b>   H\n\n" +
                "<color=#dcb554>Explore the estate:</color>  Enter the central palace portal to climb to the\n" +
                "<b>Galerie des Glaces</b>, stroll north to the <b>Parterre du Nord</b>, descend the\n" +
                "<b>Cent-Marches</b> to the <b>Orangerie</b>, or walk the <b>Tapis Vert</b> to <b>Apollo</b>.\n" +
                "<color=#dcb554>Minimap:</color>  Oriented west (palace at bottom, Grand Canal at top).",
                18, Paper, TextAnchor.UpperLeft, new Vector2(34, -76), new Vector2(680, 360));

            // --- Start / pause overlay
            var overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            overlay.SetParent(root, false);
            overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one; overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, 0.78f);
            overlayGroup = overlay.gameObject.AddComponent<CanvasGroup>();
            var t = Label(overlay, "Title", "CHÂTEAU & JARDINS DE VERSAILLES", 60, Gold, TextAnchor.MiddleCenter, new Vector2(0, 235), new Vector2(1600, 90), FontStyle.Bold);
            Center(t);
            Center(Label(overlay, "Sub", "Galerie des Glaces  ·  Parterres d'Eau, Nord & Midi  ·  Orangerie  ·  Latone  ·  Apollon", 24, Paper, TextAnchor.MiddleCenter, new Vector2(0, 168), new Vector2(1600, 40)));
            Center(Label(overlay, "Story",
                "Step inside the Château to discover the Hall of Mirrors overlooking the gardens,\n" +
                "then walk Le Nôtre's parterres from the Orangerie to the Chariot of Apollo.\n" +
                "<color=#dcb554>Your mission: find all twelve valves and bring the Grandes Eaux to life.</color>",
                24, new Color(0.9f, 0.9f, 0.88f), TextAnchor.MiddleCenter, new Vector2(0, 52), new Vector2(1400, 130)));
            Center(Label(overlay, "Controls",
                "<b>WASD / ZQSD</b> move     <b>Mouse</b> look     <b>Shift</b> walk faster     <b>E / Click</b> activate     <b>H</b> help     <b>Esc</b> pause",
                22, Paper, TextAnchor.MiddleCenter, new Vector2(0, -60), new Vector2(1600, 40)));
            overlayAction = Label(overlay, "Action", "CLICK TO START", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, -160), new Vector2(800, 60), FontStyle.Bold);
            Center(overlayAction);
        }

        // ------------------------------------------------------------------ helpers

        RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pivotAnchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot ?? pivotAnchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            go.GetComponent<Image>().color = Ink;
            go.GetComponent<Image>().raycastTarget = false;
            return r;
        }

        Image Img(RectTransform parent, string name, Sprite sprite, Color color, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            return img;
        }

        Text Label(RectTransform parent, string name, string text, int size, Color color, TextAnchor align, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos;
            r.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.text = text; t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static void Center(Text t)
        {
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
        }

        static float Disc(float x, float y, float outer, float inner)
        {
            float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
            float a = Mathf.Clamp01(outer - d + 0.5f);
            if (inner > 0) a *= Mathf.Clamp01(d - inner + 0.5f);
            return a;
        }

        static float Arrow(float x, float y)
        {
            // upward-pointing low poly arrow head
            float u = (x - 31.5f) / 31.5f, v = y / 63f;
            float half = (1 - v) * 0.85f;
            bool inside = Mathf.Abs(u) <= half && v >= 0.05f && !(v < 0.35f && Mathf.Abs(u) < (0.35f - v) * 1.2f);
            return inside ? 1 : 0;
        }

        static Sprite MakeSprite(int size, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color(1, 1, 1, alpha(x, y));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }
    }
}
