using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class PatrolOverView : MonoBehaviour
    {
        readonly List<Behaviour> _disabledWeapons = new List<Behaviour>();
        DialogueTrigger _dialogueTrigger;
        CutsceneSkip _cutsceneSkip;
        bool _isViewing;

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

        private void Awake()
        {
            _dialogueTrigger = GetComponent<DialogueTrigger>();
            _cutsceneSkip = gameObject.AddComponent<CutsceneSkip>();

            // 켜진 채로 시작하면 다른 연출 화면을 덮으므로 연출 전까지 꺼 둔다.
            if (_overViewCam != null) _overViewCam.enabled = false;
        }

        private void OnEnable()
        {
            SubscribeStart();
            _dialoguePlayer.DialogueCompleted += CompleteView;
            _dialoguePlayer.DialogueStopped += SetDefaultView;
        }

        private void OnDisable()
        {
            UnsubscribeStart();
            _dialoguePlayer.DialogueCompleted -= CompleteView;
            _dialoguePlayer.DialogueStopped -= SetDefaultView;
        }

        // 화면을 전환하는 시점. 기본은 대사가 시작될 때이다.
        protected virtual void SubscribeStart()
        {
            _dialogueTrigger.DialogueStarted += StartView;
        }

        protected virtual void UnsubscribeStart()
        {
            _dialogueTrigger.DialogueStarted -= StartView;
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

        void SkipView()
        {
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
        }

        // 씬 종료 중에도 호출될 수 있으므로 이미 파괴된 참조는 건너뛴다.
        void SetGameplayView(bool isGameplay)
        {
            if (_crossHairUI != null) _crossHairUI.SetActive(isGameplay);
            if (_vitalUI != null) _vitalUI.SetActive(isGameplay);
            if (_weaponUI != null) _weaponUI.SetActive(isGameplay);

            if (_weaponCam != null) _weaponCam.enabled = isGameplay;
            if (_mainCam != null) _mainCam.enabled = isGameplay;
            if (_overViewCam != null) _overViewCam.enabled = !isGameplay;
        }

        // 트리거 재진입이 아니라 대사 시작에 맞춰 연출한다. 대사 없이 연출 화면에 갇히는 것을 막는다.
        protected void StartView()
        {
            _isViewing = true;
            _cutsceneSkip.Begin(SkipView);
            SetGameplayView(false);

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
