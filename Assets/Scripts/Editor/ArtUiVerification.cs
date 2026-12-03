using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ArtUiVerification
{
    private const string ScenePath = "Assets/Scenes/NightShift.unity";

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only, exits Unity.");
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            VerifyLoadedScene();
            Debug.Log("ART_UI_VERIFY PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogError("ART_UI_VERIFY FAIL " + ex);
            EditorApplication.Exit(1);
        }
    }

    public static void VerifyLoadedScene()
    {
        var canvas = GameObject.Find("UI Canvas").GetComponent<Canvas>();
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler.referenceResolution != new Vector2(960, 540))
            throw new InvalidOperationException("UI Canvas needs the 960 × 540 migration.");
        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (Loc.GetFont(Language.English) != defaultFont || Loc.ChineseFont == null || Loc.ChineseFont == defaultFont)
            throw new InvalidOperationException("Expected the built-in Latin font and a separate system CJK font.");
        var hud = new SerializedObject(canvas.GetComponentInChildren<HUDController>(true));
        RequireLength(hud, "bladeIcons", 5);
        RequireLength(hud, "chargePips", 6);
        RequireLength(hud, "wavePips", GameManager.TotalWaves);

        // Check all panels, including closed menus and hidden tutorial pages, in an unsaved scene.
        scaler.enabled = false;
        canvas.renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)canvas.transform;
        rect.sizeDelta = new Vector2(960, 540);
        rect.ForceUpdateRectTransforms();
        Canvas.ForceUpdateCanvases();

        Text[] labels = canvas.GetComponentsInChildren<Text>(true);
        foreach (Text label in labels)
            if (label.font != defaultFont)
                throw new InvalidOperationException("Unexpected serialized font: " + Hierarchy(label.transform));
        var problems = new List<string>();
        var missingGlyphs = new HashSet<char>();
        int samples = 0;
        foreach (var language in new[] { Language.English, Language.Chinese })
        {
            var live = LiveSamples(canvas, hud, language);
            foreach (Text label in labels)
            {
                Font font = label.GetComponent<LanguageNameLabel>() != null ? Loc.ChineseFont : Loc.GetFont(language);
                string[] strings;
                if (!live.TryGetValue(label, out strings))
                {
                    LocalizedText localized = label.GetComponent<LocalizedText>();
                    string value = localized == null ? label.text :
                        Loc.Get(new SerializedObject(localized).FindProperty("key").stringValue, language);
                    strings = new[] { value };
                }
                foreach (string value in strings)
                {
                    if (string.IsNullOrEmpty(value)) continue;
                    foreach (char glyph in value)
                        if (!char.IsWhiteSpace(glyph) && !font.HasCharacter(glyph)) missingGlyphs.Add(glyph);
                    foreach (float factor in new[] { 2f, 2560f / 960f, 1280f / 960f })
                    {
                        string failure = CheckText(label, font, value, factor);
                        if (failure != null)
                        {
                            problems.Add($"{language} {Hierarchy(label.transform)} [{value}] {failure} at {factor:0.00}x");
                            break;
                        }
                    }
                    samples++;
                }
            }
        }
        if (missingGlyphs.Count > 0) problems.Add("Missing glyphs: " + new string(missingGlyphs.ToArray()));
        if (problems.Count > 0) throw new InvalidOperationException(string.Join("\n", problems));
        Debug.Log($"ART_UI_LAYOUT {labels.Length} labels, {samples} bilingual strings, 1080p / 1440p / 720p.");
    }

    private static string CheckText(Text label, Font font, string value, float scale)
    {
        Vector2 available = label.rectTransform.rect.size;
        if (available.x < 1 || available.y < 1) return "Empty text rect";
        TextGenerationSettings settings = label.GetGenerationSettings(available);
        settings.font = font;
        settings.scaleFactor = scale;
        settings.generateOutOfBounds = true;
        settings.updateBounds = true;
        using (var all = new TextGenerator())
        using (var clipped = new TextGenerator())
        {
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            if (!all.Populate(value, settings)) return "Font layout failed";
            if (all.rectExtents.width / scale > available.x + 1)
                return $"Line is {all.rectExtents.width / scale:0.0} px wide in {available.x:0.0} px";
            settings.generateOutOfBounds = false;
            settings.verticalOverflow = VerticalWrapMode.Truncate;
            if (!clipped.Populate(value, settings) || clipped.characterCountVisible < all.characterCountVisible)
                return $"Only {clipped.characterCountVisible} of {all.characterCountVisible} characters fit in {available.x} × {available.y}";
        }
        return null;
    }

    private static Dictionary<Text, string[]> LiveSamples(Canvas canvas, SerializedObject hud, Language language)
    {
        var samples = new Dictionary<Text, string[]>();
        string L(string key) => Loc.Get(key, language);
        void Add(SerializedObject obj, string field, params string[] values)
        {
            if (obj.FindProperty(field).objectReferenceValue is Text label)
                samples[label] = values;
        }
        Add(hud, "waveText", string.Format(L("hud.wave"), 7));
        Add(hud, "timerText", "59:59");
        Add(hud, "healthText", "175/175");
        Add(hud, "coinsText", int.MaxValue.ToString());
        Add(hud, "enemiesText", "128");
        Add(hud, "hoverText", L("hud.hover"));
        Add(hud, "hoverReadyText", L("hud.hover.kill"), L("hud.hover.bossHit"), L("hud.hover.ready"));
        Add(hud, "recallText", L("hud.recall"));
        Add(hud, "bannerText", L("hud.banner.final"), L("hud.banner.dawn"), L("hud.banner.cleared"), string.Format(L("hud.banner.wave"), 1));
        Add(hud, "bossTitle", L("hud.boss"));
        Add(hud, "bossPhase", string.Format(L("hud.boss.phase"), 3));
        Add(hud, "bossValue", "1000/1000");
        var shop = new SerializedObject(canvas.GetComponentInChildren<ShopController>(true));
        Add(shop, "titleText", string.Format(L("shop.title"), 6));
        Add(shop, "coinsText", int.MaxValue.ToString());
        Add(shop, "healthText", "175/175");
        Add(shop, "continueLabel", string.Format(L("shop.next"), 7));
        foreach (ShopItemView row in canvas.GetComponentsInChildren<ShopItemView>(true))
        {
            var item = new SerializedObject(row);
            Add(item, "levelText", "X3");
            Add(item, "priceText", L("shop.max"), "999");
        }
        var menu = new SerializedObject(canvas.GetComponent<UIManager>());
        Add(menu, "gameOverDetailText", string.Format(L("over.detail"), 7));
        Add(menu, "victoryDetailText", L("win.detail"));
        Add(menu, "languageButtonText", L("menu.switchlanguage"));
        var tutorial = new SerializedObject(canvas.GetComponentInChildren<TutorialHints>(true));
        Add(tutorial, "messageText", L("tut.throw"), L("tut.recall"), L("tut.pierce"), L("tut.barrel"));
        return samples;
    }

    private static string Hierarchy(Transform t) => t.parent == null ? t.name : Hierarchy(t.parent) + "/" + t.name;

    private static void RequireLength(SerializedObject data, string field, int expected)
    {
        SerializedProperty slots = data.FindProperty(field);
        if (slots.arraySize != expected) throw new InvalidOperationException($"{field} requires {expected} slots");
        for (int i = 0; i < slots.arraySize; i++)
            if (slots.GetArrayElementAtIndex(i).objectReferenceValue == null)
                throw new InvalidOperationException($"{field} has an empty slot");
    }
}
