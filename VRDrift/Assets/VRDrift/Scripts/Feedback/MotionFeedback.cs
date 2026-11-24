using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CarController)), DefaultExecutionOrder(10)]
public sealed class MotionFeedback : MonoBehaviour
{
    [SerializeField, Range(0f, 1f), InspectorName("Интенсивность")] private float intensity = 0.25f;
    [SerializeField, Min(0.01f), InspectorName("Сглаживание, с")] private float smoothing = 0.05f;

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
    private readonly _4DOF.MotionTelemetrySender sender = new();
    private CarController car;
    private Rigidbody body;
    private Vector3 lastVelocity, acceleration;
    private Vector3 pose;

    private void Awake()
    {
        car = GetComponent<CarController>();
        body = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        ResetMotion();
        sender.Start();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.pauseStateChanged += OnEditorPause;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.pauseStateChanged -= OnEditorPause;
#endif
        ResetMotion();
        sender.Stop();
    }

    private bool CanSend => car.InputReady && Application.isFocused && Time.timeScale > 0f;

    private void Update()
    {
        if (!CanSend)
            ResetMotion();
    }

    private void FixedUpdate()
    {
        if (!CanSend)
        {
            ResetMotion();
            return;
        }

        // берём локальные ускорения и скорость поворота из физики кузова
        float dt = Time.fixedDeltaTime;
        float blend = 1f - Mathf.Exp(-dt / smoothing);
        Vector3 velocity = body.linearVelocity;
        Vector3 localAcceleration = transform.InverseTransformDirection((velocity - lastVelocity) / dt);
        lastVelocity = velocity;
        localAcceleration.y = Mathf.Clamp(localAcceleration.y, -20f, 20f);
        acceleration = Vector3.Lerp(acceleration, localAcceleration, blend);
        Vector3 localSpeed = transform.InverseTransformDirection(velocity);
        float slip = Mathf.Atan2(localSpeed.x, Mathf.Max(0.1f, Mathf.Abs(localSpeed.z))) * Mathf.Rad2Deg;
        Vector3 angles = transform.eulerAngles;
        float pitch = Mathf.DeltaAngle(0f, angles.x) * 0.6f - acceleration.z * (6.5f / 9.81f);
        float roll = Mathf.DeltaAngle(0f, angles.z) + acceleration.x * (7.5f / 9.81f);
        float yaw = -slip * 0.85f * Mathf.Clamp01(localSpeed.magnitude / 3f);
        float step = 70f * dt;
        pose.x = Mathf.MoveTowards(pose.x, Mathf.Clamp(pitch * intensity, -13f, 13f), step);
        pose.y = Mathf.MoveTowards(pose.y, Mathf.Clamp(yaw * intensity, -16f, 16f), step);
        pose.z = Mathf.MoveTowards(pose.z, Mathf.Clamp(roll * intensity, -13f, 13f), step);

        // формат Downhill: тангаж, рыскание, крен, затем мировая скорость XYZ
        Vector3 speed = velocity * intensity;
        sender.Data.Set(pose.x, pose.y, pose.z, speed.x, speed.y, speed.z);
    }

    // при паузе и потере управления отправляем нейтраль
    private void ResetMotion()
    {
        lastVelocity = body.linearVelocity;
        acceleration = Vector3.zero;
        pose = Vector3.zero;
        sender.Data.Reset();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
            ResetMotion();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            ResetMotion();
    }

#if UNITY_EDITOR
    private void OnEditorPause(UnityEditor.PauseState state) => ResetMotion();
#endif
#endif
}
