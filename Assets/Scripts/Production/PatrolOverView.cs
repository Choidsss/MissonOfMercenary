using Unity.Cinemachine;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class PatrolOverView : MonoBehaviour
    {
        AssultRifle _ar;
        HandGun _hg;

        [Header("Dialogue Player")]
        [SerializeField] DialoguePlayer _dialoguePlayer;

        [Header("UI")]
        [SerializeField] GameObject _crossHairUI;
        [SerializeField] GameObject _vitalUI;
        [SerializeField] GameObject _weaponUI;

        [Header("Cameras")]
        [SerializeField] Camera _weaponCam;
        [SerializeField] Camera _mainCam;
        [SerializeField] Camera _overViewCam;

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
            _overViewCam.enabled = false;

            _ar.enabled = true;
            _hg.enabled = true;
        }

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
            _overViewCam.enabled = true;

            _ar.enabled = false;
            _hg.enabled = false;
        }


    }
}
