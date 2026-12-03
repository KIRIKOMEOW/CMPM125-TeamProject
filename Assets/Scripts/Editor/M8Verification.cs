using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Checks the shipping scene, localized display controls and persisted window dimensions.
public static class M8Verification
{
    // Run in a batch editor against the production scene.
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch verification only.");
        EditorSceneManager.OpenScene("Assets/Scenes/NightShift.unity");
        var canvas = GameObject.Find("UI Canvas");
        Require(canvas.GetComponent<DisplayModeController>() != null, "Display controller");
        var options = canvas.GetComponentInChildren<OptionsController>(true);
        var row = new SerializedObject(options);
        Require(row.FindProperty("displayButton").objectReferenceValue is Button, "Display button");
        Require(row.FindProperty("displayValue").objectReferenceValue is Text, "Display value");
        var caption = (GameObject)row.FindProperty("displayCaption").objectReferenceValue;
        var label = new SerializedObject(caption.GetComponent<LocalizedText>());
        Require(label.FindProperty("key").stringValue == "options.display", "Display caption");
        CheckLabel("options.display", "DISPLAY", "显示模式");
        CheckLabel("options.fullscreen", "FULLSCREEN", "全屏");
        CheckLabel("options.windowed", "WINDOWED", "窗口");
        Require(!DisplayModeController.ShowRow(RuntimePlatform.WebGLPlayer), "Web visibility");
        Require(DisplayModeController.ShowRow(RuntimePlatform.WindowsPlayer), "Windows visibility");
        int oldWidth = PlayerPrefs.GetInt(DisplayModeController.WidthKey, -1);
        int oldHeight = PlayerPrefs.GetInt(DisplayModeController.HeightKey, -1);
        try
        {
            PlayerPrefs.DeleteKey(DisplayModeController.WidthKey);
            PlayerPrefs.DeleteKey(DisplayModeController.HeightKey);
            var area = new RectInt(0, 0, 2560, 1400);
            Require(DisplayModeController.WindowSize(area) == new Vector2Int(1920, 1080), "Largest preset");
            Require(DisplayModeController.WindowSize(new RectInt(0, 0, 1920, 1040)) == new Vector2Int(1440, 810), "Medium preset");
            Require(DisplayModeController.WindowSize(new RectInt(0, 0, 1280, 720)) == new Vector2Int(960, 540), "Small preset");
            var resized = new Vector2Int(801, 601);
            DisplayModeController.RememberSize(resized);
            DisplayModeController.RememberSize(Vector2Int.zero);
            Require(DisplayModeController.WindowSize(area) == resized, "Window size round trip");
        }
        finally
        {
            Restore(DisplayModeController.WidthKey, oldWidth);
            Restore(DisplayModeController.HeightKey, oldHeight);
            PlayerPrefs.Save();
        }
        Debug.Log("M8_VERIFY PASS");
    }

    private static void Restore(string key, int value)
    {
        if (value < 0) PlayerPrefs.DeleteKey(key);
        else PlayerPrefs.SetInt(key, value);
    }

    private static void CheckLabel(string key, string english, string chinese)
    {
        Require(Loc.Get(key, Language.English) == english && Loc.Get(key, Language.Chinese) == chinese, key);
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}
