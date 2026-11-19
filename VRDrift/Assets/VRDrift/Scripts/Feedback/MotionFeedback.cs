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
    private float yawRate;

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
        if (CanSend)
            SampleMotion();
        else
            ResetMotion();
    }

    // берём локальные ускорения и скорость поворота из физики кузова
    private void SampleMotion()
    {
        float dt = Time.fixedDeltaTime;
        float blend = 1f - Mathf.Exp(-dt / smoothing);
        Vector3 velocity = body.linearVelocity;
        Vector3 localAcceleration = transform.InverseTransformDirection((velocity - lastVelocity) / dt);
        lastVelocity = velocity;
        localAcceleration.y = Mathf.Clamp(localAcceleration.y, -20f, 20f);
        acceleration = Vector3.Lerp(acceleration, localAcceleration, blend);
        float localYawRate = transform.InverseTransformDirection(body.angularVelocity).y * Mathf.Rad2Deg;
        yawRate = Mathf.Lerp(yawRate, localYawRate, blend);

        Vector3 angles = transform.eulerAngles;
        float pitch = Mathf.DeltaAngle(0f, angles.x);
        float roll = Mathf.DeltaAngle(0f, angles.z);
        sender.Data.Set(pitch * intensity, roll * intensity,
            yawRate * intensity, acceleration.z * intensity, acceleration.x * intensity, acceleration.y * intensity);
    }

    // при паузе и потере управления отправляем нейтраль
    private void ResetMotion()
    {
        lastVelocity = body.linearVelocity;
        acceleration = Vector3.zero;
        yawRate = 0f;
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
