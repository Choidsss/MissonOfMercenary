using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace NeonTactical
{
    /// <summary>Mouse-only click target for things that should not take keyboard focus (tabs, chips).</summary>
    [AddComponentMenu("Neon Tactical/NT Click")]
    public class NTClick : MonoBehaviour, IPointerClickHandler
    {
        public UnityEvent onClick = new UnityEvent();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) onClick.Invoke();
        }
    }
}
