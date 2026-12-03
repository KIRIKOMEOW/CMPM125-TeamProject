using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AnimationPass2
{
    private const string Root = "Assets/Art/Sprites48/";
    private const string Strips = Root + "Anim/";
    private const string LibraryPath = "Assets/Resources/NightShiftAnimations.asset";

    public sealed class Spec
    {
        public readonly string id, source;
        public readonly int count, fps;
        public readonly bool loop;
        public Spec(string id, string source, int count, int fps, bool loop = true)
        {
            this.id = id; this.source = Root + source + ".png";
            this.count = count; this.fps = fps; this.loop = loop;
        }
    }

    public static readonly Spec[] Specs = BuildSpecs();

    private static Spec[] BuildSpecs()
    {
        const string kestrel = "Characters/kestrel_idle", hover = "Characters/kestrel_hover",
            rusher = "Enemies/rusher", guard = "Enemies/guardbot", brute = "Enemies/brute";
        var specs = new List<Spec>
        {
            new Spec("kestrel_idle", kestrel, 4, 6), new Spec("kestrel_run", kestrel, 6, 12),
            new Spec("kestrel_throw", kestrel, 3, 18, false), new Spec("kestrel_hurt", kestrel, 2, 12, false),
            new Spec("kestrel_death", kestrel, 6, 10, false), new Spec("kestrel_leap", hover, 2, 12, false),
            new Spec("kestrel_air", hover, 2, 12), new Spec("kestrel_land", hover, 2, 12, false),
            new Spec("rusher_run", rusher, 6, 12), new Spec("rusher_pounce", rusher, 2, 12),
            new Spec("rusher_death", rusher, 5, 12, false),
            new Spec("guardbot_move", guard, 4, 8), new Spec("guardbot_scan", guard, 2, 4),
            new Spec("guardbot_fire", guard, 2, 12, false), new Spec("guardbot_death", guard, 5, 12, false),
            new Spec("brute_walk", brute, 4, 6), new Spec("brute_windup", brute, 2, 10),
            new Spec("brute_charge", brute, 2, 12), new Spec("brute_death", brute, 6, 10, false),
            new Spec("coin_spin", "Pickups/coin", 4, 10),
            new Spec("feather_planted_glint", "Weapons/feather_planted", 3, 12, false),
            new Spec("server_rack_led", "Props/server_rack", 3, 3)
        };
        for (int phase = 1; phase <= 3; phase++)
        {
            string actor = "overseer_p" + phase;
            specs.Add(new Spec(actor + "_walk", "Enemies/" + actor, 4, 6));
            specs.Add(new Spec(actor + "_beam", "Enemies/" + actor, 2, 12));
        }
        return specs.ToArray();
    }

    public static void Slice(TextureImporter importer)
    {
        string name = Path.GetFileNameWithoutExtension(importer.assetPath);
        string id = name.Replace("_emissive", "").Replace("_legs", "");
        Spec spec = Specs.First(s => s.id == id);
        // Read dimensions from the locked PNG, even on a clean first import with no Sprite subassets yet.
        Vector2Int size = PngSize(spec.source);
        var expected = new Vector2Int(size.x * spec.count, size.y);
        if (PngSize(importer.assetPath) != expected)
            throw new InvalidDataException(importer.assetPath + " must be " + expected);
        var pivot = spec.id == "coin_spin" ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = new SpriteRect[spec.count];
        for (int i = 0; i < rects.Length; i++)
        {
            string key = name + "_" + i;
            rects[i] = new SpriteRect
            {
                name = key, rect = new Rect(i * size.x, 0, size.x, size.y),
                alignment = SpriteAlignment.Custom, pivot = pivot,
                spriteID = new GUID(Hash128.Compute(key).ToString())
            };
        }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
    }

    private static Vector2Int PngSize(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        reader.BaseStream.Position = 16;
        int ReadInt() => System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32());
        return new Vector2Int(ReadInt(), ReadInt());
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run the animation pass in batch mode.");
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        var library = AssetDatabase.LoadAssetAtPath<PixelAnimationLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<PixelAnimationLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        foreach (string path in Directory.GetFiles(Strips, "*.png"))
            AssetDatabase.ImportAsset(path.Replace('\\','/'), ImportAssetOptions.ForceUpdate);
        library.clips = Specs.Select(BuildClip).ToArray();
        library.corpseLit = CorpseMaterial(library, library.corpseLit, false);
        library.corpseEmission = CorpseMaterial(library, library.corpseEmission, true);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();

        const string coinPath = "Assets/Prefabs/Coin.prefab";
        using (var prefab = new PrefabUtility.EditPrefabContentsScope(coinPath))
        {
            var renderer = prefab.prefabContentsRoot.transform.Find("Sprite").GetComponent<SpriteRenderer>();
            BindLoop(renderer, "coin_spin", false);
        }
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/NightShift.unity");
        var rack = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Props/server_rack.png");
        int racks = 0;
        foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (renderer.sprite != rack) continue;
            BindLoop(renderer, "server_rack_led", true);
            racks++;
        }
        if (racks == 0) throw new InvalidOperationException("No server racks bound.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"ANIMATION_PASS PASS: {library.clips.Length} clips; {racks} independent rack clocks.");
    }

    private static Material CorpseMaterial(PixelAnimationLibrary library, Material material, bool emission)
    {
        if (material != null) return material;
        var shader = Shader.Find("NightShift/CorpseDither");
        if (shader == null) throw new InvalidOperationException("Missing corpse shader.");
        material = new Material(shader) { name = emission ? "Corpse emission" : "Corpse lit" };
        material.SetFloat("_Emission", emission ? 1f : 0f);
        AssetDatabase.AddObjectToAsset(material, library);
        return material;
    }

    private static void BindLoop(SpriteRenderer renderer, string id, bool vary)
    {
        var anim = renderer.GetComponent<PixelAnimator>() ?? renderer.gameObject.AddComponent<PixelAnimator>();
        var so = new SerializedObject(anim);
        so.FindProperty("body").objectReferenceValue = renderer;
        var emission = renderer.transform.Find("Emissive").GetComponent<SpriteRenderer>();
        so.FindProperty("emission").objectReferenceValue = emission;
        so.FindProperty("automaticClip").stringValue = id;
        so.FindProperty("varyRackRate").boolValue = vary;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static PixelClip BuildClip(Spec spec)
    {
        string id = spec.id;
        bool boss = id.StartsWith("overseer_", StringComparison.Ordinal);
        bool beam = boss && id.EndsWith("_beam", StringComparison.Ordinal);
        string walk = beam ? id.Replace("_beam", "_walk") : id;
        Sprite[] frames;
        if (beam) frames = Repeat(ReadStrip(walk, 4)[0], spec.count);
        else if (id == "server_rack_led")
            frames = Repeat(AssetDatabase.LoadAssetAtPath<Sprite>(spec.source), spec.count);
        else frames = ReadStrip(id, spec.count);
        Sprite[] legs = Array.Empty<Sprite>();
        if (boss)
        {
            legs = ReadStrip(walk + "_legs", 4);
            if (beam) legs = Repeat(legs[0], spec.count);
        }
        return new PixelClip
        {
            id = id, fps = spec.fps, loop = spec.loop, frames = frames,
            emissive = ReadStrip(id + "_emissive", spec.count), legs = legs
        };
    }

    private static Sprite[] Repeat(Sprite sprite, int count) => Enumerable.Repeat(sprite, count).ToArray();

    private static Sprite[] ReadStrip(string name, int count)
    {
        Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(Strips + name + ".png").OfType<Sprite>()
            .OrderBy(s => s.rect.x).ToArray();
        if (frames.Length != count)
            throw new InvalidDataException($"{name} needs {count} frames, imported {frames.Length}.");
        return frames;
    }
}
