using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemyBullet : MonoBehaviour
    {
        EnemyBulletPooling _enemyBulletPooling;
        Coroutine _returnRoutine;
        int _damage;

        [SerializeField] float _lifeTime = 3f;

        private void OnEnable()
        {
            _returnRoutine = StartCoroutine(ReturnAfterTime());
        }

        public void SetPool(EnemyBulletPooling pool)
        {
            _enemyBulletPooling = pool;
        }

        public void Initialize(int damage)
        {
            _damage = Mathf.Max(0, damage);
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
            {
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
        }

        private IEnumerator ReturnAfterTime()
        {
            yield return new WaitForSeconds(_lifeTime);

            _enemyBulletPooling.ReturnBullet(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.ReceiveEnemyBulletHit(_damage);
            }

            _enemyBulletPooling.ReturnBullet(this.gameObject);
        }
    }
}
