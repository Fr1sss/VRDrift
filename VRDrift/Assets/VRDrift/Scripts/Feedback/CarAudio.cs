using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(DriftDetector))]
public sealed class CarAudio : MonoBehaviour
{
    [SerializeField, InspectorName("Звук двигателя")] private AudioSource engine;
    [SerializeField, InspectorName("Звук шин")] private AudioSource tires;
    private Rigidbody body;
    private DriftDetector drift;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        drift = GetComponent<DriftDetector>();
    }

    // скорость задаёт тон двигателя, занос включает скрип шин
    private void Update()
    {
        if (engine) engine.pitch = Mathf.Lerp(0.8f, 1.5f, body.linearVelocity.magnitude / 22f);
        if (tires) tires.volume = drift.IsDrifting ? 0.5f : 0f;
    }
}
