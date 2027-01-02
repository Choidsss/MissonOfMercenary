using UnityEngine;

namespace MIssionOfMercenary
{
    public class CalledFunctionEvent : MonoBehaviour
    {
        EnemyAttack _enemyAttack;

        void Start()
        {
            _enemyAttack = GetComponentInParent<EnemyAttack>();
        }

        void CalledOnFire()
        {
            _enemyAttack.OnFire();
        }
    }
}
