using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace CapitalBuilder.Editor
{
    public static class OpenCapitalMenu
    {
        public static void Launch()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                const string menu = "Assets/Scenes/SampleScene.unity";
                if (SceneManager.GetActiveScene().path != menu)
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                    EditorSceneManager.OpenScene(menu);
                }
                EditorApplication.EnterPlaymode();
            };
        }
    }
}
