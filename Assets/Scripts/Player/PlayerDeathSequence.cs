using System.Collections;
using MissionOfMercenary;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

namespace MIssionOfMercenary
{
    public class PlayerDeathSequence : MonoBehaviour
    {
        const float RESPAWN_BACK_DISTANCE = 2f;
        const float GROUND_CHECK_DISTANCE = 4f;

        private PlayerHealth _health;
        DialogueTrigger _checkpointPoint;
        WeaponLoadout _checkpointLoadout;
        readonly List<Behaviour> _pausedControls = new List<Behaviour>();
        readonly List<Renderer> _hiddenModels = new List<Renderer>();
        Pose _checkpoint;
        Rigidbody _body;
        RigidbodyConstraints _constraints;

        void Start()
        {
            TryGetComponent(out _body);

            if (MissionCheckpointSave.Restore(this, out _checkpoint, out _checkpointPoint, out _checkpointLoadout))
            {
                MoveToCheckpoint();
                StartCoroutine(ResumeSavedProgress());
                return;
            }

            _checkpoint = new Pose(transform.position, transform.rotation);
            _checkpointLoadout = CaptureLoadout();
        }

        // 다른 오브젝트의 초기화가 끝난 다음 프레임에 저장된 상태로 이어서 시작한다.
        private IEnumerator ResumeSavedProgress()
        {
            yield return null;
            RestoreCheckpointState(false);
        }

        private WeaponLoadout CaptureLoadout()
        {
            return TryGetComponent(out WeaponManager weaponManager) ? weaponManager.CaptureLoadout() : null;
        }

        // 체크포인트의 무기와 탄약을 되돌리고, 그 지점의 대사와 연출을 다시 시작한다.
        private void RestoreCheckpointState(bool dropCurrentWeapons)
        {
            if (TryGetComponent(out WeaponManager weaponManager))
            {
                weaponManager.RestoreLoadout(_checkpointLoadout, dropCurrentWeapons);
            }

            if (_checkpointPoint != null)
            {
                _checkpointPoint.ReplayDialogue();
            }
        }

        private void MoveToCheckpoint()
        {
            Pose pose = GetRespawnPose();
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            if (_body != null)
            {
                _body.position = pose.position;
                _body.rotation = pose.rotation;
            }
        }

        // 체크포인트에서 바라보던 방향의 뒤쪽으로 조금 물러난 위치를 구한다.
        // 뒤에 벽이 있으면 그 앞까지만 물러나고, 바닥이 없으면 원래 위치를 사용한다.
        private Pose GetRespawnPose()
        {
            if (_checkpointPoint == null || !TryGetComponent(out CapsuleCollider capsule))
            {
                return _checkpoint;
            }

            int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Weapons");
            Vector3 back = Vector3.ProjectOnPlane(_checkpoint.rotation * Vector3.back, Vector3.up).normalized;
            float radius = capsule.radius * 0.9f;
            float halfLine = Mathf.Max(0f, capsule.height * 0.5f - capsule.radius);
            // 바닥이나 완만한 경사를 벽으로 판단하지 않도록 조금 들어 올려 검사한다.
            Vector3 center = _checkpoint.position + capsule.center + Vector3.up * 0.3f;

            float distance = RESPAWN_BACK_DISTANCE;
            if (Physics.CapsuleCast(center + Vector3.up * halfLine, center - Vector3.up * halfLine, radius, back,
                out RaycastHit wall, RESPAWN_BACK_DISTANCE, mask, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0f, wall.distance - 0.1f);
            }

            Vector3 position = _checkpoint.position + back * distance;
            if (!TryGetGroundHeight(_checkpoint.position, mask, out float checkpointGround) ||
                !TryGetGroundHeight(position, mask, out float respawnGround))
            {
                return _checkpoint;
            }

            position.y += respawnGround - checkpointGround;
            return new Pose(position, _checkpoint.rotation);
        }

        private bool TryGetGroundHeight(Vector3 position, int mask, out float height)
        {
            bool isGround = Physics.Raycast(position + Vector3.up, Vector3.down, out RaycastHit hit,
                GROUND_CHECK_DISTANCE, mask, QueryTriggerInteraction.Ignore);
            height = hit.point.y;
            return isGround;
        }

        // 부활한 플레이어에게 진행 중인 미션을 다시 보여준다.
        private void ShowProgressAgain()
        {
            MissionUI missionUI = FindFirstObjectByType<MissionUI>(FindObjectsInactive.Include);
            if (missionUI != null)
            {
                missionUI.ShowCurrentMission();
            }
        }

        public void RecordCheckpoint(DialogueTrigger point)
        {
            _checkpoint = new Pose(transform.position, transform.rotation);
            _checkpointPoint = point;
            _checkpointLoadout = CaptureLoadout();
            MissionCheckpointSave.SaveVisit(point, _checkpoint, _checkpointLoadout);
        }

        private void OnEnable()
        {
            _health = GetComponent<PlayerHealth>();
            _health.Died += BeginDeath;
        }

        private void OnDisable()
        {
            _health.Died -= BeginDeath;
        }

        private void BeginDeath()
        {
            StartCoroutine(PlayDeath());
        }

        private IEnumerator PlayDeath()
        {
            PlayerLook look = GetComponent<PlayerLook>();
            Transform pivot = look.ViewPivot;
            GetComponent<WeaponManager>()?.Weapon?.TriggeredReleased();
            Quaternion originalView = pivot.localRotation;
            // *** Hide the player's first-person models before the death camera moves.
            foreach (Renderer model in GetComponentsInChildren<Renderer>(true))
            {
                if (!model.forceRenderingOff)
                {
                    _hiddenModels.Add(model);
                    model.forceRenderingOff = true;
                }
            }
            DisableControl<PlayerLook>();
            DisableControl<PlayerMove>();
            DisableControl<PlayerWeaponController>();
            DisableControl<WeaponManager>();
            DisableControl<PlayerAimController>();
            DisableControl<PlayerAssasinEnemy>();
            DisableControl<WeaponPickup>();
            if (TryGetComponent(out _body))
            {
                _constraints = _body.constraints;
                _body.constraints = RigidbodyConstraints.FreezeAll;
            }
            var menu = FindFirstObjectByType<GameplaySettingsMenu>();
            if (menu != null && menu.enabled)
            {
                _pausedControls.Add(menu);
                menu.enabled = false;
            }

            Image image = CreateDeathOverlay();
            float pitch = Mathf.DeltaAngle(0f, pivot.localEulerAngles.x);
            float raisedPitch = Mathf.Max(-85f, pitch - 24f);
            yield return TiltView(pivot, pitch, raisedPitch, 0.25f, null);
            yield return TiltView(pivot, raisedPitch, 65f, 1.6f, image);
            image.color = Color.black;
            yield return new WaitForSecondsRealtime(0.25f);
            Time.timeScale = 1f;
            Respawn(pivot, originalView);
            Destroy(image.canvas.gameObject);
            RestoreCheckpointState(true);
            ShowProgressAgain();
        }

        Image CreateDeathOverlay()
        {
            // *** Draw the blackout above both gameplay cameras and the HUD.
            var overlay = new GameObject("Death Fade", typeof(RectTransform), typeof(Canvas));
            overlay.transform.SetParent(transform, false);
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var cover = new GameObject("Black", typeof(RectTransform), typeof(Image));
            cover.transform.SetParent(overlay.transform, false);
            Image image = cover.GetComponent<Image>();
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;
            image.color = Color.clear;

            return image;
        }

        void Respawn(Transform pivot, Quaternion originalView)
        {
            MoveToCheckpoint();
            if (_body != null)
            {
                _body.constraints = _constraints;
                if (!_body.isKinematic)
                {
                    _body.linearVelocity = Vector3.zero;
                    _body.angularVelocity = Vector3.zero;
                }
            }

            pivot.localRotation = originalView;
            foreach (Renderer model in _hiddenModels)
            {
                if (model != null) model.forceRenderingOff = false;
            }
            _hiddenModels.Clear();
            _health.RestoreFullHealth();
            foreach (Behaviour control in _pausedControls)
            {
                if (control != null) control.enabled = true;
            }
            _pausedControls.Clear();
        }

        private void DisableControl<T>() where T : Behaviour
        {
            if (TryGetComponent(out T control) && control.enabled)
            {
                _pausedControls.Add(control);
                control.enabled = false;
            }
        }

        private IEnumerator TiltView(Transform pivot, float from, float to, float duration, Image fade)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                pivot.localRotation = Quaternion.Euler(Mathf.Lerp(from, to, progress), 0f, 0f);
                if (fade != null)
                {
                    fade.color = new Color(0f, 0f, 0f, progress);
                }
                yield return null;
            }
        }
    }
}
