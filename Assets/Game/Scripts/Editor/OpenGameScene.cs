using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace CompressionFactory.EditorTools
{
    // Ostatnio otwarta scena jest pamiętana tylko w Library/, więc świeży klon startuje z pustą sceną (niebieski ekran po Play).
    [InitializeOnLoad]
    static class OpenGameScene
    {
        const string ScenePath = "Assets/Scenes/SampleScene.unity";
        const string CheckedKey = "cf_open_game_scene_checked";

        static OpenGameScene()
        {
            if (SessionState.GetBool(CheckedKey, false)) return;
            EditorApplication.delayCall += OpenIfUntitled;
        }

        static void OpenIfUntitled()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(CheckedKey, true);
            var scene = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !string.IsNullOrEmpty(scene.path) || scene.isDirty) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }
}
