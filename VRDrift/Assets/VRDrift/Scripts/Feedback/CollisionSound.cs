using UnityEngine;

public sealed class CollisionSound : MonoBehaviour
{
    [SerializeField, InspectorLabel("Звук удара")] private AudioSource impact;

    // проигрываем звук при ударе от заданной скорости
    private void OnCollisionEnter(Collision collision)
    {
        if (impact && collision.relativeVelocity.sqrMagnitude >= 4f)
            impact.Play();
    }
}
