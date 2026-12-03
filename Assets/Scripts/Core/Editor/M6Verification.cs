using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class M6Verification
{
    private const string PendingKey = "NightShift.M6Verification.Pending";
    private static IEnumerator checks;
    private static double beginAfter;
    private static double deadline;
    private static string runtimeError;

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlaying)
            throw new InvalidOperationException("Run M6 verification in a batch editor starting from Edit Mode.");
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
        Debug.Log("M6_VERIFY START: editor startup finished; creating runtime-only test objects.");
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
        if (exception == null) Debug.Log("M6_VERIFY PASS: charge, untargetability, contact exclusions, projectile passage, seven-feather recall/root, pause, wave, reset, death, moving takeoff, airborne steering, volley origin, moving landing, ordinary kills, boss hits per blade leg and no hover-volley self-charge.");
        else Debug.LogError("M6_VERIFY FAIL: " + exception);
        EditorApplication.Exit(exception == null ? 0 : 1);
    }

    private static IEnumerator Verify()
    {
        if (AudioManager.Instance != null) UnityEngine.Object.DestroyImmediate(AudioManager.Instance.gameObject);
        for (int i = 0; i < SceneManager.sceneCount; i++)
            foreach (GameObject root in SceneManager.GetSceneAt(i).GetRootGameObjects())
                UnityEngine.Object.DestroyImmediate(root);

        PoolManager pool = new GameObject("M6 Pool").AddComponent<PoolManager>();
        GameObject bladeTemplate = new GameObject("M6 Feather");
        bladeTemplate.layer = LayerMask.NameToLayer("Blade");
        bladeTemplate.SetActive(false);
        bladeTemplate.AddComponent<Blade>();
        bladeTemplate.GetComponent<CircleCollider2D>().radius = 0.08f;
        GameObject actor = new GameObject("M6 Player");
        actor.layer = LayerMask.NameToLayer("Player");
        actor.SetActive(false);
        PlayerController player = actor.AddComponent<PlayerController>();
        CircleCollider2D playerCollider = actor.AddComponent<CircleCollider2D>();
        playerCollider.radius = 0.25f;
        SetField(player, "bladePrefab", bladeTemplate);
        actor.SetActive(true);
        Rigidbody2D playerBody = actor.GetComponent<Rigidbody2D>();
        int oldMask = 1 << 28;
        int enemyMask = LayerMask.GetMask("Enemy");
        playerBody.excludeLayers = oldMask;
        GameManager manager = new GameObject("M6 Manager").AddComponent<GameManager>();
        SetField(manager, "waveClearDelay", 0.05f);
        int frame = Time.frameCount;
        while (Time.frameCount == frame) yield return null;
        manager.StartGame();

        int current = -1, capacity = -1, starts = 0, ends = 0, releases = 0;
        Action<int, int> onCharge = (n, max) => { current = n; capacity = max; };
        Action<bool> onState = active => { if (active) starts++; else ends++; };
        Action onRelease = () => releases++;
        GameEvents.UltChargeChanged += onCharge;
        GameEvents.UltStateChanged += onState;
        GameEvents.UltReleased += onRelease;
        try
        {
            player.PublishStatus();
            Assert(current == 0 && capacity == 6 && !player.TryHover(), "A new run reports zero of six charges.");
            Charge(5);
            Assert(current == 5 && !player.TryHover(), "Five kills cannot start hover.");
            manager.CompleteWave(1);
            while (manager.State == GameState.Playing) yield return null;
            Assert(manager.State == GameState.Shop && !player.TryHover(), "Shop blocks activation.");
            manager.CloseShopAndStartNextWave();
            Assert(player.UltCharge == 5, "Unspent charge survives a wave transition.");
            Charge(3);
            Assert(current == 6 && player.UltCharge == 6, "The charge event caps at six.");
            player.ApplyUpgrades(0, 1, 0, 0, true);
            Assert(player.TryHover() && !player.TryHover() && starts == 1 && current == 0,
                "One activation consumes the charge and publishes a single start.");
            Assert((int)playerBody.excludeLayers == (oldMask | enemyMask), "Airborne collision excludes Enemy.");
            DamageInfo direct = new DamageInfo { amount = 15, knockback = Vector2.left * 3f };
            player.TakeDamage(direct);
            player.ApplyKnockback(Vector2.left * 3f);
            Assert(player.Health.CurrentHP == 100 && playerBody.linearVelocity == Vector2.zero &&
                !player.TryThrow() && !player.TryFanThrow() && !actor.GetComponent<BladeRecall>().TryRecall(),
                "Damage, knockback and both attack inputs are blocked during hover.");

            GameObject probe = new GameObject("M6 Enemy Contact Probe");
            probe.layer = LayerMask.NameToLayer("Enemy");
            Rigidbody2D probeBody = probe.AddComponent<Rigidbody2D>();
            probeBody.bodyType = RigidbodyType2D.Kinematic;
            CircleCollider2D probeCollider = probe.AddComponent<CircleCollider2D>();
            probeCollider.radius = 0.24f;
            GameObject boltTemplate = new GameObject("M6 Projectile");
            boltTemplate.SetActive(false);
            boltTemplate.layer = LayerMask.NameToLayer("EnemyProjectile");
            boltTemplate.AddComponent<EnemyProjectile>();
            boltTemplate.GetComponent<CircleCollider2D>().radius = 0.08f;
            EnemyProjectile shot = pool.Get(boltTemplate, Vector2.left * 1.5f, Quaternion.identity).GetComponent<EnemyProjectile>();
            shot.Launch(Vector2.right, null);
            Physics2D.SyncTransforms();
            while (shot.gameObject.activeSelf && shot.transform.position.x < 1f) yield return null;
            Assert(shot.gameObject.activeSelf && player.Health.CurrentHP == 100 &&
                !playerCollider.IsTouching(probeCollider) && playerBody.position.sqrMagnitude < 0.001f,
                "A projectile survives passing through the player and an overlapping enemy makes no contact.");
            pool.Return(shot.gameObject);
            probe.SetActive(false);

            manager.PauseGame();
            Assert((int)playerBody.excludeLayers == oldMask, "Pause restores pre-hover collision exclusions.");
            double untilReal = EditorApplication.timeSinceStartup + 0.25d;
            while (EditorApplication.timeSinceStartup < untilReal) yield return null;
            Assert(player.IsHovering && releases == 0, "The volley cannot advance on paused time.");
            manager.ResumeGame();
            Assert((int)playerBody.excludeLayers == (oldMask | enemyMask), "Resume reacquires exclusion.");
            while (releases == 0) yield return null;
            Blade[] feathers = UnityEngine.Object.FindObjectsByType<Blade>();
            Assert(feathers.Length == 7 && player.IsHovering && !actor.GetComponent<BladeRecall>().TryRecall(),
                "All seven pooled blades launch before landing and recall remains blocked.");
            float[] angles = new float[feathers.Length];
            for (int i = 0; i < feathers.Length; i++)
                angles[i] = Vector2.SignedAngle(player.AimDirection, feathers[i].FlightDirection);
            Array.Sort(angles);
            for (int i = 0; i < angles.Length; i++)
                Assert(Mathf.Abs(angles[i] - Mathf.Lerp(-35f, 35f, i / 6f)) < 0.1f, "Blade fan angle mismatch.");
            while (player.IsHovering) yield return null;
            Assert(ends == 1 && (int)playerBody.excludeLayers == oldMask, "Landing restores the prior collision mask.");
            foreach (Blade feather in feathers)
            {
                while (!feather.IsResting) yield return null;
                Assert(Mathf.Abs(Vector2.Distance(actor.transform.position, feather.transform.position) - 6f) < 0.05f,
                    "A fan feather has its own six-unit range.");
            }

            GameObject targetTemplate = new GameObject("M6 Recall Target");
            targetTemplate.layer = LayerMask.NameToLayer("Enemy");
            targetTemplate.SetActive(false);
            RusherAI template = targetTemplate.AddComponent<RusherAI>();
            targetTemplate.AddComponent<CircleCollider2D>().radius = 1.85f;
            SetField(template, "baseMoveSpeed", 0f);
            SetField(template, "knockbackMultiplier", 0f);
            EnemyBase target = pool.Get(targetTemplate, Vector2.right * 2.65f, Quaternion.identity).GetComponent<EnemyBase>();
            target.Health.ResetHealth(1000);
            Physics2D.SyncTransforms();
            Assert(actor.GetComponent<BladeRecall>().TryRecall(), "Grounded ultimate blades join the normal recall volley.");
            while (UnityEngine.Object.FindObjectsByType<Blade>().Length > 0) yield return null;
            Assert(target.Health.CurrentHP == 1000 - 7 * player.BladeDamage && target.IsRooted &&
                player.BladesInHand == player.MaxBlades,
                "Seven upgraded return hits share the root threshold and cannot exceed inventory capacity.");
            pool.Return(target.gameObject);

            Charge(6);
            Assert(player.TryHover(), "Can activate again after six kills.");
            manager.CompleteWave(manager.CurrentWave);
            Assert(!player.IsHovering && (int)playerBody.excludeLayers == oldMask && ends == 2,
                "Wave clear cancels hover immediately, before the shop.");
            Charge(6);
            Assert(!player.TryHover(), "Wave-clear transition cannot restart hover.");
            while (manager.State == GameState.Playing) yield return null;
            Assert(!player.TryHover() && manager.State == GameState.Shop, "Full charge cannot activate in shop.");
            manager.CloseShopAndStartNextWave();
            Assert(player.TryHover(), "Saved charge can activate in the next wave.");
            GameEvents.RaiseRunReset();
            Assert(!player.IsHovering && current == 0 && ends == 3 && (int)playerBody.excludeLayers == oldMask,
                "RunReset clears active hover, restores collision and empties charge.");
            Charge(6);
            Assert(player.TryHover(), "Death interrupt fixture can enter hover.");
            player.Health.ApplyDamage(new DamageInfo { amount = 10000 });
            Assert(player.Health.IsDead && !player.IsHovering && !player.TryHover() && ends == 4 &&
                (int)playerBody.excludeLayers == oldMask && releases == 1 && starts == 4,
                "Death restores collision and cancels without triggering a release.");
            manager.RestartGame();
            Assert(!player.IsHovering && current == 0 && player.Health.CurrentHP == 100,
                "Restart is grounded with an empty meter and full health.");
            VerifyMovingHover(player, playerBody);
            foreach (object step in VerifyBossBladeCharge(manager, pool, player))
                yield return step;
        }
        finally
        {
            GameEvents.UltChargeChanged -= onCharge;
            GameEvents.UltStateChanged -= onState;
            GameEvents.UltReleased -= onRelease;
        }
    }

    private static void VerifyMovingHover(PlayerController player, Rigidbody2D body)
    {
        SimulationMode2D previousMode = Physics2D.simulationMode;
        Vector2? releasePosition = null;
        Action captureRelease = () => releasePosition = body.position;
        GameEvents.UltReleased += captureRelease;
        try
        {
            // Supply keyboard-axis samples and advance the player's normal physics against the real body.
            Physics2D.simulationMode = SimulationMode2D.Script;
            Physics2D.SyncTransforms();
            SetField(player, "moveInput", Vector2.right);
            for (int i = 0; i < Mathf.CeilToInt(0.25f / Time.fixedDeltaTime); i++)
                StepMovement(player);
            Vector2 takeoff = body.position;
            Vector2 walkingVelocity = body.linearVelocity;
            Assert(walkingVelocity.x > player.MoveSpeed * 0.8f, "The player must already be walking before activation.");
            Charge(6);
            Assert(player.TryHover() && Vector2.Distance(body.linearVelocity, walkingVelocity) < 0.01f,
                "Starting hover while moving must preserve walking velocity immediately.");
            StepMovement(player);
            Assert(body.position.x > takeoff.x && body.linearVelocity.x > walkingVelocity.x * 0.8f,
                "The existing movement input must carry through the first airborne physics step.");

            for (int i = 0; i < Mathf.CeilToInt(0.25f / Time.fixedDeltaTime); i++)
                StepMovement(player);
            Vector2 turn = body.position;
            Assert(player.IsHovering && !releasePosition.HasValue && turn.x > takeoff.x + 0.5f,
                "The player must keep moving through the ascent.");
            SetField(player, "moveInput", Vector2.up);
            for (int i = 0; i < Mathf.CeilToInt(3f / Time.fixedDeltaTime) && !releasePosition.HasValue; i++)
                StepMovement(player);
            Assert(releasePosition.HasValue && player.IsHovering && body.linearVelocity.y > player.MoveSpeed * 0.8f &&
                Mathf.Abs(body.linearVelocity.x) < 0.05f && body.position.y > turn.y + 1f,
                "Changing direction while hovering must steer the body before the volley releases.");

            Vector2 origin = releasePosition.Value;
            Blade[] feathers = UnityEngine.Object.FindObjectsByType<Blade>();
            Assert(feathers.Length == 7, "The moving player must release all seven feathers.");
            foreach (Blade feather in feathers)
                Assert(Vector2.Distance(feather.GetComponent<Rigidbody2D>().position, origin) < 0.01f,
                    "Every feather must spawn at the player's position on the release frame.");

            SetField(player, "moveInput", Vector2.left);
            for (int i = 0; i < Mathf.CeilToInt(1f / Time.fixedDeltaTime) && player.IsHovering; i++)
                StepMovement(player);
            Assert(!player.IsHovering && body.position.x < origin.x - 0.15f,
                "Changing direction after the volley must move the player before landing completes.");
        }
        finally
        {
            GameEvents.UltReleased -= captureRelease;
            Physics2D.simulationMode = previousMode;
        }
    }

    private static void StepMovement(PlayerController player)
    {
        float dt = Time.fixedDeltaTime;
        player.SendMessage("FixedUpdate", SendMessageOptions.RequireReceiver);
        Assert(Physics2D.Simulate(dt), "The test physics step must run.");
        if (player.IsHovering) player.SendMessage("TickHover", dt, SendMessageOptions.RequireReceiver);
    }

    private static IEnumerable VerifyBossBladeCharge(GameManager manager, PoolManager pool, PlayerController player)
    {
        manager.RestartGame();
        BladeRecall recall = player.GetComponent<BladeRecall>();
        SetField(recall, "cooldown", 0.05f);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Brute.prefab");
        Assert(prefab != null, "The encounter needs the production Brute prefab.");
        Assert(!player.IsHovering && UnityEngine.Object.FindAnyObjectByType<Blade>() == null,
            "Restart must clear hover and return the previous volley's blades before the boss test.");
        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
        // Restart teleports the body immediately. Its Transform can still show the previous physics frame.
        Vector2 lane = playerBody.position + Vector2.right * 1.25f;
        int damage = player.BladeDamage;
        BruteAI ordinary = pool.Get(prefab, lane, Quaternion.identity).GetComponent<BruteAI>();
        ordinary.ApplyRoot(60f);
        ordinary.Health.ResetHealth(2 * damage);
        Physics2D.SyncTransforms();
        Assert(!ordinary.IsBoss && player.TryThrow(), "Throw an ordinary blade at a living non-boss Brute.");
        Blade blade = UnityEngine.Object.FindAnyObjectByType<Blade>();
        while (!blade.IsResting) yield return null;
        Assert(ordinary.Health.CurrentHP == damage && player.UltCharge == 0,
            $"A nonlethal ordinary-enemy hit must leave {damage} HP and zero charge. " +
            $"Observed HP={ordinary.Health.CurrentHP}, charge={player.UltCharge}, hovering={player.IsHovering}, " +
            $"lane={lane}, target={ordinary.GetComponent<Rigidbody2D>().position}, player={playerBody.position}, " +
            $"aim={player.AimDirection}, blade={blade.GetComponent<Rigidbody2D>().position}, direction={blade.FlightDirection}.");
        Assert(recall.TryRecall(), "Recall the same blade through the ordinary enemy.");
        while (blade.gameObject.activeSelf) yield return null;
        Assert(!ordinary.gameObject.activeSelf && player.UltCharge == 1, "An actual ordinary-enemy kill earns one charge.");

        manager.RestartGame();
        BruteAI boss = pool.Get(prefab, lane, Quaternion.identity).GetComponent<BruteAI>();
        boss.ActivateBoss();
        boss.ApplyRoot(60f);
        Rigidbody2D bossBody = boss.GetComponent<Rigidbody2D>();
        Vector2 near = lane - boss.GetComponent<CapsuleCollider2D>().offset;
        bossBody.position = near;
        Physics2D.SyncTransforms();
        Assert(boss.IsBoss && player.UltCharge == 0, "Start the boss encounter with an empty meter.");
        for (int round = 0; round < 3; round++)
        {
            int hp = boss.Health.CurrentHP;
            // On the first outbound hit, put this very same collider farther along the blade's path.
            Action<DamageInfo> moveAhead = hit => bossBody.position = near + Vector2.right * 5f;
            if (round == 0) boss.Health.Damaged += moveAhead;
            try
            {
                Assert(player.TryThrow(), "Throw one normal blade through the boss.");
                blade = UnityEngine.Object.FindAnyObjectByType<Blade>();
                while (!blade.IsResting) yield return null;
            }
            finally
            {
                if (round == 0) boss.Health.Damaged -= moveAhead;
            }
            Assert(bossBody.position.x > near.x + 4.9f && blade.transform.position.x > bossBody.position.x + 1f,
                "The outbound blade must travel completely past the relocated boss collider.");
            Assert(boss.Health.CurrentHP == hp - damage && player.UltCharge == round * 2 + 1,
                $"Outbound leg {round + 1} must charge once, including repeated crossings. " +
                $"HP={boss.Health.CurrentHP}/{hp - damage} expected, charge={player.UltCharge}/{round * 2 + 1} expected.");
            Assert(recall.TryRecall(), "Recall the normal blade through the boss.");
            while (blade.gameObject.activeSelf) yield return null;
            Assert(boss.Health.CurrentHP == hp - 2 * damage && player.UltCharge == round * 2 + 2,
                $"Return leg {round + 1} must earn a separate charge. " +
                $"HP={boss.Health.CurrentHP}/{hp - 2 * damage} expected, charge={player.UltCharge}/{round * 2 + 2} expected.");
        }

        bossBody.position = near;
        Physics2D.SyncTransforms();
        Assert(player.UltCharge == 6 && player.TryHover() && player.UltCharge == 0,
            "Six normal blade hits on a surviving boss must fund hover.");
        int beforeFan = boss.Health.CurrentHP;
        while (player.IsHovering) yield return null;
        Blade[] feathers = UnityEngine.Object.FindObjectsByType<Blade>();
        Assert(feathers.Length == 7, "The boss-funded hover must launch all seven feathers.");
        foreach (Blade feather in feathers)
            while (!feather.IsResting) yield return null;
        Assert(boss.Health.CurrentHP == beforeFan - 7 * damage && player.UltCharge == 0,
            $"Seven outbound ultimate feathers must damage the boss without charging. " +
            $"Expected HP={beforeFan - 7 * damage}, charge=0. Observed HP={boss.Health.CurrentHP}, charge={player.UltCharge}.");
        Assert(recall.TryRecall(), "Recall all seven ultimate feathers through the boss.");
        foreach (Blade feather in feathers)
            while (feather.gameObject.activeSelf) yield return null;
        Assert(boss.Health.CurrentHP == beforeFan - 14 * damage && player.UltCharge == 0,
            $"Seven returning ultimate feathers must damage the boss without charging. " +
            $"Expected HP={beforeFan - 14 * damage}, charge=0. Observed HP={boss.Health.CurrentHP}, charge={player.UltCharge}.");
        pool.Return(boss.gameObject);
    }

    private static void Charge(int kills)
    {
        for (int i = 0; i < kills; i++) GameEvents.RaiseEnemyKilled(Vector2.zero, EnemyType.Rusher);
    }

    private static void SetField(object target, string name, object value)
    {
        Type type = target.GetType();
        while (type != null)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field != null) { field.SetValue(target, value); return; }
            type = type.BaseType;
        }
        throw new MissingFieldException(target.GetType().Name, name);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
