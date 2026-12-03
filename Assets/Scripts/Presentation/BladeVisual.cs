using UnityEngine;

[RequireComponent(typeof(Blade))]
public class BladeVisual : MonoBehaviour
{
    [Header("Feathers")]
    [SerializeField] private Transform spinner;
    [SerializeField] private Sprite flightSprite;
    [SerializeField] private Sprite plantedSprite;
    [SerializeField] private Sprite plantedEmissive;
    [SerializeField] private SpriteRenderer emissiveRenderer;
    [SerializeField] private GameObject plantedLight;
    [SerializeField] private TrailRenderer trail;
    [SerializeField, Min(0.02f)] private float downInterval = 0.055f;

    private Blade blade;
    private SpriteRenderer feather;
    private PixelVfx vfx;
    private float nextMote;
    private bool planted;
    private PixelAnimator animator;
    private float nextGlint;

    private void Awake()
    {
        blade = GetComponent<Blade>();
        if (spinner != null) feather = spinner.GetComponent<SpriteRenderer>();
        if (feather != null)
        {
            animator = gameObject.AddComponent<PixelAnimator>();
            animator.Bind(feather, emissiveRenderer);
        }
        vfx = FindAnyObjectByType<PixelVfx>();
        if (trail != null)
        {
            trail.startColor = new Color32(255, 217, 122, 220);
            trail.endColor = new Color32(194, 78, 34, 0);
        }
    }

    private void OnEnable()
    {
        ShowPose(false);
        nextMote = Time.time + downInterval;
        if (trail != null) trail.Clear();
    }

    private void ShowPose(bool resting)
    {
        planted = resting;
        animator?.Stop();
        if (resting) nextGlint = Time.time + 2f;
        Sprite sprite = resting ? plantedSprite : flightSprite;
        if (feather != null && sprite != null) feather.sprite = sprite;
        if (emissiveRenderer != null)
        {
            emissiveRenderer.sprite = resting ? plantedEmissive : flightSprite;
            emissiveRenderer.enabled = emissiveRenderer.sprite != null;
        }
        if (plantedLight != null) plantedLight.SetActive(resting);
        if (trail != null) trail.emitting = !resting;
    }

    private void LateUpdate()
    {
        if (blade.IsResting != planted) ShowPose(blade.IsResting);
        if (planted && animator != null && Time.deltaTime > 0f)
        {
            if (Time.time >= nextGlint)
            {
                nextGlint = Time.time + 2f;
                animator.Play("feather_planted_glint", restart: true);
            }
            else if (animator.Finished)
            {
                animator.Stop();
                feather.sprite = plantedSprite;
                if (emissiveRenderer != null) emissiveRenderer.sprite = plantedEmissive;
            }
        }
        Vector2 direction = blade.FlightDirection;
        if (spinner != null)
            spinner.rotation = planted ? Quaternion.identity : Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        if (planted || Time.deltaTime == 0f || Time.time < nextMote) return;
        nextMote = Time.time + downInterval;
        vfx?.FeatherDown(transform.position, direction);
    }
}
