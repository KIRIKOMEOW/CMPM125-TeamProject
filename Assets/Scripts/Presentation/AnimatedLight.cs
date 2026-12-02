
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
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

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private float phase;
    private float flickerTimer;
    private float flickerBrightness = 1f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;

        phase = randomPhase
            ? Random.Range(0f, 10f)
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
                    flickerBrightness =
                        Random.value < flickerChance
                        ? Random.Range(
                            minimumBrightness,
                            maximumBrightness
                        )
                        : maximumBrightness;

                    flickerTimer =
                        Random.Range(0.05f, 0.25f) / speed;
                }

                brightness = flickerBrightness;
                break;

            case LightMode.Blink:
                brightness = Mathf.Repeat(time, 1f) < 0.5f
                    ? maximumBrightness
                    : minimumBrightness;
                break;
        }

        Color color = originalColor;
        color.a = originalColor.a * brightness;
        spriteRenderer.color = color;
    }

    private void OnDisable()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }
}
