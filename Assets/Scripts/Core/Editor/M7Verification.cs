using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using System.Linq;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

public static class M7Verification
{
    private const string PendingKey = "NightShift.M7Verification.Pending";
    private static IEnumerator checks;
    private static double beginAfter;
    private static double deadline;
    private static string runtimeError;

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlaying)
            throw new InvalidOperationException("Run M7 verification in a batch editor starting from Edit Mode.");
        CheckLibrary();
        EditorSceneManager.OpenScene("Assets/Scenes/NightShift.unity");
        SessionState.SetBool(PendingKey, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(PendingKey, false) && EditorApplication.isPlaying)
            EditorApplication.delayCall += ScheduleBegin;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode) ScheduleBegin();
    }

    private static void ScheduleBegin()
    {
        if (!SessionState.GetBool(PendingKey, false)) return;
        beginAfter = EditorApplication.timeSinceStartup + 1d;
        EditorApplication.update -= WaitForStartup;
        EditorApplication.update += WaitForStartup;
    }

    private static void WaitForStartup()
    {
        if (EditorApplication.timeSinceStartup < beginAfter) return;
        EditorApplication.update -= WaitForStartup;
        if (!SessionState.GetBool(PendingKey, false) || checks != null) return;
        SessionState.SetBool(PendingKey, false);
        runtimeError = null;
        Debug.Log("M7_VERIFY START: editor startup finished; testing production scene and pooled prefabs.");
        Application.logMessageReceived += OnLog;
        deadline = EditorApplication.timeSinceStartup + 30d;
        checks = Verify();
        EditorApplication.update += Tick;
    }

    private static void OnLog(string message, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = message;
    }

    private static void Tick()
    {
        try
        {
            Assert(EditorApplication.timeSinceStartup < deadline, "Verification timed out.");
            Assert(runtimeError == null, "Unexpected runtime error: " + runtimeError);
            if (!checks.MoveNext()) Finish(null);
        }
        catch (Exception exception) { Finish(exception); }
    }

    private static void Finish(Exception exception)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        (checks as IDisposable)?.Dispose();
        checks = null;
        if (exception == null) Debug.Log("M7_VERIFY PASS: all clip frames and pivots, synchronized layers, scaled pause, reverse run, spawn reset, synchronous drops/kill/return, corpse lifetime, player death and restart.");
        else Debug.LogError("M7_VERIFY FAIL: " + exception);
        EditorApplication.Exit(exception == null ? 0 : 1);
    }

    private static void CheckLibrary()
    {
        var library = PixelAnimationLibrary.Instance;
        Assert(library != null && library.clips.Length == AnimationPass2.Specs.Length, "Missing clip library.");
        foreach (var spec in AnimationPass2.Specs)
        {
            PixelClip clip = library.Find(spec.id);
            Assert(clip != null && clip.Count == spec.count && clip.fps == spec.fps && clip.loop == spec.loop,
                "Wrong frame count, rate or loop: " + spec.id);
            Assert(clip.emissive.Length == spec.count, "Missing emission: " + spec.id);
            if (spec.id.StartsWith("overseer_"))
                Assert(clip.legs.Length == spec.count, "Missing phase legs: " + spec.id);
            Sprite baseline = AssetDatabase.LoadAssetAtPath<Sprite>(spec.source);
            foreach (Sprite frame in clip.frames.Concat(clip.emissive).Concat(clip.legs))
            {
                Assert(frame != null && frame.pixelsPerUnit == 48 && frame.texture.filterMode == FilterMode.Point
                    && frame.pivot == baseline.pivot && frame.rect.size == baseline.rect.size, "Frame geometry: " + spec.id);
            }
        }
        Assert(library.corpseLit != null && library.corpseEmission != null &&
            !ShaderUtil.ShaderHasError(library.corpseLit.shader), "Missing or invalid corpse shader.");
    }

    private static IEnumerator Verify()
    {
        var manager = GameManager.Instance;
        var player = manager.Player;
        var pool = PoolManager.Instance;
        Object.FindAnyObjectByType<WaveSpawner>().enabled = false;
        GameFeel.Enabled = false;
        manager.StartGame();
        Time.captureDeltaTime = 1f / 60f;
        var playerAnim = player.GetComponent<PixelAnimator>();
        var body = player.GetComponent<Rigidbody2D>();
        var display = player.transform.Find("Body").GetComponent<SpriteRenderer>();
        var emission = display.transform.Find("Emissive").GetComponent<SpriteRenderer>();
        Assert(playerAnim != null, "Production player has no pixel animator.");

        // Keep input from replacing the deterministic test velocity or mouse aim.
        player.enabled = false;
        body.linearDamping = 0f;
        typeof(PlayerController).GetMethod("AimAt", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(player, new object[] { body.position + Vector2.right });
        body.linearVelocity = Vector2.left * player.MoveSpeed;
        while (playerAnim.Clip?.id != "kestrel_run") yield return null;
        Assert(playerAnim.FrameIndex == 0, "Reverse run starts on its locked first pose.");
        while (playerAnim.FrameIndex == 0) yield return null;
        Assert(playerAnim.FrameIndex == 5 && display.sprite == playerAnim.Clip.frames[5] &&
            emission.sprite == playerAnim.Clip.emissive[5], "Backward motion must select the previous synchronized frame.");
        manager.PauseGame();
        int pausedFrame = playerAnim.FrameIndex;
        double until = EditorApplication.timeSinceStartup + 0.3;
        while (EditorApplication.timeSinceStartup < until) yield return null;
        Assert(playerAnim.FrameIndex == pausedFrame && playerAnim.Clip.id == "kestrel_run", "Pause advanced or replaced the clip.");
        manager.ResumeGame();
        while (playerAnim.FrameIndex == pausedFrame) yield return null;
        Assert(playerAnim.FrameIndex == 4, "Reverse playback did not resume from the paused pose.");
        body.linearVelocity = Vector2.zero;
        player.enabled = true;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Rusher.prefab");
        var templates = new GameObject("M7 private source");
        templates.SetActive(false);
        GameObject template = Object.Instantiate(prefab, templates.transform);
        Vector2 point = body.position + Vector2.right * 3;
        GameObject instance = pool.Get(template, point, Quaternion.identity);
        var actor = instance.GetComponent<EnemyBase>();
        var animator = instance.GetComponent<PixelAnimator>();
        while (animator.FrameIndex == 0) yield return null;
        int generation = actor.SpawnId;
        int died = 0, killed = 0;
        bool dropAtDeath = false, activeAtKill = false;
        int damageFrame = Time.frameCount;
        void OnDeath(EnemyBase victim, int token)
        {
            if (victim != actor || token != generation) return;
            died++;
            dropAtDeath = Object.FindObjectsByType<Pickup>().Any(pickup => pickup.Type == PickupType.Coin && pickup.Amount >= 3);
        }
        void OnKill(Vector2 position, EnemyType type)
        {
            killed++;
            activeAtKill = Time.frameCount == damageFrame && actor.gameObject.activeSelf && died == 1 && dropAtDeath;
        }
        EnemyBase.Died += OnDeath;
        GameEvents.EnemyKilled += OnKill;
        try { actor.TakeDamage(new DamageInfo { amount = 10000 }); }
        finally { EnemyBase.Died -= OnDeath; GameEvents.EnemyKilled -= OnKill; }
        Assert(killed == 1 && activeAtKill && !instance.activeSelf, "Expected drop, death, kill, and pool return in one damage call.");
        PixelCorpse corpse = Object.FindAnyObjectByType<PixelCorpse>();
        Assert(corpse != null && corpse.GetComponentInChildren<Collider2D>() == null &&
            corpse.GetComponent<PixelAnimator>().Clip.id == "rusher_death", "Death must leave a presentation-only effect.");
        GameObject reused = pool.Get(template, point + Vector2.up, Quaternion.identity);
        Assert(reused == instance && actor.SpawnId == generation + 1 && animator.FrameIndex == 0 &&
            animator.Clip.id == "rusher_run" && instance.transform.Find("Body").GetComponent<SpriteRenderer>().sprite == animator.Clip.frames[0],
            "Pooled enemy did not reset to its first live pose.");
        pool.Return(reused);
        var deathAnim = corpse.GetComponent<PixelAnimator>();
        while (!deathAnim.Finished) yield return null;
        float finalAt = Time.time;
        while (Time.time - finalAt < 1.45f) yield return null;
        Assert(corpse.gameObject.activeSelf && deathAnim.FrameIndex == 4, "Final corpse pose was not held for 1.5 seconds.");
        while (corpse.gameObject.activeSelf) yield return null;
        Assert(Time.time - finalAt >= 2.1f, "Dither ended too early.");
        player.Health.ApplyDamage(new DamageInfo { amount = 10000 });
        Assert(manager.State == GameState.GameOver && playerAnim.Clip.id == "kestrel_death" && playerAnim.FrameIndex == 0,
            "Death pose must appear without delaying GameOver.");
        manager.RestartGame();
        Assert(manager.State == GameState.Playing && playerAnim.Clip.id == "kestrel_idle", "Restart must clear the death pose.");
        Time.captureDeltaTime = 0f;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
