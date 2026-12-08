#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

[InitializeOnLoad]
public static class PoolSceneSetup {
    static PoolSceneSetup() { EditorApplication.delayCall += EnsureScene; }
    public static void EnsureScene() {
        const string path="Assets/PoolGame.unity";
        if(!System.IO.Directory.Exists("Assets")) return;
        if(!System.IO.File.Exists(path)) {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Pool Game Bootstrap").AddComponent<PoolGameBootstrap>();
            EditorSceneManager.SaveScene(scene,path);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        AssetDatabase.SaveAssets();
    }
}
public class PoolPreBuild : IPreprocessBuildWithReport {
    public int callbackOrder=>-1000;
    public void OnPreprocessBuild(BuildReport report) { PoolSceneSetup.EnsureScene(); }
}
#endif
