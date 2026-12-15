using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(DriftDetector))]
public sealed class CarAudio : MonoBehaviour
{
    [SerializeField, InspectorLabel("Звук двигателя")] private AudioSource engine;
    [SerializeField, InspectorLabel("Звук шин")] private AudioSource tires;
    [SerializeField, InspectorLabel("Звук удара")] private AudioSource impact;
    [SerializeField, InspectorLabel("Кузов")] private Rigidbody body;
    [SerializeField, InspectorLabel("Определение заноса")] private DriftDetector drift;

    // скорость задаёт тон двигателя, занос включает скрип шин
    private void Update()
    {
        if (engine) engine.pitch = Mathf.Lerp(0.8f, 1.5f, body.linearVelocity.magnitude / 22f);
        if (tires) tires.volume = drift.IsDrifting ? 0.5f : 0f;
    }

    // озвучиваем столкновения с относительной скоростью от 2 м/с
    private void OnCollisionEnter(Collision collision)
    {
        if (impact && collision.relativeVelocity.sqrMagnitude >= 4f) impact.Play(); // сравниваем квадраты скоростей
    }
}
