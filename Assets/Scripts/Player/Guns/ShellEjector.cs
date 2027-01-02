using UnityEngine;
using System.Collections;

namespace MIssionOfMercenary
{
    public class ShellEjector : MonoBehaviour
    {
        [SerializeField] Transform _cartridgePosition;
        [SerializeField] GameObject _cartridge;
        [SerializeField] float _cartridgeUpForce;
        [SerializeField] float _cartridgeRightForce;
        [SerializeField] float _lifeTime;
        [SerializeField] float _torque;

        public void Ejector()
        {
            GameObject go = Instantiate(_cartridge, _cartridgePosition.position, _cartridgePosition.rotation);
            Rigidbody rb = go.GetComponent<Rigidbody>();

            if(rb == null){ return; }

            Vector3 cartridgeDir = Vector3.up * _cartridgeUpForce + Vector3.right;
            rb.AddForce(cartridgeDir.normalized * _cartridgeRightForce, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere, ForceMode.Impulse);
            Destroy(go, _lifeTime);
        }
    }
}
