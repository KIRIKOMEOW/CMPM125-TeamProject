using UnityEngine;

public partial class PlayerController
{
    [Header("Hover")]
    [SerializeField, Min(1)] private int maxUltCharge = 6;
    [SerializeField, Min(1)] private int chargePerKill = 1;
    [SerializeField, Min(0.01f)] private float leapDuration = 0.2f;
    [SerializeField, Min(0.01f)] private float hoverDuration = 1.5f;
    [SerializeField, Min(0.01f)] private float landingDuration = 0.2f;
    [SerializeField, Min(0f)] private float hoverHeight = 0.6f;
    [SerializeField, Range(0.1f, 1f)] private float airborneShadowSize = 0.6f;
    [SerializeField, Min(1)] private int featherCount = 7;
    [SerializeField, Range(0f, 180f)] private float featherSpread = 70f;
    [SerializeField, Min(0f)] private float featherRange = 6f;

    private CharacterVisual visual;
    private bool enemiesExcluded;
    private LayerMask groundExclusions;
    private float hoverElapsed;
    private bool feathersReleased;

    public int UltCharge { get; private set; }
    public int MaxUltCharge => maxUltCharge;
    public bool IsHovering { get; private set; }

    private void ChargeFromKill(Vector2 position, EnemyType type)
        => AddUltCharge(chargePerKill);

    internal void AddUltCharge(int amount)
    {
        if (!isActiveAndEnabled || !IsPlaying || Health.IsDead || UltCharge >= maxUltCharge) return;
        UltCharge = Mathf.Min(maxUltCharge, UltCharge + amount);
        GameEvents.RaiseUltChargeChanged(UltCharge, maxUltCharge);
    }

    public bool TryHover()
    {
        if (!isActiveAndEnabled || !IsPlaying || GameManager.Instance.IsWaveClearing ||
            Health.IsDead || IsHovering || UltCharge < maxUltCharge ||
            PoolManager.Instance == null || bladePrefab == null || !bladePrefab.TryGetComponent<Blade>(out _))
            return false;

        IsHovering = true;
        UltCharge = 0;
        hoverElapsed = 0f;
        feathersReleased = false;
        if (knockbackRemaining > 0f)
        {
            knockbackRemaining = 0f;
            body.linearVelocity = Vector2.zero;
        }
        ExcludeEnemyCollision();
        visual?.BeginHover();
        GameEvents.RaiseUltChargeChanged(0, maxUltCharge);
        GameEvents.RaiseUltStateChanged(true);
        return true;
    }

    private void TickHover(float dt)
    {
        hoverElapsed += dt;
        float releaseAt = leapDuration + hoverDuration;
        float lift = Mathf.Clamp01(hoverElapsed / leapDuration);
        float descent = Mathf.Clamp01((hoverElapsed - releaseAt) / landingDuration);
        float elevation = lift * (1f - descent);
        if (hoverElapsed >= leapDuration && !feathersReleased) visual?.SetHoverCruise();
        visual?.SetHeightOffset(elevation * hoverHeight, Mathf.Lerp(1f, airborneShadowSize, elevation));
        if (!feathersReleased && hoverElapsed >= releaseAt)
        {
            feathersReleased = true;
            visual?.ReleaseHoverFeathers();
            GameEvents.RaiseUltReleased();
            LaunchHoverFan();
        }
        if (hoverElapsed >= releaseAt + landingDuration) EndHover();
    }

    private void LaunchHoverFan()
    {
        Vector2 origin = body.position;
        Vector2 aim = AimDirection;
        for (int i = 0; i < featherCount && IsHovering; i++)
        {
            float fraction = featherCount == 1 ? 0.5f : (float)i / (featherCount - 1);
            float angle = (fraction - 0.5f) * featherSpread;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * aim;
            GameObject instance = PoolManager.Instance.Get(bladePrefab, origin, Quaternion.identity);
            if (instance == null) continue;
            Blade blade = instance.GetComponent<Blade>();
            activeBlades.Add(blade);
            blade.Launch(this, direction, bladeDamage, bladeKnockback, featherRange, fromHover: true);
        }
    }

    private void ExcludeEnemyCollision()
    {
        if (enemiesExcluded) return;
        groundExclusions = body.excludeLayers;
        body.excludeLayers = groundExclusions | LayerMask.GetMask("Enemy");
        enemiesExcluded = true;
    }

    private void RestoreHoverCollision()
    {
        if (!enemiesExcluded) return;
        body.excludeLayers = groundExclusions;
        enemiesExcluded = false;
    }

    private void OnHoverWaveCleared(int wave) => EndHover();

    private void EndHover()
    {
        if (!IsHovering) return;
        IsHovering = false;
        RestoreHoverCollision();
        visual?.EndHover();
        GameEvents.RaiseUltStateChanged(false);
    }

    private void ResetHover()
    {
        EndHover();
        UltCharge = 0;
        GameEvents.RaiseUltChargeChanged(0, maxUltCharge);
    }
}
