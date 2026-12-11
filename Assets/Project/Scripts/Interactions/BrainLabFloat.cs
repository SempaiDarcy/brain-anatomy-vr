using UnityEngine;

/// <summary>Gentle idle motion for decorative objects: vertical bobbing and rotation around Y.</summary>
public sealed class BrainLabFloat : MonoBehaviour
{
    [SerializeField] float bobAmplitude = 0.03f;
    [SerializeField] float bobFrequency = 0.5f;
    [SerializeField] float spinDegreesPerSecond = 20f;

    Vector3 _baseLocalPosition;
    float _phase;

    public void Configure(float amplitude, float frequency, float spin)
    {
        bobAmplitude = amplitude;
        bobFrequency = frequency;
        spinDegreesPerSecond = spin;
    }

    void Start()
    {
        _baseLocalPosition = transform.localPosition;
        _phase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        if (bobAmplitude > 0f)
            transform.localPosition = _baseLocalPosition + Vector3.up * (Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f + _phase) * bobAmplitude);
        if (spinDegreesPerSecond != 0f)
            transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
