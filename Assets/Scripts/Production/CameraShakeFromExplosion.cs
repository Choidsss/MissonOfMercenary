using System.Collections;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class CameraShakeFromExplosion : MonoBehaviour
    {
        const float ShakeDelay = 28f / 60f;

        //[Header("Container Production")]
        //[SerializeField] GameObject _production;
 
        [Header("Explosion Variable")]
        [SerializeField] Camera _explosionCam;
        [SerializeField] CameraShakerEditor _cameraShakerEditor;

        Coroutine _shakeRoutine;
        Vector3 _origin;

        public void PlayShake()
        {
            if (_shakeRoutine != null || _explosionCam == null || _cameraShakerEditor == null)
            {
                return;
            }

            _origin = _explosionCam.transform.localPosition;
            _shakeRoutine = StartCoroutine(Shake());
        }

        IEnumerator Shake()
        {
            yield return new WaitForSeconds(ShakeDelay);

            float duration = _cameraShakerEditor.Duration;
            for (float elapsed = 0f; elapsed < duration && _explosionCam.enabled; elapsed += Time.deltaTime)
            {
                float phase = elapsed * _cameraShakerEditor.Frequency;
                float strength = 1f - elapsed / duration;
                float x = (Mathf.PerlinNoise(phase, 0.5f) * 2f - 1f) * _cameraShakerEditor.HorizontalVibration;
                float y = (Mathf.PerlinNoise(0.5f, phase) * 2f - 1f) * _cameraShakerEditor.VerticalVibration;
                _explosionCam.transform.localPosition = _origin + new Vector3(x, y, 0f) * strength;
                yield return null;
            }

            _explosionCam.transform.localPosition = _origin;
            _shakeRoutine = null;
        }

        void OnDisable()
        {
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _explosionCam.transform.localPosition = _origin;
                _shakeRoutine = null;
            }
        }
    }
}
