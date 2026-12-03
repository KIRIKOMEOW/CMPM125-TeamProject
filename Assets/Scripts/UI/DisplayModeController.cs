using System.Collections;
using UnityEngine;

// Tracks the actual desktop window, including changes made by the OS or Alt+Enter.
public sealed class DisplayModeController : MonoBehaviour
{
    public const string WidthKey = "NightShift.WindowWidth";
    public const string HeightKey = "NightShift.WindowHeight";
    private Vector2Int lastSize;
    private Coroutine transition;

    // The web embed owns its fullscreen button.
    public static bool ShowRow(RuntimePlatform platform) => platform != RuntimePlatform.WebGLPlayer;

    // Restore the last client size or choose a centered-window preset for this monitor.
    public static Vector2Int WindowSize(RectInt workArea)
    {
        int width = PlayerPrefs.GetInt(WidthKey, 0);
        int height = PlayerPrefs.GetInt(HeightKey, 0);
        if (width > 0 && height > 0) return new Vector2Int(width, height);
        foreach (int preset in new[] { 1920, 1440, 960 })
        {
            int presetHeight = preset * 9 / 16;
            if (preset <= workArea.width * .9f && presetHeight <= workArea.height * .9f)
                return new Vector2Int(preset, presetHeight);
        }
        int units = Mathf.Max(1, Mathf.FloorToInt(.9f * Mathf.Min(workArea.width / 16f, workArea.height / 9f)));
        return new Vector2Int(16 * units, 9 * units);
    }

    // Save the observed client area, ignoring minimized or unavailable windows.
    public static void RememberSize(Vector2Int size)
    {
        if (size.x <= 0 || size.y <= 0) return;
        PlayerPrefs.SetInt(WidthKey, size.x);
        PlayerPrefs.SetInt(HeightKey, size.y);
    }

    private void Update()
    {
        if (Application.platform != RuntimePlatform.WindowsPlayer || Screen.fullScreen || transition != null) return;
        var size = new Vector2Int(Screen.width, Screen.height);
        if (size == lastSize) return;
        lastSize = size;
        RememberSize(size);
    }

    // Switch between native borderless fullscreen and the remembered resizable window.
    public void Toggle()
    {
        if (transition != null) return;
        var display = Screen.mainWindowDisplayInfo;
        if (Screen.fullScreen)
            transition = StartCoroutine(OpenWindow(display));
        else
        {
            RememberSize(new Vector2Int(Screen.width, Screen.height));
            PlayerPrefs.Save();
            Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
        }
    }

    private IEnumerator OpenWindow(DisplayInfo display)
    {
        var area = display.workArea;
        var size = WindowSize(area);
        Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
        for (int frame = 0; frame < 60; frame++)
        {
            yield return null;
            if (!Screen.fullScreen && Screen.width == size.x && Screen.height == size.y) break;
        }
        if (!Screen.fullScreen)
        {
            var position = new Vector2Int(area.x + Mathf.Max(0, (area.width - Screen.width) / 2),
                area.y + Mathf.Max(0, (area.height - Screen.height) / 2));
            yield return Screen.MoveMainWindowTo(display, position);
        }
        transition = null;
    }
}
