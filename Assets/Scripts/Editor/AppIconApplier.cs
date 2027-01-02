using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MIssionOfMercenary
{
    public static class AppIconApplier
    {
        const string ICON_PATH = "Assets/Resources/AppIcon.png";
        const string PRODUCT_NAME = "MissionOfMercenary";
        const string ASKED_KEY = "AppIconApplier.Asked";

        [InitializeOnLoadMethod]
        private static void ScheduleAsk()
        {
            EditorApplication.delayCall += AskOnce;
        }

        private static void AskOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(ASKED_KEY, false) || IsApplied())
            {
                return;
            }

            SessionState.SetBool(ASKED_KEY, true);
            if (EditorUtility.DisplayDialog("아이콘과 제목 적용",
                $"게임 아이콘을 AppIcon으로, 제목을 {PRODUCT_NAME}(으)로 바꿀까요?", "적용", "나중에"))
            {
                Apply();
            }
        }

        private static bool IsApplied()
        {
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_PATH);
            Texture2D[] icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            return icon != null && icons.Length > 0 && icons[0] == icon && PlayerSettings.productName == PRODUCT_NAME;
        }

        [MenuItem("Tools/Apply App Icon And Title")]
        private static void Apply()
        {
            AssetDatabase.ImportAsset(ICON_PATH);
            TextureImporter importer = AssetImporter.GetAtPath(ICON_PATH) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"아이콘을 찾지 못했습니다: {ICON_PATH}");
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_PATH);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.productName = PRODUCT_NAME;
            AssetDatabase.SaveAssets();
            Debug.Log($"아이콘과 제목을 적용했습니다: {PRODUCT_NAME}", icon);
        }
    }
}