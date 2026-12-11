using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Flashlight on/off (F key) with a battery that drains while on.</summary>
public class FlashlightController : MonoBehaviour
{
    public Light spot;
    public float maxBattery = 100f;
    public float drainPerSecond = 0.6f;
    public float baseIntensity = 3f;

    public float Battery { get; private set; }
    bool isOn = true;
    InputAction toggle;

    void Awake()
    {
        Battery = maxBattery;
        toggle = new InputAction("Flashlight", InputActionType.Button, "<Keyboard>/f");
    }

    void OnEnable() { toggle.Enable(); }
    void OnDisable() { toggle.Disable(); }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        if (toggle.WasPressedThisFrame())
        {
            if (Battery > 0f) isOn = !isOn;
            else UIManager.Instance.ShowMessage("Battery is dead! Find a battery.", 2.5f);
        }

        if (isOn)
        {
            Battery = Mathf.Max(0f, Battery - drainPerSecond * Time.deltaTime);
            if (Battery <= 0f)
            {
                isOn = false;
                UIManager.Instance.ShowMessage("Flashlight battery is dead!", 3f);
            }
        }

        spot.enabled = isOn;
        float intensity = baseIntensity;
        if (isOn && Battery < 15f) intensity *= Random.Range(0.3f, 1f); // low battery flicker
        spot.intensity = intensity;

        UIManager.Instance.UpdateBattery(Battery / maxBattery);
    }

    public void AddBattery(float amount)
    {
        Battery = Mathf.Min(maxBattery, Battery + amount);
        isOn = true;
    }
}
