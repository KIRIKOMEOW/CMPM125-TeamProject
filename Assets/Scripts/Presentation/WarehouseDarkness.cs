using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class WarehouseDarkness : MonoBehaviour
{
    [Header("Surface Illumination")]
    [Range(0f, 1f)] public float enemyLightPenetration = 0.45f;
    [Range(0f, 0.5f)] public float wallLightPenetration = 0.08f;

    [Header("References")]
    public Transform player;
    public Camera gameCamera;
    public Transform environmentalLighting;
    public Shader darknessShader;

    [Header("Ambient Darkness")]
    [Range(0f, 1f)] public float darkness = 0.75f;
    public Color darknessColor = new Color(0.025f, 0.035f, 0.08f, 1f);
    public Vector2 warehouseSize = new Vector2(44f, 32f);

    [Header("Player Flashlight")]
    public bool flashlightEnabled = true;
    [Range(1f, 20f)] public float flashlightRange = 9f;
    [Range(15f, 150f)] public float flashlightAngle = 65f;
    [Range(0f, 1f)] public float flashlightStrength = 1f;
    [Range(0.5f, 5f)] public float playerGlowRadius = 1.8f;

    [Header("Environmental Lights")]
    [Range(0f, 5f)] public float environmentalLightStrength = 2.5f;
    [Range(0.5f, 2f)] public float environmentalLightRadius = 1f;

    [Header("Controls")]
    public KeyCode toggleKey = KeyCode.F;

    [Header("Flashlight Shadows")]
    public LayerMask flashlightBlockingLayers = (1 << 7) | (1 << 9) | (1 << 10);
    [Range(32, 256)] public int flashlightRayCount = 128;
    [Range(0.01f, 0.5f)] public float shadowSoftness = 0.08f;

    private const int MaxLights = 64;
    private const int MaxFlashlightRays = 256;
    private Material darknessMaterial;
    private Mesh darknessMesh;
    private GameObject darknessOverlay;
    private SpriteRenderer[] lightRenderers;
    private readonly Vector4[] lightPositions = new Vector4[MaxLights];
    private readonly Vector4[] lightData = new Vector4[MaxLights];
    private readonly Vector4[] flashlightDistances = new Vector4[MaxFlashlightRays / 4];
    private readonly RaycastHit2D[] rayHits = new RaycastHit2D[1];
    private Vector2 aimDirection = Vector2.right;

    private void Start()
    {
        FindReferences();
        if (player == null || gameCamera == null)
        {
            Debug.LogError("Warehouse Darkness: Missing player or camera.");
            enabled = false;
            return;
        }
        if (darknessShader == null)
            darknessShader = Shader.Find("NightShift/WarehouseDarkness");
        if (darknessShader == null || !darknessShader.isSupported)
        {
            Debug.LogError("Warehouse Darkness: Shader missing or unsupported.");
            enabled = false;
            return;
        }
        if (flashlightBlockingLayers.value == 0)
            flashlightBlockingLayers = LayerMask.GetMask("World", "Prop", "Enemy");
        darknessMaterial = new Material(darknessShader);
        CreateDarknessOverlay();
        RefreshEnvironmentalLights();
        UpdateAim();
        UpdateLighting();
    }

    private void FindReferences()
    {
        if (player == null)
        {
            GameObject kestrel = GameObject.Find("Kestrel");
            if (kestrel != null) player = kestrel.transform;
        }
        if (gameCamera == null) gameCamera = Camera.main;
        if (environmentalLighting == null)
        {
            GameObject root = GameObject.Find("Environmental Lighting");
            if (root != null) environmentalLighting = root.transform;
        }
    }

    private void CreateDarknessOverlay()
    {
        darknessOverlay = new GameObject("Runtime Darkness Overlay");
        darknessOverlay.transform.SetParent(transform, false);
        darknessOverlay.transform.position = Vector3.zero;
        darknessOverlay.transform.rotation = Quaternion.identity;
        float halfWidth = warehouseSize.x / 2f;
        float halfHeight = warehouseSize.y / 2f;
        darknessMesh = new Mesh { name = "Warehouse Darkness Mesh" };
        darknessMesh.vertices = new Vector3[]
        {
            new Vector3(-halfWidth, -halfHeight, 0f),
            new Vector3(halfWidth, -halfHeight, 0f),
            new Vector3(halfWidth, halfHeight, 0f),
            new Vector3(-halfWidth, halfHeight, 0f)
        };
        darknessMesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
        darknessMesh.RecalculateBounds();
        MeshFilter filter = darknessOverlay.AddComponent<MeshFilter>();
        filter.sharedMesh = darknessMesh;
        MeshRenderer renderer = darknessOverlay.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = darknessMaterial;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = 100;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    public void RefreshEnvironmentalLights()
    {
        lightRenderers = environmentalLighting == null
            ? new SpriteRenderer[0]
            : environmentalLighting.GetComponentsInChildren<SpriteRenderer>(true);
    }

    private void LateUpdate()
    {
        if (darknessMaterial == null || player == null || gameCamera == null) return;
        if (Time.timeScale > 0f)
        {
            if (Input.GetKeyDown(toggleKey)) flashlightEnabled = !flashlightEnabled;
            UpdateAim();
        }
        UpdateLighting();
    }

    private void UpdateAim()
    {
        Vector3 mousePosition = Input.mousePosition;
        mousePosition.z = Mathf.Abs(gameCamera.transform.position.z - player.position.z);
        Vector3 mouseWorld = gameCamera.ScreenToWorldPoint(mousePosition);
        Vector2 direction = mouseWorld - player.position;
        if (direction.sqrMagnitude > 0.001f) aimDirection = direction.normalized;
    }

    private void UpdateLighting()
    {
        darknessMaterial.SetColor("_DarkColor", darknessColor);
        darknessMaterial.SetFloat("_Darkness", darkness);
        darknessMaterial.SetVector("_PlayerPos", new Vector4(player.position.x, player.position.y, 0f, 0f));
        darknessMaterial.SetVector("_AimDirection", new Vector4(aimDirection.x, aimDirection.y, 0f, 0f));
        darknessMaterial.SetFloat("_FlashlightRange", Mathf.Max(0.01f, flashlightRange));
        darknessMaterial.SetFloat("_FlashlightAngle", Mathf.Clamp(flashlightAngle, 15f, 150f));
        darknessMaterial.SetFloat("_FlashlightStrength", flashlightStrength);
        darknessMaterial.SetFloat("_PlayerGlowRadius", playerGlowRadius);
        darknessMaterial.SetFloat("_FlashlightEnabled", flashlightEnabled ? 1f : 0f);
        UpdateFlashlightShadows();
        UpdateEnvironmentalLights();
    }

    private void UpdateFlashlightShadows()
    {
        if (!flashlightEnabled) return;
        int rayCount = Mathf.Clamp(flashlightRayCount, 32, MaxFlashlightRays);
        float range = Mathf.Max(0.01f, flashlightRange);
        float aimAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float halfAngle = Mathf.Clamp(flashlightAngle, 15f, 150f) * 0.5f;
        Vector2 origin = player.position;

        int enemyLayer = LayerMask.NameToLayer("Enemy");

        // Only solid colliders on the selected layers block light.
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(flashlightBlockingLayers);
        filter.useTriggers = false;
        for (int i = 0; i < rayCount; i++)
        {
            float t = i / (float)(rayCount - 1);
            float angle = (aimAngle + Mathf.Lerp(-halfAngle, halfAngle, t)) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            int hits = Physics2D.Raycast(origin, direction, filter, rayHits, range);
            float distance = range;
            if (hits > 0 && rayHits[0].collider != null)
            {
                RaycastHit2D hit = rayHits[0];
                bool isEnemy = hit.collider.gameObject.layer == enemyLayer;
                float penetration = isEnemy ? enemyLightPenetration : wallLightPenetration;
                // Reveal the front surface before fading into shadow.
                distance = Mathf.Min(hit.distance + penetration, range);
            }
            int group = i / 4;
            Vector4 packed = flashlightDistances[group];
            packed[i % 4] = distance;
            flashlightDistances[group] = packed;
        }
        darknessMaterial.SetInt("_FlashlightRayCount", rayCount);
        darknessMaterial.SetVectorArray("_FlashlightDistances", flashlightDistances);
        darknessMaterial.SetFloat("_ShadowSoftness", shadowSoftness);
    }

    private void UpdateEnvironmentalLights()
    {
        int count = 0;
        if (lightRenderers != null)
        {
            foreach (SpriteRenderer light in lightRenderers)
            {
                if (count >= MaxLights) break;
                if (light == null || !light.enabled || !light.gameObject.activeInHierarchy) continue;
                Bounds bounds = light.bounds;
                lightPositions[count] = new Vector4(bounds.center.x, bounds.center.y, 0f, 0f);
                lightData[count] = new Vector4(
                    bounds.extents.x * environmentalLightRadius,
                    bounds.extents.y * environmentalLightRadius,
                    Mathf.Clamp01(light.color.a * environmentalLightStrength), 0f);
                count++;
            }
        }
        darknessMaterial.SetInt("_LightCount", count);
        darknessMaterial.SetVectorArray("_LightPositions", lightPositions);
        darknessMaterial.SetVectorArray("_LightData", lightData);
    }

    private void OnEnable()
    {
        if (darknessOverlay != null) darknessOverlay.SetActive(true);
    }
    private void OnDisable()
    {
        if (darknessOverlay != null) darknessOverlay.SetActive(false);
    }
    private void OnDestroy()
    {
        if (darknessOverlay != null) Destroy(darknessOverlay);
        if (darknessMaterial != null) Destroy(darknessMaterial);
        if (darknessMesh != null) Destroy(darknessMesh);
    }
}
