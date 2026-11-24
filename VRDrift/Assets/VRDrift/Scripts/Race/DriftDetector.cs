using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CarController), typeof(Rigidbody))]
public sealed class DriftDetector : MonoBehaviour
{
    private Rigidbody body;
    private CarController car;
    public float DriftAngle { get; private set; }
    public bool IsDrifting => DriftAngle > 0f;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        car = GetComponent<CarController>();
    }

    private void OnDisable() => DriftAngle = 0f;

    // считаем боковой угол только при движении вперёд по земле
    private void FixedUpdate()
    {
        Vector3 local = transform.InverseTransformDirection(body.linearVelocity);
        float angle = Mathf.Atan2(Mathf.Abs(local.x), local.z) * Mathf.Rad2Deg;
        DriftAngle = car.isActiveAndEnabled && car.AreWheelsGrounded && local.z >= 8f / 3.6f
            && angle >= 4f && angle <= 45f ? angle : 0f;
    }
}
