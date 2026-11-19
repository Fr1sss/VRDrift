using UnityEngine;

public sealed class CollisionSound : MonoBehaviour
{
    [SerializeField, InspectorName("Звук удара")] private AudioSource impact;
    [SerializeField, Min(0f), InspectorName("Минимальная скорость удара, м/с")] private float minSpeed = 2f;

    // проигрываем звук при ударе от заданной скорости
    private void OnCollisionEnter(Collision collision)
    {
        if (impact != null && collision.relativeVelocity.magnitude >= minSpeed)
            impact.Play();
    }
}
