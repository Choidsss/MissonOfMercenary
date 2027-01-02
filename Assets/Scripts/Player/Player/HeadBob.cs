using MissionOfMercenary;
using TMPro;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class HeadBob : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] Transform _camera;
        [SerializeField] PlayerMove _playerMove;
        [SerializeField] GameObject _weaponBox;

        [Header("HeadBob Options")]
        [SerializeField] float _bobFrequency;
        [SerializeField] float _bobReturnSpeed;
        [SerializeField] float _amountX;
        [SerializeField] float _amountY;
        [SerializeField] float _runMultiply;
        [SerializeField] float _weaponBoxMultiply;

        float _bobTimer; 
        Vector3 _bobOffset;

        Vector3 _originPosition;
        Vector3 _weaponBoxOriginPosition;

        private void Start()
        {
            _originPosition = _camera.localPosition;
            _weaponBoxOriginPosition = _weaponBox.transform.localPosition;
        }

        void Update()
        {
            HeadbobMove();
        }

        void HeadbobMove()
        {
            if(_playerMove.walkSpeed > 0)
            {
                _bobTimer += _bobFrequency * Time.deltaTime;

                float multiply = _playerMove.DoRun ? _runMultiply : 1f;
                float bobY = Mathf.Sin(_bobTimer) * _amountY * multiply;
                float bobX = Mathf.Sin(_bobTimer * 0.5f) * _amountX * multiply;
                _bobOffset = Vector3.Lerp(_bobOffset, new Vector3(bobX, bobY, 0), _bobReturnSpeed * Time.deltaTime);
            }
            else
            {
                _bobTimer = 0;
                _bobOffset = Vector3.Lerp(_bobOffset, Vector3.zero, _bobReturnSpeed * Time.deltaTime);
            }

            _camera.localPosition = _originPosition + _bobOffset;
            _weaponBox.transform.localPosition = _weaponBoxOriginPosition + _bobOffset * _weaponBoxMultiply;
        }
    }
}
