using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 탈출 대사(Run1~Run5, End)와 공장 로봇이 필요한 때에만 켜지도록 씬을 연결한다.
    // 이미 연결된 부분은 건너뛰므로 여러 번 실행해도 된다.
    public static class EscapeTriggerLinker
    {
        const string GROUP_NAME = "EscapeDialogues";
        const string LAB_NAME = "EntryLab";
        const string ESCAPE_START_NAME = "ExitFromExplosion";
        const string ROBOTS_NAME = "Robots_Factory";

        static readonly string[] ESCAPE_NAMES = { "Run1", "Run2", "Run3", "Run4", "Run5", "End" };

        [MenuItem("Tools/Link Escape Triggers")]
        private static void LinkTriggers()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowMessage("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            Dictionary<string, DialogueTrigger> triggers = new Dictionary<string, DialogueTrigger>();
            foreach (DialogueTrigger trigger in Object.FindObjectsByType<DialogueTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                triggers[trigger.name.Trim()] = trigger;
            }

            GameObject robots = FindSceneObject(ROBOTS_NAME);

            // 하나라도 없으면 아무것도 바꾸지 않는다.
            List<string> missingNames = new List<string>();
            foreach (string triggerName in ESCAPE_NAMES)
            {
                if (!triggers.ContainsKey(triggerName)) missingNames.Add(triggerName);
            }
            if (!triggers.ContainsKey(LAB_NAME)) missingNames.Add(LAB_NAME);
            if (!triggers.ContainsKey(ESCAPE_START_NAME)) missingNames.Add(ESCAPE_START_NAME);
            if (robots == null) missingNames.Add(ROBOTS_NAME);

            if (missingNames.Count > 0)
            {
                ShowMessage($"다음 오브젝트를 찾지 못해 바꾸지 않았습니다.\n{string.Join(", ", missingNames)}\n\n메인 씬을 연 뒤 실행해 주세요.");
                return;
            }

            DialogueTrigger labTrigger = triggers[LAB_NAME];
            DialogueTrigger escapeTrigger = triggers[ESCAPE_START_NAME];
            GameObject currentGroup = GetActivateTarget(escapeTrigger);
            GameObject currentRobots = GetActivateTarget(labTrigger);

            if ((currentGroup != null && currentGroup.name != GROUP_NAME) || (currentRobots != null && currentRobots != robots))
            {
                ShowMessage($"{ESCAPE_START_NAME} 또는 {LAB_NAME}의 Activate On Start에 다른 오브젝트가 연결되어 있어 바꾸지 않았습니다.");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Link Escape Triggers");
            int undoGroup = Undo.GetCurrentGroup();

            LinkEscapeDialogues(escapeTrigger, currentGroup, triggers);
            LinkRobots(labTrigger, escapeTrigger, robots);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(escapeTrigger.gameObject.scene);

            ShowMessage("연결했습니다.\n\n" +
                $"- {string.Join(", ", ESCAPE_NAMES)}: 탈출이 시작되면 켜집니다.\n" +
                $"- {ROBOTS_NAME}: 연구소에 들어가면 켜지고 탈출이 시작되면 꺼집니다.\n\n" +
                "다음 창에서 씬을 저장해 주세요.");
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        private static void LinkEscapeDialogues(DialogueTrigger escapeTrigger, GameObject group, Dictionary<string, DialogueTrigger> triggers)
        {
            if (group == null)
            {
                group = new GameObject(GROUP_NAME);
                Undo.RegisterCreatedObjectUndo(group, "Create Escape Dialogues");
                EditorSceneManager.MoveGameObjectToScene(group, escapeTrigger.gameObject.scene);
                group.transform.SetParent(escapeTrigger.transform.parent, false);
            }

            foreach (string escapeName in ESCAPE_NAMES)
            {
                Transform escapeDialogue = triggers[escapeName].transform;
                if (escapeDialogue.parent != group.transform)
                {
                    Undo.SetTransformParent(escapeDialogue, group.transform, "Group Escape Dialogues");
                }
            }

            SetActive(group, false);
            SetActivateTarget(escapeTrigger, group);
        }

        private static void LinkRobots(DialogueTrigger labTrigger, DialogueTrigger escapeTrigger, GameObject robots)
        {
            SetActive(robots, false);
            SetActivateTarget(labTrigger, robots);

            if (!escapeTrigger.TryGetComponent(out HideOnEscape hider))
            {
                hider = Undo.AddComponent<HideOnEscape>(escapeTrigger.gameObject);
            }

            SerializedObject hiderObject = new SerializedObject(hider);
            SerializedProperty targets = hiderObject.FindProperty("_targets");
            for (int i = 0; i < targets.arraySize; i++)
            {
                if (targets.GetArrayElementAtIndex(i).objectReferenceValue == robots) return;
            }

            targets.arraySize++;
            targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = robots;
            hiderObject.ApplyModifiedProperties();
        }

        private static GameObject FindSceneObject(string objectName)
        {
            foreach (Transform target in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (target.name.Trim() == objectName) return target.gameObject;
            }

            return null;
        }

        private static GameObject GetActivateTarget(DialogueTrigger trigger)
        {
            return new SerializedObject(trigger).FindProperty("_activateOnStart").objectReferenceValue as GameObject;
        }

        private static void SetActivateTarget(DialogueTrigger trigger, GameObject target)
        {
            SerializedObject triggerObject = new SerializedObject(trigger);
            triggerObject.FindProperty("_activateOnStart").objectReferenceValue = target;
            triggerObject.ApplyModifiedProperties();
        }

        private static void SetActive(GameObject target, bool isActive)
        {
            Undo.RecordObject(target, "Change Active State");
            target.SetActive(isActive);
        }

        private static void ShowMessage(string message)
        {
            EditorUtility.DisplayDialog("Link Escape Triggers", message, "확인");
        }
    }
}