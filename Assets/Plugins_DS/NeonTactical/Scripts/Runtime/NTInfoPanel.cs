using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>Shows the title and description of the focused option row or button.</summary>
    [AddComponentMenu("Neon Tactical/NT Info Panel")]
    public class NTInfoPanel : MonoBehaviour
    {
        public Text title;
        public Text body;
        public Text current;
        GameObject last;

        void Update()
        {
            var es = EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            var o = sel != null ? sel.GetComponent<NTOption>() : null;
            if (o != null && current != null)
                current.text = "CURRENT  " + o.ValueString() + (Mathf.Approximately(o.Current, o.Default) ? "   ·   DEFAULT" : "");
            if (sel == last || sel == null) return;
            last = sel;
            if (o != null)
            {
                if (title) title.text = (o.title ?? "").ToUpperInvariant();
                if (body) body.text = o.description;
                return;
            }
            var b = sel.GetComponent<NTButton>();
            if (b != null && !string.IsNullOrEmpty(b.description))
            {
                if (title) title.text = b.label != null ? b.label.text : "";
                if (body) body.text = b.description;
                if (current) current.text = "";
            }
        }
    }
}
