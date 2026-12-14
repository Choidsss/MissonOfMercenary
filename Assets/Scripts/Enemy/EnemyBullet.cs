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
            //Debug.Log("탄환 활성화 — 반환 타이머 시작");

            _returnRoutine = StartCoroutine(ReturnAfterTime());
        }

        public void SetPool(EnemyBulletPooling pool)
        {
            _enemyBulletPooling = pool;
        }

        // *** 추가: 발사한 적의 피해량과 고속 충돌 검사를 탄환에 설정한다.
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

            //Debug.Log("탄환 수명 종료 — 풀 반환");
            _enemyBulletPooling.ReturnBullet(gameObject);
        }


        private void OnCollisionEnter(Collision collision)
        {
            // *** 추가: 탄환이 반환되기 전에 맞은 플레이어에게 피해를 한 번 전달한다.
            PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.ReceiveEnemyBulletHit(_damage);
            }
            if(collision.gameObject.layer == 20)
            {
                Debug.Log("******************Player Hit******************");
            }

            //탄환에 붙어있으므로 이오브젝트 자체를 다시 큐에 넣음
            _enemyBulletPooling.ReturnBullet(this.gameObject);
        }
    }
}
