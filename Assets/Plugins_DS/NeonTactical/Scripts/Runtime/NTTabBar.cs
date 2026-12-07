using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Tabs with pages. Q / E (or the shoulder buttons) switch tabs while the owning screen
    /// is the top of the menu stack; tabs can also be clicked. Focus moves to the new page.
    /// </summary>
    [AddComponentMenu("Neon Tactical/NT Tab Bar")]
    public class NTTabBar : MonoBehaviour, INTThemed
    {
        public NTScreen screen;
        public Text[] labels = new Text[0];
        public Image[] underlines = new Image[0];
        public GameObject[] pages = new GameObject[0];
        public Selectable[] firstSelected = new Selectable[0];
        public int current;

        NTTheme theme;
        float[] lit;

        void OnEnable()
        {
            theme = NTThemes.Find(this);
            Select(current, false);
        }

        public void OnTheme(NTTheme t) { theme = t; Paint(true); }

        void Update()
        {
            if (screen != null && !screen.IsVisible) return;
            if (NTInput.TabPrev()) Select(current - 1);
            else if (NTInput.TabNext()) Select(current + 1);
            Paint(false);
        }

        public void Select(int i) { Select(i, true); }

        public void Select(int i, bool focus)
        {
            int n = pages.Length;
            if (n == 0) return;
            current = (i % n + n) % n;
            for (int p = 0; p < n; p++) if (pages[p]) pages[p].SetActive(p == current);
            if (screen != null && current < firstSelected.Length && firstSelected[current] != null)
            {
                screen.firstSelected = firstSelected[current];
                if (focus && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstSelected[current].gameObject);
            }
            Paint(!Application.isPlaying);
        }

        void Paint(bool instant)
        {
            if (theme == null) theme = NTThemes.Find(this);
            if (lit == null || lit.Length != labels.Length) { lit = new float[labels.Length]; instant = true; }
            for (int i = 0; i < labels.Length; i++)
            {
                lit[i] = Mathf.Lerp(lit[i], i == current ? 1f : 0f, instant ? 1f : NTMotion.Blend(18f));
                if (labels[i]) labels[i].color = Color.Lerp(theme.muted, theme.text, lit[i]);
                if (i < underlines.Length && underlines[i])
                {
                    underlines[i].color = theme.accent;
                    underlines[i].rectTransform.localScale = new Vector3(lit[i], 1f, 1f);
                }
            }
        }
    }
}
