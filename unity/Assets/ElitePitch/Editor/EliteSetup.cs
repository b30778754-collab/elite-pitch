// Elite Pitch — один раз настраивает проект под телефон: портретная ориентация, название, значок.
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ElitePitch.EditorTools
{
    [InitializeOnLoad]
    static class EliteSetup
    {
        static EliteSetup() { EditorApplication.delayCall += Apply; }

        [MenuItem("Elite Pitch/Настроить проект для телефона")]
        static void ApplyMenu() { Apply(true); }

        static void Apply() { Apply(false); }

        static void Apply(bool force)
        {
            if (!force && PlayerSettings.productName == "Elite Pitch") return;
            PlayerSettings.productName = "Elite Pitch";
            PlayerSettings.companyName = "Ramzan";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ramzan.elitepitch");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.ramzan.elitepitch");
            foreach (var guid in AssetDatabase.FindAssets("icon t:Texture2D"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("ElitePitch")) continue;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
                break;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Elite Pitch: проект настроен для телефона (портрет, название, значок).");
        }
    }
}
#endif
