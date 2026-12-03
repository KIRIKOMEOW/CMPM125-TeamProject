using UnityEngine;

// A presentation-only pooled object. Its lifetime is independent of the enemy's spawn generation.
public sealed class PixelCorpse : MonoBehaviour
{
    private static GameObject template;
    private SpriteRenderer body, emission, legs;
    private PixelAnimator animator;
    private MaterialPropertyBlock parameters;
    private float holdTime;
    private bool still;
    private int threshold;
    private static readonly int ThresholdProperty = Shader.PropertyToID("_DitherStep");
    private const float Hold = 1.5f;
    private const float Fade = 0.65f;

    private void Awake()
    {
        var library = PixelAnimationLibrary.Instance;
        body = Layer("Body", library.corpseLit);
        emission = Layer("Emissive", library.corpseEmission);
        legs = Layer("Legs", library.corpseLit);
        parameters = new MaterialPropertyBlock();
        animator = gameObject.AddComponent<PixelAnimator>();
        animator.Bind(body, emission, legs);
    }

    private SpriteRenderer Layer(string layerName, Material material)
    {
        var child = new GameObject(layerName);
        child.transform.SetParent(transform, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static PixelCorpse Take(SpriteRenderer source)
    {
        var pool = PoolManager.Instance;
        if (pool == null || PixelAnimationLibrary.Instance == null) return null;
        if (template == null || template.transform.parent != pool.transform)
        {
            template = new GameObject("Corpse FX");
            template.SetActive(false);
            template.transform.SetParent(pool.transform, false);
            template.AddComponent<PixelCorpse>();
        }
        GameObject obj = pool.Get(template, source.transform.position, source.transform.rotation);
        if (obj == null) return null;
        obj.transform.localScale = source.transform.lossyScale;
        var corpse = obj.GetComponent<PixelCorpse>();
        corpse.animator.Stop();
        corpse.holdTime = 0f;
        corpse.threshold = -1;
        corpse.Match(corpse.body, source, 0);
        corpse.Match(corpse.emission, source, 1);
        corpse.Match(corpse.legs, source, -1);
        corpse.Dither(0);
        return corpse;
    }

    private void Match(SpriteRenderer target, SpriteRenderer source, int order)
    {
        target.sortingLayerID = source.sortingLayerID;
        target.sortingOrder = source.sortingOrder + order;
        target.spriteSortPoint = source.spriteSortPoint;
        target.flipX = source.flipX;
        target.flipY = source.flipY;
        target.sprite = null;
    }

    public static void Spawn(PixelClip death, SpriteRenderer source)
    {
        if (death == null) return;
        PixelCorpse corpse = Take(source);
        if (corpse == null) return;
        corpse.still = false;
        corpse.animator.Play(death);
    }

    public static void SpawnStill(SpriteRenderer source, SpriteRenderer glow, SpriteRenderer legLayer)
    {
        PixelCorpse corpse = Take(source);
        if (corpse == null) return;
        corpse.still = true;
        corpse.body.sprite = source.sprite;
        corpse.emission.sprite = glow != null ? glow.sprite : null;
        corpse.legs.sprite = legLayer != null ? legLayer.sprite : null;
    }

    private void Update()
    {
        if (!still && !animator.Finished) return;
        holdTime += Time.deltaTime;
        float progress = (holdTime - Hold) / Fade;
        if (progress >= 1f)
        {
            PoolManager.Instance.Return(gameObject);
            return;
        }
        if (progress > 0f) Dither(Mathf.FloorToInt(progress * 16));
    }

    private void Dither(int step)
    {
        if (threshold == step) return;
        threshold = step;
        parameters.SetFloat(ThresholdProperty, step);
        body.SetPropertyBlock(parameters);
        emission.SetPropertyBlock(parameters);
        legs.SetPropertyBlock(parameters);
    }
}
