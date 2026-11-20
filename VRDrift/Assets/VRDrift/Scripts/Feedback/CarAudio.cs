using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(CarController), typeof(DriftDetector))]
public sealed class CarAudio : MonoBehaviour
{
    [SerializeField, InspectorName("Звук двигателя")] private AudioSource engine;
    [SerializeField, InspectorName("Звук шин")] private AudioSource tires;
    [SerializeField, Min(1f), InspectorName("Скорость максимального тона, км/ч")] private float maxSpeed = 80f;
    [SerializeField, Min(0f), InspectorName("Минимальный тон двигателя")] private float minPitch = 0.8f;
    [SerializeField, Min(0f), InspectorName("Максимальный тон двигателя")] private float maxPitch = 1.5f;
    [SerializeField, Range(0f, 1f), InspectorName("Громкость шин")] private float tireVolume = 0.5f;
    [SerializeField, Min(0f), InspectorName("Скорость изменения звука")] private float changeSpeed = 2f;

    private Rigidbody body;
    private CarController car;
    private DriftDetector drift;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        car = GetComponent<CarController>();
        drift = GetComponent<DriftDetector>();
        if (tires != null) tires.volume = 0f;
    }

    // плавно меняем тон двигателя и громкость шин
    private void Update()
    {
        float speed = body.linearVelocity.magnitude * 3.6f / Mathf.Max(1f, maxSpeed);
        float pitch = Mathf.Lerp(minPitch, maxPitch, speed * 0.7f + car.DrivingInput.y * 0.3f);
        float step = changeSpeed * Time.deltaTime;
        if (engine != null)
            engine.pitch = Mathf.MoveTowards(engine.pitch, pitch, step);
        if (tires != null)
            tires.volume = Mathf.MoveTowards(tires.volume, drift.IsDrifting ? tireVolume : 0f, step);
    }
}
