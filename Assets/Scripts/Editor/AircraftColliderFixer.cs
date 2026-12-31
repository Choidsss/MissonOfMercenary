using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MIssionOfMercenary
{
    // FA_N26 비행기 프리팹의 Box Collider를 빼고 실제 모양대로 Mesh Collider를 붙인다.
    public static class AircraftColliderFixer
    {
        const string PREFAB_PATH = "Assets/Maps/RTS_Modern_Combat_Vehicle_Pack_Free/FA_N26/0_Prefabs/FA_N26_Color_0_Prefab.prefab";

        [MenuItem("Tools/Fix FA_N26 Collider")]
        private static void FixCollider()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("플레이를 멈춘 뒤에 실행해 주세요.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PREFAB_PATH);
            try
            {
                HashSet<Renderer> lowerLodRenderers = GetLowerLodRenderers(root);
                List<MeshFilter> targets = new List<MeshFilter>();
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.sharedMesh != null && filter.TryGetComponent(out MeshRenderer renderer) &&
                        renderer.enabled && !lowerLodRenderers.Contains(renderer))
                    {
                        targets.Add(filter);
                    }
                }

                // 붙일 메시가 없으면 기존 콜라이더를 그대로 둔다.
                if (targets.Count == 0)
                {
                    Debug.LogError("비행기 메시를 찾지 못해 바꾸지 않았습니다.");
                    return;
                }

                BoxCollider[] boxes = root.GetComponentsInChildren<BoxCollider>(true);
                foreach (BoxCollider box in boxes)
                {
                    Object.DestroyImmediate(box);
                }

                foreach (MeshFilter target in targets)
                {
                    if (!target.TryGetComponent(out MeshCollider collider))
                    {
                        collider = target.gameObject.AddComponent<MeshCollider>();
                    }

                    collider.sharedMesh = target.sharedMesh;
                    collider.convex = false;
                    collider.isTrigger = false;
                    collider.enabled = true;
                }

                PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool isSaved);
                if (isSaved)
                {
                    Debug.Log($"FA_N26: Box Collider {boxes.Length}개를 빼고 Mesh Collider {targets.Count}개를 적용했습니다.");
                }
                else
                {
                    Debug.LogError("FA_N26 프리팹을 저장하지 못했습니다.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 멀리서만 보이는 간략한 메시는 겹치므로 제외한다.
        private static HashSet<Renderer> GetLowerLodRenderers(GameObject root)
        {
            HashSet<Renderer> renderers = new HashSet<Renderer>();
            foreach (LODGroup group in root.GetComponentsInChildren<LODGroup>())
            {
                LOD[] lods = group.GetLODs();
                for (int i = 1; i < lods.Length; i++)
                {
                    renderers.UnionWith(lods[i].renderers);
                }

                if (lods.Length > 0) renderers.ExceptWith(lods[0].renderers);
            }

            return renderers;
        }
    }
}