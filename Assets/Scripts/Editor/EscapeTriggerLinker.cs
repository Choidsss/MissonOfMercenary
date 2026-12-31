using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MIssionOfMercenary
{
    // Run1~Run5와 End를 한 그룹으로 묶고, ExitFromExplosion이 시작될 때 켜지도록 연결한다.
    public static class EscapeTriggerLinker
    {
        const string GROUP_NAME = "EscapeDialogues";
        const string START_NAME = "ExitFromExplosion";

        static readonly string[] ESCAPE_NAMES = { "Run1", "Run2", "Run3", "Run4", "Run5", "End" };

        [MenuItem("Tools/Link Escape Triggers")]
        private static void LinkTriggers()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            Dictionary<string, DialogueTrigger> triggers = new Dictionary<string, DialogueTrigger>();
            foreach (DialogueTrigger trigger in Object.FindObjectsByType<DialogueTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                triggers[trigger.name.Trim()] = trigger;
            }

            // 하나라도 없으면 아무것도 바꾸지 않는다.
            if (!triggers.TryGetValue(START_NAME, out DialogueTrigger start))
            {
                Debug.LogError($"{START_NAME}을 찾지 못해 바꾸지 않았습니다. 메인 씬을 연 뒤 실행해 주세요.");
                return;
            }

            foreach (string escapeName in ESCAPE_NAMES)
            {
                if (!triggers.ContainsKey(escapeName))
                {
                    Debug.LogError($"{escapeName}을 찾지 못해 바꾸지 않았습니다.");
                    return;
                }
            }

            SerializedObject startObject = new SerializedObject(start);
            SerializedProperty activateOnStart = startObject.FindProperty("_activateOnStart");
            if (activateOnStart.objectReferenceValue != null)
            {
                Debug.LogWarning($"{START_NAME}의 Activate On Start에 이미 {activateOnStart.objectReferenceValue.name}이 있어 바꾸지 않았습니다.");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Link Escape Triggers");

            GameObject group = new GameObject(GROUP_NAME);
            Undo.RegisterCreatedObjectUndo(group, "Create Escape Dialogues");
            EditorSceneManager.MoveGameObjectToScene(group, start.gameObject.scene);
            group.transform.SetParent(start.transform.parent, false);

            foreach (string escapeName in ESCAPE_NAMES)
            {
                Undo.SetTransformParent(triggers[escapeName].transform, group.transform, "Group Escape Dialogues");
            }

            Undo.RecordObject(group, "Disable Escape Dialogues");
            group.SetActive(false);
            activateOnStart.objectReferenceValue = group;
            startObject.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
            EditorSceneManager.MarkSceneDirty(start.gameObject.scene);
            Debug.Log($"{START_NAME}이 시작되면 {string.Join(", ", ESCAPE_NAMES)}이 켜지도록 연결했습니다. 씬을 저장해 주세요.");
        }
    }
}