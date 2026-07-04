#if UNITY_EDITOR
using UnityEditor;

namespace CPRGame.Editor
{
    /// <summary>
    /// Unity 6000.5 compatibility: input for UI buttons + keyboard, and default scene in build.
    /// </summary>
    public static class CPRUnity6Setup
    {
        public static void ApplyProjectFixes()
        {
            CPRURPSetup.EnsureURP();

            var scenePath = "Assets/Scenes/CPRTraining.unity";
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || scenes[0].path != scenePath)
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(scenePath, true)
                };
            }
        }
    }
}
#endif
