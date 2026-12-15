using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CarController), typeof(Rigidbody))]
public sealed class DriftDetector : MonoBehaviour
{
    [SerializeField, InspectorLabel("Кузов")] private Rigidbody body;
    [SerializeField, InspectorLabel("Управление машиной")] private CarController car;
    public float DriftAngle { get; private set; }
    public bool IsDrifting => DriftAngle > 0f;

    // сбрасываем признак заноса при отключении компонента
    private void OnDisable() => DriftAngle = 0f;

    // считаем боковой угол только при движении вперёд по земле
    private void FixedUpdate()
    {
        Vector3 local = transform.InverseTransformDirection(body.linearVelocity); // ось X направлена вбок, Z — вперёд
        float angle = Mathf.Atan2(Mathf.Abs(local.x), local.z) * Mathf.Rad2Deg;
        // учитываем занос от 4° до 45° при продольной скорости от 8 км/ч
        DriftAngle = car.isActiveAndEnabled && car.AreWheelsGrounded && local.z >= 8f / 3.6f
            && angle >= 4f && angle <= 45f ? angle : 0f;
    }
}
