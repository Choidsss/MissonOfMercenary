using MissionOfMercenary;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class PlayerAssasinEnemy : MonoBehaviour
    {
        GameObject _enemy;

        [Header("Needed")]
        [SerializeField] InputReader _inputReader;

        [Header("Assasin Distance")]
        [SerializeField] LayerMask _enemyLayer;
        [SerializeField] float _distance;
        [SerializeField] float _offsetX;
        [SerializeField] float _offsetY;
        [SerializeField] int _assasinDamage = 1000;

        bool _willAssasin = false;
        bool _doAssasin = false;

        public bool DoAssasin => _doAssasin;

        public bool WillAssasin => _willAssasin;

        private void OnEnable()
        {
            _inputReader.OnAssasinAction += EnemyAssasin;
        }

        private void OnDisable()
        {
            _inputReader.OnAssasinAction -= EnemyAssasin;
        }

        void Update()
        {
            AssasinEnableCheck();
        }

        void EnemyAssasin()
        {
            if (!_willAssasin) { return; }

            EnemyHealth enemyHealth = _enemy.GetComponent<EnemyHealth>();
            EnemyHit enemyHit = _enemy.GetComponent<EnemyHit>();

            if(enemyHealth == null) { return; }

            enemyHealth.TakeDamege(_assasinDamage);
            _doAssasin = true;
        }

        void AssasinEnableCheck()
        {
            RaycastHit hit;
            Vector3 originPos = transform.position + Vector3.up * _offsetY;

            bool isEnemy = Physics.Raycast(originPos, transform.forward, out hit, _distance, _enemyLayer);

            if (isEnemy)
            {
                EnemyFindArea findArea = hit.collider.gameObject.GetComponentInParent<EnemyFindArea>();

                if (findArea == null) { return; }

                _enemy = findArea.gameObject;

                if (findArea.CanAssasin)
                {
                    _willAssasin = true;
                }
                else
                {
                    _willAssasin = false;
                }
            }
            else
            {
                _enemy = null;
                _willAssasin = false;
            }
        }

        private void OnDrawGizmos()
        {
            Vector3 origin = transform.position + Vector3.up * _offsetY;
            Vector3 direction = transform.forward;

            bool hitEnemy = Physics.Raycast(origin, direction, out RaycastHit hit, _distance, _enemyLayer);

            Gizmos.color = hitEnemy ? Color.green : Color.white;

            Vector3 endPoint = hitEnemy ? hit.point : origin + direction * _distance;
            Gizmos.DrawLine(origin, endPoint);
        }
    }
}
