using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Light2D))]
public class FlashlightSwitch : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.F;
    private Light2D beam;

    private void Awake() => beam = GetComponent<Light2D>();

    private void Update()
    {
        if (Time.timeScale > 0f && Input.GetKeyDown(toggleKey)) Toggle();
    }

    public void Toggle() => beam.enabled = !beam.enabled;
}
