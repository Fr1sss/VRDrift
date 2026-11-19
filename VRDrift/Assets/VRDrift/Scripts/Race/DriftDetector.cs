using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CarController), typeof(Rigidbody))]
public sealed class DriftDetector : MonoBehaviour
{
    [SerializeField, Min(0f)] private float minDriftSpeed = 20f;
    [SerializeField, Range(0f, 90f)] private float minDriftAngle = 10f;
    [SerializeField, Range(0f, 90f)] private float maxDriftAngle = 45f;

    private Rigidbody body;
    private CarController car;

    public float DriftAngle { get; private set; }
    public bool IsDrifting { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        car = GetComponent<CarController>();
    }

    private void OnDisable()
    {
        DriftAngle = 0f;
        IsDrifting = false;
    }

    // сравниваем направление кузова и движения в горизонтальной плоскости
    private void FixedUpdate()
    {
        if (!car.isActiveAndEnabled)
        {
            DriftAngle = 0f;
            IsDrifting = false;
            return;
        }

        Vector3 velocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        Vector3 heading = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        DriftAngle = Vector3.Angle(heading, velocity);
        IsDrifting = velocity.magnitude * 3.6f >= minDriftSpeed
            && Vector3.Dot(heading, velocity) > 0f
            && DriftAngle >= minDriftAngle && DriftAngle <= maxDriftAngle
            && car.AreWheelsGrounded;
    }
}
