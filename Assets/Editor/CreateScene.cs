using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreateScene
{
    [MenuItem("Campus Rush/Verify reference shifts")]
    public static void Verify()
    {
        var temporary=new GameObject("Reference shift verification");
        try { temporary.AddComponent<Dispatch>().VerifyReferenceShifts(); }
        finally { Object.DestroyImmediate(temporary); }
    }

    [MenuItem("Campus Rush/Create playable scene")]
    public static void Run()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        new GameObject("Dispatch controller").AddComponent<Dispatch>();
        EditorSceneManager.SaveScene(scene,"Assets/CampusRush.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/CampusRush.unity",true)};
    }
}
