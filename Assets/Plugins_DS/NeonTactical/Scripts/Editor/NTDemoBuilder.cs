using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical.EditorTools
{
    /// <summary>
    /// Tools > Neon Tactical > Build Demo HUD
    /// Builds the FPS demo HUD from the kit's sprites into the open scene and saves it as a prefab.
    /// </summary>
    public static class NTDemoBuilder
    {
        const string Root = "Assets/NeonTactical/";
        static Font mono, monoSemi, label;

        [MenuItem("Tools/Neon Tactical/Build Demo HUD")]
        public static void Build()
        {
            mono = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/MartianMono-ExtraBold.ttf");
            monoSemi = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/MartianMono-SemiBold.ttf");
            label = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/ChakraPetch-Bold.ttf");
            var cyan = AssetDatabase.LoadAssetAtPath<NTTheme>(Root + "Themes/NT_Cyan.asset");
            var amber = AssetDatabase.LoadAssetAtPath<NTTheme>(Root + "Themes/NT_Amber.asset");
            var synth = AssetDatabase.LoadAssetAtPath<NTTheme>(Root + "Themes/NT_Synthwave.asset");
            if (UISprite("panel_bg") == null)
            {
                EditorUtility.DisplayDialog("Neon Tactical", "Sprites not found under " + Root + "Sprites. Re-import the package.", "OK");
                return;
            }

            // Replace an earlier demo instead of stacking a second one
            var old = GameObject.Find("NT_DemoHUD");
            if (old != null) Undo.DestroyObjectImmediate(old);

            // Canvas
            var canvasGO = new GameObject("NT_DemoHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            var provider = canvasGO.AddComponent<NTThemeProvider>();
            provider.theme = cyan;
            var root = canvasGO.transform;

            // Full-screen vignette (damage / low health)
            var vig = Img(root, "DamageVignette", UISprite("vignette"), Image.Type.Simple, NTRole.Danger, 0f);
            Stretch(vig.rectTransform);
            vig.raycastTarget = false;

            // Crosshair, hit marker, reload ring
            var cross = Img(root, "Crosshair", UISprite("crosshair"), Image.Type.Simple, NTRole.Accent);
            Place(cross.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            var hitm = Img(root, "Hitmarker", UISprite("hitmarker"), Image.Type.Simple, NTRole.Danger, 0f);
            Place(hitm.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            var ring = Img(root, "ReloadRing", UISprite("ring"), Image.Type.Filled, NTRole.Accent);
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            var emptyPrompt = new GameObject("EmptyPrompt", typeof(RectTransform)).GetComponent<RectTransform>();
            emptyPrompt.SetParent(root, false);
            Place(emptyPrompt, new Vector2(0.5f, 0.5f), new Vector2(0, -64), new Vector2(160, 24));
            var epKey = Img(emptyPrompt, "Key", UISprite("keycap"), Image.Type.Sliced, NTRole.Danger);
            Place(epKey.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(24, 24));
            Txt(epKey.transform, "R", "R", label, 13, NTRole.Danger, TextAnchor.MiddleCenter, true);
            var epText = Txt(emptyPrompt, "Label", "RELOAD", label, 14, NTRole.Danger, TextAnchor.MiddleLeft, false);
            Place(epText.rectTransform, new Vector2(0, 0.5f), new Vector2(104, 0), new Vector2(120, 24));

            // Minimap (top-left): grid, roads, range rings, radar sweep, blips, labels
            BuildMinimap(root);

            // Vitals panel (bottom-left)
            var vit = Panel(root, "Vitals", new Vector2(0, 0), new Vector2(24, 24), new Vector2(384, 150));
            Txt(vit, "Caption", "VITALS // K-7 CHASSIS", monoSemi, 9, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(46, -12), new Vector2(240, 14));
            var hz = Img(vit, "Hazard", UISprite("hazard_stripe"), Image.Type.Tiled, null);
            Anchor(hz.rectTransform, new Vector2(0, 1), new Vector2(14, -14), new Vector2(26, 6));
            var hpText = Txt(vit, "HealthValue", "084", mono, 50, NTRole.Text, TextAnchor.LowerLeft, false, new Vector2(12, -30), new Vector2(150, 56));
            hpText.supportRichText = true;

            var barBg = Img(vit, "HealthBar", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(barBg.rectTransform, new Vector2(0, 1), new Vector2(150, -58), new Vector2(218, 14));
            var chip = Img(barBg.transform, "Chip", UISprite("fill_square"), Image.Type.Filled, null);
            chip.color = new Color32(0xff, 0x9a, 0xb8, 0xff);
            HFill(chip); Stretch(chip.rectTransform);
            var fill = Img(barBg.transform, "Fill", UISprite("fill_square"), Image.Type.Filled, null);
            HFill(fill); Stretch(fill.rectTransform);
            var os = Img(barBg.transform, "Overshield", UISprite("bar_hatch"), Image.Type.Filled, NTRole.Accent, 0.8f);
            HFill(os); Stretch(os.rectTransform);
            var seg = Img(barBg.transform, "Segments", UISprite("bar_segments"), Image.Type.Tiled, null);
            Stretch(seg.rectTransform);

            var armBg = Img(vit, "ArmorBar", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(armBg.rectTransform, new Vector2(0, 1), new Vector2(150, -80), new Vector2(218, 5));
            var armFill = Img(armBg.transform, "Fill", UISprite("fill_square"), Image.Type.Filled, NTRole.Accent);
            HFill(armFill); armFill.fillAmount = 0.6f; Stretch(armFill.rectTransform);

            var health = vit.gameObject.AddComponent<NTHealthBar>();
            health.fill = fill; health.chip = chip; health.overshield = os; health.valueText = hpText;

            string[] icons = { "phase_dash", "optic_cloak", "overclock" };
            string[] keys = { "Q", "E", "F" };
            float[] cds = { 3f, 8f, 12f };
            var slots = new NTCooldownSlot[3];
            for (int i = 0; i < 3; i++)
                slots[i] = Slot(vit, icons[i], keys[i], cds[i], new Vector2(14 + i * 64, -92));

            // Weapon panel (bottom-right)
            var wep = Panel(root, "Weapon", new Vector2(1, 0), new Vector2(-24, 24), new Vector2(384, 150));
            Txt(wep, "Caption", "PRIMARY // SLOT 1", monoSemi, 9, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(14, -12), new Vector2(240, 14));
            var gun = Img(wep, "WeaponIcon", IconSprite("pulse_rifle"), Image.Type.Simple, null);
            gun.preserveAspect = true;
            Anchor(gun.rectTransform, new Vector2(0, 1), new Vector2(8, -22), new Vector2(110, 110));
            Txt(wep, "WeaponName", "KR-9 PULSE CARBINE", label, 13, NTRole.Text, TextAnchor.UpperLeft, false, new Vector2(14, -118), new Vector2(200, 18));
            var ammoText = Txt(wep, "Ammo", "24", mono, 58, NTRole.Text, TextAnchor.LowerRight, false, new Vector2(-70, -24), new Vector2(150, 64), true);
            ammoText.supportRichText = true;
            var reserveText = Txt(wep, "Reserve", "/180", monoSemi, 16, NTRole.Muted, TextAnchor.LowerRight, false, new Vector2(-14, -60), new Vector2(60, 24), true);
            var magBg = Img(wep, "Mag", UISprite("bar_bg"), Image.Type.Sliced, null);
            Anchor(magBg.rectTransform, new Vector2(1, 1), new Vector2(-14, -98), new Vector2(180, 10), true);
            var magFill = Img(magBg.transform, "Fill", UISprite("fill_square"), Image.Type.Filled, NTRole.Accent);
            HFill(magFill); Stretch(magFill.rectTransform);
            var magSeg = Img(magBg.transform, "Segments", UISprite("bar_segments"), Image.Type.Tiled, null);
            Stretch(magSeg.rectTransform);
            var ammo = wep.gameObject.AddComponent<NTAmmoCounter>();
            ammo.ammoText = ammoText; ammo.reserveText = reserveText; ammo.magFill = magFill;
            ammo.reloadRing = ring; ammo.crosshair = cross.gameObject; ammo.emptyPrompt = emptyPrompt.gameObject;

            // Toast (top-centre)
            var toast = Img(root, "Toast", UISprite("toast_bg"), Image.Type.Sliced, null);
            Place(toast.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(280, 48));
            var edge = Img(toast.transform, "Edge", UISprite("edge_bar"), Image.Type.Sliced, NTRole.Warn);
            edge.rectTransform.anchorMin = new Vector2(0, 0); edge.rectTransform.anchorMax = new Vector2(0, 1);
            edge.rectTransform.pivot = new Vector2(0, 0.5f); edge.rectTransform.sizeDelta = new Vector2(3, 0); edge.rectTransform.anchoredPosition = Vector2.zero;
            Txt(toast.transform, "Kicker", "OBJECTIVE UPDATED", monoSemi, 9, NTRole.Warn, TextAnchor.UpperLeft, false, new Vector2(16, -8), new Vector2(250, 14));
            Txt(toast.transform, "Title", "Reach the rooftop VTOL", label, 15, NTRole.Text, TextAnchor.UpperLeft, false, new Vector2(16, -22), new Vector2(250, 20));

            // Demo driver
            var driver = canvasGO.AddComponent<NTDemoDriver>();
            driver.health = health; driver.ammo = ammo; driver.abilities = slots;
            driver.hitmarker = hitm; driver.damageVignette = vig; driver.themeProvider = provider;
            driver.themes = new[] { cyan, amber, synth };
            driver.themeCycle = 0f;

            BuildControls(root, driver);
            EnsureEventSystem();

            provider.Apply();
            Undo.RegisterCreatedObjectUndo(canvasGO, "Build Neon Tactical Demo HUD");
            Selection.activeObject = canvasGO;

            if (!AssetDatabase.IsValidFolder(Root + "Prefabs"))
                AssetDatabase.CreateFolder("Assets/NeonTactical", "Prefabs");
            PrefabUtility.SaveAsPrefabAssetAndConnect(canvasGO, Root + "Prefabs/NT_DemoHUD.prefab", InteractionMode.UserAction);
            Debug.Log("Neon Tactical: demo HUD built and saved to " + Root + "Prefabs/NT_DemoHUD.prefab. Press Play to watch it cycle through its states.");
        }

        // ------------------------------------------------------------ helpers
        static Sprite UISprite(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/UI/" + n + ".png"); }
        static Sprite IconSprite(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/Icons/Color/" + n + ".png"); }

        static Image Img(Transform parent, string name, Sprite sprite, Image.Type type, NTRole? role, float alpha = 1f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = type;
            img.raycastTarget = false;
            if (type == Image.Type.Tiled || type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 1f;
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

        static Text Txt(Transform parent, string name, string text, Font font, int size, NTRole role, TextAnchor align, bool fill,
            Vector2? pos = null, Vector2? sizeDelta = null, bool fromRight = false)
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
            if (fill) Stretch(t.rectTransform);
            else if (pos.HasValue) Anchor(t.rectTransform, fromRight ? new Vector2(1, 1) : new Vector2(0, 1), pos.Value, sizeDelta ?? new Vector2(200, 20), fromRight);
            return t;
        }

        static RectTransform Panel(Transform parent, string name, Vector2 corner, Vector2 offset, Vector2 size)
        {
            var bg = Img(parent, name, UISprite("panel_bg"), Image.Type.Sliced, null);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = corner;
            rt.pivot = corner;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
            var br = Img(rt, "Brackets", UISprite("panel_brackets"), Image.Type.Sliced, NTRole.Accent);
            Stretch(br.rectTransform);
            return rt;
        }

        static NTCooldownSlot Slot(Transform parent, string icon, string key, float cd, Vector2 pos)
        {
            var bg = Img(parent, "Ability_" + key, UISprite("slot_bg"), Image.Type.Sliced, null);
            Anchor(bg.rectTransform, new Vector2(0, 1), pos, new Vector2(52, 52));
            var frame = Img(bg.transform, "Frame", UISprite("slot_frame"), Image.Type.Sliced, NTRole.Accent);
            Stretch(frame.rectTransform);
            var ic = Img(bg.transform, "Icon", IconSprite(icon), Image.Type.Simple, null);
            ic.preserveAspect = true;
            Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            var mask = Img(bg.transform, "CooldownMask", UISprite("fill_square"), Image.Type.Filled, null);
            mask.color = new Color(0.01f, 0.02f, 0.04f, 0.86f);
            mask.fillMethod = Image.FillMethod.Radial360;
            mask.fillOrigin = (int)Image.Origin360.Top;
            mask.fillClockwise = false;
            Stretch(mask.rectTransform);
            var timer = Txt(bg.transform, "Timer", "", mono, 16, NTRole.Text, TextAnchor.MiddleCenter, true);
            var sh = timer.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            var k = Img(bg.transform, "Key", UISprite("keycap"), Image.Type.Sliced, null);
            k.rectTransform.anchorMin = k.rectTransform.anchorMax = new Vector2(0, 0);
            k.rectTransform.pivot = new Vector2(0, 0);
            k.rectTransform.anchoredPosition = new Vector2(-5, -7);
            k.rectTransform.sizeDelta = new Vector2(18, 18);
            Txt(k.transform, "Label", key, label, 11, NTRole.Text, TextAnchor.MiddleCenter, true);
            var slot = bg.gameObject.AddComponent<NTCooldownSlot>();
            slot.icon = ic; slot.frame = frame; slot.cooldownMask = mask; slot.timerText = timer; slot.cooldown = cd;
            slot.coolingIconColor = new Color32(0x3a, 0x4b, 0x5b, 0xff);
            return slot;
        }

        static void BuildMinimap(Transform root)
        {
            var mm = Img(root, "Minimap", UISprite("panel_bg"), Image.Type.Sliced, null);
            Anchor(mm.rectTransform, new Vector2(0, 1), new Vector2(24, -24), new Vector2(184, 184));

            var view = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            view.SetParent(mm.transform, false);
            Stretch(view); view.offsetMin = new Vector2(4, 4); view.offsetMax = new Vector2(-4, -4);

            var grid = Img(view, "Grid", UISprite("minimap_grid"), Image.Type.Tiled, null);
            Stretch(grid.rectTransform);

            // Streets: a few rotated bars suggest a city block layout
            Road(view, new Vector2(-30, 10), new Vector2(10, 200), 0f);
            Road(view, new Vector2(10, 40), new Vector2(200, 9), 0f);
            Road(view, new Vector2(40, -30), new Vector2(7, 160), 35f);
            Road(view, new Vector2(-10, -50), new Vector2(160, 6), 0f);

            var zone = Img(view, "ObjectiveZone", UISprite("fill_square"), Image.Type.Simple, NTRole.Warn, 0.12f);
            Place(zone.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(52, -40), new Vector2(40, 32));

            var r1 = Img(view, "RangeRing_Near", UISprite("ring"), Image.Type.Simple, NTRole.Accent, 0.22f);
            Place(r1.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            var r2 = Img(view, "RangeRing_Far", UISprite("ring"), Image.Type.Simple, NTRole.Accent, 0.14f);
            Place(r2.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 140));

            var sweep = Img(view, "Sweep", UISprite("minimap_sweep"), Image.Type.Simple, NTRole.Accent, 0.55f);
            Place(sweep.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 240));
            sweep.gameObject.AddComponent<NTSpin>().speed = -90f;

            Blip(view, new Vector2(54, 34), 0f);
            Blip(view, new Vector2(30, 66), 0.4f);
            Blip(view, new Vector2(-58, -20), 0.8f);

            var obj = Img(view, "Objective", UISprite("diamond"), Image.Type.Simple, NTRole.Warn);
            Place(obj.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(52, -40), new Vector2(12, 12));

            var player = Img(view, "Player", UISprite("player_arrow"), Image.Type.Simple, NTRole.Accent);
            Place(player.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));

            var frame = Img(mm.transform, "Frame", UISprite("panel_brackets"), Image.Type.Sliced, NTRole.Accent);
            Stretch(frame.rectTransform);
            Txt(mm.transform, "North", "N", monoSemi, 10, NTRole.Accent, TextAnchor.UpperCenter, false, new Vector2(0, -6), new Vector2(20, 14));
            var n = mm.transform.Find("North").GetComponent<RectTransform>();
            n.anchorMin = n.anchorMax = new Vector2(0.5f, 1); n.pivot = new Vector2(0.5f, 1); n.anchoredPosition = new Vector2(0, -6);
            var lbl = Txt(mm.transform, "Sector", "SEC-7 · KAGURA", monoSemi, 8, NTRole.Muted, TextAnchor.LowerLeft, false, new Vector2(10, -164), new Vector2(160, 14));
            lbl.raycastTarget = false;
        }

        static void Road(Transform parent, Vector2 pos, Vector2 size, float angle)
        {
            var r = Img(parent, "Street", UISprite("fill_square"), Image.Type.Simple, null);
            r.color = new Color32(0x1e, 0x3a, 0x4a, 0xff);
            Place(r.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
            r.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
        }

        static void Blip(Transform parent, Vector2 pos, float phase)
        {
            var b = Img(parent, "Enemy", UISprite("diamond"), Image.Type.Simple, NTRole.Danger);
            Place(b.rectTransform, new Vector2(0.5f, 0.5f), pos, new Vector2(10, 10));
            var p = b.gameObject.AddComponent<NTPulse>();
            p.period = 1.1f; p.minAlpha = 0.25f; p.phase = phase;
        }

        static void BuildControls(Transform root, NTDemoDriver driver)
        {
            var panel = Img(root, "DemoControls", UISprite("panel_bg"), Image.Type.Sliced, null);
            Anchor(panel.rectTransform, new Vector2(1, 1), new Vector2(-24, -24), new Vector2(236, 186), true);
            var br = Img(panel.transform, "Brackets", UISprite("panel_brackets"), Image.Type.Sliced, NTRole.Accent, 0.6f);
            Stretch(br.rectTransform);
            Txt(panel.transform, "Title", "DEMO CONTROLS", monoSemi, 9, NTRole.Muted, TextAnchor.UpperLeft, false, new Vector2(14, -12), new Vector2(200, 14));

            var actions = new (string label, UnityAction act)[]
            {
                ("DAMAGE", driver.DoDamage), ("HEAL", driver.DoHeal),
                ("SHIELD", driver.DoShield), ("FIRE", driver.DoFire),
                ("RELOAD", driver.DoReload), ("ABILITIES", driver.DoAbilities),
                ("THEME", driver.NextTheme), ("AUTO", driver.ToggleAuto),
            };
            for (int i = 0; i < actions.Length; i++)
            {
                var pos = new Vector2(14 + (i % 2) * 106, -32 - (i / 2) * 36);
                var t = Btn(panel.transform, actions[i].label, pos, new Vector2(100, 30), actions[i].act);
                if (actions[i].label == "AUTO") driver.autoLabel = t;
                if (actions[i].label == "THEME") driver.themeLabel = t;
            }
        }

        static Text Btn(Transform parent, string label, Vector2 pos, Vector2 size, UnityAction action)
        {
            var bg = Img(parent, "Btn_" + label, UISprite("slot_bg"), Image.Type.Sliced, null);
            bg.raycastTarget = true;
            Anchor(bg.rectTransform, new Vector2(0, 1), pos, size);
            var fr = Img(bg.transform, "Frame", UISprite("slot_frame"), Image.Type.Sliced, NTRole.Accent, 0.7f);
            Stretch(fr.rectTransform);
            var t = Txt(bg.transform, "Label", label, monoSemi, 10, NTRole.Text, TextAnchor.MiddleCenter, true);
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var cb = b.colors;
            cb.highlightedColor = new Color(0.55f, 0.95f, 1f, 1f);
            cb.pressedColor = new Color(0.3f, 0.8f, 0.85f, 1f);
            b.colors = cb;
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
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        static void HFill(Image img)
        {
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, bool fromRight = false)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(fromRight ? 1 : anchor.x, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
