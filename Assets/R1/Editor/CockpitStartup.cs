using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apex.R1.Editor
{
    internal static class CockpitStartup
    {
        [InitializeOnLoadMethod]
        static void ScheduleFirstOpen()
        {
            if (!Application.isBatchMode)
                EditorApplication.delayCall += OpenInitialScene;
        }

        static void OpenInitialScene()
        {
            const string seen = "Apex.R1.InitialSceneChecked";
            if (SessionState.GetBool(seen, false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += OpenInitialScene;
                return;
            }
            SessionState.SetBool(seen, true);
            var current = SceneManager.GetActiveScene();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.sceneCount == 1 &&
                current.IsValid() && current.isLoaded && !current.isDirty && string.IsNullOrEmpty(current.path))
                EditorSceneManager.OpenScene(R1Build.CockpitScene);
        }
    }
}
