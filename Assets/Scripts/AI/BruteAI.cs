using UnityEngine;

[DisallowMultipleComponent]
public class BruteAI : EnemyBase
{
    private enum BruteState { Pursue, WindUp, Charge, Recover, SlamWindUp, BarrageWindUp, BeamWindUp, BeamFire }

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
    [SerializeField] private float bossAttackRange = 11f;
    [SerializeField] private float beamHalfWidth = 0.45f;
    private GameObject bossBoltPrefab;
    private SpriteRenderer bossBody;
    private Sprite originalBodySprite;
    private Sprite[] bossSprites;
    private int shownPhase;
    private LineRenderer beamLine;
    private Vector2 lockedAim;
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
        bossBody = transform.Find("Body")?.GetComponent<SpriteRenderer>();
        if (bossBody != null) originalBodySprite = bossBody.sprite;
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

    public void ActivateBoss(GameObject projectilePrefab = null)
    {
        isBoss = true;
        bossBoltPrefab = projectilePrefab;
        shownPhase = 0;
        transform.localScale = normalScale * bossScale;
        Health.ResetHealth(bossMaxHP);
        UpdateBossArt();
        attackNumber = 0;
        bossIntroUntil = Time.time + 1.5f;
        nextChargeAt = bossIntroUntil;
    }

    private void ResetBossMode()
    {
        isBoss = false;
        bossBoltPrefab = null;
        if (bossBody != null) bossBody.sprite = originalBodySprite;
        if (beamLine != null) beamLine.enabled = false;
        transform.localScale = normalScale;
        if (warningRing != null) warningRing.enabled = false;
    }

    private void UpdateBossArt()
    {
        if (bossBody == null || originalBodySprite == null || shownPhase == BossPhase) return;
        if (bossSprites == null) bossSprites = new Sprite[3];
        int index = BossPhase - 1;
        if (bossSprites[index] == null) bossSprites[index] = CreateBossSprite(index);
        bossBody.sprite = bossSprites[index];
        shownPhase = BossPhase;
    }

    // Original pixel art, sized to the existing body sprite.
    private Sprite CreateBossSprite(int phase)
    {
        const int n = 48;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.name = "Overseer Phase " + (phase + 1);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] p = new Color32[n * n];
        Color32 ink = new Color32(14, 18, 29, 255);
        Color32 steel = new Color32(77, 96, 116, 255);
        Color32 light = new Color32(151, 179, 193, 255);
        Color32 dark = new Color32(39, 49, 67, 255);
        Color32 gold = new Color32(217, 147, 49, 255);
        Color32 core = phase == 0 ? new Color32(60, 222, 240, 255)
            : phase == 1 ? new Color32(255, 171, 46, 255) : new Color32(255, 57, 65, 255);
        void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int iy = y; iy < y + h; iy++)
            for (int ix = x; ix < x + w; ix++)
                if (ix >= 0 && ix < n && iy >= 0 && iy < n) p[iy * n + ix] = c;
        }
        Rect(9, 3, 12, 13, ink); Rect(27, 3, 12, 13, ink);
        Rect(11, 5, 8, 10, dark); Rect(29, 5, 8, 10, dark);
        for (int y = 6; y < 14; y += 3) { Rect(11, y, 8, 1, steel); Rect(29, y, 8, 1, steel); }
        Rect(12, 12, 24, 25, ink); Rect(14, 14, 20, 21, steel);
        Rect(15, 30, 18, 4, light); Rect(16, 15, 16, 4, dark);
        Rect(2, 13, 12, 23, ink); Rect(34, 13, 12, 23, ink);
        Rect(4, 15, 8, 19, dark); Rect(36, 15, 8, 19, dark);
        Rect(4, 26, 8, 9, steel); Rect(36, 26, 8, 9, steel);
        Rect(5, 32, 6, 2, light); Rect(37, 32, 6, 2, light);
        Rect(5, 14, 6, 6, ink); Rect(37, 14, 6, 6, ink);
        Rect(6, 16, 4, 2, core); Rect(38, 16, 4, 2, core);
        Rect(16, 35, 16, 10, ink); Rect(18, 37, 12, 6, dark);
        Rect(19, 39, 10, 2, core);
        Rect(19, 20, 10, 10, ink); Rect(21, 22, 6, 6, core);
        Rect(23, 24, 2, 2, new Color32(245, 250, 245, 255));
        for (int x = 15; x < 33; x += 4) Rect(x, 15, 2, 3, gold);
        if (phase >= 1) { Rect(14, 28, 5, 2, ink); Rect(17, 25, 2, 4, ink); Rect(31, 30, 3, 4, dark); }
        if (phase >= 2) { Rect(30, 19, 4, 9, ink); Rect(31, 21, 2, 4, core); Rect(5, 29, 4, 3, ink); }
        tex.SetPixels32(p); tex.Apply();
        float ppu = n / Mathf.Max(0.01f, originalBodySprite.bounds.size.x);
        Vector2 pivot = originalBodySprite.pivot / originalBodySprite.rect.size;
        return Sprite.Create(tex, new Rect(0, 0, n, n), pivot, ppu);
    }

    private float BeamLength()
    {
        RaycastHit2D hit = Physics2D.Raycast(Body.position, lockedAim, bossAttackRange,
            LayerMask.GetMask("World", "Prop"));
        return hit.collider == null ? bossAttackRange : hit.distance;
    }

    private void DrawBeam(bool firing)
    {
        if (beamLine == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return;
            if (warningMaterial == null) warningMaterial = new Material(shader);
            GameObject go = new GameObject("Overseer Beam");
            go.transform.SetParent(transform, false);
            beamLine = go.AddComponent<LineRenderer>();
            beamLine.sharedMaterial = warningMaterial;
            beamLine.useWorldSpace = true;
            beamLine.positionCount = 2;
            beamLine.sortingOrder = 109;
        }
        beamLine.enabled = true;
        beamLine.startWidth = beamLine.endWidth = firing ? beamHalfWidth * 2f : 0.09f;
        beamLine.startColor = beamLine.endColor = firing
            ? new Color(1f, 0.7f, 0.35f, 0.95f) : new Color(1f, 0.22f, 0.12f, 0.8f);
        beamLine.SetPosition(0, Body.position);
        beamLine.SetPosition(1, Body.position + lockedAim * BeamLength());
    }

    private void FireBeam()
    {
        DrawBeam(true);
        Vector2 delta = (Vector2)Target.transform.position - Body.position;
        float along = Vector2.Dot(delta, lockedAim);
        float side = Mathf.Abs(delta.x * lockedAim.y - delta.y * lockedAim.x);
        if (along >= 0f && along <= BeamLength() && side <= beamHalfWidth)
            Target.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = 30, knockback = lockedAim * 6f, source = gameObject
            });
        state = BruteState.BeamFire;
        phaseUntil = Time.time + 0.18f;
    }

    private void FireBarrage()
    {
        if (bossBoltPrefab != null && PoolManager.Instance != null)
        {
            int count = BossPhase == 3 ? 12 : 5;
            for (int i = 0; i < count; i++)
            {
                float angle = BossPhase == 3 ? i * 360f / count : Mathf.Lerp(-36f, 36f, i / (float)(count - 1));
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * lockedAim;
                GameObject shot = PoolManager.Instance.Get(bossBoltPrefab, Body.position, Quaternion.identity);
                if (shot == null) continue;
                EnemyProjectile bolt = shot.GetComponent<EnemyProjectile>();
                if (bolt != null) bolt.Launch(direction, this);
                else PoolManager.Instance.Return(shot);
            }
        }
        FinishCharge();
    }

    private void BeginBossAttack(Vector2 toPlayer)
    {
        lockedAim = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.right;
        chargeDirection = lockedAim;
        int choice = attackNumber++ % (BossPhase == 1 ? 2 : BossPhase == 2 ? 3 : 4);
        if (choice == 1 && bossBoltPrefab != null) state = BruteState.BarrageWindUp;
        else if (choice == 2 && toPlayer.magnitude <= slamRadius + 1f) state = BruteState.SlamWindUp;
        else if (choice >= 2) state = BruteState.BeamWindUp;
        else if (toPlayer.magnitude <= chargeTriggerRange) state = BruteState.WindUp;
        else state = BruteState.BeamWindUp;
        phaseUntil = Time.time + (BossPhase == 3 ? 0.65f : 1f);
        StopMotion();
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
            if (warningMaterial == null) warningMaterial = new Material(shader);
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

    private void OnDestroy()
    {
        if (warningMaterial != null) Destroy(warningMaterial);
        if (bossSprites != null) foreach (Sprite sprite in bossSprites)
            if (sprite != null) { Destroy(sprite.texture); Destroy(sprite); }
    }

    protected override void FixedUpdate()
    {
        if (isBoss) UpdateBossArt();
        if (IsRooted && state != BruteState.Pursue && state != BruteState.Recover)
        {
            SetWarning(false);
            if (beamLine != null) beamLine.enabled = false;
            // Root cancels the attack even while the base class is preserving an external impulse.
            state = BruteState.Recover;
            phaseUntil = Time.time + recoveryDuration;
            nextChargeAt = Time.time + chargeCooldown;
        }
        if (!CanAct) { SetWarning(false); if (beamLine != null) beamLine.enabled = false; }
        base.FixedUpdate();
    }

    protected override void TickMovement()
    {
        if (Target == null || Target.Health == null || Target.Health.IsDead)
        {
            if (state != BruteState.Pursue && state != BruteState.Recover)
                FinishCharge();
            StopMotion();
            return;
        }

        if (isBoss && Time.time < bossIntroUntil) { StopMotion(); return; }

        switch (state)
        {
            case BruteState.Pursue:
                Vector2 toPlayer = (Vector2)Target.transform.position - Body.position;
                if (isBoss && Time.time >= nextChargeAt && toPlayer.magnitude <= bossAttackRange)
                    BeginBossAttack(toPlayer);
                else if (!isBoss && Time.time >= nextChargeAt && toPlayer.sqrMagnitude <= chargeTriggerRange * chargeTriggerRange)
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
            case BruteState.BarrageWindUp:
                StopMotion();
                DrawBeam(false);
                if (Time.time >= phaseUntil) FireBarrage();
                break;
            case BruteState.BeamWindUp:
                StopMotion();
                DrawBeam(false);
                if (Time.time >= phaseUntil) FireBeam();
                break;
            case BruteState.BeamFire:
                StopMotion();
                if (Time.time >= phaseUntil) FinishCharge();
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
        if (beamLine != null) beamLine.enabled = false;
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
