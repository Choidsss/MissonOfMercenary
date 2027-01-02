using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemyAmmoDestroy : MonoBehaviour
    {
        EnemyAttack _enemyAttack;

        void Start()
        {
            _enemyAttack = GetComponentInParent<EnemyAttack>();
        }

        void Update()
        {
        }
    }
}
