using UnityEngine;

public partial class CharacterVisual
{
    [Header("Emissive details")]
    [SerializeField] private SpriteRenderer emissiveRenderer;

    [Header("Hover visuals")]
    [SerializeField] private Sprite hoverSprite;
    [SerializeField] private Sprite hoverEmissive;
    [SerializeField] private Sprite hoverFeather;
    [SerializeField] private Material hoverOutlineMaterial;
    [SerializeField, Min(0.1f)] private float featherRingRadius = 0.72f;
    [SerializeField, Min(3)] private int featherRingCount = 8;

    private Sprite idleSprite, idleEmissive, groundShadow;
    private SpriteRenderer outline, shadow;
    private SpriteRenderer[] ring;
    private Sprite[] shadowFrames;
    private PixelVfx hoverVfx;
    private bool hoverVisible, ringReleased;
    private float heightOffset, ringAge, burstAge;
    private string hoverStage = "kestrel_air";

    private void InitializeHoverVisuals()
    {
        if (bodySprite == null || body == null) return;
        idleSprite = bodySprite.sprite;
        idleEmissive = emissiveRenderer != null ? emissiveRenderer.sprite : null;
        hoverVfx = FindAnyObjectByType<PixelVfx>();
        shadow = transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
        if (shadow != null) groundShadow = shadow.sprite;
        if (hoverOutlineMaterial != null)
            outline = MakeHoverLayer("Airborne Outline", body, hoverSprite, hoverOutlineMaterial, bodySprite.sortingOrder + 2);
        if (hoverFeather == null) return;
        ring = new SpriteRenderer[featherRingCount];
        Material unlit = emissiveRenderer != null ? emissiveRenderer.sharedMaterial : null;
        for (int i = 0; i < ring.Length; i++)
            ring[i] = MakeHoverLayer("Orbit Feather", transform, hoverFeather, unlit, bodySprite.sortingOrder + 3);
    }

    private SpriteRenderer MakeHoverLayer(string label, Transform parent, Sprite sprite, Material material, int order)
    {
        GameObject child = new GameObject(label);
        child.transform.SetParent(parent, false);
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = bodySprite.sortingLayerID;
        renderer.sortingOrder = order;
        if (material != null) renderer.sharedMaterial = material;
        renderer.enabled = false;
        return renderer;
    }

    public Sprite EmissiveSprite => emissiveRenderer != null ? emissiveRenderer.sprite : null;

    public void SetEmissive(Sprite sprite)
    {
        if (emissiveRenderer != null) emissiveRenderer.sprite = sprite;
    }

    public void SetHeightOffset(float worldHeight, float shadowScale)
    {
        heightOffset = Mathf.Round(worldHeight / Pixel) * Pixel;
        if (shadow == null || groundShadow == null) return;
        int width = Mathf.Clamp(Mathf.RoundToInt(groundShadow.bounds.size.x / Pixel * shadowScale), 1, 256);
        if (shadowFrames == null) shadowFrames = new Sprite[257];
        if (shadowFrames[width] == null)
        {
            // Redraw the footprint at native resolution as it contracts.
            int height = Mathf.Max(1, Mathf.RoundToInt(width * groundShadow.bounds.size.y / groundShadow.bounds.size.x));
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Vector2 point = new Vector2((2f * x + 1f) / width - 1f, (2f * y + 1f) / height - 1f);
                if (point.sqrMagnitude <= 1f) pixels[x + y * width] = new Color32(11, 10, 18, 190);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            shadowFrames[width] = Sprite.Create(texture, new Rect(0, 0, width, height), groundShadow.pivot / groundShadow.rect.size, 48f);
        }
        shadow.sprite = shadowFrames[width];
    }

    public void BeginHover()
    {
        hoverVisible = true;
        hoverStage = "kestrel_leap";
        ringAge = 0f;
        ringReleased = false;
        if (bodySprite != null && hoverSprite != null) bodySprite.sprite = hoverSprite;
        if (hoverEmissive != null) SetEmissive(hoverEmissive);
        animator?.Play(hoverStage, restart: true);
        if (outline != null) outline.enabled = true;
        hoverVfx?.HoverDust(shadow != null ? shadow.transform.position : transform.position);
    }

    public void SetHoverCruise()
    {
        if (!ringReleased) hoverStage = "kestrel_air";
    }

    public void ReleaseHoverFeathers()
    {
        ringReleased = true;
        hoverStage = "kestrel_land";
        animator?.Play(hoverStage);
        burstAge = 0f;
    }

    public void EndHover()
    {
        heightOffset = 0f;
        hoverVisible = false;
        if (body != null) body.localPosition = baseLocal;
        if (bodySprite != null && idleSprite != null) bodySprite.sprite = idleSprite;
        SetEmissive(idleEmissive);
        if (health != null && health.IsDead) animator?.Play("kestrel_death");
        else animator?.Play("kestrel_idle");
        if (shadow != null) shadow.sprite = groundShadow;
        if (outline != null) outline.enabled = false;
        if (ring != null)
            foreach (SpriteRenderer feather in ring) feather.enabled = false;
        hoverVfx?.HoverDust(shadow != null ? shadow.transform.position : transform.position);
    }

    private void UpdateHoverVisuals()
    {
        if (!hoverVisible) return;
        ringAge += Time.deltaTime;
        if (ringReleased) burstAge += Time.deltaTime;
        if (outline != null)
        {
            outline.sprite = bodySprite.sprite;
            outline.flipX = bodySprite.flipX;
            outline.flipY = bodySprite.flipY;
            outline.enabled = Mathf.Repeat(ringAge * 6f, 1f) < 0.8f;
        }
        if (ring == null) return;
        float opening = Mathf.SmoothStep(0.25f, 1f, ringAge * 5f);
        float burst = ringReleased ? Mathf.Clamp01(burstAge * 6f) : 0f;
        float radius = featherRingRadius * opening + burst * 0.8f;
        Vector3 center = bodySprite.bounds.center;
        for (int i = 0; i < ring.Length; i++)
        {
            float angle = i * 360f / ring.Length + Mathf.Sin(ringAge * 2f) * 6f;
            Vector3 axis = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            Vector3 position = center + axis * radius;
            position.x = Mathf.Round(position.x / Pixel) * Pixel;
            position.y = Mathf.Round(position.y / Pixel) * Pixel;
            ring[i].transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            ring[i].enabled = burst < 1f;
            ring[i].color = new Color(1f, 1f, 1f, 1f - burst);
        }
    }

    private void OnDestroy()
    {
        if (shadowFrames == null) return;
        foreach (Sprite frame in shadowFrames)
            if (frame != null) { Destroy(frame.texture); Destroy(frame); }
    }
}
