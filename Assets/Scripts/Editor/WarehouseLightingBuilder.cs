using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WarehouseLightingBuilder
{
    [MenuItem("Night Shift/Generate Environmental Lighting")]
    public static void GenerateLighting()
    {
        var root = GameObject.Find("Environmental Lighting");
        if (EditorApplication.isPlaying || root == null) return;
        LightingPass2.Apply();
        EditorSceneManager.MarkSceneDirty(root.scene);
    }
}
