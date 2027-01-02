using UnityEngine;

namespace MIssionOfMercenary
{
    public class EquippedWeaponDropData : MonoBehaviour
    {
        [SerializeField] GameObject _droppedWeaponPrefab;

        public GameObject DroppedWeaponPrefab => _droppedWeaponPrefab;
    }
}
