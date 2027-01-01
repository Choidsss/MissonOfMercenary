using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MIssionOfMercenary
{
    // 연구소 경보음, 경광등, 사이렌 카메라 전환을 한 번에 만들고 연결한다.
    // 이미 만든 것은 다시 만들지 않고 연결만 새로 하므로 여러 번 실행해도 된다.
    public static class LabAlarmCreator
    {
        const string TITLE = "Create Lab Alarm";
        const string START_NAME = "LookAtRobot";
        const string STOP_NAME = "Run5";
        const string LAB_AREA_NAME = "Area_Laboratory";
        const string SIREN_NAME = "Siren";
        const string SIREN_CAMERA_NAME = "SirenCamera";
        const string SOUND_PATH = "Assets/Sci-Fi Alarm SFX/Sci_Fi_Alarm_Loop_13.wav";
        const string SEQUENCE_PATH = "Assets/DialogueAnimationAsset/SO/Dialogue/LookAtRobots.asset";
        const string BEACON_FOLDER = "Assets/Prefabs/Objects/SirenBeacon";

        // "(사이렌)" 대사가 있는 줄. 첫 줄이 1이다.
        const int START_LINE = 7;

        // 평소에는 꺼 두어야 하는 연출용 카메라.
        static readonly string[] CUTSCENE_CAMERAS = { "Explosion", "CameraOverView", SIREN_CAMERA_NAME };

        [MenuItem("Tools/Create Lab Alarm")]
        private static void CreateAlarm()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowMessage("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            DialogueTrigger startTrigger = FindInScene<DialogueTrigger>(START_NAME);
            DialogueTrigger stopTrigger = FindInScene<DialogueTrigger>(STOP_NAME);
            Transform labArea = FindInScene<Transform>(LAB_AREA_NAME);
            Transform siren = FindInScene<Transform>(SIREN_NAME);
            Camera sirenCamera = FindInScene<Camera>(SIREN_CAMERA_NAME);
            PatrolOverView patrolView = FindPatrolView();
            AudioClip sound = AssetDatabase.LoadAssetAtPath<AudioClip>(SOUND_PATH);
            DialogueSequence sequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(SEQUENCE_PATH);

            // 하나라도 없으면 아무것도 바꾸지 않는다.
            string missing = "";
            if (startTrigger == null) missing += $"\n- {START_NAME}";
            if (stopTrigger == null) missing += $"\n- {STOP_NAME}";
            if (labArea == null) missing += $"\n- {LAB_AREA_NAME}";
            if (siren == null) missing += $"\n- {SIREN_NAME}";
            if (sirenCamera == null) missing += $"\n- {SIREN_CAMERA_NAME}";
            if (patrolView == null) missing += "\n- PatrolOverView";
            if (sound == null) missing += $"\n- {SOUND_PATH}";
            if (sequence == null) missing += $"\n- {SEQUENCE_PATH}";
            if (missing.Length > 0)
            {
                ShowMessage($"다음을 찾지 못해 바꾸지 않았습니다.{missing}\n\n메인 씬을 연 뒤 실행해 주세요.");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(TITLE);
            int undoGroup = Undo.GetCurrentGroup();

            LabAlarm alarm = LinkAlarm(labArea, sound, sequence, startTrigger, stopTrigger);
            LinkView(startTrigger, patrolView, sirenCamera, alarm);
            string placement = PlaceBeacons(siren, sirenCamera.transform);
            DisableCutsceneCameras();

            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = siren.gameObject;
            EditorSceneManager.MarkSceneDirty(siren.gameObject.scene);
            ShowMessage($"완료했습니다.\n\n- {START_NAME} 대사 {START_LINE}번째 줄에서 경보와 카메라 전환 시작\n- {STOP_NAME}에서 경보 정지\n- 경광등: {placement}\n\n다음 창에서 씬을 저장해 주세요.");
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        private static LabAlarm LinkAlarm(Transform labArea, AudioClip sound, DialogueSequence sequence, DialogueTrigger startTrigger, DialogueTrigger stopTrigger)
        {
            LabAlarm alarm = Object.FindFirstObjectByType<LabAlarm>(FindObjectsInactive.Include);
            if (alarm == null)
            {
                alarm = CreateAlarmObject(labArea, sound);
            }

            SerializedObject alarmObject = new SerializedObject(alarm);
            alarmObject.FindProperty("_startTrigger").objectReferenceValue = startTrigger;
            alarmObject.FindProperty("_startSequence").objectReferenceValue = sequence;
            alarmObject.FindProperty("_startLine").intValue = START_LINE;
            alarmObject.FindProperty("_stopTrigger").objectReferenceValue = stopTrigger;
            alarmObject.ApplyModifiedProperties();
            return alarm;
        }

        private static LabAlarm CreateAlarmObject(Transform labArea, AudioClip sound)
        {
            GameObject alarm = new GameObject("LabAlarm");
            Undo.RegisterCreatedObjectUndo(alarm, TITLE);
            EditorSceneManager.MoveGameObjectToScene(alarm, labArea.gameObject.scene);
            alarm.transform.position = labArea.position + Vector3.up * 5f;

            AudioSource source = alarm.AddComponent<AudioSource>();
            source.clip = sound;
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0.35f;
            source.priority = 32;
            source.dopplerLevel = 0f;
            source.spatialBlend = 1f;
            // Run5에서 멈추는 것이 느껴지도록 그곳에서도 절반 정도 크기로 들리게 한다.
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 40f;
            source.maxDistance = 400f;
            return alarm.AddComponent<LabAlarm>();
        }

        // UI와 플레이어 카메라는 순찰 로봇 연출에 연결된 것을 그대로 사용한다.
        private static void LinkView(DialogueTrigger startTrigger, PatrolOverView patrolView, Camera sirenCamera, LabAlarm alarm)
        {
            if (!startTrigger.TryGetComponent(out SirenView view))
            {
                view = Undo.AddComponent<SirenView>(startTrigger.gameObject);
            }

            SerializedObject source = new SerializedObject(patrolView);
            SerializedObject target = new SerializedObject(view);
            foreach (string field in new[] { "_dialoguePlayer", "_crossHairUI", "_vitalUI", "_weaponUI", "_weaponCam", "_mainCam" })
            {
                target.FindProperty(field).objectReferenceValue = source.FindProperty(field).objectReferenceValue;
            }
            target.FindProperty("_overViewCam").objectReferenceValue = sirenCamera;
            target.FindProperty("_alarm").objectReferenceValue = alarm;
            target.ApplyModifiedProperties();

            // 경광등의 빛 번짐이 보이도록 후처리를 켠다.
            UniversalAdditionalCameraData cameraData = sirenCamera.GetUniversalAdditionalCameraData();
            Undo.RecordObject(cameraData, TITLE);
            cameraData.renderPostProcessing = true;
        }

        private static string PlaceBeacons(Transform siren, Transform sirenCamera)
        {
            if (siren.GetComponentInChildren<SirenBeacon>(true) != null)
            {
                return "이미 있어서 그대로 두었습니다.";
            }

            GameObject prefab = GetBeaconPrefab();
            Physics.SyncTransforms();

            // 하나는 사이렌 카메라가 바라보는 면에, 하나는 Siren 위치에서 가장 가까운 면에 붙인다.
            bool isOnView = Physics.Raycast(sirenCamera.position, sirenCamera.forward, out RaycastHit viewHit, 40f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (isOnView)
            {
                CreateBeacon(prefab, siren, "SirenBeacon_View", viewHit.point, viewHit.normal);
            }
            else
            {
                CreateBeacon(prefab, siren, "SirenBeacon_View", sirenCamera.position + sirenCamera.forward * 5f, -sirenCamera.forward);
            }

            bool isOnSurface = TryFindNearestSurface(siren.position, out RaycastHit nearHit);
            CreateBeacon(prefab, siren, "SirenBeacon_Siren", isOnSurface ? nearHit.point : siren.position, isOnSurface ? nearHit.normal : Vector3.up);

            return isOnView && isOnSurface
                ? "2개를 벽이나 천장에 붙였습니다."
                : "2개를 만들었지만 벽을 찾지 못한 것이 있습니다. 위치를 직접 맞춰 주세요.";
        }

        private static bool TryFindNearestSurface(Vector3 origin, out RaycastHit nearest)
        {
            nearest = default;
            bool isFound = false;
            foreach (Vector3 direction in new[] { Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                if (Physics.Raycast(origin, direction, out RaycastHit hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    (!isFound || hit.distance < nearest.distance))
                {
                    nearest = hit;
                    isFound = true;
                }
            }

            return isFound;
        }

        private static void CreateBeacon(GameObject prefab, Transform parent, string beaconName, Vector3 position, Vector3 normal)
        {
            GameObject beacon = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(beacon, TITLE);
            beacon.name = beaconName;
            beacon.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, normal));
        }

        private static GameObject GetBeaconPrefab()
        {
            string prefabPath = $"{BEACON_FOLDER}/SirenBeacon.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                return prefab;
            }

            if (!AssetDatabase.IsValidFolder(BEACON_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs/Objects", "SirenBeacon");
            }

            Material body = CreateMaterial("SirenBody", new Color(0.05f, 0.05f, 0.05f), Color.black);
            Material lampOff = CreateMaterial("SirenLampOff", new Color(0.35f, 0.02f, 0.02f), Color.black);
            Material lampOn = CreateMaterial("SirenLampOn", Color.red, new Color(1f, 0.03f, 0.02f) * 6f);

            GameObject root = new GameObject("SirenBeacon");
            CreatePart(root.transform, PrimitiveType.Cylinder, "Base", new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.05f, 0.6f), body);
            Renderer lamp = CreatePart(root.transform, PrimitiveType.Cylinder, "Lamp", new Vector3(0f, 0.25f, 0f), new Vector3(0.42f, 0.15f, 0.42f), lampOff);
            Renderer lampTop = CreatePart(root.transform, PrimitiveType.Sphere, "LampTop", new Vector3(0f, 0.4f, 0f), new Vector3(0.42f, 0.25f, 0.42f), lampOff);

            Transform rotor = new GameObject("Rotor").transform;
            rotor.SetParent(root.transform, false);
            rotor.localPosition = new Vector3(0f, 0.35f, 0f);
            CreateBeam(rotor, 0f);
            CreateBeam(rotor, 180f);
            rotor.gameObject.SetActive(false);

            SerializedObject beacon = new SerializedObject(root.AddComponent<SirenBeacon>());
            beacon.FindProperty("_rotor").objectReferenceValue = rotor;
            SerializedProperty lamps = beacon.FindProperty("_lampRenderers");
            lamps.arraySize = 2;
            lamps.GetArrayElementAtIndex(0).objectReferenceValue = lamp;
            lamps.GetArrayElementAtIndex(1).objectReferenceValue = lampTop;
            beacon.FindProperty("_offMaterial").objectReferenceValue = lampOff;
            beacon.FindProperty("_onMaterial").objectReferenceValue = lampOn;
            beacon.ApplyModifiedPropertiesWithoutUndo();

            prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material CreateMaterial(string materialName, Color color, Color emission)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            if (emission != Color.black)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", emission);
            }

            AssetDatabase.CreateAsset(material, $"{BEACON_FOLDER}/{materialName}.mat");
            return material;
        }

        private static Renderer CreatePart(Transform parent, PrimitiveType type, string partName, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;

            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        private static void CreateBeam(Transform rotor, float yaw)
        {
            Light beam = new GameObject("Beam").AddComponent<Light>();
            beam.transform.SetParent(rotor, false);
            // 붙어 있는 면에서 조금 떨어진 방향을 비춘다.
            beam.transform.localRotation = Quaternion.Euler(-10f, yaw, 0f);
            beam.type = LightType.Spot;
            beam.color = new Color(1f, 0.05f, 0.03f);
            beam.intensity = 60f;
            beam.range = 20f;
            beam.spotAngle = 80f;
            beam.innerSpotAngle = 30f;
            beam.shadows = LightShadows.None;
        }

        // 켜진 카메라는 화면에 보이지 않아도 씬 전체를 다시 그리므로 연출이 시작될 때까지 꺼 둔다.
        private static void DisableCutsceneCameras()
        {
            foreach (string cameraName in CUTSCENE_CAMERAS)
            {
                Camera camera = FindInScene<Camera>(cameraName);
                if (camera == null) continue;

                Undo.RecordObject(camera, TITLE);
                camera.enabled = false;

                // 소리는 항상 플레이어 위치에서 듣는다.
                if (camera.TryGetComponent(out AudioListener listener))
                {
                    Undo.RecordObject(listener, TITLE);
                    listener.enabled = false;
                }
            }
        }

        private static PatrolOverView FindPatrolView()
        {
            foreach (PatrolOverView view in Object.FindObjectsByType<PatrolOverView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(view is SirenView)) return view;
            }

            return null;
        }

        private static T FindInScene<T>(string objectName) where T : Component
        {
            foreach (T component in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (component.name.Trim() == objectName) return component;
            }

            return null;
        }

        private static void ShowMessage(string message)
        {
            EditorUtility.DisplayDialog(TITLE, message, "확인");
        }
    }
}