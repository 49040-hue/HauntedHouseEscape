using UnityEngine;

/// <summary>Spooky flickering lights.</summary>
[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    public float minIntensity = 0.2f;
    public float maxIntensity = 0.8f;
    public float speed = 6f;
    Light l;
    float seed;

    void Awake() { l = GetComponent<Light>(); seed = Random.value * 100f; }

    void Update()
    {
        l.intensity = Mathf.Lerp(minIntensity, maxIntensity, Mathf.PerlinNoise(Time.time * speed, seed));
    }
}
