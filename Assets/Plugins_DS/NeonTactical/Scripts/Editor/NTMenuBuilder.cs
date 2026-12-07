using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical.EditorTools
{
    /// <summary>
    /// Tools > Neon Tactical > Build Menu Demo
    /// Builds a playable menu flow (main menu, settings with tabs, loading, pause, results,
    /// game over, confirm dialog) on top of the demo HUD, plus standalone control prefabs.
    /// Everything is plain uGUI + the kit's components, so it can be edited freely afterwards.
    /// </summary>
    public static class NTMenuBuilder
    {
        const string Root = "Assets/NeonTactical/";
        const float W = 1280f, H = 720f;
        static Font mono, monoSemi, label, labelSemi;
        static NTMenuController ctl;

        static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), BL = new Vector2(0, 0), BR = new Vector2(1, 0);
        static readonly Vector2 TC = new Vector2(0.5f, 1), BC = new Vector2(0.5f, 0), MC = new Vector2(0.5f, 0.5f);

        [MenuItem("Tools/Neon Tactical/Build Menu Demo")]
        public static void Build()
        {
            if (!LoadAssets()) return;
            var cyan = Theme("NT_Cyan");

            var old = GameObject.Find("NT_MenuDemo");
            if (old != null) Undo.DestroyObjectImmediate(old);

            // Gameplay HUD underneath the menus
            // Always rebuild the HUD so it matches this version of the kit (replaces any older one).
            NTDemoBuilder.Build();
            var hud = GameObject.Find("NT_DemoHUD");
            if (hud != null)
            {
                var hc = hud.GetComponent<Canvas>();
                if (hc != null) hc.sortingOrder = 0;
            }

            // Menu canvas
            var go = new GameObject("NT_MenuDemo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.matchWidthOrHeight = 0.5f;
            var provider = go.AddComponent<NTThemeProvider>();
            provider.theme = cyan;
            ctl = go.AddComponent<NTMenuController>();
            ctl.hud = hud;
            var store = go.AddComponent<NTSettings>();
            store.colorblindThemes = new[] { cyan, Theme("NT_Deutan"), Theme("NT_Protan"), Theme("NT_Tritan") };
            var providers = new List<NTThemeProvider> { provider };
            var scalers = new List<CanvasScaler>();
            if (hud != null)
            {
                var hp = hud.GetComponent<NTThemeProvider>(); if (hp != null) providers.Add(hp);
                var hs = hud.GetComponent<CanvasScaler>(); if (hs != null) scalers.Add(hs);
            }
            store.themeProviders = providers.ToArray();
            store.hudScalers = scalers.ToArray();
            ctl.settingsStore = store;
            var root = go.transform;

            ctl.mainMenu = BuildMainMenu(root);
            ctl.settings = BuildSettings(root);
            ctl.pause = BuildPause(root);
            ctl.loading = BuildLoading(root);
            ctl.results = BuildResults(root);
            ctl.gameOver = BuildGameOver(root);
            ctl.confirm = BuildConfirm(root);
            ctl.playingOnly = BuildPlayingHints(root);

            // Edit mode: show only the main menu (the controller manages visibility at runtime).
            foreach (var sc in new[] { ctl.settings, ctl.pause, ctl.loading, ctl.results, ctl.gameOver, ctl.confirm })
                sc.gameObject.SetActive(false);

            EnsureEventSystem();
            provider.Apply();
            Undo.RegisterCreatedObjectUndo(go, "Build Neon Tactical Menu Demo");
            Selection.activeObject = go;

            EnsureFolder(Root + "Prefabs");
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, Root + "Prefabs/NT_MenuDemo.prefab", InteractionMode.UserAction);
            BuildControlPrefabs(cyan);
            Debug.Log("Neon Tactical: menu demo built. Press Play: main menu > Continue > loading > HUD. Esc pauses, K = game over, L = mission complete.");
        }

        [MenuItem("Tools/Neon Tactical/Build Control Prefabs")]
        public static void BuildControlPrefabsMenu()
        {
            if (!LoadAssets()) return;
            BuildControlPrefabs(Theme("NT_Cyan"));
        }

        // ================================================================== screens
        static NTScreen BuildMainMenu(Transform root)
        {
            var s = MakeScreen(root, "Screen_MainMenu", false);
            Backdrop(s.transform, 0.9f);

            Txt(s.transform, "Studio", "[YOUR STUDIO] PRESENTS", monoSemi, 9, NTRole.Accent, TextAnchor.UpperLeft, 56, 64, 400, 14);
            Txt(s.transform, "Title1", "NEON", label, 64, NTRole.Text, TextAnchor.UpperLeft, 52, 76, 600, 70);
            Txt(s.transform, "Title2", "DISTRICT", label, 64, NTRole.Accent, TextAnchor.UpperLeft, 52, 134, 600, 70);
            var hz = Img(s.transform, "Hazard", UI("hazard_stripe"), Image.Type.Tiled, null);
            Box(hz.rectTransform, 58, 214, 36, 7);
            Txt(s.transform, "Sample", "SAMPLE TITLE · REPLACE WITH YOUR LOGO", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, 102, 212, 400, 12);

            var items = new (string text, string sub, UnityAction act, bool on)[]
            {
                ("CONTINUE", "KAGURA · 14H 22M", ctl.Play, true),
                ("NEW GAME", "", ctl.Play, true),
                ("LOAD GAME", "NO SAVES", null, false),
                ("SETTINGS", "", ctl.OpenSettings, true),
                ("CREDITS", "", null, false),
                ("QUIT", "", ctl.AskQuitGame, true),
            };
            NTButton first = null;
            for (int i = 0; i < items.Length; i++)
            {
                var b = MenuItem(s.transform, items[i].text, items[i].sub, 56, 290 + i * 46, 380, 38, items[i].act);
                b.interactable = items[i].on;
                if (i == 0) first = b;
            }
            s.firstSelected = first;

            // Profile chip
            var chip = Panel(s.transform, "Profile", 1000, 48, 232, 50, false);
            var av = Img(chip, "Avatar", UI("btn_frame"), Image.Type.Sliced, NTRole.Accent);
            Box(av.rectTransform, 12, 10, 30, 30, TL, 232, 50);
            Txt(av.transform, "G", "G", label, 14, NTRole.Accent, TextAnchor.MiddleCenter, 0, 0, 30, 30, TL, 30, 30);
            Txt(chip, "Name", "GH0ST", label, 14, NTRole.Text, TextAnchor.UpperLeft, 54, 9, 150, 18, TL, 232, 50);
            Txt(chip, "Level", "LEVEL 42 · ONLINE", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, 54, 29, 150, 12, TL, 232, 50);
            var dot = Img(chip, "Online", UI("dot"), Image.Type.Simple, NTRole.Positive);
            Box(dot.rectTransform, 206, 19, 10, 10, TL, 232, 50);
            dot.gameObject.AddComponent<NTPulse>().minAlpha = 0.4f;

            // News card
            var card = Panel(s.transform, "News", 880, 410, 352, 190, true);
            var art = Img(card, "Art", UI("fill_square"), Image.Type.Simple, NTRole.Rare, 0.12f);
            Box(art.rectTransform, 0, 0, 352, 92, TL, 352, 190);
            var sun = Img(card, "Sun", UI("dot"), Image.Type.Simple, NTRole.Danger, 0.55f);
            Box(sun.rectTransform, 250, 18, 64, 64, TL, 352, 190);
            var tag = Img(card, "Tag", UI("btn_fill"), Image.Type.Sliced, NTRole.Accent);
            Box(tag.rectTransform, 14, 14, 76, 18, TL, 352, 190);
            Txt(tag.transform, "Text", "SEASON 3", monoSemi, 8, NTRole.Surface, TextAnchor.MiddleCenter, 0, 0, 76, 18, TL, 76, 18);
            Txt(card, "Headline", "CHROME & STATIC", label, 16, NTRole.Text, TextAnchor.UpperLeft, 16, 104, 320, 20, TL, 352, 190);
            var body = Txt(card, "Body", "New district, two operators and the Rail Sniper.\nEnds in 12d 04h.", labelSemi, 12, NTRole.Muted, TextAnchor.UpperLeft, 16, 130, 320, 40, TL, 352, 190);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;

            KeyHints(s.transform, 56, 680, new[] { ("ENTER", "SELECT"), ("ESC", "BACK"), ("↑↓", "NAVIGATE") });
            Txt(s.transform, "Build", "BUILD 0.3.0 · DEMO", monoSemi, 8, NTRole.Muted, TextAnchor.UpperRight, 1024, 684, 200, 12);
            return s;
        }

        static NTScreen BuildPause(Transform root)
        {
            var s = MakeScreen(root, "Screen_Pause", true);
            var dim = Img(s.transform, "Dim", UI("fill_square"), Image.Type.Simple, null);
            dim.color = new Color(0.01f, 0.015f, 0.03f, 0.9f);
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            Shade(s.transform, 0.8f);

            Txt(s.transform, "Kicker", "MISSION 07 · PAUSED", monoSemi, 9, NTRole.Accent, TextAnchor.UpperLeft, 56, 64, 400, 14);
            Txt(s.transform, "Title", "SIGNAL LOST", label, 44, NTRole.Text, TextAnchor.UpperLeft, 54, 78, 600, 52);

            var items = new (string, UnityAction)[]
            {
                ("RESUME", ctl.Resume), ("SETTINGS", ctl.OpenSettings),
                ("RESTART CHECKPOINT", ctl.RestartCheckpoint), ("QUIT TO MENU", ctl.AskQuitToMenu),
            };
            for (int i = 0; i < items.Length; i++)
            {
                var b = MenuItem(s.transform, items[i].Item1, "", 56, 180 + i * 46, 340, 38, items[i].Item2);
                if (i == 0) s.firstSelected = b;
            }

            // Objectives
            var obj = Panel(s.transform, "Objectives", 470, 180, 460, 170, true);
            var hz = Img(obj, "Hazard", UI("hazard_stripe"), Image.Type.Tiled, null);
            Box(hz.rectTransform, 16, 18, 26, 6, TL, 460, 170);
            Txt(obj, "Head", "OBJECTIVES", monoSemi, 9, NTRole.Text, TextAnchor.UpperLeft, 50, 14, 200, 14, TL, 460, 170);
            var rows = new (string text, NTRole role, string icon, string right)[]
            {
                ("Reach Kagura rooftops", NTRole.Muted, "check", ""),
                ("Hack the relay node", NTRole.Text, "objective", "64%"),
                ("Extract via rooftop VTOL", NTRole.Muted, "empty", ""),
                ("Optional · Stay undetected", NTRole.Rare, "empty", ""),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 44 + i * 28;
                if (rows[i].icon == "objective")
                {
                    var d = Img(obj, "Marker", UI("diamond"), Image.Type.Simple, NTRole.Warn);
                    Box(d.rectTransform, 18, y + 2, 12, 12, TL, 460, 170);
                    d.gameObject.AddComponent<NTPulse>().period = 1.4f;
                }
                else
                {
                    var bx = Img(obj, "Box", UI(rows[i].icon == "check" ? "fill_square" : "btn_frame"), rows[i].icon == "check" ? Image.Type.Simple : Image.Type.Sliced, rows[i].icon == "check" ? NTRole.Positive : rows[i].role);
                    Box(bx.rectTransform, 18, y + 2, 12, 12, TL, 460, 170);
                }
                Txt(obj, "Row", rows[i].text, labelSemi, 14, rows[i].role, TextAnchor.UpperLeft, 42, y - 1, 330, 18, TL, 460, 170);
                if (rows[i].right != "") Txt(obj, "Pct", rows[i].right, monoSemi, 10, NTRole.Warn, TextAnchor.UpperRight, 360, y + 1, 80, 14, TL, 460, 170);
            }
            // strike-through on the done objective
            var strike = Img(obj, "Strike", UI("fill_square"), Image.Type.Simple, NTRole.Muted, 0.8f);
            Box(strike.rectTransform, 42, 53, 160, 1, TL, 460, 170);

            // Stats
            var st = Panel(s.transform, "Stats", 470, 370, 460, 74, false);
            var stats = new[] { ("TIME", "18:42"), ("TAKEDOWNS", "23"), ("INTEL", "4/7") };
            for (int i = 0; i < 3; i++)
            {
                Txt(st, "K", stats[i].Item1, monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, 18 + i * 148, 16, 140, 12, TL, 460, 74);
                Txt(st, "V", stats[i].Item2, mono, 20, NTRole.Text, TextAnchor.UpperLeft, 18 + i * 148, 32, 140, 28, TL, 460, 74);
            }

            // Squad
            Txt(s.transform, "SquadHead", "SQUAD", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, 960, 180, 200, 12);
            var squad = new (string, string, NTRole)[] { ("KAT · MEDIC", "READY", NTRole.Positive), ("BRICK · HEAVY", "READY", NTRole.Positive), ("JINX · RECON", "DOWNED", NTRole.Danger) };
            for (int i = 0; i < squad.Length; i++)
            {
                var p = Panel(s.transform, "Squad" + i, 960, 198 + i * 44, 270, 36, false);
                Txt(p, "Name", squad[i].Item1, label, 12, NTRole.Accent, TextAnchor.MiddleLeft, 14, 0, 160, 36, TL, 270, 36);
                Txt(p, "State", squad[i].Item2, monoSemi, 8, squad[i].Item3, TextAnchor.MiddleRight, 150, 0, 106, 36, TL, 270, 36);
            }

            KeyHints(s.transform, 56, 400, new[] { ("ENTER", "SELECT"), ("ESC", "RESUME") });
            return s;
        }

        static NTScreen BuildSettings(Transform root)
        {
            var s = MakeScreen(root, "Screen_Settings", false);
            var bg = Img(s.transform, "Background", UI("fill_square"), Image.Type.Simple, null);
            bg.color = new Color32(0x05, 0x08, 0x10, 0xff);
            bg.raycastTarget = true;
            Stretch(bg.rectTransform);
            var grid = Img(s.transform, "Grid", UI("minimap_grid"), Image.Type.Tiled, null, 0.35f);
            Stretch(grid.rectTransform);

            Txt(s.transform, "Kicker", "SYSTEM", monoSemi, 9, NTRole.Accent, TextAnchor.UpperLeft, 56, 48, 200, 14);
            Txt(s.transform, "Title", "SETTINGS", label, 34, NTRole.Text, TextAnchor.UpperLeft, 54, 60, 400, 40);

            // Tabs
            var tabs = s.gameObject.AddComponent<NTTabBar>();
            tabs.screen = s;
            string[] names = { "GRAPHICS", "AUDIO", "ACCESSIBILITY" };
            float tx = 540;
            KeyCap(s.transform, "Q", tx - 30, 78, 20);
            var labels = new Text[names.Length];
            var lines = new Image[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float w = 30 + names[i].Length * 9;
                var t = Txt(s.transform, "Tab_" + names[i], names[i], label, 12, NTRole.Muted, TextAnchor.MiddleCenter, tx, 74, w, 28);
                t.raycastTarget = true;
                var click = t.gameObject.AddComponent<NTClick>();
                UnityEventTools.AddIntPersistentListener(click.onClick, tabs.Select, i);
                labels[i] = t;
                var u = Img(s.transform, "TabLine_" + names[i], UI("fill_square"), Image.Type.Simple, null);
                Box(u.rectTransform, tx + 6, 102, w - 12, 2);
                u.rectTransform.pivot = new Vector2(0.5f, 1f);
                u.rectTransform.anchoredPosition += new Vector2((w - 12) * 0.5f, 0);
                lines[i] = u;
                tx += w + 6;
            }
            KeyCap(s.transform, "E", tx + 4, 78, 20);
            var rule = Img(s.transform, "Rule", UI("fill_square"), Image.Type.Simple, NTRole.Muted, 0.25f);
            Box(rule.rectTransform, 540, 104, tx - 540, 1);
            tabs.labels = labels;
            tabs.underlines = lines;

            // Pages
            var pages = new GameObject[3];
            var firsts = new Selectable[3];

            var g = Page(s.transform, "Page_Graphics");
            float y = 0;
            Section(g, "DISPLAY", ref y);
            firsts[0] = Row(g, ref y, "window_mode", "Window mode", "Borderless is the smoothest way to alt-tab. Fullscreen can give a few extra frames.", NTOptionKind.Segmented, opts: new[] { "WINDOWED", "BORDERLESS", "FULLSCREEN" }, idx: 1);
            Row(g, ref y, "render_scale", "Render scale", "Internal resolution before upscaling. Lower values trade sharpness for frame rate.", NTOptionKind.Slider, min: 50, max: 100, step: 5, val: 100, fmt: "{0}%");
            Row(g, ref y, "fov", "Field of view", "How much of the world you see. Higher values show more at the edges but make distant targets smaller. 90-100° suits most monitors.", NTOptionKind.Slider, min: 70, max: 110, step: 1, val: 95, fmt: "{0}°");
            Row(g, ref y, "vsync", "V-Sync", "Stops screen tearing by matching the monitor's refresh rate. Adds a little input latency.", NTOptionKind.Switch, on: true);
            Section(g, "QUALITY", ref y);
            Row(g, ref y, "quality", "Preset", "Sets texture, shadow and effect quality together. Maps onto the project's quality levels.", NTOptionKind.Segmented, opts: new[] { "LOW", "MED", "HIGH", "ULTRA" }, idx: 2);
            Row(g, ref y, "upscaling", "Upscaling", "Reconstructs a sharp image from a lower render scale.", NTOptionKind.Selector, opts: new[] { "OFF", "QUALITY", "BALANCED", "PERFORMANCE" }, idx: 1);
            Row(g, ref y, "frame_limit", "Frame limit", "Caps the frame rate to save power and keep fans quiet.", NTOptionKind.Slider, min: 30, max: 240, step: 10, val: 240, maxLabel: "UNCAPPED");
            Row(g, ref y, "motion_blur", "Motion blur", "Smears fast camera movement. Many players prefer it off.", NTOptionKind.Switch, on: false);
            pages[0] = g.gameObject;

            var a = Page(s.transform, "Page_Audio");
            y = 0;
            Section(a, "VOLUME", ref y);
            firsts[1] = Row(a, ref y, "master", "Master", "Overall volume. Drives AudioListener.volume.", NTOptionKind.Slider, min: 0, max: 100, step: 5, val: 80, fmt: "{0}%");
            Row(a, ref y, "music", "Music", "Soundtrack and menu music.", NTOptionKind.Slider, min: 0, max: 100, step: 5, val: 60, fmt: "{0}%");
            Row(a, ref y, "sfx", "Effects", "Weapons, abilities and the world.", NTOptionKind.Slider, min: 0, max: 100, step: 5, val: 90, fmt: "{0}%");
            Row(a, ref y, "voice", "Voice", "Dialogue, squad callouts and radio chatter.", NTOptionKind.Slider, min: 0, max: 100, step: 5, val: 100, fmt: "{0}%");
            Section(a, "OUTPUT", ref y);
            Row(a, ref y, "audio_mode", "Speaker setup", "Tunes the mix for your speakers or headphones.", NTOptionKind.Selector, opts: new[] { "HEADPHONES", "STEREO", "SURROUND 5.1", "SURROUND 7.1" }, idx: 0);
            Row(a, ref y, "mute_unfocused", "Mute when unfocused", "Silences the game while you are in another window.", NTOptionKind.Switch, on: true);
            pages[1] = a.gameObject;

            var c = Page(s.transform, "Page_Access");
            y = 0;
            Section(c, "VISION", ref y);
            firsts[2] = Row(c, ref y, "colorblind", "Colour-blind mode", "Swaps danger, warning and friendly colours for a set that stays distinct. Shapes and icons never rely on colour alone.", NTOptionKind.Segmented, opts: new[] { "OFF", "DEUTAN", "PROTAN", "TRITAN" }, idx: 0);
            Row(c, ref y, "hud_scale", "HUD scale", "Makes the gameplay HUD larger or smaller.", NTOptionKind.Slider, min: 80, max: 140, step: 5, val: 100, fmt: "{0}%");
            Row(c, ref y, "high_contrast", "High-contrast HUD", "Adds dark backing behind HUD text and icons.", NTOptionKind.Switch, on: false);
            Row(c, ref y, "reduce_motion", "Reduce motion & flashing", "Stops menu slides, pulsing effects and decorative spins.", NTOptionKind.Switch, on: false);
            Section(c, "SUBTITLES & INPUT", ref y);
            Row(c, ref y, "subtitle_size", "Subtitle size", "Size of subtitles and captions.", NTOptionKind.Segmented, opts: new[] { "S", "M", "L", "XL" }, idx: 1);
            Row(c, ref y, "hold_toggle", "Hold actions become toggles", "Press once instead of holding for aim, sprint and scan.", NTOptionKind.Switch, on: false);
            Row(c, ref y, "aim_assist", "Aim assist", "Slows the reticle over targets when using a controller.", NTOptionKind.Selector, opts: new[] { "OFF", "LIGHT", "STANDARD", "STRONG" }, idx: 2);
            pages[2] = c.gameObject;

            tabs.pages = pages;
            tabs.firstSelected = firsts;
            tabs.current = 0;
            s.firstSelected = firsts[0];
            for (int i = 1; i < pages.Length; i++) pages[i].SetActive(false);

            // Info panel
            var info = Panel(s.transform, "Info", 800, 150, 424, 250, true);
            var ip = info.gameObject.AddComponent<NTInfoPanel>();
            ip.title = Txt(info, "Title", "FIELD OF VIEW", label, 16, NTRole.Text, TextAnchor.UpperLeft, 20, 18, 384, 22, TL, 424, 250);
            ip.body = Txt(info, "Body", "", labelSemi, 13, NTRole.Muted, TextAnchor.UpperLeft, 20, 48, 384, 140, TL, 424, 250);
            ip.body.horizontalOverflow = HorizontalWrapMode.Wrap;
            ip.body.lineSpacing = 1.1f;
            var ir = Img(info, "Rule", UI("fill_square"), Image.Type.Simple, NTRole.Muted, 0.25f);
            Box(ir.rectTransform, 20, 206, 384, 1, TL, 424, 250);
            ip.current = Txt(info, "Current", "", monoSemi, 9, NTRole.Accent, TextAnchor.UpperLeft, 20, 218, 384, 14, TL, 424, 250);

            KeyHints(s.transform, 56, 680, new[] { ("ENTER", "CHANGE"), ("← →", "ADJUST"), ("R", "DEFAULT"), ("Q E", "TABS"), ("ESC", "BACK") });
            MakeButton(s.transform, "RESET ALL", NTButtonStyle.Secondary, 928, 664, 140, 36, ctl.ResetSettings);
            MakeButton(s.transform, "APPLY", NTButtonStyle.Primary, 1080, 664, 144, 36, ctl.SaveSettingsAndBack);
            return s;
        }

        static NTScreen BuildLoading(Transform root)
        {
            var s = MakeScreen(root, "Screen_Loading", false);
            s.allowBack = false;
            Backdrop(s.transform, 0.6f);
            var fade = Img(s.transform, "BottomFade", UI("grad_v"), Image.Type.Simple, null);
            fade.color = new Color(0.01f, 0.01f, 0.03f, 0.95f);
            Box(fade.rectTransform, 0, 300, W, 420, BL);
            fade.rectTransform.anchorMin = new Vector2(0, 0); fade.rectTransform.anchorMax = new Vector2(1, 0);
            fade.rectTransform.sizeDelta = new Vector2(0, 420); fade.rectTransform.anchoredPosition = new Vector2(0, 420);

            Txt(s.transform, "Kicker", "DISTRICT 04 · MISSION 07", monoSemi, 9, NTRole.Accent, TextAnchor.UpperLeft, 72, 404, 400, 14);
            Txt(s.transform, "Title", "KAGURA\nROOFTOPS", label, 54, NTRole.Text, TextAnchor.UpperLeft, 70, 418, 700, 130).lineSpacing = 0.85f;
            var d = Txt(s.transform, "Desc", "Neon canopy over a market that never closes. Hakuro drones own the airspace; the fixers own everything below it.", labelSemi, 14, NTRole.Muted, TextAnchor.UpperLeft, 72, 548, 600, 44);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;

            var tipP = Panel(s.transform, "Tip", 812, 522, 396, 70, false);
            Txt(tipP, "Head", "TIP", monoSemi, 8, NTRole.Warn, TextAnchor.UpperLeft, 16, 12, 100, 12, TL, 396, 70);
            var tip = Txt(tipP, "Text", "", labelSemi, 13, NTRole.Text, TextAnchor.UpperLeft, 16, 28, 364, 36, TL, 396, 70);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;

            var spin = Img(s.transform, "Spinner", UI("arc"), Image.Type.Simple, NTRole.Accent);
            Box(spin.rectTransform, 72, 622, 14, 14);
            spin.rectTransform.pivot = MC; spin.rectTransform.anchoredPosition += new Vector2(7, -7);
            var sp = spin.gameObject.AddComponent<NTSpin>(); sp.speed = -360f; sp.essential = true;
            var status = Txt(s.transform, "Status", "STREAMING DISTRICT GEOMETRY", monoSemi, 9, NTRole.Text, TextAnchor.MiddleLeft, 94, 622, 400, 14);
            var pct = Txt(s.transform, "Percent", "0%", mono, 11, NTRole.Text, TextAnchor.MiddleRight, 1008, 622, 200, 14);
            var track = Img(s.transform, "Track", UI("bar_bg"), Image.Type.Sliced, null);
            Box(track.rectTransform, 72, 646, 1136, 4);
            var fill = Img(track.transform, "Fill", UI("fill_square"), Image.Type.Filled, NTRole.Accent);
            HFill(fill); fill.fillAmount = 0f; Stretch(fill.rectTransform);

            var ld = s.gameObject.AddComponent<NTLoading>();
            ld.bar = fill; ld.percent = pct; ld.status = status; ld.tip = tip;
            ld.tips = new[]
            {
                "Takedowns from above are silent. Hold F while dropping onto a target.",
                "Elites flinch when their shield breaks. EMP first, then shoot.",
                "Drones patrol on a loop. Watch one pass before you move.",
                "Vendors restock at midnight in-game. Rare mods sell out fast.",
            };
            ctl.loader = ld;
            return s;
        }

        static NTScreen BuildResults(Transform root)
        {
            var s = MakeScreen(root, "Screen_Results", false);
            s.allowBack = false;
            var bg = Img(s.transform, "Background", UI("fill_square"), Image.Type.Simple, null);
            bg.color = new Color32(0x04, 0x06, 0x0c, 0xff);
            bg.raycastTarget = true;
            Stretch(bg.rectTransform);

            Txt(s.transform, "Kicker", "MISSION 07 · KAGURA ROOFTOPS", monoSemi, 9, NTRole.Accent, TextAnchor.UpperCenter, 340, 40, 600, 14);
            Txt(s.transform, "Title", "MISSION COMPLETE", label, 48, NTRole.Text, TextAnchor.UpperCenter, 240, 54, 800, 56);
            var rule = Img(s.transform, "Rule", UI("fill_square"), Image.Type.Simple, NTRole.Accent, 0.5f);
            Box(rule.rectTransform, 340, 118, 600, 1);

            // Rank
            Txt(s.transform, "RankHead", "RANK", monoSemi, 8, NTRole.Muted, TextAnchor.UpperCenter, 180, 188, 200, 12);
            var ring = Img(s.transform, "RankRing", UI("dotted_ring"), Image.Type.Simple, NTRole.Warn);
            Box(ring.rectTransform, 216, 204, 128, 128);
            ring.rectTransform.pivot = MC; ring.rectTransform.anchoredPosition += new Vector2(64, -64);
            ring.gameObject.AddComponent<NTSpin>().speed = -12f;
            var rank = Txt(s.transform, "Rank", "S", label, 76, NTRole.Warn, TextAnchor.MiddleCenter, 216, 204, 128, 128);
            var sh = rank.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(1f, 0.16f, 0.43f, 0.8f); sh.effectDistance = new Vector2(3, -3);
            Txt(s.transform, "RankName", "GHOST", label, 14, NTRole.Warn, TextAnchor.UpperCenter, 180, 340, 200, 18);

            // Stats
            var st = Panel(s.transform, "Stats", 424, 180, 440, 260, true);
            var rows = new (string, string, NTRole)[]
            {
                ("Time", "18:42", NTRole.Text), ("Takedowns", "23", NTRole.Text), ("Accuracy", "71%", NTRole.Text),
                ("Times detected", "0", NTRole.Positive), ("Intel recovered", "7/7", NTRole.Text),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float yy = 18 + i * 34;
                Txt(st, "K", rows[i].Item1, labelSemi, 14, NTRole.Text, TextAnchor.MiddleLeft, 20, yy, 240, 26, TL, 440, 260);
                Txt(st, "V", rows[i].Item2, mono, 13, rows[i].Item3, TextAnchor.MiddleRight, 260, yy, 160, 26, TL, 440, 260);
                var ln = Img(st, "Line", UI("fill_square"), Image.Type.Simple, NTRole.Muted, 0.15f);
                Box(ln.rectTransform, 20, yy + 30, 400, 1, TL, 440, 260);
            }
            Txt(st, "Level", "LEVEL 14 → 15", monoSemi, 9, NTRole.Text, TextAnchor.UpperLeft, 20, 196, 200, 14, TL, 440, 260);
            Txt(st, "Xp", "+3,450 XP", monoSemi, 9, NTRole.Warn, TextAnchor.UpperRight, 220, 196, 200, 14, TL, 440, 260);
            var xp = Img(st, "XpTrack", UI("bar_bg"), Image.Type.Sliced, null);
            Box(xp.rectTransform, 20, 216, 400, 5, TL, 440, 260);
            var xpOld = Img(xp.transform, "Old", UI("fill_square"), Image.Type.Filled, NTRole.Warn);
            HFill(xpOld); xpOld.fillAmount = 0.35f; Stretch(xpOld.rectTransform);
            var xpNew = Img(xp.transform, "Gain", UI("fill_square"), Image.Type.Filled, NTRole.Warn, 0.45f);
            HFill(xpNew); xpNew.fillAmount = 0.7f; Stretch(xpNew.rectTransform);
            xpNew.gameObject.AddComponent<NTPulse>().minAlpha = 0.5f;

            // Rewards
            Txt(s.transform, "RewardsHead", "REWARDS", monoSemi, 8, NTRole.Muted, TextAnchor.UpperLeft, 888, 166, 200, 12);
            var rewards = new (string icon, string name, string sub, NTRole role)[]
            {
                ("rail_sniper", "RAIL SNIPER", "EPIC", NTRole.Rare), ("cred_chip", "+2,400", "CREDITS", NTRole.Warn), ("data_shard", "DATA SHARD ×3", "RARE", NTRole.Accent),
            };
            for (int i = 0; i < rewards.Length; i++)
            {
                var p = Panel(s.transform, "Reward" + i, 888, 182 + i * 60, 300, 50, false);
                var ib = Img(p, "IconBg", UI("slot_bg"), Image.Type.Sliced, null);
                Box(ib.rectTransform, 8, 7, 36, 36, TL, 300, 50);
                var fr = Img(ib.transform, "Frame", UI("slot_frame"), Image.Type.Sliced, rewards[i].role);
                Stretch(fr.rectTransform);
                var ic = Img(ib.transform, "Icon", Icon(rewards[i].icon), Image.Type.Simple, null);
                ic.preserveAspect = true; Box(ic.rectTransform, 3, 3, 30, 30, TL, 36, 36);
                Txt(p, "Name", rewards[i].name, label, 13, rewards[i].role == NTRole.Warn ? NTRole.Warn : NTRole.Text, TextAnchor.UpperLeft, 56, 9, 230, 16, TL, 300, 50);
                Txt(p, "Sub", rewards[i].sub, monoSemi, 8, rewards[i].role, TextAnchor.UpperLeft, 56, 28, 230, 12, TL, 300, 50);
            }

            MakeButton(s.transform, "REPLAY", NTButtonStyle.Secondary, 440, 560, 130, 38, ctl.RestartCheckpoint);
            var cont = MakeButton(s.transform, "CONTINUE", NTButtonStyle.Primary, 582, 560, 160, 38, ctl.QuitToMenu);
            MakeButton(s.transform, "LOADOUT", NTButtonStyle.Ghost, 754, 560, 130, 38, null).interactable = false;
            s.firstSelected = cont;
            KeyHints(s.transform, 56, 680, new[] { ("ENTER", "SELECT"), ("← →", "NAVIGATE") });
            return s;
        }

        static NTScreen BuildGameOver(Transform root)
        {
            var s = MakeScreen(root, "Screen_GameOver", false);
            s.allowBack = false;
            var bg = Img(s.transform, "Background", UI("fill_square"), Image.Type.Simple, null);
            bg.color = new Color32(0x0c, 0x02, 0x08, 0xfa);
            bg.raycastTarget = true;
            Stretch(bg.rectTransform);
            var red = Img(s.transform, "Red", UI("vignette"), Image.Type.Simple, NTRole.Danger, 0.4f);
            Stretch(red.rectTransform);
            var scan = Img(s.transform, "Scanlines", UI("scanlines"), Image.Type.Tiled, NTRole.Danger, 0.12f);
            Stretch(scan.rectTransform);

            Txt(s.transform, "Kicker", "VITAL SIGNS LOST", monoSemi, 9, NTRole.Danger, TextAnchor.UpperCenter, 340, 196, 600, 14);
            var ghost = Txt(s.transform, "TitleGhost", "FLATLINED", label, 92, NTRole.Accent, TextAnchor.UpperCenter, 236, 208, 800, 100);
            ghost.color = new Color(0.18f, 0.89f, 0.9f, 0.55f);
            ghost.GetComponent<NTThemeTarget>().alpha = 0.55f;
            var title = Txt(s.transform, "Title", "FLATLINED", label, 92, NTRole.Text, TextAnchor.UpperCenter, 240, 206, 800, 100);
            var tsh = title.gameObject.AddComponent<Shadow>(); tsh.effectColor = new Color(1f, 0.16f, 0.43f, 0.9f); tsh.effectDistance = new Vector2(3, -2);
            title.gameObject.AddComponent<NTPulse>().minAlpha = 0.85f;
            var killed = Txt(s.transform, "Killer", "Killed by  <b>HAKURO-9 ELITE</b>   ·   12m   ·   Headshot", labelSemi, 14, NTRole.Text, TextAnchor.UpperCenter, 240, 316, 800, 20);
            killed.supportRichText = true;

            var cp = Panel(s.transform, "Checkpoint", 470, 364, 340, 52, false);
            Txt(cp, "K1", "LAST CHECKPOINT", monoSemi, 7, NTRole.Muted, TextAnchor.UpperLeft, 14, 10, 150, 10, TL, 340, 52);
            Txt(cp, "V1", "STAIRWELL B", label, 13, NTRole.Text, TextAnchor.UpperLeft, 14, 24, 170, 18, TL, 340, 52);
            Txt(cp, "K2", "PROGRESS KEPT", monoSemi, 7, NTRole.Muted, TextAnchor.UpperRight, 176, 10, 150, 10, TL, 340, 52);
            Txt(cp, "V2", "4/7 INTEL", label, 13, NTRole.Warn, TextAnchor.UpperRight, 156, 24, 170, 18, TL, 340, 52);

            var retry = MakeButton(s.transform, "RETRY CHECKPOINT", NTButtonStyle.Danger, 380, 452, 220, 40, ctl.RestartCheckpoint);
            MakeButton(s.transform, "CHANGE LOADOUT", NTButtonStyle.Ghost, 612, 452, 180, 40, null).interactable = false;
            MakeButton(s.transform, "QUIT TO MENU", NTButtonStyle.Secondary, 804, 452, 150, 40, ctl.QuitToMenu);
            s.firstSelected = retry;

            var tip = Txt(s.transform, "Tip", "<color=#ffd23f>TIP</color> · Elites flinch when their shield breaks. EMP first, then shoot.", labelSemi, 13, NTRole.Text, TextAnchor.UpperCenter, 240, 640, 800, 18);
            tip.supportRichText = true;
            return s;
        }

        static NTScreen BuildConfirm(Transform root)
        {
            var s = MakeScreen(root, "Screen_Confirm", true);
            s.slideFrom = new Vector2(0, -8);
            var dim = Img(s.transform, "Dim", UI("fill_square"), Image.Type.Simple, null);
            dim.color = new Color(0f, 0f, 0.02f, 0.86f);
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            var p = Panel(s.transform, "Dialog", 410, 250, 460, 196, true);
            var edge = Img(p, "Edge", UI("fill_square"), Image.Type.Simple, NTRole.Danger);
            Box(edge.rectTransform, 0, 0, 460, 3, TL, 460, 196);
            var dlg = s.gameObject.AddComponent<NTConfirmDialog>();
            dlg.controller = ctl; dlg.screen = s;
            ctl.dialog = dlg;
            var ic = Img(p, "Icon", Icon("warning"), Image.Type.Simple, null);
            Box(ic.rectTransform, 24, 26, 28, 28, TL, 460, 196);
            dlg.title = Txt(p, "Title", "QUIT TO MENU?", label, 20, NTRole.Text, TextAnchor.UpperLeft, 64, 28, 370, 26, TL, 460, 196);
            dlg.body = Txt(p, "Body", "Progress since the last checkpoint will be lost.", labelSemi, 14, NTRole.Muted, TextAnchor.UpperLeft, 64, 64, 370, 44, TL, 460, 196);
            dlg.body.horizontalOverflow = HorizontalWrapMode.Wrap;
            var cancel = MakeButton(p, "CANCEL", NTButtonStyle.Secondary, 180, 138, 124, 36, dlg.Cancel, 460, 196);
            var ok = MakeButton(p, "QUIT", NTButtonStyle.Danger, 314, 138, 124, 36, dlg.Confirm, 460, 196);
            dlg.confirmLabel = ok.label;
            s.firstSelected = cancel;
            return s;
        }

        static GameObject BuildPlayingHints(Transform root)
        {
            var p = Panel(root, "PlayingHints", 470, 676, 340, 30, false);
            p.anchorMin = p.anchorMax = BC; p.pivot = BC; p.anchoredPosition = new Vector2(0, 14);
            float x = 14;
            foreach (var pair in new[] { ("ESC", "PAUSE"), ("K", "FLATLINE"), ("L", "COMPLETE") })
            {
                float kw = KeyCap(p, pair.Item1, x, 6, 18, 340, 30);
                Txt(p, "Hint", pair.Item2, monoSemi, 8, NTRole.Muted, TextAnchor.MiddleLeft, x + kw + 6, 6, 100, 18, TL, 340, 30);
                x += kw + 6 + pair.Item2.Length * 7 + 18;
            }
            p.sizeDelta = new Vector2(x, 30);
            return p.gameObject;
        }

        // ================================================================== controls
        static NTButton MenuItem(Transform parent, string text, string sub, float x, float y, float w, float h, UnityAction act)
        {
            var bg = Img(parent, "Item_" + text.Replace(" ", ""), UI("btn_fill"), Image.Type.Sliced, null);
            bg.raycastTarget = true;
            Box(bg.rectTransform, x, y, w, h);
            var content = Go(bg.transform, "Content");
            Stretch(content);
            var caret = Img(content, "Caret", UI("caret"), Image.Type.Simple, null);
            Box(caret.rectTransform, 10, (h - 10) / 2, 10, 10, TL, w, h);
            var t = Txt(content, "Label", text, label, 18, NTRole.Text, TextAnchor.MiddleLeft, 26, 0, w - 40, h, TL, w, h);
            Object.DestroyImmediate(t.GetComponent<NTThemeTarget>());
            Text st = null;
            if (!string.IsNullOrEmpty(sub))
            {
                st = Txt(content, "Sub", sub, monoSemi, 8, NTRole.Muted, TextAnchor.MiddleRight, w - 200, 0, 186, h, TL, w, h);
                Object.DestroyImmediate(st.GetComponent<NTThemeTarget>());
            }
            var b = bg.gameObject.AddComponent<NTButton>();
            b.style = NTButtonStyle.MenuItem;
            b.background = bg; b.label = t; b.subLabel = st; b.caret = caret; b.content = content;
            b.targetGraphic = bg;
            if (act != null) UnityEventTools.AddPersistentListener(b.onClick, act);
            b.Refresh(true);
            return b;
        }

        static NTButton MakeButton(Transform parent, string text, NTButtonStyle style, float x, float y, float w, float h, UnityAction act, float pw = W, float ph = H)
        {
            var bg = Img(parent, "Btn_" + text.Replace(" ", ""), UI("btn_fill"), Image.Type.Sliced, null);
            bg.raycastTarget = true;
            Box(bg.rectTransform, x, y, w, h, TL, pw, ph);
            var fr = Img(bg.transform, "Frame", UI("btn_frame"), Image.Type.Sliced, null);
            Stretch(fr.rectTransform);
            var t = Txt(bg.transform, "Label", text, label, 13, NTRole.Text, TextAnchor.MiddleCenter, 0, 0, w, h, TL, w, h);
            Object.DestroyImmediate(t.GetComponent<NTThemeTarget>());
            var b = bg.gameObject.AddComponent<NTButton>();
            b.style = style;
            b.background = bg; b.frame = fr; b.label = t;
            b.targetGraphic = bg;
            if (act != null) UnityEventTools.AddPersistentListener(b.onClick, act);
            b.Refresh(true);
            return b;
        }

        const float RowW = 700f, RowH = 34f, PageH = 480f;

        static RectTransform Page(Transform parent, string name)
        {
            var p = Go(parent, name);
            Box(p, 56, 128, RowW, PageH);
            return p;
        }

        static void Section(RectTransform page, string text, ref float y)
        {
            y += y > 0 ? 12 : 0;
            Txt(page, "Section_" + text, text, monoSemi, 8, NTRole.Muted, TextAnchor.LowerLeft, 2, y, 300, 14, TL, RowW, PageH);
            y += 18;
        }

        static NTOption Row(RectTransform page, ref float y, string key, string title, string desc, NTOptionKind kind,
            string[] opts = null, int idx = 0, bool on = false, float min = 0, float max = 100, float step = 5, float val = 50,
            string fmt = "{0}", string maxLabel = "")
        {
            var bg = Img(page, "Row_" + key, UI("fill_square"), Image.Type.Simple, null);
            bg.raycastTarget = true;
            Box(bg.rectTransform, 0, y, RowW, RowH, TL, RowW, PageH);
            y += RowH + 3;
            var o = bg.gameObject.AddComponent<NTOption>();
            o.key = key; o.title = title; o.description = desc; o.kind = kind;
            o.rowBackground = bg;
            o.targetGraphic = bg;
            var bar = Img(bg.transform, "FocusBar", UI("fill_square"), Image.Type.Simple, null);
            Box(bar.rectTransform, 0, 0, 3, RowH, TL, RowW, RowH);
            o.focusBar = bar;
            o.label = Plain(Txt(bg.transform, "Label", title, labelSemi, 14, NTRole.Text, TextAnchor.MiddleLeft, 16, 0, 320, RowH, TL, RowW, RowH));

            switch (kind)
            {
                case NTOptionKind.Switch:
                    {
                        o.isOn = on;
                        var tr = Img(bg.transform, "Track", UI("btn_fill"), Image.Type.Sliced, null);
                        Box(tr.rectTransform, RowW - 60, 8, 44, 18, TL, RowW, RowH);
                        tr.pixelsPerUnitMultiplier = 2f;
                        var kn = Img(tr.transform, "Knob", UI("fill_square"), Image.Type.Simple, null);
                        kn.rectTransform.anchorMin = kn.rectTransform.anchorMax = new Vector2(0, 0.5f);
                        kn.rectTransform.pivot = new Vector2(0, 0.5f);
                        kn.rectTransform.sizeDelta = new Vector2(14, 12);
                        kn.rectTransform.anchoredPosition = new Vector2(3, 0);
                        o.switchTrack = tr; o.switchKnob = kn.rectTransform; o.switchKnobImage = kn;
                        o.valueText = Plain(Txt(bg.transform, "Value", "", monoSemi, 9, NTRole.Text, TextAnchor.MiddleRight, RowW - 140, 0, 70, RowH, TL, RowW, RowH));
                        break;
                    }
                case NTOptionKind.Slider:
                    {
                        o.min = min; o.max = max; o.step = step; o.value = val; o.format = fmt; o.maxLabel = maxLabel;
                        var tr = Img(bg.transform, "Track", UI("bar_bg"), Image.Type.Sliced, null);
                        tr.raycastTarget = true;
                        Box(tr.rectTransform, RowW - 280, 11, 180, 12, TL, RowW, RowH);
                        tr.gameObject.AddComponent<NTOptionTrack>().option = o;
                        var line = Img(tr.transform, "Line", UI("fill_square"), Image.Type.Simple, NTRole.Muted, 0.35f);
                        line.rectTransform.anchorMin = new Vector2(0, 0.5f); line.rectTransform.anchorMax = new Vector2(1, 0.5f);
                        line.rectTransform.sizeDelta = new Vector2(0, 3); line.rectTransform.anchoredPosition = Vector2.zero;
                        var fill = Img(line.transform, "Fill", UI("fill_square"), Image.Type.Filled, null);
                        HFill(fill); Stretch(fill.rectTransform);
                        var tr0 = tr.GetComponent<Image>(); tr0.color = new Color(0, 0, 0, 0);
                        var hd = Img(tr.transform, "Handle", UI("fill_square"), Image.Type.Simple, null);
                        hd.rectTransform.anchorMin = hd.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        hd.rectTransform.pivot = MC; hd.rectTransform.sizeDelta = new Vector2(5, 14); hd.rectTransform.anchoredPosition = Vector2.zero;
                        o.sliderFill = fill; o.sliderHandle = hd.rectTransform; o.sliderHandleImage = hd;
                        o.valueText = Plain(Txt(bg.transform, "Value", "", monoSemi, 10, NTRole.Text, TextAnchor.MiddleRight, RowW - 90, 0, 74, RowH, TL, RowW, RowH));
                        break;
                    }
                case NTOptionKind.Selector:
                    {
                        o.options = opts; o.index = idx;
                        float x0 = RowW - 220;
                        var l = Img(bg.transform, "Prev", UI("chevron_left"), Image.Type.Simple, null);
                        l.raycastTarget = true; Box(l.rectTransform, x0, 9, 16, 16, TL, RowW, RowH);
                        var lh = l.gameObject.AddComponent<NTOptionHit>(); lh.option = o; lh.delta = -1;
                        var r = Img(bg.transform, "Next", UI("chevron_right"), Image.Type.Simple, null);
                        r.raycastTarget = true; Box(r.rectTransform, RowW - 32, 9, 16, 16, TL, RowW, RowH);
                        var rh = r.gameObject.AddComponent<NTOptionHit>(); rh.option = o; rh.delta = 1;
                        o.arrowLeft = l; o.arrowRight = r;
                        o.valueText = Plain(Txt(bg.transform, "Value", "", label, 12, NTRole.Text, TextAnchor.MiddleCenter, x0 + 16, 0, RowW - 32 - x0 - 16, RowH, TL, RowW, RowH));
                        break;
                    }
                case NTOptionKind.Segmented:
                    {
                        o.options = opts; o.index = idx;
                        float total = 0;
                        var widths = new float[opts.Length];
                        for (int i = 0; i < opts.Length; i++) { widths[i] = 18 + opts[i].Length * 7.4f; total += widths[i] + 2; }
                        float x = RowW - 14 - total;
                        var bgs = new Image[opts.Length];
                        var lbs = new Text[opts.Length];
                        for (int i = 0; i < opts.Length; i++)
                        {
                            var sg = Img(bg.transform, "Seg_" + opts[i], UI("fill_square"), Image.Type.Simple, null);
                            sg.raycastTarget = true;
                            Box(sg.rectTransform, x, 7, widths[i], 20, TL, RowW, RowH);
                            var hit = sg.gameObject.AddComponent<NTOptionHit>(); hit.option = o; hit.setIndex = i;
                            lbs[i] = Plain(Txt(sg.transform, "Label", opts[i], monoSemi, 8, NTRole.Text, TextAnchor.MiddleCenter, 0, 0, widths[i], 20, TL, widths[i], 20));
                            bgs[i] = sg;
                            x += widths[i] + 2;
                        }
                        o.segmentBackgrounds = bgs; o.segmentLabels = lbs;
                        break;
                    }
            }
            o.Refresh(true);
            return o;
        }

        static void BuildControlPrefabs(NTTheme theme)
        {
            string dir = Root + "Prefabs/Controls";
            EnsureFolder(Root + "Prefabs");
            EnsureFolder(dir);
            var tmp = new GameObject("NT_ControlTemp", typeof(RectTransform), typeof(Canvas));
            tmp.AddComponent<NTThemeProvider>().theme = theme;
            var t = tmp.transform;
            var made = new List<GameObject>
            {
                MakeButton(t, "PRIMARY", NTButtonStyle.Primary, 0, 0, 160, 38, null).gameObject,
                MakeButton(t, "SECONDARY", NTButtonStyle.Secondary, 0, 0, 160, 38, null).gameObject,
                MakeButton(t, "DANGER", NTButtonStyle.Danger, 0, 0, 160, 38, null).gameObject,
                MakeButton(t, "GHOST", NTButtonStyle.Ghost, 0, 0, 160, 38, null).gameObject,
                MenuItem(t, "MENU ITEM", "SUB LABEL", 0, 0, 380, 38, null).gameObject,
            };
            string[] names = { "NT_Button_Primary", "NT_Button_Secondary", "NT_Button_Danger", "NT_Button_Ghost", "NT_MenuItem" };
            var page = Go(t, "Page");
            float y = 0;
            made.Add(Row(page, ref y, "switch", "Switch option", "", NTOptionKind.Switch, on: true).gameObject);
            made.Add(Row(page, ref y, "slider", "Slider option", "", NTOptionKind.Slider, min: 0, max: 100, step: 5, val: 60, fmt: "{0}%").gameObject);
            made.Add(Row(page, ref y, "selector", "Selector option", "", NTOptionKind.Selector, opts: new[] { "LOW", "MEDIUM", "HIGH" }, idx: 1).gameObject);
            made.Add(Row(page, ref y, "segmented", "Segmented option", "", NTOptionKind.Segmented, opts: new[] { "OFF", "ON", "AUTO" }, idx: 1).gameObject);
            var all = new List<string>(names) { "NT_Option_Switch", "NT_Option_Slider", "NT_Option_Selector", "NT_Option_Segmented" };
            for (int i = 0; i < made.Count; i++)
            {
                var rt = (RectTransform)made[i].transform;
                rt.anchoredPosition = Vector2.zero;
                PrefabUtility.SaveAsPrefabAsset(made[i], dir + "/" + all[i] + ".prefab");
            }
            Object.DestroyImmediate(tmp);
            AssetDatabase.SaveAssets();
        }

        // ================================================================== layout helpers
        static NTScreen MakeScreen(Transform parent, string name, bool overlay)
        {
            var rt = Go(parent, name);
            Stretch(rt);
            rt.gameObject.AddComponent<CanvasGroup>();
            var s = rt.gameObject.AddComponent<NTScreen>();
            s.overlay = overlay;
            return s;
        }

        static void Backdrop(Transform parent, float shade)
        {
            var b = Img(parent, "Backdrop", UI("backdrop_city"), Image.Type.Simple, null);
            b.raycastTarget = true;
            Stretch(b.rectTransform);
            Shade(parent, shade);
        }

        static void Shade(Transform parent, float alpha)
        {
            var g = Img(parent, "Shade", UI("grad_h"), Image.Type.Simple, null);
            g.color = new Color(0.01f, 0.015f, 0.03f, alpha);
            g.rectTransform.anchorMin = new Vector2(0, 0); g.rectTransform.anchorMax = new Vector2(0, 1);
            g.rectTransform.pivot = new Vector2(0, 0.5f);
            g.rectTransform.sizeDelta = new Vector2(820, 0);
            g.rectTransform.anchoredPosition = Vector2.zero;
        }

        static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, bool brackets, float pw = W, float ph = H)
        {
            var bg = Img(parent, name, UI("panel_bg"), Image.Type.Sliced, null);
            Box(bg.rectTransform, x, y, w, h, TL, pw, ph);
            if (brackets)
            {
                var br = Img(bg.transform, "Brackets", UI("panel_brackets"), Image.Type.Sliced, NTRole.Accent, 0.8f);
                Stretch(br.rectTransform);
            }
            return bg.rectTransform;
        }

        static void KeyHints(Transform parent, float x, float y, (string, string)[] hints)
        {
            foreach (var h in hints)
            {
                float kw = KeyCap(parent, h.Item1, x, y - 9, 18);
                Txt(parent, "Hint_" + h.Item2, h.Item2, monoSemi, 8, NTRole.Muted, TextAnchor.MiddleLeft, x + kw + 6, y - 9, 120, 18);
                x += kw + 6 + h.Item2.Length * 7 + 18;
            }
        }

        static float KeyCap(Transform parent, string key, float x, float y, float h, float pw = W, float ph = H)
        {
            float w = Mathf.Max(h, 10 + key.Length * 7);
            var k = Img(parent, "Key_" + key, UI("keycap"), Image.Type.Sliced, null);
            k.pixelsPerUnitMultiplier = 2f;
            Box(k.rectTransform, x, y, w, h, TL, pw, ph);
            Txt(k.transform, "Label", key, monoSemi, 8, NTRole.Text, TextAnchor.MiddleCenter, 0, -1, w, h, TL, w, h);
            return w;
        }

        static bool LoadAssets()
        {
            mono = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/MartianMono-ExtraBold.ttf");
            monoSemi = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/MartianMono-SemiBold.ttf");
            label = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/ChakraPetch-Bold.ttf");
            labelSemi = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/ChakraPetch-SemiBold.ttf");
            if (UI("btn_fill") == null || UI("backdrop_city") == null)
            {
                EditorUtility.DisplayDialog("Neon Tactical", "Menu sprites not found under " + Root + "Sprites/UI. Re-import the v0.3 package.", "OK");
                return false;
            }
            return true;
        }

        static NTTheme Theme(string n) { return AssetDatabase.LoadAssetAtPath<NTTheme>(Root + "Themes/" + n + ".asset"); }
        static Sprite UI(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/UI/" + n + ".png"); }
        static Sprite Icon(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/Icons/Color/" + n + ".png"); }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
        }

        static RectTransform Go(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Image.Type type, NTRole? role, float alpha = 1f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = type;
            img.raycastTarget = false;
            if (role.HasValue)
            {
                var t = go.AddComponent<NTThemeTarget>();
                t.role = role.Value;
                t.alpha = alpha;
            }
            else if (alpha < 1f)
            {
                var c = img.color; c.a = alpha; img.color = c;
            }
            return img;
        }

        static Text Txt(Transform parent, string name, string text, Font font, int size, NTRole role, TextAnchor align,
            float x, float y, float w, float h, Vector2? anchor = null, float pw = W, float ph = H)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = text;
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            go.AddComponent<NTThemeTarget>().role = role;
            Box(t.rectTransform, x, y, w, h, anchor ?? TL, pw, ph);
            return t;
        }

        static Text Plain(Text t)
        {
            var tt = t.GetComponent<NTThemeTarget>();
            if (tt != null) Object.DestroyImmediate(tt);
            return t;
        }

        /// <summary>Place by design coordinates: (x, y) is the top-left corner in a pw × ph parent, measured from its top-left.</summary>
        static void Box(RectTransform rt, float x, float y, float w, float h, Vector2? anchor = null, float pw = W, float ph = H)
        {
            var a = anchor ?? TL;
            rt.anchorMin = rt.anchorMax = a;
            rt.pivot = TL;
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x - a.x * pw, (ph - y) - a.y * ph);
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static void HFill(Image img)
        {
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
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
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }
    }
}
