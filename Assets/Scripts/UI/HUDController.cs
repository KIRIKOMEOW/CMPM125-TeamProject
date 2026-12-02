using UnityEngine;
using UnityEngine.UI;

// Read-only HUD: every value comes from GameEvents, nothing here changes game state.
public class HUDController : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Text healthText;

    [Header("Blades")]
    [SerializeField] private Image[] bladeIcons = new Image[0];
    [SerializeField] private Color bladeReadyColor = Color.white;
    [SerializeField] private Color bladeOutColor = new Color(1f, 1f, 1f, 0.15f);
    [SerializeField] private Image recallFill;
    [SerializeField] private Text recallText;
    [SerializeField] private Color recallReadyColor = new Color(1f, 0.63f, 0.24f);
    [SerializeField] private Color recallCoolingColor = new Color(0.45f, 0.5f, 0.65f);

    [Header("Night Progress")]
    [SerializeField] private Image[] wavePips = new Image[0];
    [SerializeField] private Sprite pipDone;
    [SerializeField] private Sprite pipCurrent;
    [SerializeField] private Sprite pipTodo;
    [SerializeField] private Text waveText;
    [SerializeField] private Text timerText;

    [Header("Counters")]
    [SerializeField] private Text enemiesText;
    [SerializeField] private Text coinsText;

    [Header("Banner")]
    [SerializeField] private CanvasGroup bannerGroup;
    [SerializeField] private Text bannerText;
    [SerializeField] private float bannerDuration = 1.6f;

    [Header("Hurt Overlay")]
    [SerializeField] private Image hurtOverlay;
    [SerializeField] private float hurtFadeTime = 0.45f;

    private RectTransform bossPanel;
    private Image bossFill;
    private Text bossTitle, bossPhase, bossValue;
    private BruteAI displayedBoss;
    private float nextBossSearch;

    private float bannerUntil;
    private float hurtAlpha;
    private int currentWave;
    private int clearedWave;
    private float recallRemaining;
    private float recallTotal = 1f;

    private void OnEnable()
    {
        GameEvents.PlayerHealthChanged += OnHealthChanged;
        GameEvents.BladesChanged += OnBladesChanged;
        GameEvents.RecallCooldownChanged += OnRecallChanged;
        GameEvents.CoinsChanged += OnCoinsChanged;
        GameEvents.WaveStarted += OnWaveStarted;
        GameEvents.WaveCleared += OnWaveCleared;
        GameEvents.EnemiesRemainingChanged += OnEnemiesChanged;
        GameEvents.WaveTimerChanged += OnTimerChanged;
        GameEvents.PlayerHit += OnPlayerHit;
        GameEvents.RunReset += OnRunReset;
        Loc.Changed += RefreshText;

        // The HUD is hidden in menus, so pull a fresh snapshot whenever it reappears.
        if (GameManager.Instance != null)
        {
            currentWave = GameManager.Instance.CurrentWave;
            OnCoinsChanged(GameManager.Instance.Coins);
            if (GameManager.Instance.Player != null)
                GameManager.Instance.Player.PublishStatus();
        }
        RefreshPips();
        RefreshText();
        nextBossSearch = 0f;
        RefreshBossPanel();
    }

    private void OnDisable()
    {
        GameEvents.PlayerHealthChanged -= OnHealthChanged;
        GameEvents.BladesChanged -= OnBladesChanged;
        GameEvents.RecallCooldownChanged -= OnRecallChanged;
        GameEvents.CoinsChanged -= OnCoinsChanged;
        GameEvents.WaveStarted -= OnWaveStarted;
        GameEvents.WaveCleared -= OnWaveCleared;
        GameEvents.EnemiesRemainingChanged -= OnEnemiesChanged;
        GameEvents.WaveTimerChanged -= OnTimerChanged;
        GameEvents.PlayerHit -= OnPlayerHit;
        GameEvents.RunReset -= OnRunReset;
        Loc.Changed -= RefreshText;
        hurtAlpha = 0f;
        ApplyHurtAlpha();
    }

    private void Update()
    {
        RefreshBossPanel();
        // Unscaled so the banner, red edge and pip pulse still animate during hit stop.
        if (bannerGroup != null && bannerGroup.alpha > 0f)
            bannerGroup.alpha = Mathf.Clamp01((bannerUntil - Time.unscaledTime) / 0.4f);

        if (hurtAlpha > 0f)
        {
            hurtAlpha = Mathf.Max(0f, hurtAlpha - Time.unscaledDeltaTime / Mathf.Max(0.01f, hurtFadeTime));
            ApplyHurtAlpha();
        }

        int index = currentWave - 1;
        if (index >= 0 && index < wavePips.Length && wavePips[index] != null && clearedWave < currentWave)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
            wavePips[index].color = new Color(1f, 1f, 1f, pulse);
        }
    }

    private void RefreshBossPanel()
    {
        bool playing = GameManager.Instance != null &&
            GameManager.Instance.State == GameState.Playing &&
            GameManager.Instance.CurrentWave == GameManager.TotalWaves;
        if (playing && (displayedBoss == null || !displayedBoss.isActiveAndEnabled ||
            !displayedBoss.IsBoss || displayedBoss.Health == null || displayedBoss.Health.IsDead))
        {
            displayedBoss = null;
            if (Time.unscaledTime >= nextBossSearch)
            {
                nextBossSearch = Time.unscaledTime + 0.2f;
                foreach (BruteAI brute in FindObjectsByType<BruteAI>(FindObjectsSortMode.None))
                    if (brute.IsBoss && brute.Health != null && !brute.Health.IsDead)
                    {
                        displayedBoss = brute;
                        break;
                    }
            }
        }

        bool show = playing && displayedBoss != null;
        if (!show)
        {
            if (bossPanel != null) bossPanel.gameObject.SetActive(false);
            if (!playing) displayedBoss = null;
            return;
        }

        if (bossPanel == null) BuildBossPanel();
        bossPanel.gameObject.SetActive(true);
        int hp = displayedBoss.Health.CurrentHP;
        int max = displayedBoss.Health.MaxHP;
        float fraction = max > 0 ? Mathf.Clamp01((float)hp / max) : 0f;
        int phase = fraction <= 0.25f ? 3 : fraction <= 0.6f ? 2 : 1;
        bossFill.fillAmount = fraction;
        bossFill.color = new Color32(220, 56, 70, 255);
        bossTitle.font = bossPhase.font = bossValue.font = Loc.Font;
        bool chinese = Loc.Current == Language.Chinese;
        bossTitle.text = chinese ? "安保监察者" : "SECURITY OVERSEER";
        bossPhase.text = chinese ? $"阶段 {phase}/3" : $"PHASE {phase}/3";
        bossValue.text = $"{hp}/{max}";
    }

    private void BuildBossPanel()
    {
        // Reuse the actual HUD artwork, not a separate GUI skin.
        Image status = transform.Find("Status")?.GetComponent<Image>();
        Image hpBackground = healthFill != null ? healthFill.transform.parent.GetComponent<Image>() : null;
        Image panel = BossImage(transform, "Boss HUD", status != null ? status.sprite : null,
            status != null ? status.color : new Color32(20, 18, 32, 240),
            new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(300f, 44f));
        bossPanel = panel.rectTransform;
        if (status != null) panel.type = status.type;

        Color accent = new Color32(255, 160, 60, 255);
        Color text = new Color32(230, 234, 245, 255);
        bossTitle = BossText(bossPanel, "Boss Name", new Vector2(-42f, 12f),
            new Vector2(202f, 13f), 10, accent, TextAnchor.MiddleLeft);
        bossPhase = BossText(bossPanel, "Phase", new Vector2(105f, 12f),
            new Vector2(80f, 13f), 8, new Color32(150, 160, 190, 255), TextAnchor.MiddleRight);

        Image track = BossImage(bossPanel, "HP Bar", hpBackground != null ? hpBackground.sprite : null,
            hpBackground != null ? hpBackground.color : new Color32(32, 24, 42, 255),
            new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(284f, 12f));
        if (hpBackground != null) track.type = hpBackground.type;
        bossFill = BossImage(track.rectTransform, "Fill", healthFill != null ? healthFill.sprite : null,
            new Color32(220, 56, 70, 255), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(280f, 8f));
        bossFill.type = Image.Type.Filled;
        bossFill.fillMethod = Image.FillMethod.Horizontal;
        bossFill.fillOrigin = 0;

        // Mark the phase thresholds on the same health scale.
        foreach (float threshold in new[] { 0.25f, 0.6f })
            BossImage(track.rectTransform, "Phase Threshold", null, new Color32(20, 18, 32, 255),
                new Vector2(0.5f, 0.5f), new Vector2((threshold - 0.5f) * 280f, 0f), new Vector2(1f, 8f));
        bossValue = BossText(bossPanel, "HP Value", new Vector2(0f, -15f),
            new Vector2(284f, 10f), 8, text, TextAnchor.MiddleCenter);
    }

    private static RectTransform BossRect(Transform parent, string name, Vector2 anchor,
        Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, anchor.y == 0f ? 0f : 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Image BossImage(Transform parent, string name, Sprite sprite, Color color,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        Image image = BossRect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text BossText(Transform parent, string name, Vector2 position, Vector2 size,
        int fontSize, Color color, TextAnchor alignment)
    {
        Text label = BossRect(parent, name, new Vector2(0.5f, 0.5f), position, size)
            .gameObject.AddComponent<Text>();
        label.font = Loc.Font;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = alignment;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 5;
        label.resizeTextMaxSize = fontSize;
        label.raycastTarget = false;
        Outline outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.08f, 0.07f, 0.12f, 1f);
        outline.effectDistance = new Vector2(1f, -1f);
        return label;
    }

    private void OnHealthChanged(int current, int max)
    {
        if (healthFill != null)
            healthFill.fillAmount = max > 0 ? (float)current / max : 0f;
        if (healthText != null)
            healthText.text = $"{current}/{max}";
    }

    private void OnBladesChanged(int inHand, int max)
    {
        for (int i = 0; i < bladeIcons.Length; i++)
        {
            if (bladeIcons[i] == null)
                continue;
            bladeIcons[i].enabled = i < max;
            bladeIcons[i].color = i < inHand ? bladeReadyColor : bladeOutColor;
        }
    }

    private void OnRecallChanged(float remaining, float total)
    {
        recallRemaining = remaining;
        recallTotal = total;
        if (recallFill != null)
        {
            recallFill.fillAmount = total > 0f ? 1f - remaining / total : 1f;
            recallFill.color = remaining > 0f ? recallCoolingColor : recallReadyColor;
        }
        RefreshRecallText();
    }

    private void OnCoinsChanged(int total)
    {
        if (coinsText != null)
            coinsText.text = total.ToString();
    }

    private void OnWaveStarted(int wave, int totalWaves)
    {
        currentWave = wave;
        clearedWave = wave - 1;
        RefreshPips();
        RefreshText();
        ShowBanner(wave == totalWaves ? Loc.Get("hud.banner.final") : Loc.Format("hud.banner.wave", wave));
    }

    private void OnWaveCleared(int wave)
    {
        clearedWave = wave;
        RefreshPips();
        ShowBanner(Loc.Get(wave >= GameManager.TotalWaves ? "hud.banner.dawn" : "hud.banner.cleared"));
    }

    private void OnRunReset()
    {
        displayedBoss = null;
        nextBossSearch = 0f;
        if (bossPanel != null) bossPanel.gameObject.SetActive(false);
        currentWave = 0;
        clearedWave = 0;
        RefreshPips();
        RefreshText();
    }

    private void OnEnemiesChanged(int count)
    {
        if (enemiesText != null)
            enemiesText.text = count.ToString();
    }

    private void OnTimerChanged(float seconds)
    {
        if (timerText == null)
            return;
        int total = Mathf.FloorToInt(seconds);
        timerText.text = $"{total / 60}:{total % 60:00}";
    }

    private void OnPlayerHit(Vector2 position)
    {
        hurtAlpha = 1f;
        ApplyHurtAlpha();
    }

    private void RefreshPips()
    {
        for (int i = 0; i < wavePips.Length; i++)
        {
            if (wavePips[i] == null)
                continue;
            int wave = i + 1;
            wavePips[i].sprite = wave <= clearedWave ? pipDone : wave == currentWave ? pipCurrent : pipTodo;
            wavePips[i].color = Color.white;
        }
    }

    private void RefreshText()
    {
        if (waveText != null)
            waveText.text = Loc.Format("hud.wave", Mathf.Max(1, currentWave));
        RefreshRecallText();
    }

    private void RefreshRecallText()
    {
        if (recallText != null)
            recallText.text = recallRemaining > 0f ? Loc.Format("hud.recall.cd", recallRemaining) : Loc.Get("hud.recall.ready");
    }

    private void ShowBanner(string message)
    {
        if (bannerText != null)
        {
            bannerText.font = Loc.Font;
            bannerText.text = message;
        }
        if (bannerGroup != null)
            bannerGroup.alpha = 1f;
        bannerUntil = Time.unscaledTime + bannerDuration;
    }

    private void ApplyHurtAlpha()
    {
        if (hurtOverlay == null)
            return;
        Color color = hurtOverlay.color;
        color.a = hurtAlpha * 0.6f;
        hurtOverlay.color = color;
        hurtOverlay.enabled = hurtAlpha > 0f;
    }
}
