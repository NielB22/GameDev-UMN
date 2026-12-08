using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class MenuFlickerLight : MonoBehaviour
{
    [Header("Pola Kedip")]
    public float minIntensity = 0.1f;
    public float maxIntensity = 1.5f;
    public float minInterval = 0.04f;
    public float maxInterval = 0.25f;

    [Header("Jeda Stabil (lampu normal sebentar)")]
    public bool useStablePause = true;
    public float minStableTime = 1.5f;
    public float maxStableTime = 5f;
    public float burstDuration = 1.5f;   // lama satu rangkaian kedipan

    [Header("Opsional: bohlam emissive")]
    public Renderer bulbRenderer;
    public Color emissionColor = new Color(1f, 0.85f, 0.5f);

    private Light lamp;
    private float normalIntensity;

    void Awake()
    {
        lamp = GetComponent<Light>();
        normalIntensity = lamp.intensity;

        if (bulbRenderer != null)
            bulbRenderer.material.EnableKeyword("_EMISSION");
    }

    void OnEnable()
    {
        StartCoroutine(FlickerLoop());
    }

    IEnumerator FlickerLoop()
    {
        while (true)
        {
            // Fase kedip
            float elapsed = 0f;
            float duration = useStablePause ? burstDuration : float.MaxValue;

            while (elapsed < duration)
            {
                SetLight(Random.Range(minIntensity, maxIntensity));

                // sesekali mati total biar lebih seram
                if (Random.value < 0.2f) SetLight(0f);

                float wait = Random.Range(minInterval, maxInterval);
                elapsed += wait;
                yield return new WaitForSeconds(wait);
            }

            // Fase stabil
            SetLight(normalIntensity);
            yield return new WaitForSeconds(Random.Range(minStableTime, maxStableTime));
        }
    }

    void SetLight(float intensity)
    {
        lamp.intensity = intensity;

        if (bulbRenderer != null)
        {
            float t = normalIntensity > 0f ? intensity / normalIntensity : 0f;
            bulbRenderer.material.SetColor("_EmissionColor", emissionColor * t * 2f);
        }
    }
}