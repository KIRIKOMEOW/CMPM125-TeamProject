using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class WarehouseArtworkMigration
{
    private const string Root = "Assets/Art/Sprites48/";
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    private static Material lit, unlit;

    private static Sprite Art(string id)
    {
        if (!sprites.TryGetValue(id, out Sprite result)) throw new InvalidOperationException("Missing art: " + id);
        return result;
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run the migration in batch mode.");
        var scene = EditorSceneManager.OpenScene(WarehouseRenderingMigration.ScenePath);
        lit = WarehouseRenderingMigration.SpriteMaterial(true);
        unlit = WarehouseRenderingMigration.SpriteMaterial(false);
        sprites.Clear();
        foreach (var path in Directory.GetFiles(Root, "*.png", SearchOption.AllDirectories))
        {
            string normalized = path.Replace('\\','/');
            if (normalized.Contains("/HUD/") || normalized.Contains("/Anim/")) continue;
            string id = Path.GetFileNameWithoutExtension(path);
            sprites.Add(id, AssetDatabase.LoadAssetAtPath<Sprite>(normalized));
            if (sprites[id] == null) throw new InvalidOperationException("Not imported as Sprite: " + normalized);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                var root = scope.prefabContentsRoot;
                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) Replace(sr);
                if (root.TryGetComponent(out BruteAI brute))
                {
                    var so = new SerializedObject(brute);
                    SetPhases(so, "bossPhaseSprites", "");
                    SetPhases(so, "bossPhaseEmissives", "_emissive");
                    Set(so,"beamMaterial", AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/OverseerBeam.mat"));
                    so.FindProperty("laserOriginOffset").vector2Value = new Vector2(-0.0036f, 0.0405f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (root.TryGetComponent(out BladeVisual blade))
                {
                    var so = new SerializedObject(blade);
                    var body = root.transform.Find("Sprite").GetComponent<SpriteRenderer>();
                    Set(so, "flightSprite", Art("feather_flight"));
                    Set(so, "plantedSprite", Art("feather_planted"));
                    Set(so, "plantedEmissive", Art("feather_planted_emissive"));
                    Set(so, "emissiveRenderer", Emission(body, "feather_flight"));
                    var light = WarehouseRenderingMigration.Child<Light2D>(root.transform, "Planted glimmer");
                    light.lightType = Light2D.LightType.Point;
                    light.color = WarehouseRenderingMigration.ColorOf("F7AD45");
                    light.pointLightOuterRadius = 0.38f;
                    light.pointLightInnerRadius = 0.06f;
                    light.intensity = 0.65f;
                    light.gameObject.SetActive(false);
                    Set(so,"plantedLight",light.gameObject);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (PrefabUtility.IsPartOfPrefabInstance(sr)) continue;
            Replace(sr);
        }
        var player = Object.FindAnyObjectByType<PlayerController>();
        var visual = new SerializedObject(player.GetComponent<CharacterVisual>());
        Set(visual,"hoverSprite",Art("kestrel_hover"));
        Set(visual,"hoverEmissive",Art("kestrel_hover_emissive"));
        Set(visual,"hoverFeather",Art("feather_flight"));
        Set(visual,"hoverOutlineMaterial",AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HoverOutline.mat"));
        visual.ApplyModifiedPropertiesWithoutUndo();
        var trail = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/BladeTrail.mat");
        trail.shader = unlit.shader;
        EditorUtility.SetDirty(trail);

        Decorate(GameObject.Find("Arena").transform);
        var fx = new SerializedObject(Object.FindAnyObjectByType<PixelVfx>());
        Set(fx,"pixelSprite",Art("pixel"));
        fx.ApplyModifiedPropertiesWithoutUndo();
        var overlay = new SerializedObject(Object.FindAnyObjectByType<DebugOverlay>());
        Set(overlay,"markerSprite",Art("marker"));
        overlay.ApplyModifiedPropertiesWithoutUndo();
        ArtUiMigration.ApplyIllustrations();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Archive();
        Debug.Log("ARTWORK_MIGRATION PASS");
    }

    private static void SetPhases(SerializedObject so, string property, string suffix)
    {
        var array = so.FindProperty(property);
        array.arraySize = 3;
        for (int i=0; i<3; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = Art("overseer_p" + (1+i) + suffix);
    }

    private static void Set(SerializedObject so, string field, Object value)
    {
        if (value == null) throw new InvalidOperationException("Missing serialized reference " + field);
        so.FindProperty(field).objectReferenceValue = value;
    }

    private static SpriteRenderer Emission(SpriteRenderer body, string id)
    {
        var glow = WarehouseRenderingMigration.Child<SpriteRenderer>(body.transform, "Emissive");
        glow.sprite = Art(id + "_emissive");
        glow.sharedMaterial = unlit;
        glow.sortingLayerID = body.sortingLayerID;
        glow.sortingOrder = body.sortingOrder + 1;
        glow.spriteSortPoint = body.spriteSortPoint;
        return glow;
    }

    private static void Replace(SpriteRenderer sr)
    {
        if (sr.sprite == null) return;
        string path = AssetDatabase.GetAssetPath(sr.sprite);
        if (!path.StartsWith("Assets/Art/Sprites/")) return;
        string old = Path.GetFileNameWithoutExtension(path);
        Vector2 size = sr.drawMode == SpriteDrawMode.Simple ? (Vector2)sr.sprite.bounds.size : sr.size;
        size = Vector2.Scale(size,sr.transform.localScale);
        if (old == "contact_shadow")
        {
            sr.sprite = Art(old);
            sr.color = new Color32(255,255,255,65);
            sr.transform.localScale = Vector3.one;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            return;
        }
        if (old == "wall")
        {
            bool front = sr.name == "Wall Top";
            sr.sprite = Art(front ? "wall_front" : "wall_top");
            sr.size = front ? new Vector2(size.x,97f/48) : size;
            return;
        }
        if (old.StartsWith("label_"))
        {
            BindSign(sr, old);
            return;
        }
        string id = old == "kestrel" ? "kestrel_idle" : old == "blade" ? "feather_flight" :
                    old == "storage_shelf" ? "pallet_rack" : old;
        if (!sprites.TryGetValue(id, out Sprite sprite)) return;
        sr.transform.localScale = Vector3.one;
        sr.sprite = sprite;
        sr.flipX = size.x < 0;
        if (id == "shadow" || id == "shadow_big") sr.color = new Color32(255,255,255,90);
        else if (id == "aim") sr.color = new Color32(255,255,255,200);
        sr.sharedMaterial = id == "bolt" || id == "feather_flight" ? unlit : lit;
        if (sr.drawMode == SpriteDrawMode.Tiled)
            sr.size = size;
        if (sprite.pivot.y == 0)
            sr.transform.localPosition += Vector3.down * Mathf.Abs(size.y) * .5f;
        if (id == "cable_run")
        {
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1f, Mathf.Abs(size.y));
        }
        var character = sr.GetComponentInParent<CharacterVisual>();
        if (sprites.ContainsKey(id + "_emissive"))
        {
            var glow = Emission(sr,id);
            if (character != null)
            {
                var so = new SerializedObject(character);
                Set(so,"emissiveRenderer",glow);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        // The old long aisles have one physics footprint. Pack native-scale modules along it.
        if (id == "server_rack" || id == "pallet_rack")
        {
            int rows = Mathf.CeilToInt(Mathf.Abs(size.y) / sprite.bounds.size.y);
            int cols = id == "server_rack" ? 2 : 1;
            Vector3 origin = sr.transform.localPosition;
            for (int row=0; row<rows; row++)
                for (int col=0; col<cols; col++)
                {
                    var module = row == 0 && col == 0 ? sr : Object.Instantiate(sr,sr.transform.parent);
                    module.name = row == 0 && col == 0 ? "Artwork" : $"Bay {row+1}.{col+1}";
                    float x = cols > 1 ? (col - .5f) * (Mathf.Abs(size.x) - sprite.bounds.size.x) : 0;
                    float y = rows > 1 ? row * (Mathf.Abs(size.y) - sprite.bounds.size.y) / (rows-1) : 0;
                    module.transform.localPosition = origin + new Vector3(x,y,0);
                    // Closest row hides the feet of the row behind it.
                    module.sortingOrder = sr.sortingOrder - row * 2;
                    var emission = module.transform.Find("Emissive");
                    if (emission != null) emission.GetComponent<SpriteRenderer>().sortingOrder = module.sortingOrder + 1;
                }
        }
    }

    private static void BindSign(SpriteRenderer sr, string id)
    {
        sr.transform.localScale = Vector3.one;
        sr.sprite = Art(id + "_en");
        var sign = sr.GetComponent<WarehouseSign>() ?? sr.gameObject.AddComponent<WarehouseSign>();
        var so = new SerializedObject(sign);
        Set(so,"english",sr.sprite);
        Set(so,"chinese",Art(id + "_zh"));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Decorate(Transform arena)
    {
        var decals = arena.Find("Floor Markings");
        for (int i=-10;i<=10;i+=2)
            Decoration(decals,"Lane marking " + i,"lane_dash",new Vector2(0,i),-94);
        for (int i=0;i<8;i++)
            Decoration(decals,"Concrete crack " + i,"crack",new Vector2(-18+i*4.7f,2+(i%3)*3.2f),-94);
        var dock = arena.Find("Loading Dock");
        for (int i=0;i<3;i++)
            Decoration(dock,"Dock cone "+(i+1),"traffic_cone",new Vector2(-15+i*3f,-11.8f),1);
        for (int i=0;i<5;i++)
        {
            var sign=Decoration(arena,"Exit lamp "+i,"label_exit_en",new Vector2(-17+i*8f,14.75f),2);
            BindSign(sign,"label_exit");
            sign.sharedMaterial=unlit;
        }
    }

    private static SpriteRenderer Decoration(Transform parent,string name,string id,Vector2 position,int order)
    {
        var sr=WarehouseRenderingMigration.Child<SpriteRenderer>(parent,name);
        sr.transform.localPosition=position;
        sr.sprite=Art(id);
        sr.sharedMaterial=lit;
        sr.sortingOrder=order;
        return sr;
    }

    private static void Archive()
    {
        const string archive = "Assets/Art/Legacy";
        if (!AssetDatabase.IsValidFolder(archive)) AssetDatabase.CreateFolder("Assets/Art","Legacy");
        var roots = AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath)
            .Append(WarehouseRenderingMigration.ScenePath).ToArray();
        var live = new HashSet<string>(AssetDatabase.GetDependencies(roots,true));
        foreach (var path in Directory.GetFiles("Assets/Art/Sprites","*.png"))
        {
            string normalized = path.Replace('\\','/');
            if (live.Contains(normalized)) continue;
            string error = AssetDatabase.MoveAsset(normalized,archive+"/"+Path.GetFileName(path));
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }
        string shader = "Assets/Shaders/WarehouseDarkness.shader";
        if (File.Exists(shader))
        {
            string error = AssetDatabase.MoveAsset(shader,archive+"/WarehouseDarkness.shader");
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }
    }
}
