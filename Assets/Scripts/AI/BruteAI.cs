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
    private float aimWindupDuration = 0.9f;
    private float sweepStart;
    private float sweepDuration;
    private float nextBeamPulse;
    private float sweepArc;
    private Vector2 sweepCenter;
    private Vector2 bombardCenter;
    private int lastAttack = -1;
    private GameObject bossBoltPrefab;
    private SpriteRenderer bossBody;
    private Sprite originalBodySprite;
    private Sprite[] bossSprites;
    private int shownPhase;
    [Header("Overseer Beam Visuals")]
    [Tooltip("Laser origin relative to the center of the 48px boss sprite, in normalized sprite coordinates. Follows body animation and horizontal flip.")]
    [SerializeField] private Vector2 laserOriginOffset = new Vector2(2.5f / 48f, -1.5f / 48f);
    [SerializeField] private Color phase1LaserColor = new Color(0.12f, 0.60f, 1f, 1f);
    [SerializeField] private Color phase2LaserColor = new Color(1f, 0.82f, 0.10f, 1f);
    [SerializeField] private Color phase3LaserColor = new Color(1f, 0.12f, 0.18f, 1f);
    private Color CurrentLaserColor => BossPhase == 3 ? phase3LaserColor
        : BossPhase == 2 ? phase2LaserColor : phase1LaserColor;
    [SerializeField, Range(0.5f, 2f)] private float laserGlowScale = 1.3f;
    private LineRenderer beamLine, beamGlow, beamCore, aimRailLeft, aimRailRight, sweepOutline, aimProgress;
    [SerializeField] private Color chargeWarningColor = new Color(1f, 0.73f, 0.16f, 1f);
    [SerializeField, Range(0.2f, 1f)] private float chargeWarningWidthScale = 0.55f;
    private SpriteRenderer chargeLandingMarker;
    private Sprite chargeLandingSprite;
    private readonly RaycastHit2D[] chargeLandingHits = new RaycastHit2D[32];
    // Each narrow strip is clipped independently so the beam follows corners
    // and curved colliders instead of using one flat center-ray endpoint.
    private const int LaserStrips = 48;
    private readonly Mesh[] laserMeshes = new Mesh[3];
    private readonly MeshRenderer[] laserRenderers = new MeshRenderer[3];
    private readonly Vector3[] laserVertices = new Vector3[LaserStrips * 4];
    private readonly Color[] laserColors = new Color[LaserStrips * 4];
    private readonly Vector2[] laserUVs = new Vector2[LaserStrips * 4];
    private readonly int[] laserTriangles = new int[LaserStrips * 6];
    private Material laserMeshMaterial;
    private Mesh sweepMesh;
    private MeshRenderer sweepRenderer;
    private Material sweepMaterial;
    private const int SweepSamples = 32;
    private readonly Vector3[] sweepVertices = new Vector3[SweepSamples + 2];
    private readonly Color[] sweepColors = new Color[SweepSamples + 2];
    private readonly int[] sweepTriangles = new int[SweepSamples * 3];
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
        HideBeamVisuals();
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

    private Vector2 LaserOrigin
    {
        get
        {
            if (bossBody == null || bossBody.sprite == null)
                return transform.TransformPoint(laserOriginOffset);
            Sprite sprite = bossBody.sprite;
            Vector2 pixel = (new Vector2(0.5f, 0.5f) + laserOriginOffset) * sprite.rect.size;
            Vector2 local = (pixel - sprite.pivot) / sprite.pixelsPerUnit;
            if (bossBody.flipX) local.x = -local.x;
            if (bossBody.flipY) local.y = -local.y;
            return bossBody.transform.TransformPoint(local);
        }
    }

    private float DirectionLength(Vector2 direction, float range)
    {
        return DirectionLength(Body.position, direction, range);
    }

    private float DirectionLength(Vector2 origin, Vector2 direction, float range)
    {
        RaycastHit2D hit = Physics2D.Raycast(origin, direction, range,
            LayerMask.GetMask("World", "Prop"));
        return hit.collider == null ? range : hit.distance;
    }

    // Laser collision has no maximum range. A finite visual fallback keeps
    // the renderers valid if a ray never encounters a wall or prop.
    private const float OpenLaserVisualDistance = 1000f;

    private float LaserDistance(Vector2 origin, Vector2 direction)
    {
        return DirectionLength(origin, direction, Mathf.Infinity);
    }

    private float LaserVisualDistance(Vector2 origin, Vector2 direction)
    {
        float distance = LaserDistance(origin, direction);
        return float.IsInfinity(distance) ? OpenLaserVisualDistance : distance;
    }

    private float CurrentSweepArc => BossPhase == 3 ? 120f : BossPhase == 2 ? 60f : 30f;

    private LineRenderer CreateBeamLayer(string label, int order)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(transform, false);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = warningMaterial;
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.sortingOrder = order;
        line.numCapVertices = 0;
        line.numCornerVertices = 0;
        line.enabled = false;
        return line;
    }

    private bool EnsureBeamVisuals()
    {
        if (beamLine != null) return true;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return false;
        if (warningMaterial == null) warningMaterial = new Material(shader);
        beamGlow = CreateBeamLayer("Overseer Laser Halo", 104);
        beamLine = CreateBeamLayer("Overseer Laser Body", 106);
        beamCore = CreateBeamLayer("Overseer Laser Core", 108);
        aimRailLeft = CreateBeamLayer("Overseer Aim Left", 107);
        aimRailRight = CreateBeamLayer("Overseer Aim Right", 107);
        aimProgress = CreateBeamLayer("Overseer Aim Charge", 108);
        sweepOutline = CreateBeamLayer("Overseer Sweep Boundary", 105);
        sweepOutline.positionCount = SweepSamples + 3;

        GameObject sector = new GameObject("Overseer Sweep Area");
        // World-space vertices: keep the sector independent of boss scaling.
        sector.transform.SetParent(transform, false);
        MeshFilter filter = sector.AddComponent<MeshFilter>();
        sweepRenderer = sector.AddComponent<MeshRenderer>();
        sweepMesh = new Mesh { name = "Overseer Sweep Preview" };
        sweepMesh.MarkDynamic();
        for (int i = 0; i < SweepSamples; i++)
        {
            sweepTriangles[i * 3] = 0;
            sweepTriangles[i * 3 + 1] = i + 1;
            sweepTriangles[i * 3 + 2] = i + 2;
        }
        filter.sharedMesh = sweepMesh;
        sweepMaterial = new Material(shader);
        sweepMaterial.mainTexture = Texture2D.whiteTexture;
        sweepRenderer.sharedMaterial = sweepMaterial;
        sweepRenderer.sortingOrder = 103;
        sweepRenderer.enabled = false;
        return true;
    }

    private bool EnsureLaserMeshes()
    {
        if (laserMeshes[0] != null) return true;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return false;
        laserMeshMaterial = new Material(shader);
        laserMeshMaterial.mainTexture = Texture2D.whiteTexture;
        for (int i = 0; i < LaserStrips; i++)
        {
            int v = i * 4, t = i * 6;
            laserTriangles[t] = v;
            laserTriangles[t + 1] = v + 1;
            laserTriangles[t + 2] = v + 2;
            laserTriangles[t + 3] = v;
            laserTriangles[t + 4] = v + 2;
            laserTriangles[t + 5] = v + 3;
            for (int j = 0; j < 4; j++) laserUVs[v + j] = new Vector2(0.5f, 0.5f);
        }
        for (int i = 0; i < 3; i++)
        {
            GameObject go = new GameObject(i == 0 ? "Clipped Laser Halo" : i == 1 ? "Clipped Laser Body" : "Clipped Laser Core");
            go.transform.SetParent(transform, false);
            Mesh mesh = new Mesh { name = go.name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = laserMeshMaterial;
            renderer.sortingOrder = 104 + i * 2;
            renderer.enabled = false;
            laserMeshes[i] = mesh;
            laserRenderers[i] = renderer;
        }
        return true;
    }

    private void HideLaserMeshes()
    {
        foreach (MeshRenderer renderer in laserRenderers)
            if (renderer != null) renderer.enabled = false;
    }

    private void DrawClippedLaserLayer(int layer, Vector2 origin, float width, Color color)
    {
        DrawClippedStripLayer(layer, origin, lockedAim, width, color, Mathf.Infinity);
    }

    private void DrawClippedStripLayer(int layer, Vector2 origin, Vector2 direction, float width, Color color, float range)
    {
        MeshRenderer renderer = laserRenderers[layer];
        Mesh mesh = laserMeshes[layer];
        Vector2 normal = new Vector2(-direction.y, direction.x);
        Transform space = renderer.transform;
        int mask = LayerMask.GetMask("World", "Prop");
        for (int i = 0; i < LaserStrips; i++)
        {
            float a = Mathf.Lerp(-width * 0.5f, width * 0.5f, i / (float)LaserStrips);
            float b = Mathf.Lerp(-width * 0.5f, width * 0.5f, (i + 1f) / LaserStrips);
            Vector2 startA = origin + normal * a;
            Vector2 startB = origin + normal * b;
            Vector2 middle = (startA + startB) * 0.5f;
            RaycastHit2D hit = Physics2D.Raycast(middle, direction, range, mask);
            float distance = hit.collider == null ? (float.IsInfinity(range) ? OpenLaserVisualDistance : range) : Mathf.Max(0f, hit.distance - 0.005f);
            int v = i * 4;
            laserVertices[v] = space.InverseTransformPoint(startA);
            laserVertices[v + 1] = space.InverseTransformPoint(startA + direction * distance);
            laserVertices[v + 2] = space.InverseTransformPoint(startB + direction * distance);
            laserVertices[v + 3] = space.InverseTransformPoint(startB);
            for (int j = 0; j < 4; j++) laserColors[v + j] = color;
        }
        mesh.Clear();
        mesh.vertices = laserVertices;
        mesh.uv = laserUVs;
        mesh.colors = laserColors;
        mesh.triangles = laserTriangles;
        mesh.RecalculateBounds();
        renderer.enabled = true;
    }

    private static void DrawLine(LineRenderer line, Vector2 start, Vector2 end, float width, Color color)
    {
        line.enabled = true;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
    }

    private void HideBeamVisuals()
    {
        HideLaserMeshes();
        if (chargeLandingMarker != null) chargeLandingMarker.enabled = false;
        if (beamLine == null) return;
        beamLine.enabled = beamGlow.enabled = beamCore.enabled = false;
        aimRailLeft.enabled = aimRailRight.enabled = aimProgress.enabled = false;
        sweepOutline.enabled = false;
        sweepRenderer.enabled = false;
    }

    private float PredictChargeLanding(Vector2 direction, float range, Collider2D collider)
    {
        if (collider == null) return DirectionLength(direction, range);
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(chargeBlockingLayers.value != 0 ? chargeBlockingLayers : (LayerMask)LayerMask.GetMask("World", "Prop"));
        filter.useTriggers = false;
        int count = collider.Cast(direction, filter, chargeLandingHits, range);
        float distance = range;
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = chargeLandingHits[i];
            if (hit.collider != null && hit.collider.attachedRigidbody != Body)
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - Physics2D.defaultContactOffset));
        }
        return distance;
    }

    private Sprite CreateChargeDecal(bool landing)
    {
        int n = landing ? 64 : 32;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.name = landing ? "Overseer Landing Reticle" : "Overseer Hazard Arrow";
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n * 2f - 1f;
            float v = (y + 0.5f) / n * 2f - 1f;
            float absY = Mathf.Abs(v);
            Color32 c = new Color32(0, 0, 0, 0);
            if (landing)
            {
                float r = new Vector2(u, v).magnitude;
                float angle = Mathf.Atan2(v, u) * Mathf.Rad2Deg;
                float sector = Mathf.Abs(Mathf.Repeat(angle + 45f, 90f) - 45f);
                // Subtle solid footprint and four heavy, segmented locking brackets.
                if (r < 0.86f) c = new Color32(255, 255, 255, 24);
                if (r >= 0.76f && r <= 0.92f && sector > 13f)
                    c = new Color32(255, 255, 255, 225);
                if (r >= 0.52f && r <= 0.57f && sector < 12f)
                    c = new Color32(255, 255, 255, 150);
                // Center diamond instead of a large crossed-out circle.
                float diamond = Mathf.Abs(u) + absY;
                if (diamond < 0.16f) c = new Color32(255, 255, 255, 245);
                else if (diamond < 0.25f) c = new Color32(255, 255, 255, 90);
            }
            else
            {
                // Filled forward-pointing chevron, with a shaded trailing edge.
                float front = 0.85f - absY * 1.15f;
                if (absY < 0.82f && u <= front && u >= front - 0.48f)
                {
                    byte alpha = (byte)(u > front - 0.17f ? 255 : 185);
                    c = new Color32(255, 255, 255, alpha);
                }
            }
            pixels[y * n + x] = c;
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    private SpriteRenderer CreateChargeDecalRenderer(string label, Sprite sprite, int order)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(transform, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.enabled = false;
        return renderer;
    }

    private void PlaceChargeDecal(SpriteRenderer renderer, Vector2 position, Vector2 size, float angle, Color color)
    {
        renderer.transform.position = new Vector3(position.x, position.y, transform.position.z);
        renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        Vector3 scale = transform.lossyScale;
        renderer.transform.localScale = new Vector3(size.x / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
            size.y / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f);
        renderer.color = color;
        renderer.enabled = true;
    }

    private void DrawChargeLanding(Vector2 destination, Collider2D collider, float progress)
    {
        if (chargeLandingMarker == null)
        {
            chargeLandingSprite = CreateChargeDecal(true);
            chargeLandingMarker = CreateChargeDecalRenderer("Overseer Landing Lock", chargeLandingSprite, 109);
        }
        Vector2 center = destination;
        Vector2 extents = new Vector2(0.65f, 0.8f);
        if (collider != null)
        {
            center += (Vector2)collider.bounds.center - Body.position;
            extents = (Vector2)collider.bounds.extents;
        }
        Vector2 size = new Vector2(Mathf.Max(0.3f, extents.x * 2f), Mathf.Max(0.3f, extents.y * 2f));
        Color color = chargeWarningColor;
        color.a = 0.28f + 0.16f * progress;
        PlaceChargeDecal(chargeLandingMarker, center, size, 0f, color);
    }

    private void DrawChargeWarning()
    {
        HideBeamVisuals();
        if (!EnsureBeamVisuals() || !EnsureLaserMeshes()) return;

        Vector2 origin = Body.position;
        Vector2 direction = chargeDirection;
        Vector2 normal = new Vector2(-direction.y, direction.x);
        float speed = bossChargeSpeed * (bruteMoveSpeed > 0.0001f ? MoveSpeed / bruteMoveSpeed : 1f)
            * (BossPhase == 3 ? 1.2f : 1f);
        float range = speed * chargeDuration / (1f + Body.linearDamping * Time.fixedDeltaTime);
        Collider2D collider = GetComponent<Collider2D>();
        float landingDistance = PredictChargeLanding(direction, range, collider);
        float bodyHalfWidth = collider != null
            ? Mathf.Max(0.35f, Mathf.Max(collider.bounds.extents.x, collider.bounds.extents.y) * 0.8f)
            : 0.55f;
        float shaftHalfWidth = bodyHalfWidth * chargeWarningWidthScale * 0.55f;
        float headHalfWidth = bodyHalfWidth * 0.85f;
        // Stop the arrow just outside the landing reticle, so neither decal overlaps.
        Vector2 destination = origin + direction * landingDistance;
        Vector2 markerCenter = destination;
        Vector2 markerExtents = new Vector2(0.65f, 0.8f);
        if (collider != null)
        {
            markerCenter += (Vector2)collider.bounds.center - Body.position;
            markerExtents = (Vector2)collider.bounds.extents;
        }
        float clearance = Mathf.Abs(direction.x) * markerExtents.x + Mathf.Abs(direction.y) * markerExtents.y;
        float arrowLength = Mathf.Clamp(Vector2.Dot(markerCenter - origin, direction) - clearance - 0.06f, 0f, landingDistance);
        float headLength = Mathf.Min(arrowLength * 0.48f, Mathf.Max(0.45f, headHalfWidth * 1.5f));
        float neck = Mathf.Max(0f, arrowLength - headLength);
        float progress = 1f - Mathf.Clamp01((phaseUntil - Time.time) / Mathf.Max(0.01f, aimWindupDuration));
        Color color = chargeWarningColor;
        color.a = 0.14f + progress * 0.10f;

        // Single translucent arrow ends before the matching landing reticle.
        MeshRenderer renderer = laserRenderers[0];
        Mesh mesh = laserMeshes[0];
        Transform space = renderer.transform;
        int mask = LayerMask.GetMask("World", "Prop");
        for (int i = 0; i < LaserStrips; i++)
        {
            float left = Mathf.Lerp(-headHalfWidth, headHalfWidth, i / (float)LaserStrips);
            float right = Mathf.Lerp(-headHalfWidth, headHalfWidth, (i + 1f) / LaserStrips);
            float mid = (left + right) * 0.5f;
            float start = Mathf.Abs(mid) <= shaftHalfWidth ? 0f : neck;
            float end = arrowLength - headLength * Mathf.Abs(mid) / Mathf.Max(0.001f, headHalfWidth);
            RaycastHit2D hit = Physics2D.Raycast(origin + normal * mid, direction, landingDistance, mask);
            if (hit.collider != null) end = Mathf.Min(end, Mathf.Max(0f, hit.distance - 0.005f));
            start = Mathf.Min(start, end);
            int v = i * 4;
            laserVertices[v] = space.InverseTransformPoint(origin + normal * left + direction * start);
            laserVertices[v + 1] = space.InverseTransformPoint(origin + normal * left + direction * end);
            laserVertices[v + 2] = space.InverseTransformPoint(origin + normal * right + direction * end);
            laserVertices[v + 3] = space.InverseTransformPoint(origin + normal * right + direction * start);
            for (int j = 0; j < 4; j++) laserColors[v + j] = color;
        }
        mesh.Clear();
        mesh.vertices = laserVertices;
        mesh.uv = laserUVs;
        mesh.colors = laserColors;
        mesh.triangles = laserTriangles;
        mesh.RecalculateBounds();
        renderer.enabled = arrowLength > 0.01f;
        DrawChargeLanding(destination, collider, progress);
    }

    private void DrawSweepPreview(float pulse)
    {
        float arc = CurrentSweepArc;
        Vector2 origin = LaserOrigin;
        sweepVertices[0] = sweepRenderer.transform.InverseTransformPoint(origin);
        sweepOutline.SetPosition(0, origin);
        for (int i = 0; i <= SweepSamples; i++)
        {
            float angle = Mathf.Lerp(-arc * 0.5f, arc * 0.5f, i / (float)SweepSamples);
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * lockedAim;
            Vector2 point = origin + direction * LaserVisualDistance(origin, direction);
            sweepVertices[i + 1] = sweepRenderer.transform.InverseTransformPoint(point);
            sweepOutline.SetPosition(i + 1, point);
        }
        sweepOutline.SetPosition(SweepSamples + 2, origin);
        sweepMesh.Clear();
        sweepMesh.vertices = sweepVertices;
        sweepMesh.triangles = sweepTriangles;
        Color fill = CurrentLaserColor;
        fill.a = 0.08f + 0.09f * pulse;
        // Sprites/Default reads vertex colors.
        for (int i = 0; i < sweepColors.Length; i++) sweepColors[i] = fill;
        sweepMesh.colors = sweepColors;
        sweepMesh.RecalculateBounds();
        sweepRenderer.enabled = true;
        Color edge = CurrentLaserColor;
        edge.a = 0.35f + 0.35f * pulse;
        sweepOutline.startWidth = sweepOutline.endWidth = 0.022f;
        sweepOutline.startColor = sweepOutline.endColor = edge;
        sweepOutline.enabled = true;
    }

    private void DrawBeam(bool firing)
    {
        if (!EnsureBeamVisuals()) return;
        Vector2 origin = LaserOrigin;
        float length = LaserVisualDistance(origin, lockedAim);
        Vector2 end = origin + lockedAim * length;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 19f);

        if (firing)
        {
            aimRailLeft.enabled = aimRailRight.enabled = aimProgress.enabled = false;
            sweepOutline.enabled = sweepRenderer.enabled = false;
            Color halo = CurrentLaserColor;
            halo.a = 0.18f + 0.09f * pulse;
            Color body = CurrentLaserColor;
            body.a = 0.92f;
            Color core = Color.Lerp(CurrentLaserColor, Color.white, 0.72f);
            core.a = 1f;
            if (EnsureLaserMeshes())
            {
                beamGlow.enabled = beamLine.enabled = beamCore.enabled = false;
                DrawClippedLaserLayer(0, origin, beamHalfWidth * 2f * laserGlowScale, halo);
                DrawClippedLaserLayer(1, origin, beamHalfWidth * 2f, body);
                DrawClippedLaserLayer(2, origin, beamHalfWidth * (0.8f + 0.15f * pulse), core);
            }
            else
            {
                DrawLine(beamGlow, origin, end, beamHalfWidth * 2f * laserGlowScale, halo);
                DrawLine(beamLine, origin, end, beamHalfWidth * 2f, body);
                DrawLine(beamCore, origin, end, beamHalfWidth * (0.8f + 0.15f * pulse), core);
            }
            return;
        }

        // Only the fan-shaped sweep preview remains during laser windup.
        HideBeamVisuals();
        if (state == BruteState.BeamWindUp)
            DrawSweepPreview(pulse);
    }

    private void FireBeam()
    {
        sweepCenter = lockedAim;
        sweepArc = CurrentSweepArc;
        sweepDuration = BossPhase == 3 ? 1.5f : 1.1f;
        sweepStart = Time.time;
        state = BruteState.BeamFire;
        phaseUntil = Time.time + sweepDuration;
        nextBeamPulse = Time.time;
        TickBeam();
    }

    private void TickBeam()
    {
        if (Time.time >= nextBeamPulse)
        {
            AudioManager.Instance?.PlaySfx(SfxId.BossLaserPulse, 0f);
            nextBeamPulse = Time.time + 0.18f;
        }
        float t = Mathf.Clamp01((Time.time - sweepStart) / sweepDuration);
        lockedAim = Quaternion.Euler(0f, 0f, Mathf.Lerp(-sweepArc / 2f, sweepArc / 2f, t)) * sweepCenter;
        DrawBeam(true);
        Vector2 origin = LaserOrigin;
        Vector2 delta = (Vector2)Target.transform.position - origin;
        float along = Vector2.Dot(delta, lockedAim);
        float side = Mathf.Abs(delta.x * lockedAim.y - delta.y * lockedAim.x);
        // Match the visual beam: test the parallel ray at the player's lateral offset.
        Vector2 lateralOrigin = origin + delta - lockedAim * along;
        if (along >= 0f && side <= beamHalfWidth &&
            along <= LaserDistance(lateralOrigin, lockedAim))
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
        AudioManager.Instance?.PlaySfx(SfxId.BossVolley, 0f);
        FireVolley(BossPhase == 3 ? 9 : BossPhase == 2 ? 7 : 5, false, volleyIndex % 2 == 0 ? 0f : 8f);
        volleyIndex++;
        if (--comboRemaining > 0)
        {
            lockedAim = AimAtPlayer();
            aimWindupDuration = 0.32f;
            phaseUntil = Time.time + aimWindupDuration;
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
        HideBeamVisuals();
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
                AudioManager.Instance?.PlaySfx(SfxId.BossTargetLock, 0f);
                comboRemaining = 3;
                bombardCenter = Target.transform.position;
                break;
            default:
                state = BruteState.BeamWindUp;
                AudioManager.Instance?.PlaySfx(SfxId.BossLaserCharge, 0f);
                Vector2 laserAim = (Vector2)Target.transform.position - LaserOrigin;
                if (laserAim.sqrMagnitude > 0.0001f) lockedAim = laserAim.normalized;
                comboRemaining = 1;
                break;
        }
        aimWindupDuration = BossPhase == 3 ? 0.65f : 0.9f;
        phaseUntil = Time.time + aimWindupDuration;
        StopMotion();
    }

    private void CompleteDash()
    {
        if (isBoss && --comboRemaining > 0 && Target != null && !Target.Health.IsDead)
        {
            StopMotion();
            chargeDirection = lockedAim = AimAtPlayer();
            state = BruteState.WindUp;
            aimWindupDuration = 0.35f;
            phaseUntil = Time.time + aimWindupDuration;
        }
        else if (isBoss && BossPhase >= 2)
        {
            StopMotion();
            lockedAim = AimAtPlayer();
            state = BruteState.BarrageWindUp;
            comboRemaining = 1;
            volleyIndex = 0;
            aimWindupDuration = 0.45f;
            phaseUntil = Time.time + aimWindupDuration;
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
            AudioManager.Instance?.PlaySfx(SfxId.BossTargetLock, 0f);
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
        if (sweepMaterial != null) Destroy(sweepMaterial);
        if (sweepMesh != null) Destroy(sweepMesh);
        if (laserMeshMaterial != null) Destroy(laserMeshMaterial);
        if (chargeLandingSprite != null) { Destroy(chargeLandingSprite.texture); Destroy(chargeLandingSprite); }
        foreach (Mesh mesh in laserMeshes)
            if (mesh != null) Destroy(mesh);
        if (bossSprites != null) foreach (Sprite sprite in bossSprites)
            if (sprite != null) { Destroy(sprite.texture); Destroy(sprite); }
    }

    protected override void FixedUpdate()
    {
        if (isBoss) UpdateBossArt();
        if (IsRooted && state != BruteState.Pursue && state != BruteState.Recover)
        {
            SetWarning(false);
            HideBeamVisuals();
            // Root cancels the attack even while the base class is preserving an external impulse.
            state = BruteState.Recover;
            phaseUntil = Time.time + recoveryDuration;
            nextChargeAt = Time.time + (isBoss ? 0.8f : chargeCooldown);
            comboRemaining = 0;
        }
        if (!CanAct) { SetWarning(false); HideBeamVisuals(); }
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
                if (isBoss) DrawChargeWarning();
                if (Time.time >= phaseUntil)
                {
                    HideBeamVisuals();
                    state = BruteState.Charge;
                    if (isBoss) AudioManager.Instance?.PlaySfx(SfxId.BossDash, 0f);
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
                HideBeamVisuals();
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
        HideBeamVisuals();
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
