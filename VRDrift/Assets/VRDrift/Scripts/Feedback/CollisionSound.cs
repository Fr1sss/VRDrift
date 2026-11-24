using UnityEngine;

public sealed class CollisionSound : MonoBehaviour
{
    [SerializeField, InspectorName("Звук удара")] private AudioSource impact;

    // проигрываем звук при ударе от заданной скорости
    private void OnCollisionEnter(Collision collision)
    {
        if (impact != null && collision.relativeVelocity.magnitude >= 2f)
            impact.Play();
    }
}
