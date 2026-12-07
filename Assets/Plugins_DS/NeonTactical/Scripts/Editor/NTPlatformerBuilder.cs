using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical.EditorTools
{
    /// <summary>
    /// Tools > Neon Tactical > Build Platformer HUD (Corners / Bar) and Create Platformer Demo Scene.
    /// Both layouts are arrangements of the same parts; each is saved as its own prefab with an
    /// NTPlatformerHUD root so your game talks to one API whichever layout you ship.
    /// Design space is 1280 × 720 (CanvasScaler, match 0.5).
    /// </summary>
    public static class NTPlatformerBuilder
    {
        const string Root = "Assets/NeonTactical/";
        static Font mono, monoSemi, label, labelSemi;

        public enum Layout { Corners, Bar }

        [MenuItem("Tools/Neon Tactical/Build Platformer HUD (Corners)", false, 10)]
        public static void BuildCorners() { Build(Layout.Corners, true); }

        [MenuItem("Tools/Neon Tactical/Build Platformer HUD (Bar)", false, 11)]
        public static void BuildBar() { Build(Layout.Bar, true); }

        [MenuItem("Tools/Neon Tactical/Create Platformer Demo Scene", false, 2)]
        public static void CreateDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            var c = cam.GetComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color32(0x05, 0x06, 0x0c, 0xff);
            c.transform.position = new Vector3(0, 1, -10);

            BuildBackdrop();
            var corners = Build(Layout.Corners, false);
            var bar = Build(Layout.Bar, false);
            bar.gameObject.SetActive(false);

            // Demo controls on their own canvas so they survive the layout switch
            var demoGO = new GameObject("NT_PlatformerDemo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SetupCanvas(demoGO, 10);
            var demoProv = demoGO.AddComponent<NTThemeProvider>(); demoProv.theme = Theme("NT_Cyan");
            var demo = demoGO.AddComponent<NTPlatformerDemo>();
            demo.layouts = new[] { corners, bar };
            demo.themeProviders = new[] { corners.GetComponent<NTThemeProvider>(), bar.GetComponent<NTThemeProvider>(), demoProv };
            demo.themes = new[] { Theme("NT_Cyan"), Theme("NT_Amber"), Theme("NT_Synthwave") };
            BuildControls(demoGO.transform, demo);
            demoProv.Apply();

            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(es.gameObject);
            if (!AssetDatabase.IsValidFolder(Root + "Demo")) AssetDatabase.CreateFolder("Assets/NeonTactical", "Demo");
            EditorSceneManager.SaveScene(scene, Root + "Demo/NT_PlatformerDemo.unity");
            Debug.Log("Neon Tactical: saved " + Root + "Demo/NT_PlatformerDemo.unity");
        }

        // ================================================================== layouts
        static NTPlatformerHUD Build(Layout layout, bool replaceExisting)
        {
            Fonts();
            if (UISprite("panel_bg") == null) { EditorUtility.DisplayDialog("Neon Tactical", "Sprites not found under " + Root + "Sprites. Re-import the package.", "OK"); return null; }
            string name = layout == Layout.Corners ? "NT_PlatformerHUD_Corners" : "NT_PlatformerHUD_Bar";
            if (replaceExisting) { var old = GameObject.Find(name); if (old != null) Undo.DestroyObjectImmediate(old); }

            var canvasGO = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SetupCanvas(canvasGO, 0);
            var provider = canvasGO.AddComponent<NTThemeProvider>(); provider.theme = Theme("NT_Cyan");
            var hud = canvasGO.AddComponent<NTPlatformerHUD>();
            var root = canvasGO.transform;

            var vig = Img(root, "DamageVignette", UISprite("vignette"), Image.Type.Simple, NTRole.Danger, 0f);
            Stretch(vig.rectTransform); hud.damageVignette = vig;

            if (layout == Layout.Corners) ArrangeCorners(root, hud); else ArrangeBar(root, hud);

            hud.boss = BossBar(root, new Vector2(0.5f, 1), new Vector2(0, -24), 530);
            hud.banner = AreaBanner(root);
            hud.ApplyHealthMode();
            EnsureEventSystem();
            provider.Apply();

            Undo.RegisterCreatedObjectUndo(canvasGO, "Build " + name);
            Selection.activeObject = canvasGO;
            if (!AssetDatabase.IsValidFolder(Root + "Prefabs")) AssetDatabase.CreateFolder("Assets/NeonTactical", "Prefabs");
            var saved = PrefabUtility.SaveAsPrefabAssetAndConnect(canvasGO, Root + "Prefabs/" + name + ".prefab", InteractionMode.AutomatedAction);
            Debug.Log("Neon Tactical: built " + name + " and saved to " + Root + "Prefabs/" + name + ".prefab");
            return hud;
        }

        static void ArrangeCorners(Transform root, NTPlatformerHUD hud)
        {
            // Top-left: sector + timer
            var tl = Panel(root, "Sector", new Vector2(0, 1), new Vector2(24, -24), new Vector2(240, 68));
            Hazard(tl, new Vector2(14, -14));
            Txt(tl, "Caption", "SECTOR 03 // NEON DISTRICT", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(46, -12), new Vector2(190, 12));
            hud.timerText = Txt(tl, "Timer", "00:00", mono, 24, NTRole.Text, TextAnchor.LowerLeft, false, new Vector2(12, -28), new Vector2(120, 30));
            hud.timerText.supportRichText = true;
            hud.checkpointText = Txt(tl, "Checkpoint", "CHECKPOINT 2/5", monoSemi, 8, NTRole.Muted, TextAnchor.LowerRight, false, new Vector2(-14, -40), new Vector2(110, 14), true);

            // Top-right: score / combo / cores / credits
            var tr = Panel(root, "Score", new Vector2(1, 1), new Vector2(-24, -24), new Vector2(254, 96));
            Txt(tr, "Caption", "SCORE", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(14, -12), new Vector2(60, 12));
            hud.score = Counter(tr, "ScoreValue", mono, 24, new Vector2(-14, -8), new Vector2(160, 30), true, 7, "", NTRole.Text);
            hud.combo = Combo(tr, new Vector2(14, -42), 226);
            Rule(tr, new Vector2(14, -66), 226);
            hud.cores = Collectible(tr, new Vector2(14, -72));
            hud.credits = Counter(tr, "Credits", monoSemi, 12, new Vector2(-14, -72), new Vector2(90, 16), true, 0, "¤ ", NTRole.Accent);
            hud.credits.groupThousands = true;

            // Bottom-left: vitals + abilities
            var bl = Panel(root, "Vitals", new Vector2(0, 0), new Vector2(24, 24), new Vector2(374, 148));
            Hazard(bl, new Vector2(14, -14));
            Txt(bl, "Caption", "VITALS // K-7 CHASSIS", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(46, -12), new Vector2(190, 12));
            Vitals(bl, hud, new Vector2(12, -26), 220);
            hud.abilities = Abilities(bl, new Vector2(14, -90));
            Txt(bl, "UltHint", "ULT READY", monoSemi, 8, NTRole.Muted, TextAnchor.LowerRight, false, new Vector2(-14, -118), new Vector2(80, 12), true);

            // Bottom-right: weapon
            var br = Panel(root, "Weapon", new Vector2(1, 0), new Vector2(-24, 24), new Vector2(314, 104));
            Weapon(br, hud, new Vector2(14, -12), 286);

            // Bottom-centre: toast above key hints
            hud.toasts = Toast(root, new Vector2(0.5f, 0), new Vector2(0, 104));
            Hints(root, new Vector2(0.5f, 0), new Vector2(0, 32));
        }

        static void ArrangeBar(Transform root, NTPlatformerHUD hud)
        {
            // Top-left: sector + timer as a text row
            var tlGo = new GameObject("Sector", typeof(RectTransform)).GetComponent<RectTransform>();
            tlGo.SetParent(root, false);
            Anchor(tlGo, new Vector2(0, 1), new Vector2(24, -22), new Vector2(360, 24));
            Hazard(tlGo, new Vector2(0, -9));
            Txt(tlGo, "Caption", "SECTOR 03 // NEON DISTRICT", monoSemi, 8, NTRole.Muted, TextAnchor.MiddleLeft, false, new Vector2(34, 0), new Vector2(190, 24));
            hud.timerText = Txt(tlGo, "Timer", "00:00", mono, 16, NTRole.Text, TextAnchor.MiddleLeft, false, new Vector2(200, 0), new Vector2(100, 24));
            hud.timerText.supportRichText = true;
            hud.checkpointText = Txt(tlGo, "Checkpoint", "CHECKPOINT 2/5", monoSemi, 8, NTRole.Muted, TextAnchor.MiddleLeft, false, new Vector2(290, 0), new Vector2(110, 24));

            // Top-right: stacked score / combo / cores
            var trGo = new GameObject("Score", typeof(RectTransform)).GetComponent<RectTransform>();
            trGo.SetParent(root, false);
            Anchor(trGo, new Vector2(1, 1), new Vector2(-24, -18), new Vector2(260, 80), true);
            hud.score = Counter(trGo, "ScoreValue", mono, 28, new Vector2(0, 0), new Vector2(200, 32), true, 7, "", NTRole.Text);
            hud.combo = Combo(trGo, new Vector2(60, -36), 200);
            hud.cores = Collectible(trGo, new Vector2(0, -58));
            hud.credits = Counter(trGo, "Credits", monoSemi, 12, new Vector2(0, -58), new Vector2(90, 16), true, 0, "¤ ", NTRole.Accent);
            hud.credits.groupThousands = true;

            // The bar
            var bar = Img(root, "Bar", UISprite("fill_square"), Image.Type.Simple, NTRole.Surface, 0.9f);
            var brt = bar.rectTransform;
            brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(1, 0); brt.pivot = new Vector2(0.5f, 0);
            brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(0, 100);
            var edge = Img(brt, "Edge", UISprite("grad_h"), Image.Type.Simple, NTRole.Accent, 0.9f);
            edge.rectTransform.anchorMin = new Vector2(0, 1); edge.rectTransform.anchorMax = new Vector2(1, 1); edge.rectTransform.pivot = new Vector2(0.5f, 1);
            edge.rectTransform.anchoredPosition = Vector2.zero; edge.rectTransform.sizeDelta = new Vector2(0, 2);

            // vitals (left)
            Vitals(brt, hud, new Vector2(32, -16), 220);
            Divider(brt, 348);
            // abilities
            hud.abilities = Abilities(brt, new Vector2(366, -18));
            Divider(brt, 556);
            // key hints (centre, stretches)
            Hints(brt, new Vector2(0.5f, 0.5f), new Vector2(120, 0));
            Divider(brt, 968);
            // weapon (right)
            Weapon(brt, hud, new Vector2(-32, -12), 270, true);

            hud.toasts = Toast(root, new Vector2(0.5f, 0), new Vector2(0, 118));
        }

        // ================================================================== parts
        static void Vitals(Transform parent, NTPlatformerHUD hud, Vector2 pos, float width)
        {
            var hp = Txt(parent, "HealthValue", "084", mono, 34, NTRole.Text, TextAnchor.LowerLeft, false, pos + new Vector2(0, -2), new Vector2(80, 40));
            hp.supportRichText = true;

            // Segment bar
            var segRoot = new GameObject("Segments", typeof(RectTransform)).GetComponent<RectTransform>();
            segRoot.SetParent(parent, false);
            Anchor(segRoot, new Vector2(0, 1), pos + new Vector2(78, -4), new Vector2(width, 60));
            int n = 12; float sw = (width - (n - 1) * 2f) / n;
            var segs = new Image[n];
            for (int i = 0; i < n; i++)
            {
                segs[i] = Img(segRoot, "Seg" + i, UISprite("fill_square"), Image.Type.Simple, null);
                Anchor(segs[i].rectTransform, new Vector2(0, 1), new Vector2(i * (sw + 2f), 0), new Vector2(sw, 9));
            }
            var shBg = Img(segRoot, "ShieldBar", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(shBg.rectTransform, new Vector2(0, 1), new Vector2(0, -14), new Vector2(width, 4));
            var shFill = Img(shBg.transform, "Fill", UISprite("fill_square"), Image.Type.Filled, NTRole.Accent);
            HFill(shFill); Stretch(shFill.rectTransform);
            var seg = segRoot.gameObject.AddComponent<NTSegmentBar>();
            seg.segments = segs; seg.shieldFill = shFill; seg.valueText = hp; seg.vignette = hud.damageVignette;
            hud.health = seg; hud.segmentsRoot = segRoot.gameObject;

            // Hearts (alternative, hidden by default)
            var heartRoot = new GameObject("Hearts", typeof(RectTransform)).GetComponent<RectTransform>();
            heartRoot.SetParent(parent, false);
            Anchor(heartRoot, new Vector2(0, 1), pos + new Vector2(78, -4), new Vector2(width, 24));
            var hearts = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var holder = new GameObject("Heart" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(heartRoot, false);
                Place(holder, new Vector2(0, 1), new Vector2(12 + i * 30, -11), new Vector2(24, 22));
                var empty = Img(holder, "Empty", UISprite("heart"), Image.Type.Simple, NTRole.Muted, 0.35f);
                Stretch(empty.rectTransform);
                var full = Img(holder, "Full", UISprite("heart"), Image.Type.Filled, null);
                HFill(full); Stretch(full.rectTransform);
                hearts[i] = full;
            }
            var lives = Txt(heartRoot, "Lives", "x3", mono, 14, NTRole.Accent, TextAnchor.MiddleLeft, false, new Vector2(160, 0), new Vector2(40, 22));
            var h = heartRoot.gameObject.AddComponent<NTHearts>();
            h.hearts = hearts; h.livesText = lives; h.perHeart = 20f; h.current = 84f;
            hud.hearts = h; hud.heartsRoot = heartRoot.gameObject;

            // Dash charges + recharge
            var dashRoot = new GameObject("Dash", typeof(RectTransform)).GetComponent<RectTransform>();
            dashRoot.SetParent(parent, false);
            Anchor(dashRoot, new Vector2(0, 1), pos + new Vector2(78, -28), new Vector2(width, 12));
            Txt(dashRoot, "Label", "DASH", monoSemi, 8, NTRole.Positive, TextAnchor.MiddleLeft, false, new Vector2(0, 0), new Vector2(36, 12));
            var pips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                pips[i] = Img(dashRoot, "Pip" + i, UISprite("fill_square"), Image.Type.Simple, null);
                Anchor(pips[i].rectTransform, new Vector2(0, 1), new Vector2(38 + i * 20, -2), new Vector2(16, 7));
                pips[i].rectTransform.localEulerAngles = new Vector3(0, 0, 0); pips[i].rectTransform.localScale = Vector3.one;
            }
            var rcBg = Img(dashRoot, "Recharge", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(rcBg.rectTransform, new Vector2(0, 1), new Vector2(104, -3), new Vector2(width - 104, 4));
            var rcFill = Img(rcBg.transform, "Fill", UISprite("fill_square"), Image.Type.Filled, null);
            HFill(rcFill); Stretch(rcFill.rectTransform);
            var ch = dashRoot.gameObject.AddComponent<NTCharges>();
            ch.pips = pips; ch.rechargeFill = rcFill; ch.charges = 3; ch.rechargeTime = 2.5f;
            hud.dash = ch;
        }

        static NTCooldownSlot[] Abilities(Transform parent, Vector2 pos)
        {
            string[] icons = { "double_jump", "hex_barrier", "berserk" };
            string[] keys = { "Q", "E", "F" };
            float[] cds = { 3f, 8f, 14f };
            NTRole[] frames = { NTRole.Accent, NTRole.Accent, NTRole.Rare };
            var slots = new NTCooldownSlot[3];
            for (int i = 0; i < 3; i++) slots[i] = Slot(parent, icons[i], keys[i], cds[i], pos + new Vector2(i * 60, 0), frames[i]);
            return slots;
        }

        static void Weapon(Transform parent, NTPlatformerHUD hud, Vector2 pos, float width, bool fromRight = false)
        {
            // Container so the Bar layout can anchor it from the right edge.
            var w = new GameObject("WeaponGroup", typeof(RectTransform)).GetComponent<RectTransform>();
            w.SetParent(parent, false);
            Anchor(w, fromRight ? new Vector2(1, 1) : new Vector2(0, 1), pos, new Vector2(width, 80), fromRight);
            Txt(w, "Caption", "PRIMARY // SLOT 2", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(0, 0), new Vector2(120, 12));
            var keys = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                keys[i] = Img(w, "SlotKey" + (i + 1), UISprite("keycap"), Image.Type.Sliced, null);
                Anchor(keys[i].rectTransform, new Vector2(1, 1), new Vector2(-(2 - i) * 22, 0), new Vector2(18, 18), true);
                Txt(keys[i].transform, "Label", (i + 1).ToString(), label, 10, i == 1 ? NTRole.Text : NTRole.Muted, TextAnchor.MiddleCenter, true);
            }
            hud.weaponSlotKeys = keys;
            var ic = Img(w, "WeaponIcon", IconSprite("mono_katana"), Image.Type.Simple, null);
            ic.preserveAspect = true;
            Anchor(ic.rectTransform, new Vector2(0, 1), new Vector2(0, -16), new Vector2(60, 60));
            hud.weaponIcon = ic;
            hud.weaponName = Txt(w, "WeaponName", "ARC BLADE", label, 14, NTRole.Text, TextAnchor.UpperLeft, false, new Vector2(66, -22), new Vector2(140, 18));
            Txt(w, "ChargeLabel", "CHARGE", monoSemi, 8, NTRole.Muted, TextAnchor.MiddleLeft, false, new Vector2(66, -44), new Vector2(50, 12));
            var cBg = Img(w, "Charge", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(cBg.rectTransform, new Vector2(0, 1), new Vector2(112, -47), new Vector2(width - 112 - 70, 5));
            var cFill = Img(cBg.transform, "Fill", UISprite("bar_hatch"), Image.Type.Filled, NTRole.Accent);
            HFill(cFill); cFill.fillAmount = 0.8f; Stretch(cFill.rectTransform);
            hud.weaponCharge = cFill;
            var count = Txt(w, "Count", "012", mono, 30, NTRole.Text, TextAnchor.LowerRight, false, new Vector2(0, -20), new Vector2(80, 36), true);
            count.supportRichText = true;
            hud.weaponCount = count;
        }

        static NTCounter Counter(Transform parent, string name, Font font, int size, Vector2 pos, Vector2 sizeDelta, bool fromRight, int digits, string prefix, NTRole role)
        {
            var t = Txt(parent, name, "0", font, size, role, fromRight ? TextAnchor.UpperRight : TextAnchor.UpperLeft, false, pos, sizeDelta, fromRight);
            t.supportRichText = true;
            var fl = Txt(parent, name + "Float", "+50", monoSemi, 10, role, fromRight ? TextAnchor.UpperRight : TextAnchor.UpperLeft, false, pos + new Vector2(0, 2), new Vector2(sizeDelta.x, 14), fromRight);
            var c = t.gameObject.AddComponent<NTCounter>();
            c.valueText = t; c.floatText = fl; c.digits = digits; c.prefix = prefix; c.role = role;
            c.value = digits > 0 ? 48250 : 1240;
            return c;
        }

        static NTCombo Combo(Transform parent, Vector2 pos, float width)
        {
            var g = new GameObject("Combo", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            g.SetParent(parent, false);
            Anchor(g, new Vector2(0, 1), pos, new Vector2(width, 20));
            var mult = Txt(g, "Multiplier", "x12", mono, 18, NTRole.Warn, TextAnchor.MiddleLeft, false, new Vector2(0, 0), new Vector2(50, 20));
            var lab = Txt(g, "Label", "COMBO", monoSemi, 8, NTRole.Warn, TextAnchor.MiddleLeft, false, new Vector2(52, 0), new Vector2(60, 20));
            var bg = Img(g, "Timer", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(bg.rectTransform, new Vector2(0, 1), new Vector2(112, -7), new Vector2(width - 112, 5));
            var fill = Img(bg.transform, "Fill", UISprite("fill_square"), Image.Type.Filled, null);
            HFill(fill); Stretch(fill.rectTransform);
            var c = g.gameObject.AddComponent<NTCombo>();
            c.multiplierText = mult; c.label = lab; c.timerFill = fill; c.group = g.GetComponent<CanvasGroup>();
            c.count = 0;
            return c;
        }

        static NTCounter Collectible(Transform parent, Vector2 pos)
        {
            var g = new GameObject("Cores", typeof(RectTransform)).GetComponent<RectTransform>();
            g.SetParent(parent, false);
            Anchor(g, new Vector2(0, 1), pos, new Vector2(120, 16));
            var ic = Img(g, "Icon", UISprite("diamond"), Image.Type.Simple, NTRole.Warn);
            Anchor(ic.rectTransform, new Vector2(0, 1), new Vector2(0, -3), new Vector2(10, 10));
            var t = Txt(g, "Value", "3/5", monoSemi, 12, NTRole.Text, TextAnchor.MiddleLeft, false, new Vector2(14, 0), new Vector2(40, 16));
            t.supportRichText = true;
            Txt(g, "Label", "DATA CORES", monoSemi, 8, NTRole.Muted, TextAnchor.MiddleLeft, false, new Vector2(52, 0), new Vector2(70, 16));
            var c = g.gameObject.AddComponent<NTCounter>();
            c.valueText = t; c.value = 3; c.max = 5;
            return c;
        }

        static NTBossBar BossBar(Transform root, Vector2 anchor, Vector2 pos, float width)
        {
            var g = new GameObject("BossBar", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            g.SetParent(root, false);
            g.anchorMin = g.anchorMax = anchor; g.pivot = new Vector2(0.5f, 1); g.anchoredPosition = pos; g.sizeDelta = new Vector2(width, 40);
            Txt(g, "Kicker", "BOSS", monoSemi, 8, NTRole.Danger, TextAnchor.MiddleRight, false, new Vector2(width / 2 - 170, -2), new Vector2(60, 16));
            var nameT = Txt(g, "Name", "K-7 SENTINEL", label, 15, NTRole.Text, TextAnchor.MiddleCenter, false, new Vector2(width / 2 - 100, -2), new Vector2(200, 16));
            var pips = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                pips[i] = Img(g, "Phase" + i, UISprite("fill_square"), Image.Type.Simple, null);
                Anchor(pips[i].rectTransform, new Vector2(0, 1), new Vector2(width / 2 + 104 + i * 18, -6), new Vector2(14, 6));
            }
            var bg = Img(g, "Bar", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(bg.rectTransform, new Vector2(0, 1), new Vector2(0, -24), new Vector2(width, 8));
            var chip = Img(bg.transform, "Chip", UISprite("fill_square"), Image.Type.Filled, null);
            chip.color = new Color(1f, 1f, 1f, 0.6f); HFill(chip); Stretch(chip.rectTransform);
            var fill = Img(bg.transform, "Fill", UISprite("fill_square"), Image.Type.Filled, null);
            HFill(fill); Stretch(fill.rectTransform);
            var frame = Img(bg.transform, "Frame", UISprite("btn_frame"), Image.Type.Sliced, NTRole.Danger, 0.4f);
            Stretch(frame.rectTransform);
            var b = g.gameObject.AddComponent<NTBossBar>();
            b.fill = fill; b.chip = chip; b.phasePips = pips; b.nameText = nameT; b.group = g.GetComponent<CanvasGroup>();
            b.visible = false;
            return b;
        }

        static NTToastQueue Toast(Transform root, Vector2 anchor, Vector2 pos)
        {
            var toast = Img(root, "Toast", UISprite("toast_bg"), Image.Type.Sliced, null);
            var rt = toast.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(280, 44);
            toast.gameObject.AddComponent<CanvasGroup>();
            var edge = Img(rt, "Edge", UISprite("edge_bar"), Image.Type.Sliced, null);
            edge.rectTransform.anchorMin = new Vector2(0, 0); edge.rectTransform.anchorMax = new Vector2(0, 1);
            edge.rectTransform.pivot = new Vector2(0, 0.5f); edge.rectTransform.sizeDelta = new Vector2(3, 0); edge.rectTransform.anchoredPosition = Vector2.zero;
            var kick = Txt(rt, "Kicker", "CHECKPOINT REACHED", monoSemi, 8, NTRole.Positive, TextAnchor.UpperLeft, false, new Vector2(16, -8), new Vector2(250, 12));
            var title = Txt(rt, "Title", "Relay Station", label, 14, NTRole.Text, TextAnchor.UpperLeft, false, new Vector2(16, -20), new Vector2(250, 18));
            Object.DestroyImmediate(kick.GetComponent<NTThemeTarget>());
            var q = toast.gameObject.AddComponent<NTToastQueue>();
            q.group = toast.GetComponent<CanvasGroup>(); q.slide = rt; q.edge = edge; q.kicker = kick; q.title = title;
            return q;
        }

        static NTAreaBanner AreaBanner(Transform root)
        {
            var g = new GameObject("AreaBanner", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            g.SetParent(root, false);
            Place(g, new Vector2(0, 0.5f), new Vector2(60, 80), new Vector2(400, 70));
            g.pivot = new Vector2(0, 0.5f);
            var kick = Txt(g, "Kicker", "SECTOR 03", monoSemi, 10, NTRole.Accent, TextAnchor.UpperLeft, false, new Vector2(0, 0), new Vector2(200, 14));
            var title = Txt(g, "Title", "NEON DISTRICT", label, 34, NTRole.Text, TextAnchor.UpperLeft, false, new Vector2(-2, -14), new Vector2(400, 40));
            var rule = Img(g, "Rule", UISprite("grad_h"), Image.Type.Filled, NTRole.Accent);
            HFill(rule); Anchor(rule.rectTransform, new Vector2(0, 1), new Vector2(0, -58), new Vector2(160, 2));
            var b = g.gameObject.AddComponent<NTAreaBanner>();
            b.group = g.GetComponent<CanvasGroup>(); b.slide = g; b.kicker = kick; b.title = title; b.rule = rule;
            return b;
        }

        static void Hints(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var g = new GameObject("KeyHints", typeof(RectTransform)).GetComponent<RectTransform>();
            g.SetParent(parent, false);
            g.anchorMin = g.anchorMax = anchor; g.pivot = new Vector2(0.5f, 0.5f); g.anchoredPosition = pos; g.sizeDelta = new Vector2(360, 22);
            (string key, string act, float w)[] items = { ("SPACE", "JUMP", 44), ("SHIFT", "DASH", 40), ("J", "ATTACK", 18), ("ESC", "PAUSE", 30) };
            float x = 0;
            foreach (var it in items)
            {
                var k = Img(g, "Key_" + it.key, UISprite("keycap"), Image.Type.Sliced, null);
                Anchor(k.rectTransform, new Vector2(0, 0.5f), new Vector2(x, 9), new Vector2(it.w, 18));
                Txt(k.transform, "Label", it.key, label, 9, NTRole.Text, TextAnchor.MiddleCenter, true);
                var a = Txt(g, "Act_" + it.key, it.act, monoSemi, 8, NTRole.Muted, TextAnchor.MiddleLeft, false, new Vector2(x + it.w + 6, 9), new Vector2(60, 18));
                a.rectTransform.anchorMin = a.rectTransform.anchorMax = new Vector2(0, 0.5f);
                x += it.w + 6 + 8 * it.act.Length + 14;
            }
            g.sizeDelta = new Vector2(x, 22);
        }

        // ================================================================== demo
        static void BuildBackdrop()
        {
            var go = new GameObject("NT_PlatformerBackdrop", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SetupCanvas(go, -10);
            var root = go.transform;
            var sky = Img(root, "Sky", UISprite("grad_v"), Image.Type.Simple, null);
            sky.color = new Color32(0x0a, 0x14, 0x20, 0xff); Stretch(sky.rectTransform);
            var top = Img(root, "SkyTop", UISprite("fill_square"), Image.Type.Simple, null);
            top.color = new Color32(0x07, 0x10, 0x1a, 0xff); Stretch(top.rectTransform); top.rectTransform.anchorMin = new Vector2(0, 0.5f);
            // Buildings (x, y from bottom of 1280x720, w, h)
            float[,] b = { {40,0,107,373},{173,0,60,293},{280,0,133,413},{467,0,80,320},{600,0,173,440},{827,0,100,347},{973,0,147,400},{1160,0,93,280} };
            for (int i = 0; i < b.GetLength(0); i++)
            {
                var r = Img(root, "Building" + i, UISprite("fill_square"), Image.Type.Simple, null);
                r.color = new Color32(0x0f, 0x1a, 0x28, 0xff);
                var rt = r.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 0); rt.pivot = new Vector2(0, 0);
                rt.anchoredPosition = new Vector2(b[i, 0], b[i, 1]); rt.sizeDelta = new Vector2(b[i, 2], b[i, 3]);
            }
            var ground = Img(root, "Ground", UISprite("fill_square"), Image.Type.Simple, null);
            ground.color = new Color32(0x0a, 0x10, 0x18, 0xff);
            ground.rectTransform.anchorMin = new Vector2(0, 0); ground.rectTransform.anchorMax = new Vector2(1, 0); ground.rectTransform.pivot = new Vector2(0.5f, 0);
            ground.rectTransform.anchoredPosition = Vector2.zero; ground.rectTransform.sizeDelta = new Vector2(0, 146);
            Platform(root, 0, 146, 1280, 4, true);
            Platform(root, 347, 240, 173, 9, false);
            Platform(root, 747, 293, 147, 9, false);
            Platform(root, 573, 200, 107, 9, false);
            var player = Img(root, "Player", UISprite("btn_fill"), Image.Type.Sliced, null);
            player.color = new Color32(0xe6, 0xf6, 0xff, 0xff);
            var prt = player.rectTransform; prt.anchorMin = prt.anchorMax = new Vector2(0, 0); prt.pivot = new Vector2(0, 0);
            prt.anchoredPosition = new Vector2(400, 249); prt.sizeDelta = new Vector2(17, 37);
            var enemy = Img(root, "Enemy", UISprite("fill_square"), Image.Type.Simple, null);
            enemy.color = new Color32(0xff, 0x2a, 0x6d, 0xcc);
            var ert = enemy.rectTransform; ert.anchorMin = ert.anchorMax = new Vector2(0, 0); ert.pivot = new Vector2(0, 0);
            ert.anchoredPosition = new Vector2(787, 302); ert.sizeDelta = new Vector2(20, 29);
            foreach (var p in new[] { new Vector2(467, 258), new Vector2(800, 345), new Vector2(640, 215) })
            {
                var d = Img(root, "Core", UISprite("diamond"), Image.Type.Simple, null);
                d.color = new Color32(0xff, 0xd2, 0x3f, 0xff);
                var drt = d.rectTransform; drt.anchorMin = drt.anchorMax = new Vector2(0, 0); drt.pivot = new Vector2(0.5f, 0.5f);
                drt.anchoredPosition = p; drt.sizeDelta = new Vector2(14, 14);
                d.gameObject.AddComponent<NTPulse>().period = 1.6f;
            }
            var scan = Img(root, "Scanlines", UISprite("scanlines"), Image.Type.Tiled, null);
            scan.color = new Color(0.18f, 0.89f, 0.9f, 0.035f); Stretch(scan.rectTransform);
        }

        static void Platform(Transform root, float x, float y, float w, float h, bool stretch)
        {
            var p = Img(root, "Platform", UISprite("fill_square"), Image.Type.Simple, null);
            p.color = new Color32(0x16, 0x24, 0x33, 0xff);
            var rt = p.rectTransform; rt.anchorMin = new Vector2(0, 0); rt.anchorMax = stretch ? new Vector2(1, 0) : new Vector2(0, 0); rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(stretch ? 0 : w, h);
            var edge = Img(rt, "Edge", UISprite("fill_square"), Image.Type.Simple, null);
            edge.color = new Color32(0x2d, 0xe2, 0xe6, 0xe6);
            edge.rectTransform.anchorMin = new Vector2(0, 1); edge.rectTransform.anchorMax = new Vector2(1, 1); edge.rectTransform.pivot = new Vector2(0.5f, 1);
            edge.rectTransform.anchoredPosition = Vector2.zero; edge.rectTransform.sizeDelta = new Vector2(0, 1.5f);
        }

        static void BuildControls(Transform root, NTPlatformerDemo demo)
        {
            var panel = Img(root, "DemoControls", UISprite("panel_bg"), Image.Type.Sliced, null);
            Anchor(panel.rectTransform, new Vector2(1, 1), new Vector2(-24, -130), new Vector2(236, 292), true);
            var br = Img(panel.transform, "Brackets", UISprite("panel_brackets"), Image.Type.Sliced, NTRole.Accent, 0.6f);
            Stretch(br.rectTransform);
            Txt(panel.transform, "Title", "DEMO CONTROLS", monoSemi, 9, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(14, -12), new Vector2(200, 14));
            var actions = new (string label, UnityAction act)[]
            {
                ("DAMAGE", demo.DoDamage), ("HEAL", demo.DoHeal),
                ("DASH", demo.DoDash), ("HIT x5", demo.DoHit),
                ("COLLECT", demo.DoCollect), ("BOSS", demo.DoBoss),
                ("CHECKPOINT", demo.DoCheckpoint), ("AREA", demo.DoArea),
                ("ABILITIES", demo.DoAbilities), ("UNLOCK", demo.DoUnlock),
                ("LAYOUT", demo.NextLayout), ("HP", demo.ToggleHearts),
                ("THEME", demo.NextTheme), ("AUTO", demo.ToggleAuto),
            };
            for (int i = 0; i < actions.Length; i++)
            {
                var pos = new Vector2(14 + (i % 2) * 106, -32 - (i / 2) * 36);
                var t = Btn(panel.transform, actions[i].label, pos, new Vector2(100, 30), actions[i].act);
                if (actions[i].label == "AUTO") demo.autoLabel = t;
                if (actions[i].label == "THEME") demo.themeLabel = t;
                if (actions[i].label == "LAYOUT") demo.layoutLabel = t;
                if (actions[i].label == "HP") demo.heartsLabel = t;
            }
        }

        // ================================================================== helpers
        static void Fonts()
        {
            mono = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/MartianMono-ExtraBold.ttf");
            monoSemi = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/MartianMono-SemiBold.ttf");
            label = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/ChakraPetch-Bold.ttf");
            labelSemi = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/ChakraPetch-SemiBold.ttf");
        }
        static NTTheme Theme(string n) { return AssetDatabase.LoadAssetAtPath<NTTheme>(Root + "Themes/" + n + ".asset"); }
        static Sprite UISprite(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/UI/" + n + ".png"); }
        static Sprite IconSprite(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/Icons/Color/" + n + ".png"); }

        static void SetupCanvas(GameObject go, int order)
        {
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Image.Type type, NTRole? role, float alpha = 1f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.type = type; img.raycastTarget = false;
            if (type == Image.Type.Tiled || type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 1f;
            if (role.HasValue) { var t = go.AddComponent<NTThemeTarget>(); t.role = role.Value; t.alpha = alpha; }
            else if (alpha < 1f) { var c = img.color; c.a = alpha; img.color = c; }
            return img;
        }

        static Text Txt(Transform parent, string name, string text, Font font, int size, NTRole role, TextAnchor align, bool fill,
            Vector2? pos = null, Vector2? sizeDelta = null, bool fromRight = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = text; t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            go.AddComponent<NTThemeTarget>().role = role;
            if (fill) Stretch(t.rectTransform);
            else if (pos.HasValue) Anchor(t.rectTransform, fromRight ? new Vector2(1, 1) : new Vector2(0, 1), pos.Value, sizeDelta ?? new Vector2(200, 20), fromRight);
            return t;
        }

        static RectTransform Panel(Transform parent, string name, Vector2 corner, Vector2 offset, Vector2 size)
        {
            var bg = Img(parent, name, UISprite("panel_bg"), Image.Type.Sliced, null);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = corner; rt.pivot = corner; rt.anchoredPosition = offset; rt.sizeDelta = size;
            var br = Img(rt, "Brackets", UISprite("panel_brackets"), Image.Type.Sliced, NTRole.Accent);
            Stretch(br.rectTransform);
            return rt;
        }

        static void Hazard(Transform parent, Vector2 pos)
        {
            var hz = Img(parent, "Hazard", UISprite("hazard_stripe"), Image.Type.Tiled, null);
            Anchor(hz.rectTransform, new Vector2(0, 1), pos, new Vector2(26, 6));
        }

        static void Rule(Transform parent, Vector2 pos, float width)
        {
            var r = Img(parent, "Rule", UISprite("fill_square"), Image.Type.Simple, NTRole.Accent, 0.18f);
            Anchor(r.rectTransform, new Vector2(0, 1), pos, new Vector2(width, 1));
        }

        static void Divider(Transform bar, float x)
        {
            var d = Img(bar, "Divider", UISprite("fill_square"), Image.Type.Simple, NTRole.Accent, 0.22f);
            var rt = d.rectTransform; rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0); rt.sizeDelta = new Vector2(1, -28);
        }

        static NTCooldownSlot Slot(Transform parent, string icon, string key, float cd, Vector2 pos, NTRole frameRole)
        {
            var bg = Img(parent, "Ability_" + key, UISprite("slot_bg"), Image.Type.Sliced, null);
            Anchor(bg.rectTransform, new Vector2(0, 1), pos, new Vector2(52, 52));
            var frame = Img(bg.transform, "Frame", UISprite("slot_frame"), Image.Type.Sliced, frameRole);
            Stretch(frame.rectTransform);
            var ic = Img(bg.transform, "Icon", IconSprite(icon), Image.Type.Simple, null);
            ic.preserveAspect = true;
            Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            var mask = Img(bg.transform, "CooldownMask", UISprite("fill_square"), Image.Type.Filled, null);
            mask.color = new Color(0.01f, 0.02f, 0.04f, 0.86f);
            mask.fillMethod = Image.FillMethod.Radial360; mask.fillOrigin = (int)Image.Origin360.Top; mask.fillClockwise = false;
            Stretch(mask.rectTransform);
            var timer = Txt(bg.transform, "Timer", "", mono, 16, NTRole.Text, TextAnchor.MiddleCenter, true);
            var sh = timer.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.9f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            var k = Img(bg.transform, "Key", UISprite("keycap"), Image.Type.Sliced, null);
            k.rectTransform.anchorMin = k.rectTransform.anchorMax = new Vector2(0, 0); k.rectTransform.pivot = new Vector2(0, 0);
            k.rectTransform.anchoredPosition = new Vector2(-5, -7); k.rectTransform.sizeDelta = new Vector2(18, 18);
            Txt(k.transform, "Label", key, label, 11, NTRole.Text, TextAnchor.MiddleCenter, true);
            var slot = bg.gameObject.AddComponent<NTCooldownSlot>();
            slot.icon = ic; slot.frame = frame; slot.cooldownMask = mask; slot.timerText = timer; slot.cooldown = cd;
            slot.coolingIconColor = new Color32(0x3a, 0x4b, 0x5b, 0xff);
            return slot;
        }

        static Text Btn(Transform parent, string lbl, Vector2 pos, Vector2 size, UnityAction action)
        {
            var bg = Img(parent, "Btn_" + lbl, UISprite("slot_bg"), Image.Type.Sliced, null);
            bg.raycastTarget = true;
            Anchor(bg.rectTransform, new Vector2(0, 1), pos, size);
            var fr = Img(bg.transform, "Frame", UISprite("slot_frame"), Image.Type.Sliced, NTRole.Accent, 0.7f);
            Stretch(fr.rectTransform);
            var t = Txt(bg.transform, "Label", lbl, monoSemi, 10, NTRole.Text, TextAnchor.MiddleCenter, true);
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var cb = b.colors; cb.highlightedColor = new Color(0.55f, 0.95f, 1f, 1f); cb.pressedColor = new Color(0.3f, 0.8f, 0.85f, 1f); b.colors = cb;
            UnityEventTools.AddPersistentListener(b.onClick, action);
            return t;
        }

        static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static void HFill(Image img) { img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = (int)Image.OriginHorizontal.Left; img.fillAmount = 1f; }
        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size) { rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size; }
        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, bool fromRight = false)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(fromRight ? 1 : anchor.x, 1); rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}
