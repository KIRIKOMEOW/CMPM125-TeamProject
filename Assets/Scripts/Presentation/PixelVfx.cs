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
        public float size;
        public float spin;
    }

    private class Blast
    {
        public SpriteRenderer flash, ring, smoke, scorch;
        public float age;
    }

    private readonly List<Blast> blasts = new List<Blast>();
    private Sprite flashSprite, ringSprite, smokeSprite, scorchSprite;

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
        flashSprite = MakeBlastSprite(0);
        ringSprite = MakeBlastSprite(1);
        smokeSprite = MakeBlastSprite(2);
        scorchSprite = MakeBlastSprite(3);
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

        Blast b = new Blast
        {
            flash = MakeLayer("Explosion Flash", flashSprite, position, 112),
            ring = MakeLayer("Explosion Shockwave", ringSprite, position, 111),
            smoke = MakeLayer("Explosion Smoke", smokeSprite, position, 45),
            scorch = MakeLayer("Explosion Scorch", scorchSprite, position, -85)
        };
        blasts.Add(b);
        DrawBlast(b);
        Burst(position, 24, new Color(1f, 0.85f, 0.35f), 12f, 0.45f, 1.5f, 112);
        Burst(position, 20, explosionColor, 8f, 0.65f, 2f, 110);
        Burst(position, 12, new Color(0.62f, 0.20f, 0.12f), 6f, 0.8f, 2.8f, 45);
    }

    private SpriteRenderer MakeLayer(string label, Sprite sprite, Vector2 position, int order)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(transform, false);
        go.transform.position = position;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    // Original point-filtered procedural artwork, with no asset dependencies.
    private static Sprite MakeBlastSprite(int kind)
    {
        const int size = 64;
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
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
    }

    private static void DrawLayer(SpriteRenderer sr, float diameter, float alpha)
    {
        sr.transform.localScale = Vector3.one * (diameter / 2f);
        sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        sr.enabled = alpha > 0f;
    }

    private static void DrawBlast(Blast b)
    {
        float t = b.age;
        DrawLayer(b.flash, Mathf.Lerp(1.6f, 3.5f, Mathf.Clamp01(t / 0.18f)), 1f - t / 0.18f);
        DrawLayer(b.ring, Mathf.Lerp(0.8f, 6f, Mathf.Clamp01(t / 0.38f)), 1f - t / 0.38f);
        DrawLayer(b.smoke, Mathf.Lerp(1.2f, 4.5f, Mathf.Clamp01(t / 0.95f)),
            Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01(1f - t / 1.25f));
        DrawLayer(b.scorch, 2.8f, 0.9f * Mathf.Clamp01((12f - t) / 2f));
    }

    private static void ReleaseBlast(Blast b)
    {
        foreach (SpriteRenderer sr in new[] { b.flash, b.ring, b.smoke, b.scorch })
            if (sr != null) { sr.gameObject.SetActive(false); Destroy(sr.gameObject); }
    }
    private void OnCoinCollected(Vector2 position, int amount) => Burst(position, 4, coinColor, 2.5f, 0.2f);
    private void OnPlayerHit(Vector2 position) => Burst(position, 10, playerHitColor, 4f, 0.3f);

    private void Burst(Vector2 position, int count, Color color, float speed, float life, float size = 1f, int order = 40)
    {
        for (int i = 0; i < count && free.Count > 0; i++)
        {
            Particle p = free.Pop();
            p.velocity = Random.insideUnitCircle.normalized * Random.Range(speed * 0.4f, speed);
            p.maxLife = Random.Range(life * 0.6f, life);
            p.life = p.maxLife;
            p.color = color;
            p.size = size * Random.Range(0.7f, 1.25f);
            p.spin = order >= 110 || order == 45 ? Random.Range(-400f, 400f) : 0f;
            p.renderer.sortingOrder = order;
            p.renderer.transform.localScale = Vector3.one * p.size;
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
        foreach (Sprite sprite in new[] { flashSprite, ringSprite, smokeSprite, scorchSprite })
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
