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

        // 연출을 이미 본 저장에서 이어 하면 컨테이너가 무너져 길이 막힌 상태로 시작한다.
        private IEnumerator Start()
        {
            // 저장된 진행 상태가 모두 복원될 때까지 기다린다.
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

        // 끝까지 본 연출만 다음부터 건너뛸 수 있다.
        void CompleteView()
        {
            if (_isViewing)
            {
                _cutsceneSkip.MarkSeen();
            }

            SetDefaultView();
        }

        // 폭발 결과가 남도록 타임라인을 끝 시점으로 옮긴 뒤 대사와 연출을 끝낸다.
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

            // 연출이 끝나면 탈출 구간의 폭발을 시작한다.
            if (TryGetComponent(out EscapeExplosions explosions))
            {
                explosions.BeginEscape();
            }
        }

        // 씬 종료 중에도 호출될 수 있으므로 이미 파괴된 참조는 건너뛴다.
        void SetGameplayView(bool isGameplay)
        {
            if (_crossHairUI != null) _crossHairUI.SetActive(isGameplay);
            if (_vitalUI != null) _vitalUI.SetActive(isGameplay);
            if (_weaponUI != null) _weaponUI.SetActive(isGameplay);

            if (_weaponCam != null) _weaponCam.enabled = isGameplay;
            if (_mainCam != null) _mainCam.enabled = isGameplay;
            if (_explosionCam != null) _explosionCam.enabled = !isGameplay;
        }


        //VFX를 터트리는 함수
        //void PlayExplosionVFX()
        //{

        //}

        // 트리거 재진입이 아니라 대사 시작에 맞춰 연출한다. 대사 없이 연출 화면에 갇히는 것을 막는다.
        private void StartView()
        {
            _isViewing = true;
            _cutsceneSkip.Begin(SkipView);
            SetGameplayView(false);

            // 다시 재생할 때도 처음부터 시작한다.
            _director.time = 0d;
            _director.Play();

            //연출 배속관련 코드 
            //_director.playableGraph.GetRootPlayable(0).SetSpeed(20d);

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
