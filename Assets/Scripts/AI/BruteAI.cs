using UnityEngine;

[DisallowMultipleComponent]
public class BruteAI : EnemyBase
{
    private enum BruteState { Pursue, WindUp, Charge, Recover, SlamWindUp }

    [Header("Brute Stats")]
    [SerializeField] private int bruteMaxHP = 200;
    [SerializeField] private float bruteMoveSpeed = 2f;
    [SerializeField, Range(0f, 1f)] private float knockbackResistance = 0.5f;

    [Header("Charge")]
    [SerializeField] private float chargeTriggerRange = 7f;
    [SerializeField] private float windupDuration = 0.8f;
    [SerializeField] private float chargeSpeed = 12f;
    [SerializeField] private float chargeDuration = 0.5f;
    [SerializeField] private float recoveryDuration = 0.5f;
    [SerializeField] private float chargeCooldown = 2.5f;
    [SerializeField] private LayerMask chargeBlockingLayers;

    [Header("Contact Attack")]
    [SerializeField] private int contactDamage = 20;
    [SerializeField] private float contactKnockback = 6f;

    [Header("Security Overseer")]
    [SerializeField] private int bossMaxHP = 800;
    [SerializeField] private float bossScale = 1.45f;
    [SerializeField] private float slamRadius = 3.5f;
    private bool isBoss;
    private Vector3 normalScale;
    private LineRenderer warningRing;
    private Material warningMaterial;
    private int attackNumber;
    private float bossIntroUntil;
    public bool IsBoss => isBoss;
    private int BossPhase => Health.CurrentHP <= Health.MaxHP * 0.25f ? 3
        : Health.CurrentHP <= Health.MaxHP * 0.6f ? 2 : 1;

    private BruteState state;
    private Vector2 chargeDirection;
    private float phaseUntil;
    private float nextChargeAt;

    public override EnemyType Type => EnemyType.Brute;
    protected override int SpawnMaxHP => bruteMaxHP;
    protected override float BaseMoveSpeed => bruteMoveSpeed;
    protected override float KnockbackScale => isBoss ? 0.12f : base.KnockbackScale * knockbackResistance;
    public string CurrentStateName => state.ToString();
    public bool IsCharging => state == BruteState.Charge;

    protected override void Awake()
    {
        base.Awake();
        normalScale = transform.localScale;
        Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    public override void OnSpawn()
    {
        ResetBossMode();
        base.OnSpawn();
        state = BruteState.Pursue;
        chargeDirection = Vector2.right;
        phaseUntil = 0f;
        nextChargeAt = Time.time;
    }

    public override void OnDespawn()
    {
        ResetBossMode();
        state = BruteState.Pursue;
        chargeDirection = Vector2.right;
        phaseUntil = 0f;
        nextChargeAt = 0f;
        base.OnDespawn();
    }

    public void ActivateBoss()
    {
        isBoss = true;
        transform.localScale = normalScale * bossScale;
        Health.ResetHealth(bossMaxHP);
        attackNumber = 0;
        bossIntroUntil = Time.time + 1.5f;
        nextChargeAt = bossIntroUntil;
    }

    private void ResetBossMode()
    {
        isBoss = false;
        transform.localScale = normalScale;
        if (warningRing != null) warningRing.enabled = false;
    }

    private void SetWarning(bool visible)
    {
        if (!visible)
        {
            if (warningRing != null) warningRing.enabled = false;
            return;
        }
        if (warningRing == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return;
            GameObject go = new GameObject("Overseer Attack Warning");
            go.transform.SetParent(transform, false);
            warningRing = go.AddComponent<LineRenderer>();
            warningMaterial = new Material(shader);
            warningRing.sharedMaterial = warningMaterial;
            warningRing.useWorldSpace = true;
            warningRing.loop = true;
            warningRing.positionCount = 64;
            warningRing.startWidth = warningRing.endWidth = 0.07f;
            warningRing.sortingOrder = 108;
        }
        warningRing.enabled = true;
        Color color = new Color(1f, 0.24f, 0.12f, 0.8f);
        warningRing.startColor = warningRing.endColor = color;
        for (int i = 0; i < warningRing.positionCount; i++)
        {
            float a = i * Mathf.PI * 2f / warningRing.positionCount;
            warningRing.SetPosition(i, transform.position +
                new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * slamRadius);
        }
    }

    private void Slam()
    {
        SetWarning(false);
        Vector2 away = (Vector2)Target.transform.position - Body.position;
        int mask = LayerMask.GetMask("World", "Prop");
        bool blocked = Physics2D.Raycast(Body.position, away.normalized, away.magnitude, mask).collider != null;
        if (!blocked && away.sqrMagnitude <= slamRadius * slamRadius)
            Target.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = BossPhase == 3 ? 25 : 18,
                knockback = away.normalized * 8f,
                source = gameObject
            });
        // Existing explosion event supplies audiovisual feedback, not barrel damage.
        GameEvents.RaiseBarrelExploded(Body.position);
        FinishCharge();
    }

    private void OnGUI()
    {
        if (!isBoss || Health == null || Health.IsDead || GameManager.Instance == null ||
            GameManager.Instance.State != GameState.Playing) return;
        float width = Mathf.Min(600f, Screen.width * 0.65f);
        Rect bar = new Rect((Screen.width - width) / 2f, Screen.height * 0.12f, width, 18f);
        Color old = GUI.color;
        GUI.color = new Color(0.12f, 0.08f, 0.12f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = new Color(0.9f, 0.18f, 0.12f);
        GUI.DrawTexture(new Rect(bar.x + 2f, bar.y + 2f,
            (bar.width - 4f) * Health.CurrentHP / Health.MaxHP, bar.height - 4f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUIStyle label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
        GUI.Label(new Rect(bar.x, bar.y - 25f, bar.width, 24f),
            "SECURITY OVERSEER  /  PHASE " + BossPhase, label);
        GUI.Label(new Rect(bar.x, bar.y + 18f, bar.width, 24f),
            Health.CurrentHP + " / " + Health.MaxHP, label);
        GUI.color = old;
    }

    private void OnDestroy()
    {
        if (warningMaterial != null) Destroy(warningMaterial);
    }

    protected override void FixedUpdate()
    {
        if (IsRooted && (state == BruteState.WindUp || state == BruteState.Charge || state == BruteState.SlamWindUp))
        {
            SetWarning(false);
            // Root cancels the attack even while the base class is preserving an external impulse.
            state = BruteState.Recover;
            phaseUntil = Time.time + recoveryDuration;
            nextChargeAt = Time.time + chargeCooldown;
        }
        if (!CanAct) SetWarning(false);
        base.FixedUpdate();
    }

    protected override void TickMovement()
    {
        if (Target == null || Target.Health == null || Target.Health.IsDead)
        {
            if (state == BruteState.WindUp || state == BruteState.Charge)
                FinishCharge();
            StopMotion();
            return;
        }

        if (isBoss && Time.time < bossIntroUntil) { StopMotion(); return; }

        switch (state)
        {
            case BruteState.Pursue:
                Vector2 toPlayer = (Vector2)Target.transform.position - Body.position;
                if (Time.time >= nextChargeAt && toPlayer.sqrMagnitude <= chargeTriggerRange * chargeTriggerRange)
                {
                    chargeDirection = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.right;
                    bool slam = isBoss && BossPhase >= 2 && ++attackNumber % 2 == 0
                        && toPlayer.sqrMagnitude <= slamRadius * slamRadius * 1.5f;
                    state = slam ? BruteState.SlamWindUp : BruteState.WindUp;
                    phaseUntil = Time.time + (slam ? 0.85f : isBoss && BossPhase == 3 ? 0.55f : windupDuration);
                    if (slam) SetWarning(true);
                    StopMotion();
                }
                else
                {
                    Move(toPlayer);
                }
                break;
            case BruteState.WindUp:
                StopMotion();
                if (Time.time >= phaseUntil)
                {
                    state = BruteState.Charge;
                    phaseUntil = Time.time + chargeDuration;
                    MoveCharge();
                }
                break;
            case BruteState.Charge:
                if (Time.time >= phaseUntil)
                    FinishCharge();
                else
                    MoveCharge();
                break;
            case BruteState.SlamWindUp:
                StopMotion();
                SetWarning(true);
                if (Time.time >= phaseUntil) Slam();
                break;
            case BruteState.Recover:
                StopMotion();
                if (Time.time >= phaseUntil)
                    state = BruteState.Pursue;
                break;
        }
    }

    private void MoveCharge()
    {
        float waveMultiplier = bruteMoveSpeed > 0.0001f ? MoveSpeed / bruteMoveSpeed : 1f;
        Body.linearVelocity = chargeDirection * (chargeSpeed * waveMultiplier * (isBoss && BossPhase == 3 ? 1.2f : 1f));
    }

    private void FinishCharge()
    {
        SetWarning(false);
        state = BruteState.Recover;
        phaseUntil = Time.time + (isBoss ? 0.9f : recoveryDuration);
        nextChargeAt = Time.time + (isBoss ? (BossPhase == 3 ? 1.3f : 2f) : chargeCooldown);
        StopMotion();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleContact(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleContact(collision.collider);
    }

    private void HandleContact(Collider2D other)
    {
        if (!CanAct || other == null)
            return;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null && other.attachedRigidbody != null)
            player = other.attachedRigidbody.GetComponent<PlayerController>();
        if (player != null)
        {
            IDamageable damageable = player.GetComponent<IDamageable>();
            Vector2 away = (Vector2)player.transform.position - Body.position;
            damageable?.TakeDamage(new DamageInfo
            {
                amount = isBoss ? 25 : contactDamage,
                knockback = (away.sqrMagnitude > 0.0001f ? away.normalized : chargeDirection) * contactKnockback,
                fromRecall = false,
                source = gameObject
            });
        }

        if (state == BruteState.Charge && (chargeBlockingLayers.value & (1 << other.gameObject.layer)) != 0)
            FinishCharge();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = state == BruteState.WindUp ? Color.yellow : Color.red;
        Gizmos.DrawWireSphere(transform.position, chargeTriggerRange);
        if (Application.isPlaying && (state == BruteState.WindUp || state == BruteState.Charge))
            Gizmos.DrawRay(transform.position, chargeDirection * chargeSpeed * chargeDuration);
    }

    protected override void OnValidate()
    {
        base.OnValidate();
        bruteMaxHP = Mathf.Max(1, bruteMaxHP);
        bruteMoveSpeed = Mathf.Max(0f, bruteMoveSpeed);
        knockbackResistance = Mathf.Clamp01(knockbackResistance);
        chargeTriggerRange = Mathf.Max(0f, chargeTriggerRange);
        windupDuration = Mathf.Max(0f, windupDuration);
        chargeSpeed = Mathf.Max(0f, chargeSpeed);
        chargeDuration = Mathf.Max(0.01f, chargeDuration);
        recoveryDuration = Mathf.Max(0f, recoveryDuration);
        chargeCooldown = Mathf.Max(0f, chargeCooldown);
        contactDamage = Mathf.Max(1, contactDamage);
        contactKnockback = Mathf.Max(0f, contactKnockback);
    }
}
