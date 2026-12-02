
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class WarehouseLightingBuilder
{
    private const string RootName = "Environmental Lighting";

    [MenuItem("Night Shift/Generate Environmental Lighting")]
    public static void GenerateLighting()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play Mode before generating lighting.");
            return;
        }

        Sprite glow = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Art/Sprites/ui_glow.png"
        );

        if (glow == null)
        {
            Debug.LogError("Glow sprite not found.");
            return;
        }

        // Only replace previously generated lighting.
        GameObject existing = GameObject.Find(RootName);

        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Generate Lighting");

        // ---------- Storage ----------

        Color storage = new Color(0.71f, 0.83f, 1f, 0.25f);

        CreateLight(root, glow, "Storage Light 01",
            new Vector2(-15f, 10f), new Vector2(7f, 7f), storage);

        CreateLight(root, glow, "Storage Light 02",
            new Vector2(-8f, 10f), new Vector2(7f, 7f), storage);

        CreateLight(root, glow, "Storage Entrance",
            new Vector2(-11f, 4f), new Vector2(8f, 5f), storage);

        // ---------- Server Room ----------

        Color server = new Color(0.15f, 0.8f, 1f, 0.32f);

        for (int i = 0; i < 3; i++)
        {
            CreateLight(root, glow, "Server Light " + (i + 1),
                new Vector2(7f + i * 4.5f, 9f),
                new Vector2(5f, 8f), server);
        }

        CreateLight(root, glow, "Server Console Light",
            new Vector2(11.5f, 4f),
            new Vector2(6f, 5f), server);

        // ---------- Loading Bay ----------

        Color loading = new Color(1f, 0.65f, 0.25f, 0.28f);

        CreateLight(root, glow, "Loading Light 01",
            new Vector2(-15f, -9f),
            new Vector2(9f, 8f), loading);

        CreateLight(root, glow, "Loading Light 02",
            new Vector2(-7f, -9f),
            new Vector2(8f, 8f), loading);

        // ---------- Security Bay ----------

        Color security = new Color(1f, 0.18f, 0.15f, 0.23f);

        CreateLight(root, glow, "Security Light 01",
            new Vector2(8f, -7f),
            new Vector2(7f, 7f), security);

        CreateLight(root, glow, "Security Light 02",
            new Vector2(17f, -10f),
            new Vector2(7f, 7f), security);

        // ---------- Central Corridor ----------

        Color corridor = new Color(0.8f, 0.86f, 1f, 0.18f);

        for (int i = 0; i < 5; i++)
        {
            CreateLight(root, glow, "Corridor Light " + (i + 1),
                new Vector2(0f, -10f + i * 5f),
                new Vector2(6f, 7f), corridor);
        }

        // ---------- Spawn Vents ----------

        GameObject spawnRoot = GameObject.Find("Spawn Points");

        if (spawnRoot != null)
        {
            int index = 1;

            foreach (Transform spawn in spawnRoot.transform)
            {
                CreateLight(root, glow, "Vent Light " + index,
                    spawn.position,
                    new Vector2(2.5f, 2.5f),
                    new Color(1f, 0.12f, 0.08f, 0.25f));

                index++;
            }
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        Debug.Log("Warehouse environmental lighting generated.");
    }

    private static void CreateLight(
        GameObject parent,
        Sprite sprite,
        string name,
        Vector2 position,
        Vector2 size,
        Color color)
    {
        GameObject light = new GameObject(name);

        light.transform.SetParent(parent.transform);
        light.transform.position = new Vector3(
            position.x, position.y, 0f
        );

        light.transform.localScale = new Vector3(
            size.x / sprite.bounds.size.x,
            size.y / sprite.bounds.size.y,
            1f
        );

        SpriteRenderer sr = light.AddComponent<SpriteRenderer>();

        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = -80;
    }
}
