using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CarController), typeof(Rigidbody))]
public sealed class DriftDetector : MonoBehaviour
{
    [SerializeField, Range(0f, 45f), InspectorName("Угол начала заноса, °")] private float minDriftAngle = 4f;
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

    // угол между движением и носом машины; задний ход и разворот не дают очков
    private void FixedUpdate()
    {
        Vector3 local = transform.InverseTransformDirection(body.linearVelocity);
        var motion = new Vector2(local.x, local.z);
        DriftAngle = car.isActiveAndEnabled ? Vector2.Angle(Vector2.up, motion) : 0f;
        IsDrifting = car.isActiveAndEnabled && car.AreWheelsGrounded && motion.magnitude * 3.6f >= 8f
            && DriftAngle >= minDriftAngle && DriftAngle <= 45f;
    }
}
