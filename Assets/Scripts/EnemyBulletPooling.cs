using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class EnemyBulletPooling : MonoBehaviour
    {
        Queue<GameObject> _prefabPool = new Queue<GameObject>();

        [SerializeField] GameObject _bulletEnemy;
        [SerializeField] int _poolingCount = 20;

        private void Awake()
        {
            CreateBullets();
        }

        void CreateBullets()
        {
            for (int i = 0;i < _poolingCount;i++)
            {
                GameObject bullet = Instantiate(_bulletEnemy, transform);

                foreach (TrailRenderer trailRenderer in bullet.GetComponentsInChildren<TrailRenderer>(true))
                {
                    trailRenderer.emitting = false;
                    trailRenderer.Clear();
                    trailRenderer.enabled = false;
                }

                EnemyBullet enemyBullet = bullet.GetComponent<EnemyBullet>();
                enemyBullet.SetPool(this);

                bullet.SetActive(false);
                _prefabPool.Enqueue(bullet);
            }
        }

        public GameObject GetBullet(Vector3 position, Quaternion rotation)
        {
            if (_prefabPool.Count == 0) { return null; }

            GameObject bullet = _prefabPool.Dequeue();

            bullet.transform.SetPositionAndRotation(position, rotation);
            bullet.SetActive(true);

            return bullet;
        }

        public void ReturnBullet(GameObject bullet)
        {
            Rigidbody rb = bullet.GetComponent<Rigidbody>();

            if(rb != null) 
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            bullet.SetActive(false);
            bullet.transform.SetParent(transform);
            _prefabPool.Enqueue(bullet);
        }
    }
}
