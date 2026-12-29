using UnityEngine;
using UnityEngine.Playables;

namespace MIssionOfMercenary
{
    public class ExplosionView : MonoBehaviour
    {
        AssultRifle _ar;
        HandGun _hg;

        [Header("Production Director")]
        [SerializeField] PlayableDirector _director;

        [Header("Dialogue Player")]
        [SerializeField] DialoguePlayer _dialoguePlayer;

        [Header("UI")]
        [SerializeField] GameObject _crossHairUI;
        [SerializeField] GameObject _vitalUI;
        [SerializeField] GameObject _weaponUI;

        [Header("Cameras")]
        [SerializeField] Camera _weaponCam;
        [SerializeField] Camera _mainCam;
        [SerializeField] Camera _explosionCam;

        [Header("Explosion VFX")]
        [SerializeField] ParticleSystem _explosion;

        private void Start()
        {
            _ar = _dialoguePlayer.gameObject.GetComponentInChildren<AssultRifle>();
            _hg = _dialoguePlayer.gameObject.GetComponentInChildren<HandGun>();
        }

        private void OnEnable()
        {
            _dialoguePlayer.DialogueCompleted += SetDefaultView;
        }

        private void OnDisable()
        {
            _dialoguePlayer.DialogueCompleted -= SetDefaultView;

        }

        void SetDefaultView()
        {
            _crossHairUI.SetActive(true);
            _vitalUI.SetActive(true);
            _weaponUI.SetActive(true);

            _weaponCam.enabled = true;
            _mainCam.enabled = true;
            _explosionCam.enabled = false;

            _ar.enabled = true;
            _hg.enabled = true;
        }


        //VFX를 터트리는 함수
        //void PlayExplosionVFX()
        //{

        //}

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || other.gameObject.layer != 20)
            {
                return;
            }

            _crossHairUI.SetActive(false);
            _vitalUI.SetActive(false);
            _weaponUI.SetActive(false);

            _weaponCam.enabled = false;
            _mainCam.enabled = false;
            _explosionCam.enabled = true;

            _director.Play();

            //연출 배속관련 코드 
            //_director.playableGraph.GetRootPlayable(0).SetSpeed(20d);

            if (TryGetComponent(out CameraShakeFromExplosion cameraShake))
            {
                cameraShake.PlayShake();
            }

            _ar.enabled = false;
            _hg.enabled = false;
        }
    }
}
