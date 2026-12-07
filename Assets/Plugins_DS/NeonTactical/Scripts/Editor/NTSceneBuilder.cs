using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonTactical.EditorTools
{
    /// <summary>Creates the kit's two demo scenes: the playable menu + HUD demo and the icon gallery.</summary>
    public static class NTSceneBuilder
    {
        const string Root = "Assets/NeonTactical/";
        const string DemoDir = Root + "Demo";

        [MenuItem("Tools/Neon Tactical/Create Demo Scene", false, 0)]
        public static void CreateDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera();

            // Backdrop behind the HUD, so the demo reads as a game without a 3D level.
            var bd = Canvas("NT_DemoBackdrop", -10);
            var img = Child<Image>(bd.transform, "City");
            img.sprite = Sprite("UI", "backdrop_city");
            img.raycastTarget = false;
            Stretch(img.rectTransform);
            var scan = Child<Image>(bd.transform, "Scanlines");
            scan.sprite = Sprite("UI", "scanlines");
            scan.type = Image.Type.Tiled;
            scan.color = new Color(0.18f, 0.89f, 0.9f, 0.035f);
            scan.raycastTarget = false;
            Stretch(scan.rectTransform);

            NTMenuBuilder.Build();
            Save(scene, DemoDir + "/NT_Demo.unity");
        }

        [MenuItem("Tools/Neon Tactical/Create Icon Gallery Scene", false, 1)]
        public static void CreateIconGallery()
        {
            var index = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Sprites/Icons/icon_index.txt");
            if (index == null) { EditorUtility.DisplayDialog("Neon Tactical", "icon_index.txt not found under Sprites/Icons.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera();

            var label = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/ChakraPetch-Bold.ttf");
            var mono = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/MartianMono-SemiBold.ttf");
            var canvas = Canvas("NT_IconGallery", 0);
            canvas.gameObject.AddComponent<NTThemeProvider>().theme = AssetDatabase.LoadAssetAtPath<NTTheme>(Root + "Themes/NT_Cyan.asset");
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var bg = Child<Image>(canvas.transform, "Background");
            bg.sprite = Sprite("UI", "fill_square");
            bg.color = new Color32(0x05, 0x08, 0x10, 0xff);
            Stretch(bg.rectTransform);
            var grid = Child<Image>(canvas.transform, "Grid");
            grid.sprite = Sprite("UI", "minimap_grid"); grid.type = Image.Type.Tiled; grid.color = new Color(1, 1, 1, 0.3f); grid.raycastTarget = false;
            Stretch(grid.rectTransform);

            // Header
            var kicker = Text(canvas.transform, "Kicker", "NEON TACTICAL · ICON SET", mono, 10, NTRole.Accent);
            Place(kicker.rectTransform, 40, 26, 600, 16);
            var title = Text(canvas.transform, "Title", "", label, 30, NTRole.Text);
            Place(title.rectTransform, 38, 40, 700, 40);
            var modeText = Text(canvas.transform, "Mode", "COLOUR", mono, 10, NTRole.Muted);
            modeText.alignment = TextAnchor.MiddleRight;
            Place(modeText.rectTransform, 780, 52, 200, 20);

            // Scroll view
            var view = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
            view.SetParent(canvas.transform, false);
            view.anchorMin = new Vector2(0, 0); view.anchorMax = new Vector2(1, 1);
            view.offsetMin = new Vector2(40, 24); view.offsetMax = new Vector2(-40, -96);
            view.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = new Vector2(0, 0);
            var vl = content.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 8; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.GetComponent<ScrollRect>();
            sr.content = content; sr.horizontal = false; sr.scrollSensitivity = 40; sr.movementType = ScrollRect.MovementType.Clamped;

            var icons = new List<Image>();
            var colors = new List<Sprite>();
            var monos = new List<Sprite>();
            string current = null;
            RectTransform gridRt = null;
            int count = 0;
            foreach (var raw in index.text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var parts = line.Split('|');
                if (parts.Length < 3) continue;
                if (parts[0] != current)
                {
                    current = parts[0];
                    var head = Text(content, "Section_" + current, current.ToUpperInvariant(), mono, 10, NTRole.Muted);
                    head.gameObject.AddComponent<LayoutElement>().preferredHeight = 28;
                    head.alignment = TextAnchor.LowerLeft;
                    gridRt = new GameObject("Grid_" + current, typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
                    gridRt.SetParent(content, false);
                    var g = gridRt.GetComponent<GridLayoutGroup>();
                    g.cellSize = new Vector2(96, 92); g.spacing = new Vector2(4, 4);
                    g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 12;
                }
                var cell = Child<Image>(gridRt, parts[1]);
                cell.sprite = Sprite("UI", "slot_bg"); cell.type = Image.Type.Sliced;
                var fr = Child<Image>(cell.transform, "Frame");
                fr.sprite = Sprite("UI", "slot_frame"); fr.type = Image.Type.Sliced; fr.raycastTarget = false;
                Stretch(fr.rectTransform);
                var t = fr.gameObject.AddComponent<NTThemeTarget>(); t.role = NTRole.Muted; t.alpha = 0.45f;
                var ic = Child<Image>(cell.transform, "Icon");
                ic.sprite = Sprite("Icons/Color", parts[1]); ic.preserveAspect = true; ic.raycastTarget = false;
                var irt = ic.rectTransform; irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1); irt.pivot = new Vector2(0.5f, 1);
                irt.sizeDelta = new Vector2(52, 52); irt.anchoredPosition = new Vector2(0, -8);
                var name = Text(cell.transform, "Name", parts[2].ToUpperInvariant(), mono, 7, NTRole.Muted);
                name.alignment = TextAnchor.MiddleCenter;
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
                var nrt = name.rectTransform; nrt.anchorMin = new Vector2(0, 0); nrt.anchorMax = new Vector2(1, 0); nrt.pivot = new Vector2(0.5f, 0);
                nrt.sizeDelta = new Vector2(-8, 24); nrt.anchoredPosition = new Vector2(0, 4);
                icons.Add(ic); colors.Add(ic.sprite); monos.Add(Sprite("Icons/Mono", parts[1]));
                count++;
            }
            title.text = count + " ICONS · COLOUR + MONO";

            var gal = canvas.gameObject.AddComponent<NTIconGallery>();
            gal.icons = icons.ToArray(); gal.colorSprites = colors.ToArray(); gal.monoSprites = monos.ToArray(); gal.modeLabel = modeText;

            // Colour / mono toggle button
            var btnBg = Child<Image>(canvas.transform, "Btn_Toggle");
            btnBg.sprite = Sprite("UI", "btn_fill"); btnBg.type = Image.Type.Sliced;
            Place(btnBg.rectTransform, 1000, 44, 240, 36);
            var btnFr = Child<Image>(btnBg.transform, "Frame");
            btnFr.sprite = Sprite("UI", "btn_frame"); btnFr.type = Image.Type.Sliced; btnFr.raycastTarget = false;
            Stretch(btnFr.rectTransform);
            var btnLabel = Text(btnBg.transform, "Label", "SWITCH COLOUR / MONO", label, 12, NTRole.Text);
            btnLabel.alignment = TextAnchor.MiddleCenter;
            Object.DestroyImmediate(btnLabel.GetComponent<NTThemeTarget>());
            Stretch(btnLabel.rectTransform);
            var b = btnBg.gameObject.AddComponent<NTButton>();
            b.style = NTButtonStyle.Secondary; b.background = btnBg; b.frame = btnFr; b.label = btnLabel; b.targetGraphic = btnBg;
            UnityEventTools.AddPersistentListener(b.onClick, gal.Toggle);

            canvas.GetComponent<NTThemeProvider>().Apply();
            Save(scene, DemoDir + "/NT_IconGallery.unity");
        }

        // ------------------------------------------------------------------ helpers
        static void Camera()
        {
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            var c = cam.GetComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color32(0x05, 0x06, 0x0c, 0xff);
            c.transform.position = new Vector3(0, 1, -10);
        }

        static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1280, 720);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        static T Child<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            return go.GetComponent<T>();
        }

        static Text Text(Transform parent, string name, string text, Font font, int size, NTRole role)
        {
            var t = Child<Text>(parent, name);
            t.text = text; t.font = font; t.fontSize = size; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.gameObject.AddComponent<NTThemeTarget>().role = role;
            return t;
        }

        static Sprite Sprite(string folder, string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/" + folder + "/" + n + ".png"); }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        /// <summary>Top-left placement in 1280 × 720 design coordinates.</summary>
        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        static void Save(Scene scene, string path)
        {
            // No EventSystem in the saved scene: NTEventSystem.Ensure() adds one with the right input module at runtime.
            foreach (var es in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(es.gameObject);
            if (!AssetDatabase.IsValidFolder(DemoDir)) AssetDatabase.CreateFolder("Assets/NeonTactical", "Demo");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("Neon Tactical: saved " + path);
        }
    }
}
