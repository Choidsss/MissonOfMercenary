using UnityEngine;
using UnityEngine.Playables;
using System.Collections;
using System.Collections.Generic;

namespace MIssionOfMercenary
{
    public class ExplosionView : MonoBehaviour
    {
        readonly List<Behaviour> _disabledWeapons = new List<Behaviour>();
        DialogueTrigger _dialogueTrigger;
        CutsceneSkip _cutsceneSkip;
        bool _isViewing;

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

        private void Awake()
        {
            _dialogueTrigger = GetComponent<DialogueTrigger>();
            _cutsceneSkip = gameObject.AddComponent<CutsceneSkip>();
        }

        private IEnumerator Start()
        {
            yield return null;

            if (_dialogueTrigger.HasTriggered && !_isViewing)
            {
                _director.Play();
                _director.time = _director.duration;
                _director.Evaluate();
            }
        }

        private void OnEnable()
        {
            _dialogueTrigger.DialogueStarted += StartView;
            _dialoguePlayer.DialogueCompleted += CompleteView;
            _dialoguePlayer.DialogueStopped += SetDefaultView;
        }

        private void OnDisable()
        {
            _dialogueTrigger.DialogueStarted -= StartView;
            _dialoguePlayer.DialogueCompleted -= CompleteView;
            _dialoguePlayer.DialogueStopped -= SetDefaultView;
        }

        void CompleteView()
        {
            if (_isViewing)
            {
                _cutsceneSkip.MarkSeen();
            }

            SetDefaultView();
        }

        void SkipView()
        {
            _director.time = _director.duration;
            _director.Evaluate();
            _dialoguePlayer.Skip();
        }

        void SetDefaultView()
        {
            if (!_isViewing)
            {
                return;
            }

            _isViewing = false;
            _cutsceneSkip.End();
            SetGameplayView(true);

            foreach (Behaviour weapon in _disabledWeapons)
            {
                if (weapon != null) weapon.enabled = true;
            }
            _disabledWeapons.Clear();

            if (TryGetComponent(out EscapeExplosions explosions))
            {
                explosions.BeginEscape();
            }
        }

        void SetGameplayView(bool isGameplay)
        {
            if (_crossHairUI != null) _crossHairUI.SetActive(isGameplay);
            if (_vitalUI != null) _vitalUI.SetActive(isGameplay);
            if (_weaponUI != null) _weaponUI.SetActive(isGameplay);

            if (_weaponCam != null) _weaponCam.enabled = isGameplay;
            if (_mainCam != null) _mainCam.enabled = isGameplay;
            if (_explosionCam != null) _explosionCam.enabled = !isGameplay;
        }

        private void StartView()
        {
            _isViewing = true;
            _cutsceneSkip.Begin(SkipView);
            SetGameplayView(false);

            _director.time = 0d;
            _director.Play();

            if (TryGetComponent(out EscapeExplosions explosions))
            {
                explosions.PlayCollapse();
            }

            if (TryGetComponent(out CameraShakeFromExplosion cameraShake))
            {
                cameraShake.PlayShake();
            }

            foreach (IFirearm firearm in _dialoguePlayer.GetComponentsInChildren<IFirearm>(true))
            {
                if (firearm is Behaviour weapon && weapon.enabled)
                {
                    weapon.enabled = false;
                    _disabledWeapons.Add(weapon);
                }
            }
        }
    }
}
