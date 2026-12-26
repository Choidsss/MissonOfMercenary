using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemyBullet : MonoBehaviour
    {
        EnemyBulletPooling _enemyBulletPooling;
        Coroutine _returnRoutine;
        int _damage;
        // const float NEAR_MISS_RADIUS = 2f;
        // const float PASS_CLEARANCE = 1.5f;
        // Transform _listener;
        // Vector3 _targetOffset;
        // Vector3 _flightDirection;
        // Vector3 _startPosition;
        // AudioClip _nearMissClip;
        // float _nearMissVolume;

        [SerializeField] float _lifeTime = 3f;

        private void OnEnable()
        {
        // _listener = null;
            //Debug.Log("탄환 활성화 — 반환 타이머 시작");

            _returnRoutine = StartCoroutine(ReturnAfterTime());
        }

        public void SetPool(EnemyBulletPooling pool)
        {
            _enemyBulletPooling = pool;
        }

        // public void SetNearMissSound(Transform player, Vector3 targetOffset, Vector3 direction,
        // AudioClip clip, float volume)
        // {
        // _listener = player;
        // _targetOffset = targetOffset;
        // _flightDirection = direction;
        // _startPosition = transform.position;
        // _nearMissClip = clip;
        // _nearMissVolume = volume;
        // }

        // private void FixedUpdate()
        // {
        // if (_listener != null)
        // {
        // CheckNearMiss(transform.position, false);
        // }
        // }

        // // 통과한 탄만 한 번 재생하고, 충돌 시에는 실제 충돌 지점까지만 검사한다. By_Codex
        // private void CheckNearMiss(Vector3 endPosition, bool stopped)
        // {
        // Vector3 target = _listener.position + _targetOffset;
        // float along = Vector3.Dot(target - _startPosition, _flightDirection);
        // float passed = Vector3.Dot(endPosition - target, _flightDirection);
        // if (passed < (stopped ? 0f : PASS_CLEARANCE))
        // {
        // return;
        // }

        // Vector3 closest = _startPosition + _flightDirection * along;
        // if (along > 0f && (closest - target).sqrMagnitude <= NEAR_MISS_RADIUS * NEAR_MISS_RADIUS)
        // {
        // // AudioSource.PlayClipAtPoint(_nearMissClip, closest, _nearMissVolume); // By_Codex
        // SoundPlayManager playerAudio = _listener.GetComponentInParent<SoundPlayManager>();
        // playerAudio?.PlayNearMiss(_nearMissClip, _nearMissVolume);
        // }
        // _listener = null;
        // }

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
        // else if (_listener != null && collision.contactCount > 0)
        // {
        // CheckNearMiss(collision.GetContact(0).point, true);
        // }
            if(collision.gameObject.layer == 20)
            {
                Debug.Log("******************Player Hit******************");
            }

            //탄환에 붙어있으므로 이오브젝트 자체를 다시 큐에 넣음
            _enemyBulletPooling.ReturnBullet(this.gameObject);
        }
    }
}
