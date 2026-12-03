using UnityEngine;

// Only the render hierarchy moves. Physics, aiming and the AI own the actor root.
public partial class CharacterVisual : MonoBehaviour, IPoolable
{
    [SerializeField] private Transform body;
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private bool flipFromVelocity = true;
    [SerializeField] private float bobRate = 10f;
    [SerializeField] private Color rootedTint = new Color(0.55f, 0.75f, 1f);
    [SerializeField] private Color windupTint = new Color(1f, 0.55f, 0.45f);

    private const float Pixel = 1f / 48f;
    private static readonly string[] BossWalk = { "overseer_p1_walk", "overseer_p2_walk", "overseer_p3_walk" };
    private static readonly string[] BossBeam = { "overseer_p1_beam", "overseer_p2_beam", "overseer_p3_beam" };
    private Rigidbody2D rb;
    private EnemyBase enemy;
    private BruteAI brute;
    private GuardBotAI guard;
    private PlayerController player;
    private Health health;
    private PixelAnimator animator;
    private SpriteRenderer legs;
    private Vector3 baseLocal;
    private float bobPhase;
    private int lastThrow = -1;
    private bool oneShot;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        enemy = GetComponent<EnemyBase>();
        brute = GetComponent<BruteAI>();
        guard = GetComponent<GuardBotAI>();
        player = GetComponent<PlayerController>();
        health = GetComponent<Health>();
        if (body == null || bodySprite == null) return;
        baseLocal = body.localPosition;
        if (player != null) InitializeHoverVisuals();
        if (brute != null)
        {
            legs = MakeHoverLayer("Overseer Legs", body, null, bodySprite.sharedMaterial, bodySprite.sortingOrder - 1);
            legs.enabled = true;
        }
        animator = gameObject.AddComponent<PixelAnimator>();
        animator.Bind(bodySprite, emissiveRenderer, legs, outline);
    }

    private void OnEnable()
    {
        if (player != null)
        {
            GameEvents.BladeThrown += OnThrow;
            GameEvents.RunReset += OnSpawn;
            health.Damaged += OnHurt;
            health.Died += OnPlayerDeath;
        }
        if (guard != null) guard.Fired += OnGuardFire;
    }

    private void OnDisable()
    {
        if (player != null)
        {
            GameEvents.BladeThrown -= OnThrow;
            GameEvents.RunReset -= OnSpawn;
            health.Damaged -= OnHurt;
            health.Died -= OnPlayerDeath;
        }
        if (guard != null) guard.Fired -= OnGuardFire;
    }

    public void OnSpawn()
    {
        oneShot = false;
        lastThrow = -1;
        if (animator == null) return;
        animator.Stop();
        animator.Play(player != null ? "kestrel_idle" : brute != null ? "brute_walk" :
            guard != null ? "guardbot_scan" : "rusher_run", player != null || guard != null ? 1f : 0f);
    }

    public void OnDespawn()
    {
        animator?.Stop();
        if (legs != null) legs.sprite = null;
        if (body != null) body.localPosition = baseLocal;
    }

    private void OnThrow(Vector2 position)
    {
        if (lastThrow == Time.frameCount || hoverVisible || health.IsDead) return;
        lastThrow = Time.frameCount;
        StartOneShot("kestrel_throw");
    }

    private void OnHurt(DamageInfo damage)
    {
        if (!health.IsDead) StartOneShot("kestrel_hurt");
    }

    private void OnGuardFire() => StartOneShot("guardbot_fire");
    private void OnPlayerDeath() => StartOneShot("kestrel_death");

    private void StartOneShot(string id)
    {
        if (animator == null) return;
        oneShot = true;
        animator.Play(id, restart: true);
    }

    public void ShowCorpse()
    {
        if (animator == null || enemy == null) return;
        if (brute != null && brute.IsBoss)
        {
            // The boss has no authored death strip. Preserve the final Overseer phase.
            PixelCorpse.SpawnStill(bodySprite, emissiveRenderer, legs);
            return;
        }
        string id = guard != null ? "guardbot_death" : brute != null ? "brute_death" : "rusher_death";
        PixelCorpse.Spawn(PixelAnimationLibrary.Instance?.Find(id), bodySprite);
    }

    private void SelectClip(Vector2 velocity, bool moving, string bruteState)
    {
        if (animator == null || Time.timeScale <= 0f) return;
        if (player != null && health.IsDead) return;
        if (hoverVisible)
        {
            oneShot = false;
            animator.Play(hoverStage);
            return;
        }
        if (oneShot && animator.Clip != null && !animator.Finished) return;
        oneShot = false;

        if (player != null)
        {
            bool backwards = moving && Vector2.Dot(velocity.normalized, player.AimDirection) < -0.2f;
            if (moving) animator.Play("kestrel_run", velocity.magnitude / Mathf.Max(0.01f, player.MoveSpeed), backwards);
            else animator.Play("kestrel_idle");
        }
        else if (brute != null && brute.IsBoss)
        {
            int phase = brute.BossPhase - 1;
            bool beam = bruteState == "BeamWindUp";
            animator.Play(beam ? BossBeam[phase] : BossWalk[phase], moving || beam ? 1f : 0f);
        }
        else if (brute != null)
        {
            if (bruteState == "WindUp") animator.Play("brute_windup");
            else if (brute.IsCharging) animator.Play("brute_charge");
            else animator.Play("brute_walk", moving ? 1f : 0f);
        }
        else if (guard != null)
        {
            string state = guard.CurrentStateName;
            if (state == "Patrol" || state == "Search") animator.Play("guardbot_scan");
            else animator.Play("guardbot_move", moving ? 1f : 0f);
        }
        else if (enemy != null)
        {
            PlayerController target = GameManager.Instance != null ? GameManager.Instance.Player : null;
            bool pounce = target != null && (target.transform.position - transform.position).sqrMagnitude < 1.2f * 1.2f;
            animator.Play(pounce ? "rusher_pounce" : "rusher_run", moving || pounce ? 1f : 0f);
        }
    }

    private void LateUpdate()
    {
        if (body == null || bodySprite == null) return;
        Vector2 velocity = rb != null ? rb.linearVelocity : Vector2.zero;
        bool moving = !hoverVisible && velocity.sqrMagnitude > 0.01f;
        string bruteState = brute != null ? brute.CurrentStateName : "";
        SelectClip(velocity, moving, bruteState);
        bool windingUp = brute != null && bruteState.EndsWith("WindUp", System.StringComparison.Ordinal);
        Vector3 offset = Vector3.zero;
        if (moving && (animator == null || animator.Clip == null))
        {
            bobPhase += Time.deltaTime * bobRate;
            offset.y = Mathf.Sin(bobPhase) > 0f ? Pixel : 0f;
        }
        else bobPhase = 0f;
        if (windingUp)
            offset.x = (Mathf.FloorToInt(Time.time * 30f) % 2 == 0 ? 1f : -1f) * Pixel;
        body.localPosition = baseLocal + offset + Vector3.up * heightOffset;

        if (flipFromVelocity && enemy != null && Mathf.Abs(velocity.x) > 0.1f)
            bodySprite.flipX = velocity.x < 0f;
        if (emissiveRenderer != null)
        {
            emissiveRenderer.flipX = bodySprite.flipX;
            emissiveRenderer.flipY = bodySprite.flipY;
        }
        UpdateHoverVisuals();
        if (enemy != null && Time.timeScale > 0f)
        {
            Color tint = enemy.IsRooted ? rootedTint : windingUp ? windupTint : Color.white;
            tint.a = bodySprite.color.a;
            bodySprite.color = tint;
        }
        if (legs != null && legs.sprite != null)
        {
            legs.flipX = bodySprite.flipX;
            legs.flipY = bodySprite.flipY;
            legs.color = bodySprite.color;
            legs.sharedMaterial = bodySprite.sharedMaterial;
        }
    }
}
