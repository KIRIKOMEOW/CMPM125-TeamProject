using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using PixelCamera = UnityEngine.Rendering.Universal.PixelPerfectCamera;

public static class WarehouseRenderingMigration
{
    internal const string ScenePath = "Assets/Scenes/NightShift.unity";
    internal const string Urp = "Packages/com.unity.render-pipelines.universal/Runtime/";
    private const string Settings = "Assets/Settings/NightShift";
    internal static Material SpriteMaterial(bool lit) =>
        AssetDatabase.LoadAssetAtPath<Material>(Urp + "Materials/Sprite-" + (lit ? "Lit" : "Unlit") + "-Default.mat");

    internal static Color ColorOf(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    internal static T Child<T>(Transform parent, string name) where T : Component
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
        }
        return child.TryGetComponent(out T component) ? component : child.gameObject.AddComponent<T>();
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        ConfigurePipeline();
        Camera cam = Camera.main;
        foreach (var component in cam.GetComponents<MonoBehaviour>())
            if (component != null && component.GetType().FullName == "UnityEngine.U2D.PixelPerfectCamera")
                Object.DestroyImmediate(component);
        PixelCamera pixel = cam.GetComponent<PixelCamera>() ?? cam.gameObject.AddComponent<PixelCamera>();
        pixel.assetsPPU = 48;
        pixel.refResolutionX = 960;
        pixel.refResolutionY = 540;
        pixel.gridSnapping = PixelCamera.GridSnapping.UpscaleRenderTexture;
        pixel.cropFrame = PixelCamera.CropFrame.StretchFill;
        var pixelSettings = new SerializedObject(pixel);
        pixelSettings.FindProperty("m_FilterMode").enumValueIndex = 1;
        pixelSettings.ApplyModifiedPropertiesWithoutUndo();
        cam.allowHDR = true;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var scene = cam.gameObject.scene;
        Transform env = GameObject.Find("Environmental Lighting").transform;
        Light2D ambient = Child<Light2D>(env, "Night Ambient");
        ambient.lightType = Light2D.LightType.Global;
        ambient.color = ColorOf("AAC3EF");
        ambient.intensity = 0.17f;
        Sprite cookie = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites48/Environment/pool_cookie.png");
        if (cookie == null) throw new InvalidOperationException("Missing pool_cookie sprite.");
        foreach (var old in env.GetComponentsInChildren<SpriteRenderer>())
        {
            var light = old.gameObject.GetComponent<Light2D>() ?? old.gameObject.AddComponent<Light2D>();
            var size = old.bounds.size;
            ConfigureZoneLamp(light, cookie);
            light.transform.localScale = new Vector3(size.x / cookie.bounds.size.x, size.y / cookie.bounds.size.y, 1f);
            Object.DestroyImmediate(old);
        }

        var player = Object.FindAnyObjectByType<PlayerController>();
        Light2D beam = Child<Light2D>(player.transform.Find("Aim Pivot"), "Flashlight");
        beam.lightType = Light2D.LightType.Point;
        beam.color = ColorOf("FFF6DC");
        beam.intensity = 2.15f;
        beam.pointLightOuterRadius = 10f;
        beam.pointLightInnerRadius = 0.45f;
        beam.pointLightOuterAngle = 65f;
        beam.pointLightInnerAngle = 41f;
        beam.transform.localRotation = Quaternion.Euler(0, 0, -90);
        beam.falloffIntensity = 0.53f;
        beam.shadowsEnabled = true;
        beam.shadowIntensity = 0.94f;
        if (!beam.TryGetComponent(out FlashlightSwitch _)) beam.gameObject.AddComponent<FlashlightSwitch>();
        Light2D halo = Child<Light2D>(player.transform, "Personal Light");
        halo.lightType = Light2D.LightType.Point;
        halo.color = ColorOf("FFF6DC");
        halo.pointLightInnerRadius = 0.4f;
        halo.pointLightOuterRadius = 2.15f;
        halo.intensity = 0.86f;
        var darkness = GameObject.Find("Warehouse Darkness");
        if (darkness != null) Object.DestroyImmediate(darkness);

        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            SetLegacyMaterial(sr, true);
        foreach (var col in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include))
            if (col.name.StartsWith("Wall ") || col.name.Contains("Shelf") || col.name.Contains("Rack") || col.name.Contains("Column"))
                AddShadow(col);
        foreach (var prefab in new[]{"Crate", "ExplosiveBarrel", "Rusher", "GuardBot", "Brute", "Coin", "Medkit", "GuardBolt", "Blade"})
        {
            string path = "Assets/Prefabs/" + prefab + ".prefab";
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                foreach (var sr in scope.prefabContentsRoot.GetComponentsInChildren<SpriteRenderer>(true))
                    SetLegacyMaterial(sr, prefab != "GuardBolt" && prefab != "Blade");
                if (prefab == "Crate" || prefab == "ExplosiveBarrel") AddShadow(scope.prefabContentsRoot.GetComponent<Collider2D>());
            }
        }
        var flash = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HitFlash.mat");
        flash.shader = Shader.Find("NightShift/HitFlash");
        EditorUtility.SetDirty(flash);
        Volume volume = Child<Volume>(env, "Warehouse Post Processing");
        volume.isGlobal = true;
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Settings + "/WarehouseVolume.asset");
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Settings + "/WarehouseVolume.asset");
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.20f);
            bloom.scatter.Override(0.48f);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.23f);
            vignette.smoothness.Override(0.46f);
            AssetDatabase.AddObjectToAsset(vignette, profile);
        }
        volume.sharedProfile = profile;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("RENDER_MIGRATION PASS");
    }

    internal static void ConfigureZoneLamp(Light2D light, Sprite cookie)
    {
        string name = light.name;
        light.lightType = Light2D.LightType.Sprite;
        light.lightCookieSprite = cookie;
        light.color = ColorOf(name.StartsWith("Storage") ? "F7AD45" : name.StartsWith("Server") ? "7CC8D4" :
            name.StartsWith("Security") || name.StartsWith("Vent") ? "EC3B4C" : "D8FBFF");
        light.intensity = name.StartsWith("Vent") ? 0.95f : 1.85f;
        light.overlapOperation = Light2D.OverlapOperation.Additive;
    }

    private static void SetLegacyMaterial(SpriteRenderer renderer, bool lit)
    {
        // A repeated migration preserves the assigned materials of finished emissive layers.
        if (renderer.sprite != null && AssetDatabase.GetAssetPath(renderer.sprite).StartsWith("Assets/Art/Sprites/"))
            renderer.sharedMaterial = SpriteMaterial(lit);
    }

    private static void ConfigurePipeline()
    {
        System.IO.Directory.CreateDirectory(Settings);
        AssetDatabase.Refresh();
        var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(Settings + "/Warehouse2D.asset");
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<Renderer2DData>();
            var so = new SerializedObject(renderer);
            so.FindProperty("m_PostProcessData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PostProcessData>(Urp + "Data/PostProcessData.asset");
            so.FindProperty("m_LightRenderTextureScale").floatValue = 1;
            so.FindProperty("m_HDREmulationScale").floatValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(renderer, Settings + "/Warehouse2D.asset");
        }
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Settings + "/NightShiftURP.asset");
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.supportsHDR = true;
            AssetDatabase.CreateAsset(pipeline, Settings + "/NightShiftURP.asset");
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var levels = quality.FindProperty("m_QualitySettings");
        for (int i = 0; i < levels.arraySize; ++i)
            levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
        quality.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddShadow(Collider2D collider)
    {
        if (collider == null || collider.TryGetComponent(out ShadowCaster2D _)) return;
        var caster = collider.gameObject.AddComponent<ShadowCaster2D>();
        caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
        if (collider is BoxCollider2D box)
        {
            Vector2 ext = box.size * 0.5f;
            var so = new SerializedObject(caster);
            so.FindProperty("m_ShadowCastingSource").intValue = 1;
            var path = so.FindProperty("m_ShapePath");
            path.arraySize = 4;
            var signs = new[] { new Vector2(-1,-1), new Vector2(-1,1), new Vector2(1,1), new Vector2(1,-1) };
            for (int i = 0; i < signs.Length; i++) path.GetArrayElementAtIndex(i).vector3Value = box.offset + Vector2.Scale(ext, signs[i]);
            so.FindProperty("m_ShapePathHash").intValue = box.size.GetHashCode();
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
