using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace MIssionOfMercenary
{
    public class EnemyAnimation : MonoBehaviour
    {
        const float HIT_SPEED = 2.5f;

        Animator _anim;

        [SerializeField] NavMeshAgent _nav;

        float _speed;
        bool _isChase = false;
        bool _isShot = false;
        bool _aim = false;
        bool _isFinish = false;
        bool _isHit = false;

        //Terror_Enemy
        bool _terroristIsShot = false;
        bool _terroristIsRun = false;
        bool _terroristIsReload = false;

        public bool IsChase { get { return _isFinish; }  }
        public bool IsAnimationFinish { get { return _isFinish; }  }

        void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
        }

        void Update()
        {
            PlayRobotEnemyMovementAnim();
        }

        void PlayRobotEnemyMovementAnim()
        {
            if(_nav == null || _anim == null)
            {
                return;
            }

            _speed = _nav.isActiveAndEnabled && _nav.isOnNavMesh && _nav.speed > 0.1f
                ? _nav.velocity.magnitude / _nav.speed : 0f;
            _anim.SetFloat("Speed", _speed);
        }

        public void PlayRobotEnemyShotAnim()
        {
            _isShot = true;
            _anim.SetBool("Shot", _isShot);
        }

        public void StopRobotEnemyShotAnim()
        {
            _isShot = false;
            _anim.SetBool("Shot", _isShot);
        }

        public void PlayRobotEnemyAimAnimation()
        {
            _aim = true;
            _anim.SetBool("Aim", _aim);

            ReadAnimationFinishOrNot();
        }

        public void StopRobotEnemyAimCancelAnimation()
        {
            _aim = false;
            _anim.SetBool("Aim", _aim);
        }

        //Aim포즈까지 자세를 올렸을때 정지하도록 하는 함수
        public void StopRobotAnimation()
        {
            _anim.speed = 0.0f;
        }

        public void PlayRobotAnimation()
        {
            _anim.speed = 1.0f;
        }

        public void PlayRobotEnemyChaseAnimation()
        {
            _isChase = true;
            _anim.SetBool("Chase", _isChase);
        }

        public void StopRobotEnemyChaseAnimationReset()
        {
            _isChase = false;
            _anim.SetBool("Chase", _isChase);
        }

        //**************Terrorist_Enemy_Animation**************
        public void PlayTerroristIdleToShotAnimation()
        {
            _terroristIsReload = false;
            _terroristIsShot = true;

            _anim.SetBool("IsFiring", true);
            _anim.SetBool("IsReloading", false);
        }

        public void PlayTerroristShotToIdleAnimation()
        {
            _terroristIsReload = false;
            _terroristIsShot = false;

            _anim.SetBool("IsFiring", false);
            _anim.SetBool("IsReloading", false);
        }

        public void PlayTerroristReloadAnimation()
        {
            _terroristIsReload = true;

            _anim.SetBool("IsReloading", true);
        }

        public void PlayTerroristRunAnimation()
        {
            _terroristIsRun = true;

            _anim.SetBool("IsMoving", true);
        }

        public void PlayTerroristStopRunAnimation()
        {
            _terroristIsRun = false;

            _anim.SetBool("IsMoving", false);
        }

        public void PlayTerroristStopReloadAnimation()
        {
            _terroristIsReload = false;

            _anim.SetBool("IsReloading", false);
        }

        void ReadAnimationFinishOrNot()
        {
            AnimatorStateInfo stateInfo = _anim.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.IsName("Aiming") && !_anim.IsInTransition(0) && stateInfo.normalizedTime >= 1)
            {
                _isFinish = true;
            }
            else
            {
                _isFinish = false;
            }
        }

        public void EnemyHitAnimation()
        {
            //_isHit = true;

            _anim.SetFloat("Hit", HIT_SPEED);
            _anim.SetTrigger("IsHit");
        }

        //public void EnemyHitCancelAnimation()
        //{
        //    _isHit = false;

        //    _anim.SetTrigger("IsHit");
        //}
    }
}
