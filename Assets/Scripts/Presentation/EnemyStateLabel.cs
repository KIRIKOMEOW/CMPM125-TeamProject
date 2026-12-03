using UnityEngine;

// F2 exposes AI state without changing the state machine's diagnostic identifiers.
public class EnemyStateLabel : MonoBehaviour
{
    [SerializeField] private TextMesh label;

    private GuardBotAI guard;
    private BruteAI brute;
    private SpriteRenderer body;
    private MeshRenderer textRenderer;
    private string shownState;
    private Language shownLanguage;

    private void Awake()
    {
        guard = GetComponentInParent<GuardBotAI>();
        brute = GetComponentInParent<BruteAI>();
        EnemyBase enemy = guard != null ? (EnemyBase)guard : brute;
        if (enemy != null) body = enemy.transform.Find("Body")?.GetComponent<SpriteRenderer>();
        if (label == null) return;
        label.fontSize = 12;
        // A legacy TextMesh uses one tenth of a world unit per characterSize and font pixel.
        label.characterSize = 10f / 48f;
        label.richText = false;
        textRenderer = label.GetComponent<MeshRenderer>();
        if (textRenderer != null) textRenderer.enabled = false;
    }

    private void OnEnable()
    {
        DebugOverlay.EnabledChanged += Show;
        Show(DebugOverlay.Enabled);
    }

    private void OnDisable()
    {
        DebugOverlay.EnabledChanged -= Show;
        Show(false);
    }

    private void Show(bool enabled)
    {
        if (textRenderer != null) textRenderer.enabled = enabled;
        shownState = null;
    }

    private void LateUpdate()
    {
        if (!DebugOverlay.Enabled || label == null) return;
        string state = guard != null ? guard.CurrentStateName : brute != null ? brute.CurrentStateName : null;
        if (state == null) return;
        Language language = Loc.Current;
        if (state != shownState || language != shownLanguage)
        {
            Font font = Loc.GetFont(language);
            if (label.font != font || (textRenderer != null && textRenderer.sharedMaterial != font.material))
            {
                label.font = font;
                if (textRenderer != null) textRenderer.sharedMaterial = font.material;
            }
            label.text = Loc.Get("debug.ai." + state, language);
            shownState = state;
            shownLanguage = language;
        }
        label.color = guard == null ? new Color32(255,143,128,255) :
            guard.HasLineOfSight ? new Color32(79,208,138,255) : new Color32(255,217,122,255);
        if (body != null)
        {
            Vector3 position = label.transform.position;
            position.x = Mathf.Round(body.bounds.center.x * 48f) / 48f;
            position.y = (Mathf.Ceil(body.bounds.max.y * 48f) + 1f) / 48f;
            label.transform.position = position;
        }
        label.transform.rotation = Quaternion.identity;
    }
}
