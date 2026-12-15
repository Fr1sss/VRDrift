using UnityEngine;
using Bhaptics.SDK2;
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
using _4DOF;
#endif

[DisallowMultipleComponent, RequireComponent(typeof(CarController)), DefaultExecutionOrder(10)]
public sealed class MotionFeedback : MonoBehaviour
{
    [SerializeField, Range(0f, 1f), InspectorLabel("Интенсивность")] private float intensity = 0.25f;
    [SerializeField, Min(0.01f), InspectorLabel("Сглаживание, с")] private float smoothing = 0.05f;
    [SerializeField, Min(0f), InspectorLabel("Разгон / торможение, °/g")] private float pitchPerG = 32f;
    [SerializeField, Min(0f), InspectorLabel("Крен в повороте, град/G")] private float rollPerG = 14f;
    [SerializeField, Min(0f), InspectorLabel("Лобовой удар, °/(м/с)")] private float impactPitch = 14f;
    [SerializeField, Min(0f), InspectorLabel("Боковой удар, °/(м/с)")] private float impactRoll = 18f;
    [SerializeField, Range(0f, 1f), InspectorLabel("Сила тактильных эффектов")] private float tactileGain = 0.5f;

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
    private readonly MotionTelemetrySender sender = new();
    private CarController car;
    private DriftDetector driftDetector;
    private Rigidbody body;
    private Vector3 lastVelocity, acceleration, pose, impact;
    private bool applicationPaused;
    private bool accelerating, braking, drifting, driftLimit, onKerb;

    // передаём короткий толчок в направлении удара
    private void OnCollisionEnter(Collision collision)
    {
        if (!CanSend || collision.contactCount == 0) return;
        if (collision.relativeVelocity.sqrMagnitude >= 4f) BhapticsLibrary.Play(BhapticsEvent.BARRIERIMPACT);
        Vector3 impulse = transform.InverseTransformDirection(collision.impulse) / body.mass;
        impact = Vector3.ClampMagnitude(impact + impulse, 4f);
    }

    // получаем данные управления, движения кузова и заноса
    private void Awake()
    {
        car = GetComponent<CarController>();
        body = GetComponent<Rigidbody>();
        driftDetector = GetComponent<DriftDetector>();
    }

    // запускаем передачу телеметрии из нейтрального положения
    private void OnEnable()
    {
        ResetMotion();
        sender.Start();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.pauseStateChanged += OnEditorPause;
#endif
    }

    // сбрасываем отклик и останавливаем передачу
    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.pauseStateChanged -= OnEditorPause;
#endif
        ResetMotion();
        sender.Stop();
    }

    // фокус окна не требуется: на стенде оператор работает в X-DOF и Link
    private bool CanSend => car.InputReady && Time.timeScale > 0f && !applicationPaused;

    // проверяем паузу даже тогда, когда физика остановлена
    private void Update()
    {
        if (!CanSend) ResetMotion();
    }

    // на каждом шаге физики готовим отклик платформы и жилета
    private void FixedUpdate()
    {
        if (!CanSend)
        {
            ResetMotion();
            return;
        }

        // берём локальные ускорения и скорость поворота кузова
        float dt = Time.fixedDeltaTime;
        float blend = 1f - Mathf.Exp(-dt / smoothing); // учитываем длительность шага при сглаживании
        Vector3 velocity = body.linearVelocity;
        Vector3 localAcceleration = transform.InverseTransformDirection((velocity - lastVelocity) / dt);
        lastVelocity = velocity;
        acceleration = Vector3.Lerp(acceleration, Vector3.ClampMagnitude(localAcceleration, 20f), blend);
        // запускаем эффекты при переходе через пороги
        bool gas = acceleration.z > 3f, brake = acceleration.z < -3f;
        float drift = driftDetector.DriftAngle;
        if (gas && !accelerating) BhapticsLibrary.Play(BhapticsEvent.HARDACCELERATION);
        if (brake && !braking) BhapticsLibrary.Play(BhapticsEvent.HARDBRAKING);
        if (drift > 0f && !drifting) BhapticsLibrary.Play(BhapticsEvent.DRIFTSTART);
        if (drift >= 35f && !driftLimit) BhapticsLibrary.Play(BhapticsEvent.DRIFTLIMIT);
        bool touchingKerb = car.OnKerb;
        if (touchingKerb && !onKerb) BhapticsLibrary.Play(BhapticsEvent.CURB);
        onKerb = touchingKerb;
        accelerating = gas; braking = brake; drifting = drift > 0f; driftLimit = drift >= 35f;
        // вычисляем боковую скорость и скорость разворота относительно машины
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
        // ограничиваем наклоны и сглаживаем поворот платформы
        float step = 70f * dt;
        pose.x = Mathf.MoveTowards(pose.x, Mathf.Clamp(pitch * intensity, -13f, 13f), step);
        pose.y = Mathf.Lerp(pose.y, Mathf.Clamp(yawRate * intensity, -16f, 16f), blend);
        pose.z = Mathf.MoveTowards(pose.z, Mathf.Clamp(roll * intensity, -13f, 13f), step);

        // добавляем удар после сглаживания: лобовой — в тангаж, боковой — в крен и поперечный толчок
        Vector3 hit = impact * (tactileGain * intensity);
        pitch = Mathf.Clamp(pose.x - hit.z * impactPitch, -13f, 13f);
        roll = Mathf.Clamp(pose.z + hit.x * impactRoll, -13f, 13f);
        float sway = Mathf.Clamp(acceleration.x * intensity + hit.x * impactRoll / 9.81f, -20f, 20f);
        sender.Data.Set(pitch, roll, pose.y, acceleration.z * intensity, sway, heave * intensity);
        impact = Vector3.MoveTowards(impact, Vector3.zero, 16f * dt); // постепенно гасим толчок
    }

    // при паузе и потере управления отправляем нейтраль
    public void ResetMotion()
    {
        lastVelocity = body.linearVelocity;
        acceleration = pose = impact = Vector3.zero;
        onKerb = false;
        sender.Data.Reset();
    }

    // при приостановке приложения сразу сбрасываем движение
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
