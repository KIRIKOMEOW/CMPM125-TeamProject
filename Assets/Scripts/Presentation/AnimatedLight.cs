
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public class AnimatedLight : MonoBehaviour
{
    public enum LightMode
    {
        Steady,
        Pulse,
        Flicker,
        Blink
    }

    [Header("Animation")]
    public LightMode mode = LightMode.Pulse;

    [Header("Brightness")]
    [Range(0f, 1f)]
    public float minimumBrightness = 0.3f;

    [Range(0f, 1f)]
    public float maximumBrightness = 1f;

    [Header("Timing")]
    [Min(0.01f)]
    public float speed = 1f;

    public bool randomPhase = true;

    [Header("Flicker")]
    [Range(0f, 1f)]
    public float flickerChance = 0.15f;

    public bool normallyDark;

    private System.Random noise;
    private SpriteRenderer spriteRenderer;
    private Light2D light2D;
    private float initialIntensity;
    private Color zoneColor;
    private Color originalColor;

    private void OnEnable()
    {
        GameEvents.WaveStarted += OnWaveStarted;
        GameEvents.RunReset += RestoreZone;
    }

    private void OnWaveStarted(int wave, int total)
    {
        if (light2D != null)
            light2D.color = wave == total ? new Color32(236, 59, 76, 255) : zoneColor;
    }

    private void RestoreZone()
    {
        if (light2D != null) light2D.color = zoneColor;
    }

    private float phase;
    private float flickerTimer;
    private float flickerBrightness = 1f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
        light2D = GetComponent<Light2D>();
        if (light2D != null)
        {
            initialIntensity = light2D.intensity;
            zoneColor = light2D.color;
        }

        noise = new System.Random(Mathf.RoundToInt(transform.position.x * 107f + transform.position.y * 719f));
        phase = randomPhase
            ? (float)noise.NextDouble() * 10f
            : 0f;
    }

    private void Update()
    {
        float time = Time.time * speed + phase;
        float brightness = 1f;

        switch (mode)
        {
            case LightMode.Steady:
                brightness = maximumBrightness;
                break;

            case LightMode.Pulse:
                brightness = Mathf.Lerp(
                    minimumBrightness,
                    maximumBrightness,
                    (Mathf.Sin(time * Mathf.PI * 2f) + 1f) * 0.5f
                );
                break;

            case LightMode.Flicker:
                flickerTimer -= Time.deltaTime;

                if (flickerTimer <= 0f)
                {
                    bool irregular = noise.NextDouble() < flickerChance;
                    flickerBrightness = normallyDark
                        ? (irregular ? maximumBrightness : minimumBrightness)
                        : (irregular ? Mathf.Lerp(minimumBrightness, maximumBrightness, (float)noise.NextDouble()) : maximumBrightness);
                    flickerTimer = Mathf.Lerp(0.05f, 0.25f, (float)noise.NextDouble()) / speed;
                }

                brightness = flickerBrightness;
                break;

            case LightMode.Blink:
                brightness = Mathf.Repeat(time, 1f) < 0.5f
                    ? maximumBrightness
                    : minimumBrightness;
                break;
        }

        if (light2D != null)
        {
            light2D.intensity = initialIntensity * brightness;
            return;
        }
        if (spriteRenderer == null) return;
        Color color = originalColor;
        color.a = originalColor.a * brightness;
        spriteRenderer.color = color;
    }

    private void OnDisable()
    {
        GameEvents.WaveStarted -= OnWaveStarted;
        GameEvents.RunReset -= RestoreZone;
        RestoreZone();
        if (light2D != null) light2D.intensity = initialIntensity;
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
    }
}
