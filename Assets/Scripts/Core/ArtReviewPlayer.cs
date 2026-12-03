// The capture driver must be absent from every non-development player, including debug-code variants.
#pragma warning disable UAC0009
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
#pragma warning restore UAC0009
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// A development player can exercise the shipped scene, controls and final framebuffer unattended.
public class ArtReviewPlayer : MonoBehaviour
{
    private static readonly Regex SchoolWording = new Regex(
        @"\b(?:UCSC|CMPM\s*\d*|UC\s+Santa\s+Cruz|university|school|assignment|homework|coursework|gameplay\s+project|fall\s+2026)\b|加州大学|圣克鲁[斯兹]|学校|课程|作业|2026\s*年?秋",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private string directory;
    private Canvas canvas;
    private ArtReviewFrame capture;
    private Vector2 shotCenter;
    private BruteAI shotBoss;
    private SpriteRenderer playerArt;
    private bool quick, finished;
    private string runtimeError;
    private float deadline;
    private string step = "startup";
    private int captures, purchases, leapEvents, releaseEvents;
    private Language originalLanguage;
    private bool originalHints, hadLanguage, hadHints;
    private GameManager manager;
    private PlayerController player;
    private UIManager ui;
    private WaveSpawner spawner;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void MuteReview()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-artReview") < 0) return;
        AudioListener.pause = true;
        AudioListener.volume = 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-artReview");
        if (index < 0) return;
        if (index + 1 >= args.Length || !Path.IsPathRooted(args[index + 1]))
        {
            Debug.LogError("ART_REVIEW FAIL: Supply an absolute screenshot directory after -artReview.");
            Application.Quit(1);
            return;
        }
        var runner = new GameObject("Art Review").AddComponent<ArtReviewPlayer>();
        runner.directory = args[index + 1];
        runner.quick = Array.IndexOf(args, "-artReviewQuick") >= 0;
        Application.runInBackground = true;
        runner.deadline = Time.realtimeSinceStartup + 480f;
        runner.hadHints = PlayerPrefs.HasKey("NightShift.TutorialHints");
        runner.hadLanguage = PlayerPrefs.HasKey("NightShift.Language");
        runner.originalHints = TutorialHints.Enabled;
        runner.originalLanguage = Loc.Current;
        Application.logMessageReceived += runner.OnLog;
        runner.StartCoroutine(runner.Drive());
    }

    private void OnEnable()
    {
        GameEvents.UltStateChanged += CountLeap;
        GameEvents.UltReleased += CountRelease;
    }

    private void OnDisable()
    {
        GameEvents.UltStateChanged -= CountLeap;
        GameEvents.UltReleased -= CountRelease;
    }

    private void CountLeap(bool active) { if (active) leapEvents++; }
    private void CountRelease() { releaseEvents++; }

    private void OnLog(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            runtimeError = message + "\n" + trace;
    }

    private IEnumerator Drive()
    {
        var tasks = new Stack<IEnumerator>();
        tasks.Push(Review());
        while (tasks.Count > 0)
        {
            object value;
            try
            {
                Require(runtimeError == null, runtimeError);
                Require(Time.realtimeSinceStartup < deadline, "Timed out");
                IEnumerator job = tasks.Peek();
                if (!job.MoveNext())
                {
                    tasks.Pop();
                    continue;
                }
                value = job.Current;
                if (value is IEnumerator nested)
                {
                    tasks.Push(nested);
                    continue;
                }
            }
            catch (Exception e)
            {
                Finish(e);
                yield break;
            }
            yield return value;
        }
        Finish(null);
    }

    private void Finish(Exception error)
    {
        if (finished) return;
        finished = true;
        Application.logMessageReceived -= OnLog;
        Loc.Current = originalLanguage;
        TutorialHints.Enabled = originalHints;
        if (!hadLanguage) PlayerPrefs.DeleteKey("NightShift.Language");
        if (!hadHints) PlayerPrefs.DeleteKey("NightShift.TutorialHints");
        PlayerPrefs.Save();
        capture?.Dispose();
        if (error != null) Debug.LogError("ART_REVIEW FAIL at " + step + ": " + error);
        else Debug.Log($"ART_REVIEW PASS ({capture?.Width}x{capture?.Height}, {captures} screenshots, {purchases} purchases, quick={quick})");
        Application.Quit(error == null ? 0 : 1);
    }

    private IEnumerator Review()
    {
        Directory.CreateDirectory(directory);
        // Encoding a full frame must not advance game time or skip a 0.2-second story beat.
        Time.captureDeltaTime = 1f / 40f;
        yield return null;
        manager = GameManager.Instance;
        player = manager.Player;
        ui = FindAnyObjectByType<UIManager>();
        spawner = FindAnyObjectByType<WaveSpawner>();
        canvas = GameObject.Find("UI Canvas").GetComponent<Canvas>();
        capture = new ArtReviewFrame(canvas, directory, ResolutionArg("-screen-width", 1920),
            ResolutionArg("-screen-height", 1080));
        Require(AudioListener.pause, "Review player was not muted before scene startup.");
        Require(manager.State == GameState.MainMenu && player != null && spawner != null, "Main scene is incomplete.");
        Set(spawner, "spawnInterval", 0.12f);
        Set(manager, "waveClearDelay", 0.15f);
        TutorialHints.Enabled = false;
        Transform credits = Field<GameObject>(ui, "creditsPanel").transform;
        string zhizhuo = credits.Find("Window/Zhizhuo Name").GetComponent<Text>().text;
        string weichen = credits.Find("Window/Weichen Name").GetComponent<Text>().text;
        Require(!string.IsNullOrWhiteSpace(zhizhuo) && !string.IsNullOrWhiteSpace(weichen) && zhizhuo != weichen,
            "Credits need two distinct names authored in the Inspector");
        Loc.Current = Language.English;
        foreach (Language language in new[] { Language.English, Language.Chinese })
        {
            if (Loc.Current != language) Click(ui, "languageButton");
            Require(Loc.Current == language, "Main menu language binding");
            CheckFonts(canvas);
            string suffix = language == Language.English ? "_en" : "_zh";
            yield return Capture("menu" + suffix);
            yield return Credits(suffix, zhizhuo, weichen);
        }
        Click(ui, "languageButton");
        Require(Loc.Current == Language.English, "English restore");
        CheckFonts(canvas);
        Click(ui, "startButton");
        Require(manager.State == GameState.Playing && manager.CurrentWave == 1 &&
            !Field<GameObject>(ui, "creditsPanel").activeInHierarchy, "Start shift after leaving credits");
        playerArt = player.transform.Find("Body").GetComponent<SpriteRenderer>();
        // The review moves instantly across rooms. Frame the existing rig after every cut.
        Camera.main.transform.parent.GetComponent<CameraFollow>().enabled = false;
        Set(player, "aimCamera", null);
        yield return WaitForBanner();
        yield return Zone("storage", new Vector2(-11.25f, 8.8f), new Vector2(-11f, 9.375f));
        if (quick) yield break;
        yield return Zone("server", new Vector2(9.1f, 6.4f), new Vector2(10.75f, 8.5f));
        yield return Zone("loading", new Vector2(-11.4f, -8.5f), new Vector2(-11f, -9.25f));
        yield return Zone("security", new Vector2(10.5f, -7.2f), new Vector2(11f, -8.9f));
        yield return CheckControls();
        yield return Menus();
        yield return HoverShots();
        yield return SevenNights();
        yield return Endings();
    }

    private IEnumerator Credits(string suffix, string zhizhuo, string weichen)
    {
        step = "credits" + suffix;
        GameObject menu = Field<GameObject>(ui, "mainMenuPanel");
        GameObject panel = Field<GameObject>(ui, "creditsPanel");
        Button open = Field<Button>(ui, "menuCreditsButton");
        string title = Loc.Get("menu.credits");
        Require(menu.transform.Find("Footer") == null, "Main menu must omit the course footer");
        Require(menu.activeInHierarchy && !panel.activeInHierarchy && title != "menu.credits" &&
            Array.Exists(open.GetComponentsInChildren<Text>(), label => label.isActiveAndEnabled && label.text == title),
            "Visible localized credits button on the main menu");
        Click(ui, "menuCreditsButton");
        Require(manager.State == GameState.MainMenu && panel.activeInHierarchy && !menu.activeInHierarchy,
            "Credits open from the main menu");
        CheckContributor(panel, "Zhizhuo", zhizhuo, "credits.role.zhizhuo");
        CheckContributor(panel, "Weichen", weichen, "credits.role.weichen");
        CheckCreditsLink();
        yield return Capture("credits" + suffix);
        Click(ui, "creditsBackButton");
        Require(manager.State == GameState.MainMenu && menu.activeInHierarchy && !panel.activeInHierarchy,
            "Credits back button restores the main menu");
    }

    private static void CheckContributor(GameObject panel, string slot, string authoredName, string roleKey)
    {
        Text name = panel.transform.Find("Window/" + slot + " Name").GetComponent<Text>();
        Text role = panel.transform.Find("Window/" + slot + " Role").GetComponent<Text>();
        string translatedRole = Loc.Get(roleKey);
        Require(name.isActiveAndEnabled && name.text == authoredName && name.GetComponent<LocalizedText>() == null,
            "Credits preserve the Inspector name for " + slot);
        Require(role.isActiveAndEnabled && translatedRole != roleKey && role.text == translatedRole,
            "Credits display the localized role paired with " + slot);
    }

    private void CheckCreditsLink()
    {
        const string repository = "https://github.com/KIRIKOMEOW/CMPM125-TeamProject";
        Button github = Field<Button>(ui, "creditsGithubButton");
        string title = Loc.Get("credits.github");
        Require(github != null && github.isActiveAndEnabled && github.IsInteractable() && title != "credits.github" &&
            Array.Exists(github.GetComponentsInChildren<Text>(), label => label.isActiveAndEnabled && label.text == title),
            "Credits show an interactive localized GitHub button");
        Require(string.Equals(UIManager.ProjectRepositoryUrl, repository, StringComparison.Ordinal),
            "Credits link to the project's public GitHub repository");
        Action<string> original = Field<Action<string>>(ui, "openCreditsUrl");
        Require(original != null, "Credits need a URL opener");
        var requests = new List<string>();
        try
        {
            // Exercise the actual binding while keeping URL requests inside the review process.
            Set(ui, "openCreditsUrl", new Action<string>(requests.Add));
            Click(ui, "creditsGithubButton");
            Require(requests.Count == 1 && requests[0] == repository, "GitHub button issues one request for the project URL");
        }
        finally
        {
            Set(ui, "openCreditsUrl", original);
        }
    }

    private static void CheckFonts(Canvas canvas)
    {
        foreach (Text label in canvas.GetComponentsInChildren<Text>(true))
        {
            Font expected = label.GetComponent<LanguageNameLabel>() != null ? Loc.ChineseFont : Loc.Font;
            Require(label.font == expected, "Wrong font for " + Loc.Current + " on " + label.name);
        }
    }

    private IEnumerator Zone(string name, Vector2 position, Vector2 center)
    {
        MovePlayer(position);
        shotCenter = center;
        for (int i = 0; i < 16; i++) yield return null;
        yield return Capture(name);
    }

    private IEnumerator CheckControls()
    {
        step = "F / F1 / F2";
        FlashlightSwitch flashlight = FindAnyObjectByType<FlashlightSwitch>();
        Light2D light = flashlight.GetComponent<Light2D>();
        bool original = light.enabled;
        flashlight.Toggle();
        Require(light.enabled != original, "F binding toggles the spotlight.");
        yield return Capture("flashlight_off");
        flashlight.Toggle();
        Require(light.enabled == original, "Spotlight restores.");
        bool feel = GameFeel.Enabled;
        GameFeel.Enabled = !feel;
        Require(GameFeel.Enabled != feel, "F1 game-feel binding.");
        GameFeel.Enabled = feel;
        DebugOverlay.Enabled = true;
        yield return Capture("debug");
        DebugOverlay.Enabled = false;
    }

    private IEnumerator Menus()
    {
        manager.PauseGame();
        Require(manager.State == GameState.Paused && Time.timeScale == 0f, "Pause");
        foreach (Language language in new[] { Language.English, Language.Chinese })
        {
            string suffix = language == Language.English ? "" : "_zh";
            Loc.Current = language;
            yield return Capture("pause" + suffix);
            Click(ui, "pauseOptionsButton");
            Require(Field<GameObject>(ui, "optionsPanel").activeInHierarchy, "Settings overlay");
            yield return Capture("options" + suffix);
            Click(ui, "optionsBackButton");
            Click(ui, "pauseHowToButton");
            HowToPlayController tutorial = FindAnyObjectByType<HowToPlayController>();
            GameObject[] pages = Field<GameObject[]>(tutorial, "pages");
            Require(pages.Length >= 5, "Tutorial pages");
            for (int i = 0; i < pages.Length; i++)
            {
                Require(pages[i].activeInHierarchy, "Tutorial navigation " + i);
                yield return Capture((i == 0 ? "tutorial" : "tutorial_" + (i + 1)) + suffix);
                if (i < pages.Length - 1) Click(tutorial, "nextButton");
            }
            Click(ui, "howToCloseButton");
        }
        Loc.Current = Language.English;
        Click(ui, "resumeButton");
        Require(manager.State == GameState.Playing, "Resume");
    }

    private IEnumerator HoverShots()
    {
        step = "charging hover from live kills";
        MovePlayer(new Vector2(-11.3f, 4.1f));
        shotCenter = new Vector2(-9.3f, 5.1f);
        while (player.UltCharge < player.MaxUltCharge)
        {
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>())
            {
                if (player.UltCharge == player.MaxUltCharge) break;
                Kill(enemy);
            }
            yield return null;
        }
        // Leave the seventh enemy outside the six-unit volley so cinematics cannot prematurely clear night one.
        foreach (EnemyBase survivor in FindObjectsByType<EnemyBase>())
        {
            survivor.GetComponent<Rigidbody2D>().position = (Vector2)player.transform.position + Vector2.right * 8f;
            survivor.ApplyRoot(3f);
        }
        yield return Capture("hud_en");
        Loc.Current = Language.Chinese;
        yield return Capture("hud_zh");
        Loc.Current = Language.English;
        Require(player.TryHover(), "R activation");
        yield return new WaitForSeconds(0.075f);
        yield return Capture("hover_leap");
        yield return new WaitForSeconds(0.45f);
        Require(player.IsHovering, "Hover persists in the air");
        yield return Capture("hover_air");
        while (FindObjectsByType<Blade>().Length < 7 && player.IsHovering) yield return null;
        Require(player.IsHovering && FindObjectsByType<Blade>().Length == 7, "Seven actual pooled feathers");
        yield return Capture("hover_release");
        yield return new WaitForSeconds(0.075f);
        yield return Capture("hover_landing");
        while (player.IsHovering) yield return null;
        Require(player.GetComponent<BladeRecall>().TryRecall(), "E recall after landing");
        yield return Capture("hover_recall");
        Require(leapEvents == 1 && releaseEvents == 1, "Expected one audible-cue event per airborne action.");
        CheckHoverSounds();
    }

    private static void CheckHoverSounds()
    {
        AudioClip[] bank = Field<AudioClip[]>(AudioManager.Instance, "clips");
        float[][] cues = new float[2][];
        SfxId[] ids = { SfxId.UltLeap, SfxId.UltRelease };
        for (int i = 0; i < ids.Length; i++)
        {
            AudioClip clip = bank[(int)ids[i]];
            Require(clip != null && clip.samples > 0 && clip.channels == 1, "Missing generated audio " + ids[i]);
            cues[i] = new float[clip.samples];
            Require(clip.GetData(cues[i], 0), "Unable to read PCM " + ids[i]);
            float peak = 0f;
            foreach (float sample in cues[i]) peak = Mathf.Max(peak, Mathf.Abs(sample));
            Require(peak > .005f, "Empty waveform " + ids[i]);
            Debug.Log(FormattableString.Invariant($"ART_REVIEW PCM {ids[i]} samples={clip.samples} peak={peak:F4}"));
        }
        double difference = 0;
        int length = Mathf.Min(cues[0].Length, cues[1].Length);
        for (int i = 0; i < length; i++) difference += Math.Abs(cues[0][i] - cues[1][i]);
        Require(difference / length > .001 && AudioListener.pause, "Cues must have distinct non-silent waveforms while muted.");
        Debug.Log("ART_REVIEW PCM PASS event=1 leap / 1 release");
    }

    private IEnumerator SevenNights()
    {
        for (int night = 1; night < GameManager.TotalWaves; night++)
        {
            step = "night " + night;
            Require(manager.State == GameState.Playing && manager.CurrentWave == night, step);
            while (manager.State == GameState.Playing)
            {
                foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>())
                {
                    if ((night == 2 || night == GameManager.TotalWaves - 1) &&
                        spawner.RemainingEnemies == 1 && player.UltCharge == player.MaxUltCharge)
                    {
                        Require(player.TryHover(), "Wave-end interrupt starts");
                        Kill(enemy);
                        Require(!player.IsHovering, "Wave-end interrupt lands before shop");
                    }
                    else Kill(enemy);
                }
                yield return null;
            }
            Require(manager.State == GameState.Shop && spawner.RemainingEnemies == 0, "Night cleared " + night);
            ShopController shop = FindAnyObjectByType<ShopController>();
            if (night == 1)
            {
                yield return Capture("shop");
                Loc.Current = Language.Chinese;
                yield return Capture("shop_zh", false);
                Loc.Current = Language.English;
            }
            foreach (ShopItemView item in FindObjectsByType<ShopItemView>())
            {
                if (!UpgradeSystem.Instance.CanBuy(item.Upgrade)) continue;
                int before = UpgradeSystem.Instance.GetLevel(item.Upgrade);
                Click(item, "buyButton");
                Require(UpgradeSystem.Instance.GetLevel(item.Upgrade) == before + 1, "Purchase");
                purchases++;
                break;
            }
            Click(shop, "continueButton");
        }
        Require(purchases > 0 && manager.CurrentWave == 7 && spawner.WaveBudget == 0, "Six shops and a dedicated boss night");
        BruteAI boss = FindAnyObjectByType<BruteAI>();
        Require(boss != null && boss.IsBoss && FindObjectsByType<EnemyBase>().Length == 1, "Single Overseer");
        MovePlayer((Vector2)boss.transform.position + new Vector2(-3.7f, -0.45f));
        shotBoss = boss;
        player.AimAt(boss.transform.position);
        int chargeBeforeHit = player.UltCharge;
        Require(chargeBeforeHit < player.MaxUltCharge && player.TryThrow(), "Boss night starts with room to charge");
        float hitDeadline = Time.time + 2f;
        while (player.UltCharge == chargeBeforeHit && Time.time < hitDeadline) yield return null;
        Require(player.UltCharge == chargeBeforeHit + 1, "A normal feather hit on the lone Overseer charges Hover");
        shotCenter = (boss.transform.position + player.transform.position) * 0.5f;
        yield return WaitForBanner();
        for (int i = 0; i < 18; i++) yield return null;
        for (int phase = 1; phase <= 3; phase++)
        {
            Require(boss.BossPhase == phase, "Overseer phase " + phase);
            yield return Capture("boss_p" + phase);
            if (phase == 1)
            {
                DebugOverlay.Enabled = true;
                Loc.Current = Language.Chinese;
                yield return Capture("debug_boss_zh");
                Loc.Current = Language.English;
                DebugOverlay.Enabled = false;
                yield return BossEffects(boss);
            }
            if (phase < 3)
            {
                int targetHP = Mathf.RoundToInt(boss.Health.MaxHP * (phase == 1 ? 0.55f : 0.22f));
                boss.TakeDamage(new DamageInfo { amount = boss.Health.CurrentHP - targetHP });
                yield return new WaitForSeconds(0.18f);
            }
        }
        shotBoss = null;
        Kill(boss);
        while (manager.State == GameState.Playing) yield return null;
        Require(manager.State == GameState.Victory, "Seventh night victory");
        yield return Capture("victory");
        Loc.Current = Language.Chinese;
        yield return Capture("victory_zh", false);
        Loc.Current = Language.English;
    }

    private IEnumerator BossEffects(BruteAI boss)
    {
        MovePlayer((Vector2)boss.transform.position + new Vector2(-9.8f, .6f));
        player.AimAt(boss.transform.position);
        SpriteRenderer body = boss.transform.Find("Body").GetComponent<SpriteRenderer>();
        Material lit = body.sharedMaterial;
        Material flash = Field<Material>(boss.Health, "flashMaterial");
        Require(lit.shader.name.Contains("Sprite-Lit") && flash != null && flash.shader.isSupported &&
            flash.shader.name == "NightShift/HitFlash", "Packed hit flash and original lit body");
        int hp = boss.Health.CurrentHP;
        boss.TakeDamage(new DamageInfo { amount = 1 });
        Require(boss.Health.CurrentHP == hp - 1 && body.sharedMaterial == flash, "Damage activates hit flash");
        yield return Capture("hit_flash", false);
        while (body.sharedMaterial == flash) yield return null;
        Require(body.sharedMaterial == lit, "Hit flash restores the lit sprite material");

        // At this distance the first real attack is a sweeping beam. Wait for the AI's own timer.
        step = "live laser windup";
        float expires = Time.time + 12f;
        while (boss.CurrentStateName != "BeamWindUp" || !MeshVisible(boss, "Overseer Sweep Area"))
        {
            Require(Time.time < expires && manager.State == GameState.Playing, "Boss did not telegraph its sweep");
            yield return null;
        }
        CheckMesh(boss, "Overseer Sweep Area");
        yield return Capture("boss_laser_windup", false);
        step = "live laser emission";
        while (boss.CurrentStateName != "BeamFire" || !MeshVisible(boss, "Clipped Laser Body"))
        {
            Require(Time.time < expires && manager.State == GameState.Playing, "Boss did not fire its beam");
            yield return null;
        }
        CheckMesh(boss, "Clipped Laser Body");
        CheckMesh(boss, "Clipped Laser Core");
        yield return Capture("boss_laser", false);
        Debug.Log("ART_REVIEW EFFECTS PASS: packed sweep and beam meshes, lit hit flash and recovery.");
        MovePlayer((Vector2)boss.transform.position + new Vector2(-3.7f, -0.45f));
        player.AimAt(boss.transform.position);
    }

    private static bool MeshVisible(BruteAI boss, string name)
    {
        Transform layer = boss.transform.Find(name);
        return layer != null && layer.GetComponent<MeshRenderer>().enabled;
    }

    private static void CheckMesh(BruteAI boss, string name)
    {
        Transform layer = boss.transform.Find(name);
        Material material = layer.GetComponent<MeshRenderer>().sharedMaterial;
        Mesh mesh = layer.GetComponent<MeshFilter>().sharedMesh;
        Require(material != null && material.shader.name == "NightShift/OverseerBeam" && material.shader.isSupported &&
            mesh != null && mesh.vertexCount > 2 && mesh.bounds.size.sqrMagnitude > 0.1f, "Packed mesh " + name);
    }

    private IEnumerator Endings()
    {
        Click(ui, "victoryRetryButton");
        Require(manager.CurrentWave == 1 && player.UltCharge == 0, "Victory retry");
        while (player.UltCharge < player.MaxUltCharge)
        {
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>())
            {
                if (player.UltCharge == player.MaxUltCharge) break;
                Kill(enemy);
            }
            yield return null;
        }
        Require(player.TryHover(), "Death interrupt starts");
        player.Health.ApplyDamage(new DamageInfo { amount = player.Health.MaxHP });
        Require(!player.IsHovering && manager.State == GameState.GameOver, "Death interrupt");
        yield return Capture("game_over");
        Loc.Current = Language.Chinese;
        yield return Capture("game_over_zh", false);
        Loc.Current = Language.English;
        Click(ui, "gameOverRetryButton");
        Require(manager.CurrentWave == 1 && player.UltCharge == 0 && !player.Health.IsDead &&
            manager.State == GameState.Playing, "Game Over retry");
        manager.PauseGame();
        Click(ui, "pauseMenuButton");
        Require(manager.State == GameState.MainMenu, "Return to menu");
    }

    private IEnumerator WaitForBanner()
    {
        var hud = FindAnyObjectByType<HUDController>();
        CanvasGroup banner = Field<CanvasGroup>(hud, "bannerGroup");
        float previous = Time.timeScale;
        Time.timeScale = 0f;
        try
        {
            // The HUD fades on unscaled time. Keep the live combat pose during the fade.
            while (banner != null && banner.alpha > 0.001f) yield return null;
        }
        finally { Time.timeScale = previous; }
    }

    private IEnumerator Capture(string name, bool settle = true)
    {
        step = name;
        if (settle) yield return null;
        Camera camera = Camera.main;
        Vector3? hero = null, boss = null;
        if (manager.State == GameState.Playing)
        {
            if (shotBoss != null)
            {
                boss = shotBoss.transform.Find("Body").GetComponent<SpriteRenderer>().bounds.center;
                shotCenter = ((Vector2)boss.Value + (Vector2)playerArt.bounds.center) * 0.5f;
            }
            float x = Mathf.Clamp(shotCenter.x, -11f, 11f);
            float y = Mathf.Clamp(shotCenter.y, -9.375f, 9.375f);
            var rig = camera.transform.parent;
            rig.position = new Vector3(x, y, rig.position.z);
            hero = playerArt.bounds.center;
        }
        foreach (Text label in canvas.GetComponentsInChildren<Text>())
            if (label.isActiveAndEnabled && label.color.a > 0f && label.canvasRenderer.GetInheritedAlpha() > 0f)
                Require(!SchoolWording.IsMatch(label.text), $"School or assignment wording on {name}: {label.text}");
        capture.Frame(camera, name, hero, boss);
        captures++;
        Debug.Log($"ART_REVIEW FRAME {name} {capture.Width}x{capture.Height}");
    }

    private static int ResolutionArg(string name, int fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) && n >= 64 ? n : fallback;
    }

    private void MovePlayer(Vector2 point)
    {
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        body.position = point;
        player.transform.position = point;
        body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        player.AimAt(point + new Vector2(4f, 1f));
    }

    private static void Kill(EnemyBase enemy) =>
        enemy.TakeDamage(new DamageInfo { amount = enemy.Health.MaxHP * 2 });

    private static void Click(Component owner, string field)
    {
        Button button = Field<Button>(owner, field);
        Require(button != null && button.isActiveAndEnabled && button.IsInteractable(), "UI control " + field);
        button.onClick.Invoke();
    }

    private static T Field<T>(object owner, string name) =>
        (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

    private static void Set(object owner, string name, object value) =>
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
