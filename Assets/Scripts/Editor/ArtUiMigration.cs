using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ArtUiMigration
{
    private static readonly Vector2 TL = new Vector2(0, 1);
    private static readonly Vector2 TC = new Vector2(.5f, 1);
    private static readonly Vector2 TR = new Vector2(1, 1);
    private static readonly Vector2 BL = Vector2.zero;
    private static readonly Vector2 BC = new Vector2(.5f, 0);
    private static readonly Color Ink = new Color32(11, 10, 18, 255);
    private static readonly Color Paper = new Color32(230, 233, 238, 255);
    private static readonly Color Gold = new Color32(255, 217, 122, 255);
    private static readonly Color Amber = new Color32(247, 173, 69, 255);
    private static readonly Color Red = new Color32(236, 59, 76, 255);
    private static readonly Color Dark = new Color32(53, 53, 72, 255);

    public static void Apply()
    {
        ApplyMenus();
        ApplyHud();
        ApplyIllustrations();
    }

    public static void ApplyMenus()
    {
        Canvas canvas = GameObject.Find("UI Canvas").GetComponent<Canvas>();
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler.referenceResolution == new Vector2(640, 360))
        {
            foreach (RectTransform child in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (child == canvas.transform) continue;
                child.anchoredPosition = Round(child.anchoredPosition * 1.5f);
                child.sizeDelta = Round(child.sizeDelta * 1.5f);
            }
            scaler.referenceResolution = new Vector2(960, 540);
        }
        canvas.pixelPerfect = true;
        foreach (Text label in canvas.GetComponentsInChildren<Text>(true))
        {
            label.font = Loc.GetFont(Language.English);
            label.fontStyle = FontStyle.Normal;
            label.fontSize = label.name == "Title" || label.name == "Text" && label.transform.parent.name == "Banner" ? 24 : 12;
            label.resizeTextForBestFit = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.lineSpacing = 1f;
            label.supportRichText = false;
        }

        // Header backgrounds were 18 px tall with 2 px insets. Give a full 24 px row to each title.
        foreach (Text label in canvas.GetComponentsInChildren<Text>(true))
        {
            if (label.name != "Title") continue;
            RectTransform rect = label.rectTransform;
            if (rect.parent.name == "Header")
            {
                rect.offsetMin = new Vector2(rect.offsetMin.x, 0);
                rect.offsetMax = new Vector2(rect.offsetMax.x, 0);
            }
            if (rect.parent.name.StartsWith("Page ", StringComparison.Ordinal))
            {
                // The original tutorial used a 12 px subheading on its 640 × 360 canvas.
                label.fontSize = 18;
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, 26);
            }
        }

        RectTransform menu = (RectTransform)canvas.transform.Find("Main Menu");
        Localize(menu.Find("Title").GetComponent<Text>(), "menu.title");
        Transform footer = menu.Find("Footer");
        if (footer != null)
            Object.DestroyImmediate(footer.gameObject);
        Transform oldCredit = menu.Find("Font Credit");
        if (oldCredit != null)
            Object.DestroyImmediate(oldCredit.gameObject);
        RectTransform pause = (RectTransform)canvas.transform.Find("Pause/Window");
        if (pause.Find("Keyboard") == null)
            Localize(Label(pause, "Keyboard", BC, BC, 0, 8, 302, 18, 12, Paper,
                TextAnchor.MiddleCenter, false), "pause.keys");

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
    }

    public static void ApplyHud()
    {
        RectTransform hud = (RectTransform)GameObject.Find("UI Canvas").transform.Find("HUD");
        if (hud.Find("Night Progress") != null) return;
        var controller = new SerializedObject(hud.GetComponent<HUDController>());
        foreach (string name in new[] { "Status", "Night", "Coins", "Intruders", "Wave", "Timer",
            "ESC Key", "ESC Hint", "F1 Key", "F1 Hint", "F2 Key", "F2 Hint" })
        {
            Transform retired = hud.Find(name);
            if (retired != null) Object.DestroyImmediate(retired.gameObject);
        }

        CanvasGroup visibility = hud.GetComponent<CanvasGroup>();
        if (visibility == null) visibility = hud.gameObject.AddComponent<CanvasGroup>();
        visibility.alpha = 0;
        visibility.blocksRaycasts = false;
        visibility.interactable = false;
        hud.gameObject.SetActive(true);
        var shade = Rect(hud, "Night Shade", TL, TL, 0, 0, 0, 68);
        shade.anchorMax = Vector2.one;
        var gradient = shade.gameObject.AddComponent<HudShade>();
        gradient.color = new Color32(11, 10, 18, 128);
        gradient.raycastTarget = false;
        shade.SetAsFirstSibling();

        Icon(hud, "Heart", "heart", TL, 16, -14);
        Image hp = Bar(hud, "Health", TL, 34, -16, 148, 10, Red);
        Ref(controller, "healthFill", hp);
        Ref(controller, "healthText", Label(hud, "HP", TL, TL, 189, -11, 96, 20, 12, Paper));
        var blades = new Image[5];
        for (int i = 0; i < blades.Length; i++)
            blades[i] = Icon(hud, "Hand Feather " + (i + 1), "feather", TL, 34 + 16 * i, -30);
        Refs(controller, "bladeIcons", blades);
        controller.FindProperty("bladeReadyColor").colorValue = Color.white;
        controller.FindProperty("bladeOutColor").colorValue = new Color32(82, 83, 107, 255);

        RectTransform night = Rect(hud, "Night Progress", TC, TC, 0, -13,
            38 + GameManager.TotalWaves * 18, 36);
        Icon(night, "Moon", "moon", TL, 0, 0);
        var nights = new Image[GameManager.TotalWaves];
        for (int i = 0; i < nights.Length; i++)
            nights[i] = Icon(night, "Night " + (i + 1), i == nights.Length - 1 ? "pip_boss" : "pip_todo",
                TL, 19 + 18 * i, -3);
        Icon(night, "Sun", "sun", TR, 0, 0);
        Refs(controller, "wavePips", nights);
        foreach (var item in new[] { ("pipDone", "pip_done"), ("pipCurrent", "pip_current"),
            ("pipTodo", "pip_todo"), ("pipBoss", "pip_boss"), ("pipBossActive", "pip_boss_on"),
            ("chargeOn", "charge_on"), ("chargeOff", "charge_off") })
            Ref(controller, item.Item1, HudSprite(item.Item2));
        Ref(controller, "waveText", Label(night, "Wave", TC, TR, 8, -15, 77, 18, 12, Amber, TextAnchor.MiddleRight));
        Ref(controller, "timerText", Label(night, "Time", TC, TL, 18, -15, 60, 18, 12, Paper));

        Icon(hud, "Coins", "coin", TR, -84, -13);
        Ref(controller, "coinsText", Label(hud, "Coin Count", TR, TR, -7, -10, 72, 19, 12, Gold));
        Icon(hud, "Enemies", "enemy", TR, -84, -31);
        Ref(controller, "enemiesText", Label(hud, "Remaining", TR, TR, -7, -28, 72, 19, 12, new Color32(255,143,128,255)));

        Icon(hud, "Recall", "recall", BL, 16, 36);
        Ref(controller, "recallFill", Bar(hud, "Recall Cooldown", BL, 36, 39, 54, 7, Amber));
        Ref(controller, "recallText", Label(hud, "Recall Key", BL, BL, 98, 33, 105, 19, 12, Paper));
        controller.FindProperty("recallReadyColor").colorValue = Color.white;
        controller.FindProperty("recallCoolingColor").colorValue = new Color32(185, 129, 87, 255);
        Icon(hud, "Hover", "hover", BL, 16, 15);
        var charges = new Image[6];
        for (int i = 0; i < charges.Length; i++)
            charges[i] = Icon(hud, "Hover Charge " + (i + 1), "charge_off", BL, 36 + i * 9, 18);
        Refs(controller, "chargePips", charges);
        Ref(controller, "hoverText", Label(hud, "Hover Key", BL, BL, 98, 12, 60, 19, 12, Paper));
        Ref(controller, "hoverReadyText", Label(hud, "Hover Ready", BL, BL, 160, 12, 136, 19, 12, Paper));

        Transform tutorial = hud.Find("Tutorial");
        tutorial.GetComponent<Image>().enabled = false;
        tutorial.Find("Key").GetComponent<Image>().enabled = false;
        Text key = tutorial.Find("Key/Label").GetComponent<Text>();
        key.color = Gold;
        foreach (Text label in tutorial.GetComponentsInChildren<Text>(true)) OutlineText(label);
        Transform banner = hud.Find("Banner");
        foreach (Image strip in banner.GetComponentsInChildren<Image>(true)) strip.enabled = false;
        Text bannerLabel = banner.Find("Text").GetComponent<Text>();
        bannerLabel.fontSize = 24;
        OutlineText(bannerLabel);

        RectTransform boss = Rect(hud, "Overseer Health", BC, BC, 0, 14, 360, 43);
        Ref(controller, "bossPanel", boss);
        Ref(controller, "bossTitle", Label(boss, "Name", TL, TL, 0, 0, 185, 20, 12, Amber));
        Ref(controller, "bossPhase", Label(boss, "Phase", TR, TR, 0, 0, 100, 20, 12, Paper, TextAnchor.MiddleRight));
        Ref(controller, "bossFill", Bar(boss, "Armor", TL, 0, -21, 360, 8, Red));
        Image track = boss.Find("Armor").GetComponent<Image>();
        foreach (float percent in new[] { .30f, .65f })
            Solid(track.rectTransform, "Threshold", TL, Mathf.RoundToInt(360 * percent), -1, 1, 6, Ink);
        Ref(controller, "bossValue", Label(boss, "Integrity", BC, BC, 0, -4, 150, 18, 12, Paper, TextAnchor.MiddleCenter));
        boss.gameObject.SetActive(false);
        controller.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
    }

    public static void ApplyIllustrations()
    {
        Transform canvas = GameObject.Find("UI Canvas").transform;
        var replacements = new Dictionary<string, string> {
            { "aim", "Environment/aim" }, { "pixel", "Environment/pixel" }, { "marker", "Environment/marker" },
            { "kestrel", "Characters/kestrel_idle" }, { "rusher", "Enemies/rusher" },
            { "guardbot", "Enemies/guardbot" }, { "brute", "Enemies/brute" },
            { "blade", "Weapons/feather_flight" }, { "bolt", "Weapons/bolt" },
            { "crate", "Props/crate" }, { "barrel", "Props/barrel" },
            { "coin", "Pickups/coin" }, { "medkit", "Pickups/medkit" }
        };
        foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == null) continue;
            string old = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(image.sprite));
            if (!replacements.TryGetValue(old, out string replacement)) continue;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites48/" + replacement + ".png");
            if (sprite == null) continue;
            image.sprite = sprite;
            image.preserveAspect = true;
        }
        RectTransform controls = (RectTransform)canvas.Find("How To Play/Window/Page 3");
        if (controls.Find("Key R") == null)
        {
            var recall = (RectTransform)controls.Find("Key E");
            var hover = Object.Instantiate(recall, controls);
            hover.name = "Key R";
            hover.anchoredPosition = recall.anchoredPosition + new Vector2(42, 0);
            Localize(hover.GetComponentInChildren<Text>(), "tut.key.hover");
        }

        RectTransform dawn = (RectTransform)canvas.Find("How To Play/Window/Page 5");
        if (dawn.Find("Night 1") == null)
        {
            for (int i = dawn.childCount - 1; i >= 0; i--)
            {
                Transform child = dawn.GetChild(i);
                if (child.name.StartsWith("pip_", StringComparison.Ordinal))
                    Object.DestroyImmediate(child.gameObject);
            }
            for (int i = 0; i < GameManager.TotalWaves; i++)
            {
                int x = Mathf.RoundToInt((i - (GameManager.TotalWaves - 1) * .5f) * 50);
                var cell = Icon(dawn, "Night " + (i + 1),
                    i == GameManager.TotalWaves - 1 ? "pip_boss_on" : "pip_done", TC, x, -103);
                cell.rectTransform.sizeDelta *= 2;
            }
        }
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
    }

    private static Vector2 Round(Vector2 value)
        => new Vector2(Mathf.Round(value.x), Mathf.Round(value.y));

    private static Sprite HudSprite(string name)
    {
        string path = "Assets/Art/Sprites48/HUD/hud_" + name + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new InvalidOperationException("HUD sprite is missing or not imported: " + path);
        return sprite;
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot,
        int x, int y, int width, int height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private static Image Solid(Transform parent, string name, Vector2 anchor, int x, int y, int w, int h, Color color)
    {
        Image image = Rect(parent, name, anchor, anchor, x, y, w, h).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        return image;
    }

    private static Image Icon(Transform parent, string name, string id, Vector2 anchor, int x, int y)
    {
        Sprite sprite = HudSprite(id);
        Image image = Solid(parent, name, anchor, x, y, (int)sprite.rect.width, (int)sprite.rect.height, Color.white);
        image.sprite = sprite;
        return image;
    }

    private static Image Bar(Transform parent, string name, Vector2 anchor, int x, int y, int w, int h, Color color)
    {
        Image track = Solid(parent, name, anchor, x, y, w, h, Ink);
        Solid(track.transform, "Track", TL, 1, -1, w - 2, h - 2, Dark);
        Image fill = Solid(track.transform, "Fill", TL, 1, -1, w - 2, h - 2, color);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.sprite = HudSprite(color == Red ? "health_fill" : "recall_fill");
        fill.color = Color.white;
        return fill;
    }

    private static Text Label(Transform parent, string name, Vector2 anchor, Vector2 pivot,
        int x, int y, int w, int h, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool outline = true)
    {
        Text text = Rect(parent, name, anchor, pivot, x, y, w, h).gameObject.AddComponent<Text>();
        text.font = Loc.GetFont(Language.English);
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
        text.alignment = align;
        text.color = color;
        text.raycastTarget = false;
        text.supportRichText = false;
        if (outline) OutlineText(text);
        return text;
    }

    private static void OutlineText(Text text)
    {
        Outline outline = text.GetComponent<Outline>();
        if (outline == null) outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(1, -1);
    }

    private static void Localize(Text text, string key)
    {
        var binding = text.GetComponent<LocalizedText>();
        if (binding == null) binding = text.gameObject.AddComponent<LocalizedText>();
        var data = new SerializedObject(binding);
        data.FindProperty("key").stringValue = key;
        data.ApplyModifiedPropertiesWithoutUndo();
        text.text = Loc.Get(key);
    }

    private static void Ref(SerializedObject data, string key, Object value)
        => data.FindProperty(key).objectReferenceValue = value;

    private static void Refs(SerializedObject data, string key, Image[] values)
    {
        SerializedProperty array = data.FindProperty(key);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
