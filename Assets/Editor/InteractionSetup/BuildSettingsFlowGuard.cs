using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Automatically ensures every required Sort It Out! scene is registered and ENABLED (enabled = true)
    /// in ProjectSettings/EditorBuildSettings.asset in the exact canonical gameflow order:
    ///   [0] MainMenu -> [1] PowerupsShop -> [2] LevelSelect -> [3] Tutorial ->
    ///   [4..7] Levels 1-4 -> [8] SortingMinigame -> [9] TEST AREA -> [10] Interaction.
    /// Prevents Unity from ever leaving scenes unchecked (enabled: 0), which breaks all SceneManager.LoadScene transitions.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildSettingsFlowGuard
    {
        public static readonly string[] CanonicalFlowScenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/PowerupsShop.unity",
            "Assets/Scenes/LevelSelect.unity",
            "Assets/Levels/Tutorial.unity",
            "Assets/Levels/Level 1 - Paul's House.unity",
            "Assets/Levels/Level 2 - MJ's House.unity",
            "Assets/Levels/Level 3 - Benggg's House.unity",
            "Assets/Levels/Level 4 - Adrianne's House.unity",
            "Assets/Scenes/SortingMinigame.unity",
            "Assets/Levels/TEST AREA.unity",
            "Assets/Scenes/Interaction.unity"
        };

        static BuildSettingsFlowGuard()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureCanonicalBuildSettings(false);
            };
        }

        [MenuItem("Tools/Sort It Out/Fix Build Settings Scene Flow")]
        public static void FixBuildSettingsMenu()
        {
            EnsureCanonicalBuildSettings(true);
        }

        public static void EnsureCanonicalBuildSettings(bool forceLog)
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            List<EditorBuildSettingsScene> desired = new List<EditorBuildSettingsScene>();

            for (int i = 0; i < CanonicalFlowScenes.Length; i++)
            {
                string path = CanonicalFlowScenes[i];
                if (File.Exists(path))
                {
                    desired.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            // Preserve any extra valid user scenes (enabled) at the end
            if (current != null)
            {
                for (int i = 0; i < current.Length; i++)
                {
                    string p = current[i].path;
                    if (!string.IsNullOrEmpty(p) && File.Exists(p) && !desired.Exists(s => s.path == p))
                    {
                        desired.Add(new EditorBuildSettingsScene(p, current[i].enabled));
                    }
                }
            }

            bool needsUpdate = current == null || current.Length != desired.Count;
            if (!needsUpdate)
            {
                for (int i = 0; i < desired.Count; i++)
                {
                    if (current[i].path != desired[i].path || current[i].enabled != desired[i].enabled)
                    {
                        needsUpdate = true;
                        break;
                    }
                }
            }

            if (needsUpdate)
            {
                EditorBuildSettings.scenes = desired.ToArray();
                Debug.Log($"[BuildSettingsFlowGuard] Restored & enabled all {desired.Count} gameflow scenes in Build Settings (MainMenu [0] -> Shop -> LevelSelect -> Tutorial -> Levels 1-4 -> SortingMinigame -> TEST AREA).");
            }
            else if (forceLog)
            {
                Debug.Log($"[BuildSettingsFlowGuard] All {desired.Count} gameflow scenes are already enabled and aligned in Build Settings.");
            }
        }
    }
}
