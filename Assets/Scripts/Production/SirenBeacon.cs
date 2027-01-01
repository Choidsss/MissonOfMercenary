using UnityEngine;

namespace MIssionOfMercenary
{
    // 연구소 경보가 울리는 동안 불을 켜고 돌린다. 프리팹을 씬에 더 놓기만 해도 함께 동작한다.
    public class SirenBeacon : MonoBehaviour
    {
        [SerializeField] Transform _rotor;
        [SerializeField] float _degreesPerSecond = 240f;

        [Header("Lamp")]
        [SerializeField] Renderer[] _lampRenderers;
        [SerializeField] Material _offMaterial;
        [SerializeField] Material _onMaterial;

        LabAlarm _alarm;

        private void Awake()
        {
            _alarm = FindFirstObjectByType<LabAlarm>();
        }

        private void OnEnable()
        {
            if (_alarm != null)
            {
                _alarm.AlarmStarted += TurnOn;
                _alarm.AlarmStopped += TurnOff;
            }

            SetLit(_alarm != null && _alarm.IsRinging);
        }

        private void OnDisable()
        {
            if (_alarm != null)
            {
                _alarm.AlarmStarted -= TurnOn;
                _alarm.AlarmStopped -= TurnOff;
            }
        }

        private void Update()
        {
            if (_rotor.gameObject.activeSelf)
            {
                _rotor.Rotate(0f, _degreesPerSecond * Time.deltaTime, 0f, Space.Self);
            }
        }

        private void TurnOn()
        {
            SetLit(true);
        }

        private void TurnOff()
        {
            SetLit(false);
        }

        private void SetLit(bool isLit)
        {
            _rotor.gameObject.SetActive(isLit);
            foreach (Renderer lamp in _lampRenderers)
            {
                lamp.sharedMaterial = isLit ? _onMaterial : _offMaterial;
            }
        }
    }
}