using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WarehouseUiPass
{
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(WarehouseRenderingMigration.ScenePath);
        ArtUiMigration.Apply();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("UI_MIGRATION PASS");
    }
}
