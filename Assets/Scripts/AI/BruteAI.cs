using UnityEngine;

[DisallowMultipleComponent]
public class BruteAI : EnemyBase
{
    private enum BruteState { Pursue, WindUp, Charge, Recover, SlamWindUp, BarrageWindUp, BeamWindUp, BeamFire, BombardWindUp }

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
    [SerializeField] private int bossMaxHP = 1200;
    [SerializeField] private float bossScale = 1.65f;
    [SerializeField] private float slamRadius = 4f;
    [SerializeField] private float bossAttackRange = 14f;
    [SerializeField] private float beamHalfWidth = 0.45f;
    [SerializeField] private int bossContactDamage = 30;
    [SerializeField] private int bossBeamDamage = 35;
    [SerializeField] private float bossChargeSpeed = 15f;
    [SerializeField] private float bombardRadius = 1.8f;
    [SerializeField] private float bossRecovery = 0.6f;
    private int comboRemaining;
    private int volleyIndex;
    private float sweepStart;
    private float sweepDuration;
    private float sweepArc;
    private Vector2 sweepCenter;
    private Vector2 bombardCenter;
    private int lastAttack = -1;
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
    public int BossPhase => Health.CurrentHP <= Health.MaxHP * 0.30f ? 3
        : Health.CurrentHP <= Health.MaxHP * 0.65f ? 2 : 1;

    private BruteState state;
    private Vector2 chargeDirection;
    private float phaseUntil;
    private float nextChargeAt;

    public override EnemyType Type => EnemyType.Brute;
    protected override int SpawnMaxHP => bruteMaxHP;
    protected override float BaseMoveSpeed => bruteMoveSpeed;
    protected override float KnockbackScale => isBoss ? 0.05f : base.KnockbackScale * knockbackResistance;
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
        lastAttack = -1;
        comboRemaining = 0;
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

    // Same palette, rounded shapes and one-pixel outline as PixelArt.Brute().
    private Sprite CreateBossSprite(int phase)
    {
        const int n = 48;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.name = "Overseer Phase " + (phase + 1);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] p = new Color32[n * n];
        Color32 ink = new Color32(20, 18, 32, 255);
        Color32 maroon = new Color32(96, 38, 56, 255);
        Color32 maroonLight = new Color32(140, 58, 76, 255);
        Color32 maroonDark = new Color32(62, 24, 38, 255);
        Color32 grey = new Color32(100, 106, 122, 255);
        Color32 greyDark = new Color32(58, 62, 76, 255);
        Color32 greyLight = new Color32(150, 158, 176, 255);
        Color32 gold = new Color32(255, 208, 64, 255);
        Color32 core = phase == 0 ? new Color32(80, 230, 255, 255)
            : phase == 1 ? new Color32(255, 140, 40, 255) : new Color32(232, 60, 70, 255);
        void Set(int x, int y, Color32 c)
        {
            if (x >= 0 && x < n && y >= 0 && y < n) p[y * n + x] = c;
        }
        void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int iy = y; iy < y + h; iy++)
            for (int ix = x; ix < x + w; ix++) Set(ix, iy, c);
        }
        void Ellipse(float x, float y, float rx, float ry, Color32 c)
        {
            for (int iy = 0; iy < n; iy++)
            for (int ix = 0; ix < n; ix++)
            {
                float dx = (ix - x) / rx, dy = (iy - y) / ry;
                if (dx * dx + dy * dy <= 1f) Set(ix, iy, c);
            }
        }
        Rect(14, 2, 9, 11, maroonDark); Rect(26, 2, 9, 11, maroonDark);
        Rect(13, 2, 11, 3, greyDark); Rect(25, 2, 11, 3, greyDark);
        Rect(6, 12, 7, 15, maroon); Rect(36, 12, 7, 15, maroon);
        Ellipse(9, 10, 5, 4, greyDark); Ellipse(39, 10, 5, 4, greyDark);
        Ellipse(24, 20, 14, 12, maroon);
        Ellipse(26, 21, 10, 8, maroonLight);
        Rect(13, 12, 23, 3, greyDark);
        for (int x = 15; x < 35; x += 4) Rect(x, 13, 2, 1, grey);
        Ellipse(11, 28, 7, 5, greyDark); Ellipse(38, 28, 7, 5, greyDark);
        Ellipse(11, 29, 6, 4, grey); Ellipse(38, 29, 6, 4, grey);
        Rect(7, 30, 7, 1, greyLight); Rect(34, 30, 7, 1, greyLight);
        for (int x = 7; x < 15; x += 3) { Set(x, 27, gold); Set(x + 1, 28, gold); }
        for (int x = 34; x < 42; x += 3) { Set(x, 27, gold); Set(x + 1, 28, gold); }
        Ellipse(26, 34, 6, 5, maroonDark);
        Rect(24, 35, 7, 2, greyDark); Rect(27, 35, 3, 1, core);
        Ellipse(26, 22, 5, 5, ink); Ellipse(26, 22, 3, 3, core);
        Rect(26, 23, 2, 1, new Color32(255, 240, 210, 255));
        Rect(5, 15, 4, 7, greyDark); Rect(40, 15, 4, 7, greyDark);
        Rect(6, 16, 2, 2, core); Rect(41, 16, 2, 2, core);
        if (phase >= 1) { Rect(15, 24, 3, 1, ink); Rect(17, 22, 1, 3, ink); Rect(37, 29, 4, 2, maroonDark); }
        if (phase >= 2) { Rect(31, 19, 3, 5, ink); Rect(32, 20, 1, 3, core); Rect(8, 29, 4, 2, maroonDark); Set(16, 27, gold); }
        Color32[] source = (Color32[])p.Clone();
        for (int y = 1; y < n - 1; y++)
        for (int x = 1; x < n - 1; x++)
            if (source[y*n+x].a == 0 && (source[y*n+x-1].a != 0 || source[y*n+x+1].a != 0 ||
                source[(y-1)*n+x].a != 0 || source[(y+1)*n+x].a != 0)) Set(x,y,ink);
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
        sweepCenter = lockedAim;
        sweepArc = BossPhase == 3 ? 120f : BossPhase == 2 ? 60f : 30f;
        sweepDuration = BossPhase == 3 ? 1.5f : 1.1f;
        sweepStart = Time.time;
        state = BruteState.BeamFire;
        phaseUntil = Time.time + sweepDuration;
        TickBeam();
    }

    private void TickBeam()
    {
        float t = Mathf.Clamp01((Time.time - sweepStart) / sweepDuration);
        lockedAim = Quaternion.Euler(0f, 0f, Mathf.Lerp(-sweepArc / 2f, sweepArc / 2f, t)) * sweepCenter;
        DrawBeam(true);
        Vector2 delta = (Vector2)Target.transform.position - Body.position;
        float along = Vector2.Dot(delta, lockedAim);
        float side = Mathf.Abs(delta.x * lockedAim.y - delta.y * lockedAim.x);
        if (along >= 0f && along <= BeamLength() && side <= beamHalfWidth &&
            !Physics2D.Raycast(Body.position, delta.normalized, delta.magnitude, LayerMask.GetMask("World", "Prop")))
            Target.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = bossBeamDamage, knockback = lockedAim * 6f, source = gameObject
            });
    }

    private void FireVolley(int count, bool radial, float offset)
    {
        if (bossBoltPrefab == null || PoolManager.Instance == null) return;
        for (int i = 0; i < count; i++)
        {
            float angle = offset + (radial ? i * 360f / count : Mathf.Lerp(-40f, 40f, i / (float)(count - 1)));
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * lockedAim;
            GameObject shot = PoolManager.Instance.Get(bossBoltPrefab, Body.position, Quaternion.identity);
            if (shot == null) continue;
            EnemyProjectile bolt = shot.GetComponent<EnemyProjectile>();
            if (bolt != null) bolt.Launch(direction, this);
            else PoolManager.Instance.Return(shot);
        }
    }

    private void FireBarrage()
    {
        FireVolley(BossPhase == 3 ? 9 : BossPhase == 2 ? 7 : 5, false, volleyIndex % 2 == 0 ? 0f : 8f);
        volleyIndex++;
        if (--comboRemaining > 0)
        {
            lockedAim = AimAtPlayer();
            phaseUntil = Time.time + 0.32f;
        }
        else if (BossPhase == 3)
        {
            FireVolley(16, true, 11.25f);
            FinishCharge();
        }
        else FinishCharge();
    }

    private Vector2 AimAtPlayer()
    {
        Vector2 delta = (Vector2)Target.transform.position - Body.position;
        return delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
    }

    private void BeginBossAttack(Vector2 toPlayer)
    {
        lockedAim = AimAtPlayer();
        chargeDirection = lockedAim;
        // Rotate through distinct patterns; close-range slams and ranged beams
        // substitute for moves that would be ineffective at the current distance.
        int count = BossPhase == 1 ? 3 : BossPhase == 2 ? 4 : 5;
        int choice = attackNumber++ % count;
        if (choice == lastAttack) choice = (choice + 1) % count;
        if (choice == 0 && toPlayer.magnitude > chargeTriggerRange + 2f) choice = 3;
        if (choice == 2 && toPlayer.magnitude > slamRadius + 1f) choice = 3;
        lastAttack = choice;
        volleyIndex = 0;
        switch (choice)
        {
            case 0:
                state = BruteState.WindUp;
                comboRemaining = BossPhase == 3 ? 3 : 2;
                break;
            case 1:
                state = BruteState.BarrageWindUp;
                comboRemaining = BossPhase == 1 ? 2 : 3;
                break;
            case 2:
                state = BruteState.SlamWindUp;
                comboRemaining = BossPhase == 3 ? 2 : 1;
                break;
            case 4:
                state = BruteState.BombardWindUp;
                comboRemaining = 3;
                bombardCenter = Target.transform.position;
                break;
            default:
                state = BruteState.BeamWindUp;
                comboRemaining = 1;
                break;
        }
        phaseUntil = Time.time + (BossPhase == 3 ? 0.65f : 0.9f);
        StopMotion();
    }

    private void CompleteDash()
    {
        if (isBoss && --comboRemaining > 0 && Target != null && !Target.Health.IsDead)
        {
            StopMotion();
            chargeDirection = lockedAim = AimAtPlayer();
            state = BruteState.WindUp;
            phaseUntil = Time.time + 0.35f;
        }
        else if (isBoss && BossPhase >= 2)
        {
            StopMotion();
            lockedAim = AimAtPlayer();
            state = BruteState.BarrageWindUp;
            comboRemaining = 1;
            volleyIndex = 0;
            phaseUntil = Time.time + 0.45f;
        }
        else FinishCharge();
    }

    private void Bombard()
    {
        Vector2 away = (Vector2)Target.transform.position - bombardCenter;
        GameEvents.RaiseBarrelExploded(bombardCenter);
        if (away.sqrMagnitude <= bombardRadius * bombardRadius &&
            !Physics2D.Raycast(bombardCenter, away.normalized, away.magnitude, LayerMask.GetMask("World", "Prop")))
            Target.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = 25, knockback = away.normalized * 6f, source = gameObject
            });
        if (--comboRemaining > 0)
        {
            bombardCenter = Target.transform.position;
            phaseUntil = Time.time + 0.8f;
        }
        else FinishCharge();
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
            Vector2 center = state == BruteState.BombardWindUp ? bombardCenter : Body.position;
            float radius = state == BruteState.BombardWindUp ? bombardRadius : slamRadius;
            warningRing.SetPosition(i, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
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
                amount = BossPhase == 3 ? 35 : 25,
                knockback = away.normalized * 8f,
                source = gameObject
            });
        // Existing explosion event supplies audiovisual feedback, not barrel damage.
        GameEvents.RaiseBarrelExploded(Body.position);
        FireVolley(12, true, comboRemaining % 2 == 0 ? 15f : 0f);
        if (--comboRemaining > 0) phaseUntil = Time.time + 0.7f;
        else FinishCharge();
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
            nextChargeAt = Time.time + (isBoss ? 0.8f : chargeCooldown);
            comboRemaining = 0;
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
                if (isBoss) DrawBeam(false);
                if (Time.time >= phaseUntil)
                {
                    if (beamLine != null) beamLine.enabled = false;
                    state = BruteState.Charge;
                    phaseUntil = Time.time + chargeDuration;
                    MoveCharge();
                }
                break;
            case BruteState.Charge:
                if (Time.time >= phaseUntil)
                    CompleteDash();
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
                else TickBeam();
                break;
            case BruteState.BombardWindUp:
                StopMotion();
                SetWarning(true);
                if (Time.time >= phaseUntil) Bombard();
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
        Body.linearVelocity = chargeDirection * ((isBoss ? bossChargeSpeed : chargeSpeed) * waveMultiplier * (isBoss && BossPhase == 3 ? 1.2f : 1f));
    }

    private void FinishCharge()
    {
        SetWarning(false);
        if (beamLine != null) beamLine.enabled = false;
        state = BruteState.Recover;
        phaseUntil = Time.time + (isBoss ? bossRecovery : recoveryDuration);
        nextChargeAt = Time.time + (isBoss ? (BossPhase == 3 ? 0.75f : 1.15f) : chargeCooldown);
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
                amount = isBoss ? bossContactDamage : contactDamage,
                knockback = (away.sqrMagnitude > 0.0001f ? away.normalized : chargeDirection) * contactKnockback,
                fromRecall = false,
                source = gameObject
            });
        }

        if (state == BruteState.Charge && (chargeBlockingLayers.value & (1 << other.gameObject.layer)) != 0)
            CompleteDash();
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
        bossMaxHP = Mathf.Max(1, bossMaxHP);
        bossScale = Mathf.Max(0.5f, bossScale);
        bossRecovery = Mathf.Max(0.2f, bossRecovery);
        bossAttackRange = Mathf.Max(1f, bossAttackRange);
        bossChargeSpeed = Mathf.Max(1f, bossChargeSpeed);
        slamRadius = Mathf.Max(0.5f, slamRadius);
        bombardRadius = Mathf.Max(0.5f, bombardRadius);
        beamHalfWidth = Mathf.Max(0.1f, beamHalfWidth);
        bossContactDamage = Mathf.Max(1, bossContactDamage);
        bossBeamDamage = Mathf.Max(1, bossBeamDamage);
        contactDamage = Mathf.Max(1, contactDamage);
        contactKnockback = Mathf.Max(0f, contactKnockback);
    }
}
