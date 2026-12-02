
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class WarehouseAnimationBuilder
{
    [MenuItem("Night Shift/Animate Environmental Lighting")]
    public static void AnimateLighting()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play Mode first.");
            return;
        }

        GameObject root = GameObject.Find(
            "Environmental Lighting"
        );

        if (root == null)
        {
            Debug.LogError(
                "Environmental Lighting object not found."
            );
            return;
        }

        int count = 0;

        foreach (SpriteRenderer sr in
            root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            string name = sr.gameObject.name.ToLowerInvariant();

            AnimatedLight light =
                sr.GetComponent<AnimatedLight>();

            if (light == null)
            {
                light = Undo.AddComponent<AnimatedLight>(
                    sr.gameObject
                );
            }

            Undo.RecordObject(light, "Configure Light");

            light.randomPhase = true;
            light.maximumBrightness = 1f;

            if (name.Contains("security"))
            {
                light.mode = AnimatedLight.LightMode.Pulse;
                light.minimumBrightness = 0.25f;
                light.speed = 0.65f;
            }
            else if (name.Contains("server"))
            {
                light.mode = AnimatedLight.LightMode.Pulse;
                light.minimumBrightness = 0.75f;
                light.speed = 0.45f;
            }
            else if (name.Contains("storage"))
            {
                light.mode = AnimatedLight.LightMode.Flicker;
                light.minimumBrightness = 0.65f;
                light.flickerChance = 0.08f;
                light.speed = 0.7f;
            }
            else if (name.Contains("loading"))
            {
                light.mode = AnimatedLight.LightMode.Flicker;
                light.minimumBrightness = 0.55f;
                light.flickerChance = 0.12f;
                light.speed = 0.8f;
            }
            else if (name.Contains("vent"))
            {
                light.mode = AnimatedLight.LightMode.Steady;
                light.minimumBrightness = 1f;
            }
            else
            {
                light.mode = AnimatedLight.LightMode.Steady;
                light.minimumBrightness = 1f;
            }

            EditorUtility.SetDirty(light);
            count++;
        }

        EditorSceneManager.MarkSceneDirty(root.scene);

        Debug.Log(
            "Night Shift: configured " + count +
            " environmental lights."
        );
    }
}
