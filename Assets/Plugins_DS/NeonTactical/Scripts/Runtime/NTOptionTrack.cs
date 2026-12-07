using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTactical
{
    /// <summary>Slider track: click or drag to set the value.</summary>
    [AddComponentMenu("Neon Tactical/NT Option Track")]
    public class NTOptionTrack : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public NTOption option;

        public void OnPointerDown(PointerEventData eventData) { Set(eventData); }
        public void OnDrag(PointerEventData eventData) { Set(eventData); }

        void Set(PointerEventData e)
        {
            if (option == null || !option.IsInteractable() || e.button != PointerEventData.InputButton.Left) return;
            var rt = (RectTransform)transform;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out local)) return;
            var r = rt.rect;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(option.gameObject);
            option.SetNormalized(Mathf.InverseLerp(r.xMin, r.xMax, local.x));
        }
    }
}
