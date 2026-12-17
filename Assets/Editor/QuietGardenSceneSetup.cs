using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class QuietGardenSceneSetup
{
    static QuietGardenSceneSetup()
    {
        EditorApplication.delayCall += CreateSceneOnce;
    }

    static void CreateSceneOnce()
    {
        const string scenePath = "Assets/Scenes/QuietGarden.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Quiet Garden");
        root.AddComponent<QuietGardenGame>();
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Quiet Garden scene created.");
    }
}
