using System.Collections.Generic;
using UnityEngine;

// Tiny pooled square-pixel particles for hits, deaths, explosions and coins.
// Uses scaled time on purpose: hit stop freezes the particles along with everything else.
public class PixelVfx : MonoBehaviour
{
    private class Particle
    {
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public float life;
        public float maxLife;
        public Color color;
        public float spin;
    }

    private class Blast
    {
        public SpriteRenderer flash, ring, smoke, scorch;
        public float age;
    }

    private readonly List<Blast> blasts = new List<Blast>();
    private readonly Stack<Blast> unusedBlasts = new Stack<Blast>();
    private readonly Dictionary<int, Sprite> blastFrames = new Dictionary<int, Sprite>();

    [SerializeField] private Sprite pixelSprite;
    [SerializeField] private int poolSize = 160;
    [SerializeField] private Color hitColor = new Color(1f, 0.85f, 0.55f);
    [SerializeField] private Color recallColor = new Color(1f, 0.55f, 0.15f);
    [SerializeField] private Color deathColor = new Color(0.85f, 0.85f, 0.95f);
    [SerializeField] private Color explosionColor = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private Color coinColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color playerHitColor = new Color(1f, 0.25f, 0.3f);

    private readonly List<Particle> active = new List<Particle>();
    private readonly Stack<Particle> free = new Stack<Particle>();

    private void Awake()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject go = new GameObject("Pixel");
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = pixelSprite;
            sr.sortingOrder = 40;
            go.SetActive(false);
            free.Push(new Particle { renderer = sr });
        }
    }

    private void OnEnable()
    {
        GameEvents.EnemyHit += OnEnemyHit;
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.BarrelExploded += OnBarrelExploded;
        GameEvents.CoinCollected += OnCoinCollected;
        GameEvents.PlayerHit += OnPlayerHit;
        GameEvents.RunReset += ClearAll;
    }

    private void OnDisable()
    {
        GameEvents.EnemyHit -= OnEnemyHit;
        GameEvents.EnemyKilled -= OnEnemyKilled;
        GameEvents.BarrelExploded -= OnBarrelExploded;
        GameEvents.CoinCollected -= OnCoinCollected;
        GameEvents.PlayerHit -= OnPlayerHit;
        GameEvents.RunReset -= ClearAll;
        ClearAll();
    }

    private void OnEnemyHit(Vector2 position, bool fromRecall) => Burst(position, fromRecall ? 10 : 6, fromRecall ? recallColor : hitColor, 4f, 0.25f);
    private void OnEnemyKilled(Vector2 position, EnemyType type) => Burst(position, type == EnemyType.Brute ? 28 : 16, deathColor, 5f, 0.45f);
    private void OnBarrelExploded(Vector2 position)
    {
        // The barrel already publishes damage, sound and game-feel feedback.
        // Keep this event handler purely visual.
        if (blasts.Count >= 24)
        {
            ReleaseBlast(blasts[0]);
            blasts.RemoveAt(0);
        }

        Blast b = unusedBlasts.Count > 0 ? unusedBlasts.Pop() : new Blast
        {
            flash = MakeLayer("Explosion Flash", 112),
            ring = MakeLayer("Explosion Shockwave", 111),
            smoke = MakeLayer("Explosion Smoke", 45),
            scorch = MakeLayer("Explosion Scorch", -85)
        };
        b.age = 0f;
        b.flash.transform.position = b.ring.transform.position =
            b.smoke.transform.position = b.scorch.transform.position = position;
        blasts.Add(b);
        DrawBlast(b);
        Burst(position, 24, new Color(1f, 0.85f, 0.35f), 12f, 0.45f, 1.5f, 112);
        Burst(position, 20, explosionColor, 8f, 0.65f, 2f, 110);
        Burst(position, 12, new Color(0.62f, 0.20f, 0.12f), 6f, 0.8f, 2.8f, 45);
    }

    private SpriteRenderer MakeLayer(string label, int order)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        return sr;
    }

    // Original point-filtered procedural artwork, with no asset dependencies.
    private static Sprite MakeBlastSprite(int kind, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "Barrel VFX " + kind;
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f - size / 2f) / (size / 2f);
            float dy = (y + 0.5f - size / 2f) / (size / 2f);
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Atan2(dy, dx);
            float edge = 0.78f + 0.09f * Mathf.Sin(a * 9f) + 0.05f * Mathf.Cos(a * 15f);
            Color32 c = new Color32(0, 0, 0, 0);
            if (kind == 0 && r < edge)
                c = r < 0.33f ? new Color32(255, 255, 225, 255)
                    : r < 0.58f ? new Color32(255, 205, 78, 255)
                    : new Color32(255, 97, 25, 235);
            else if (kind == 1 && r > 0.78f && r < 0.96f)
                c = r > 0.88f ? new Color32(255, 235, 155, 255)
                    : new Color32(255, 123, 32, 210);
            else if (kind == 2 && r < edge)
                c = r < 0.45f ? new Color32(83, 76, 76, 205)
                    : new Color32(52, 48, 53, 155);
            else if (kind == 3 && r < edge)
                c = new Color32(19, 15, 19, (byte)(150 * Mathf.Clamp01(1f - r)));
            pixels[y * size + x] = c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 48f, 0, SpriteMeshType.FullRect);
    }

    private void DrawLayer(int kind, SpriteRenderer sr, float diameter, float alpha)
    {
        sr.enabled = alpha > 0f;
        if (!sr.enabled) return;
        // Each six-pixel size step is drawn once at native density and shared by all explosions.
        int pixels = Mathf.Max(6, 6 * Mathf.RoundToInt(diameter * 8f));
        int key = pixels * 4 + kind;
        if (!blastFrames.TryGetValue(key, out Sprite sprite))
        {
            sprite = MakeBlastSprite(kind, pixels);
            blastFrames.Add(key, sprite);
        }
        sr.sprite = sprite;
        sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
    }

    private void DrawBlast(Blast b)
    {
        float t = b.age;
        DrawLayer(0, b.flash, Mathf.Lerp(1.6f, 3.5f, Mathf.Clamp01(t / 0.18f)), 1f - t / 0.18f);
        DrawLayer(1, b.ring, Mathf.Lerp(0.8f, 6f, Mathf.Clamp01(t / 0.38f)), 1f - t / 0.38f);
        DrawLayer(2, b.smoke, Mathf.Lerp(1.2f, 4.5f, Mathf.Clamp01(t / 0.95f)),
            Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01(1f - t / 1.25f));
        DrawLayer(3, b.scorch, 2.8f, 0.9f * Mathf.Clamp01((12f - t) / 2f));
    }

    private void ReleaseBlast(Blast b)
    {
        b.flash.enabled = b.ring.enabled = b.smoke.enabled = b.scorch.enabled = false;
        unusedBlasts.Push(b);
    }
    private void OnCoinCollected(Vector2 position, int amount) => Burst(position, 4, coinColor, 2.5f, 0.2f);
    private void OnPlayerHit(Vector2 position) => Burst(position, 10, playerHitColor, 4f, 0.3f);

    public void HoverDust(Vector2 position)
    {
        Color color = new Color32(110, 118, 144, 255);
        for (int i = 0; i < 16; i++)
        {
            float angle = i * 2f * Mathf.PI / 16f;
            Vector2 outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.42f);
            EmitMote(position + outward * 0.22f, outward * 2.2f, color, 0.28f);
        }
    }

    public void FeatherDown(Vector2 position, Vector2 heading)
    {
        Vector2 sideways = Vector2.Perpendicular(heading) * Random.Range(-0.8f, 0.8f);
        EmitMote(position, -heading * 0.65f + sideways, new Color32(247, 173, 69, 255), 0.18f);
    }

    private void EmitMote(Vector2 position, Vector2 velocity, Color color, float life)
    {
        if (free.Count == 0) return;
        Particle p = free.Pop();
        p.velocity = velocity;
        p.maxLife = p.life = life;
        p.color = color;
        p.spin = 0f;
        p.renderer.sortingOrder = 105;
        p.renderer.transform.SetPositionAndRotation(position, Quaternion.identity);
        p.renderer.transform.localScale = Vector3.one;
        p.renderer.color = color;
        p.renderer.gameObject.SetActive(true);
        active.Add(p);
    }

    private void Burst(Vector2 position, int count, Color color, float speed, float life, float size = 1f, int order = 40)
    {
        for (int i = 0; i < count && free.Count > 0; i++)
        {
            Particle p = free.Pop();
            p.velocity = Random.insideUnitCircle.normalized * Random.Range(speed * 0.4f, speed);
            p.maxLife = Random.Range(life * 0.6f, life);
            p.life = p.maxLife;
            p.color = color;
            int pixelScale = Mathf.Max(1, Mathf.RoundToInt(size * Random.Range(0.7f, 1.25f)));
            p.spin = order >= 110 || order == 45 ? Random.Range(-400f, 400f) : 0f;
            p.renderer.sortingOrder = order;
            p.renderer.transform.localScale = Vector3.one * pixelScale;
            p.renderer.transform.rotation = Quaternion.identity;
            p.renderer.color = color;
            p.renderer.transform.position = position;
            p.renderer.gameObject.SetActive(true);
            active.Add(p);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = blasts.Count - 1; i >= 0; i--)
        {
            Blast b = blasts[i];
            b.age += dt;
            if (b.age >= 12f) { ReleaseBlast(b); blasts.RemoveAt(i); }
            else DrawBlast(b);
        }
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Particle p = active[i];
            p.life -= dt;
            if (p.life <= 0f)
            {
                Recycle(i);
                continue;
            }
            p.velocity *= 1f - Mathf.Min(1f, 6f * dt);
            Vector3 pos = p.renderer.transform.position + (Vector3)(p.velocity * dt);
            p.renderer.transform.position = pos;
            p.renderer.transform.Rotate(0f, 0f, p.spin * dt);
            Color c = p.color;
            c.a = Mathf.Clamp01(p.life / p.maxLife * 1.5f);
            p.renderer.color = c;
        }
    }

    private void Recycle(int index)
    {
        Particle p = active[index];
        p.renderer.gameObject.SetActive(false);
        active.RemoveAt(index);
        free.Push(p);
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in blastFrames.Values)
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }

    private void ClearAll()
    {
        foreach (Blast b in blasts) ReleaseBlast(b);
        blasts.Clear();
        for (int i = active.Count - 1; i >= 0; i--)
            Recycle(i);
    }
}
