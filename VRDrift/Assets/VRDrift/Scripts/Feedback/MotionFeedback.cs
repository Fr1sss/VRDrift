using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CarController)), DefaultExecutionOrder(10)]
public sealed class MotionFeedback : MonoBehaviour
{
    [SerializeField, Range(0f, 1f), InspectorName("Интенсивность")] private float intensity = 0.25f;
    [SerializeField, Min(0.01f), InspectorName("Сглаживание, с")] private float smoothing = 0.05f;
    [SerializeField, Min(0f), InspectorName("Наклон при разгоне и торможении, град/G")] private float pitchPerG = 32f;
    [SerializeField, Min(0f), InspectorName("Крен в повороте, град/G")] private float rollPerG = 14f;
    [SerializeField, Min(0f), InspectorName("Наклон от продольного удара, град на м/с")] private float impactPitch = 14f;
    [SerializeField, Min(0f), InspectorName("Крен от бокового удара, град на м/с")] private float impactRoll = 18f;

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
    private readonly _4DOF.MotionTelemetrySender sender = new();
    private readonly MotionDiagnostics diagnostics = new();
    private CarController car;
    private Rigidbody body;
    private Vector3 lastVelocity, acceleration;
    [SerializeField, Range(0f, 1f), InspectorName("Сила тактильных эффектов")] private float tactileGain = 0.5f;
    private Vector3 pose, impact;
    private bool applicationPaused;

    // передаём короткий толчок в направлении удара
    private void OnCollisionEnter(Collision collision)
    {
        if (!CanSend || collision.contactCount == 0) return;
        Vector3 impulse = transform.InverseTransformDirection(collision.impulse) / body.mass;
        impact = Vector3.ClampMagnitude(impact + impulse, 4f);
    }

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
        Debug.Log("[4DOF] Отправитель остановлен.");
    }

    // фокус окна не требуется: на стенде оператор работает в X-DOF и Link
    private bool CanSend => car.InputReady && Time.timeScale > 0f && !applicationPaused;

    private void Update()
    {
        if (!CanSend)
            ResetMotion();

        diagnostics.Refresh(sender, GetMotionStatus());
    }

    private void OnGUI() => diagnostics.Draw();

    // объясняем причину нейтрального сигнала даже когда меню остановило физику
    private string GetMotionStatus()
    {
        if (applicationPaused || Time.timeScale <= 0f)
            return "Нейтраль — игра на паузе или в меню";
        if (intensity <= 0f)
            return "Нейтраль — интенсивность 0";
        if (CanSend)
            return car.UsesWheel && car.Wheel.Connected
                ? "Движение разрешено · руль готов" : "Движение разрешено · клавиатура";
        if (!car.isActiveAndEnabled || !car.UsesWheel)
            return "Нейтраль — ввод не готов";

        var wheel = car.Wheel;
        if (!wheel.Connected)
            return wheel.Status;
        return "Нейтраль — проверь ввод, отпусти педали";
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
        localAcceleration = Vector3.ClampMagnitude(localAcceleration, 20f);
        acceleration = Vector3.Lerp(acceleration, localAcceleration, blend);
        Vector3 localSpeed = transform.InverseTransformDirection(velocity);
        float yawRate = transform.InverseTransformDirection(body.angularVelocity).y * Mathf.Rad2Deg;
        Vector3 angles = transform.eulerAngles;
        // наклоняем кресло назад при разгоне, вперёд при торможении и наружу поворота
        float pitch = Mathf.DeltaAngle(0f, angles.x) * 0.6f - acceleration.z * (pitchPerG / 9.81f);
        float roll = Mathf.DeltaAngle(0f, angles.z) + acceleration.x * (rollPerG / 9.81f);
        // добавляем вибрацию при боковом скольжении
        float slide = car.AreWheelsGrounded ? Mathf.InverseLerp(1f, 5f, Mathf.Abs(localSpeed.x)) : 0f;
        roll += tactileGain * slide * Mathf.Sin(Time.fixedTime * 2f * Mathf.PI * 9f);
        float heave = Mathf.Clamp(acceleration.y + tactileGain * impact.y, -20f, 20f);
        float step = 70f * dt;
        pose.x = Mathf.MoveTowards(pose.x, Mathf.Clamp(pitch * intensity, -13f, 13f), step);
        pose.y = Mathf.Lerp(pose.y, Mathf.Clamp(yawRate * intensity, -16f, 16f), blend);
        pose.z = Mathf.MoveTowards(pose.z, Mathf.Clamp(roll * intensity, -13f, 13f), step);

        // передаём каналы в порядке из примера пакета 4DOF
        Vector3 motion = acceleration * intensity;
        // прибавляем удар после сглаживания, чтобы сохранить короткий пик
        float impactGain = tactileGain * intensity;
        pitch = Mathf.Clamp(pose.x - impact.z * impactPitch * impactGain, -13f, 13f);
        roll = Mathf.Clamp(pose.z + impact.x * impactRoll * impactGain, -13f, 13f);
        sender.Data.Set(pitch, roll, pose.y, motion.z, motion.x, heave * intensity);
        impact = Vector3.MoveTowards(impact, Vector3.zero, 16f * dt);
    }

    // при паузе и потере управления отправляем нейтраль
    private void ResetMotion()
    {
        lastVelocity = body.linearVelocity;
        acceleration = Vector3.zero;
        pose = impact = Vector3.zero;
        sender.Data.Reset();
    }

    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        if (paused)
            ResetMotion();
    }

#if UNITY_EDITOR
    private void OnEditorPause(UnityEditor.PauseState state) => ResetMotion();
#endif
#endif
}
