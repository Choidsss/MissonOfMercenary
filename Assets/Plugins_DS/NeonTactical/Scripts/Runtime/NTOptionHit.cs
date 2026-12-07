using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTactical
{
    /// <summary>Clickable part of an option row: an arrow (delta) or a segment (setIndex).</summary>
    [AddComponentMenu("Neon Tactical/NT Option Hit")]
    public class NTOptionHit : MonoBehaviour, IPointerClickHandler
    {
        public NTOption option;
        public int delta = 1;
        [Tooltip("When 0 or more, clicking sets this index instead of stepping.")]
        public int setIndex = -1;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (option == null || !option.IsInteractable() || eventData.button != PointerEventData.InputButton.Left) return;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(option.gameObject);
            if (setIndex >= 0) option.SetCurrent(setIndex);
            else option.Step(delta);
        }
    }
}
