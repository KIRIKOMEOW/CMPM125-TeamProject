using UnityEngine;

// Controllers select a clip first, then a single clock presents all of its layers.
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class PixelAnimator : MonoBehaviour, IPoolable
{
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer emission;
    [SerializeField] private SpriteRenderer legs;
    [SerializeField] private string automaticClip;
    [SerializeField] private bool varyRackRate;

    private SpriteRenderer silhouette;
    private float remainder;
    private int changedAt;
    private float speed = 1f;
    private bool reverse;
    public int FrameIndex { get; private set; }
    public PixelClip Clip { get; private set; }
    public bool Finished { get; private set; }

    private void OnEnable() => OnSpawn();

    public void Bind(SpriteRenderer bodyLayer, SpriteRenderer emissionLayer, SpriteRenderer legLayer = null, SpriteRenderer outline = null)
    {
        body = bodyLayer;
        emission = emissionLayer;
        legs = legLayer;
        silhouette = outline;
    }

    public void OnSpawn()
    {
        Stop();
        if (string.IsNullOrEmpty(automaticClip)) return;
        // Vary independent rack clocks without consuming gameplay's random sequence.
        float localSpeed = varyRackRate ? Mathf.Lerp(2f, 4f,
            Mathf.Repeat(Mathf.Sin(transform.position.x * 35.17f + transform.position.y * 17.71f) * 4375.83f, 1f)) / 3f : 1f;
        Play(automaticClip, localSpeed);
    }

    public void OnDespawn() => Stop();

    public void Stop()
    {
        Clip = null;
        FrameIndex = 0;
        Finished = false;
        remainder = 0f;
    }

    public void Play(string id, float rate = 1f, bool backwards = false, bool restart = false)
    {
        Play(PixelAnimationLibrary.Instance?.Find(id), rate, backwards, restart);
    }

    public void Play(PixelClip clip, float rate = 1f, bool backwards = false, bool restart = false)
    {
        if (clip == null) return;
        speed = Mathf.Max(0f, rate);
        reverse = backwards;
        if (Clip == clip && !restart) return;
        Clip = clip;
        FrameIndex = backwards && !clip.loop ? clip.Count - 1 : 0;
        remainder = 0f;
        Finished = false;
        changedAt = Time.frameCount;
        ShowFrame();
    }

    private void LateUpdate()
    {
        if (Clip == null || Finished || Time.frameCount == changedAt) return;
        remainder += Time.deltaTime * Clip.fps * speed;
        int steps = Mathf.FloorToInt(remainder);
        if (steps == 0) return;
        remainder -= steps;
        int count = Clip.Count;
        if (Clip.loop)
        {
            int delta = steps % count;
            FrameIndex = (FrameIndex + (reverse ? count - delta : delta)) % count;
        }
        else
        {
            int next = FrameIndex + (reverse ? -steps : steps);
            Finished = next < 0 || next >= count;
            FrameIndex = Mathf.Clamp(next, 0, count - 1);
        }
        ShowFrame();
    }

    private void ShowFrame()
    {
        if (body != null) body.sprite = Clip.frames[FrameIndex];
        if (silhouette != null) silhouette.sprite = Clip.frames[FrameIndex];
        if (emission != null) emission.sprite = Clip.emissive[FrameIndex];
        if (legs != null) legs.sprite = Clip.legs.Length > 0 ? Clip.legs[FrameIndex] : null;
    }
}
