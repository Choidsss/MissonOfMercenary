using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace MIssionOfMercenary
{
    public static class DialogueTableImporter
    {
        [MenuItem("Tools/Dialogue/대사 테이블 연결")]
        public static void ImportDialogue()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("Dialogue");
            var koreanTable = collection?.GetTable(new LocaleIdentifier("ko-KR")) as StringTable;

            if (koreanTable == null)
            {
                Debug.LogError("Dialogue 테이블의 ko-KR항목을 찾을 수 없습니다");
                return;
            }

            var folders = new[] { "Assets/DialogueAnimationAsset/SO/Dialogue" };
            var guids = AssetDatabase.FindAssets("t:DialogueSequence", folders);
            int addedCount = 0;
            int linkedCount = 0;

            foreach(string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);

                string prefix = Regex.Replace(sequence.name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();

                for (int i = 0;i < sequence.Lines.Count; i++)
                {
                    var line = sequence.Lines[i];

                    if (line == null || string.IsNullOrEmpty(line.Message))
                    {
                        continue;
                    }

                    if (!line.LocalizedMessage.IsEmpty)
                    {
                        continue;
                    }

                    string key = $"{prefix}_{i + 1:D2}";
                    var entry = koreanTable.GetEntry(key);

                    if (entry == null)
                    {
                        entry = koreanTable.AddEntry(key, line.Message);
                        addedCount++;
                    }
                    else if (entry.Value != line.Message)
                    {
                        Debug.LogWarning($"{key}의 기존 한글과 원문이 달라 연결은 건너뜁니다");
                        continue;
                    }

                    line.LocalizedMessage.SetReference(collection.SharedData.TableCollectionNameGuid, entry.KeyId);
                    EditorUtility.SetDirty(sequence);
                    linkedCount++;
                }

                EditorUtility.SetDirty(koreanTable);
                EditorUtility.SetDirty(collection.SharedData);
                AssetDatabase.SaveAssets();

                Debug.Log($"대사 테이블 등록 완료. 새 한글 항목 {addedCount}개, 대사 연결 {linkedCount}개");
            }
        }

    }
}
