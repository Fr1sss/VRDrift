using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Колёса")]
    [SerializeField, InspectorLabel("Переднее левое колесо")] private WheelCollider frontLeft;
    [SerializeField, InspectorLabel("Переднее правое колесо")] private WheelCollider frontRight;
    [SerializeField, InspectorLabel("Заднее левое колесо")] private WheelCollider rearLeft;
    [SerializeField, InspectorLabel("Заднее правое колесо")] private WheelCollider rearRight;
    [Header("Ввод")]
    [SerializeField, InspectorLabel("Действие руля")] private InputActionReference steering;
    [SerializeField, InspectorLabel("Действие газа")] private InputActionReference throttle;
    [SerializeField, InspectorLabel("Действие тормоза")] private InputActionReference brake;
    [SerializeField, InspectorLabel("Ввод с руля и педалей")] private bool useWheel;
    [SerializeField, InspectorLabel("Калибровка руля и педалей")] private WheelInput wheel = new();
    [Header("Езда")]
    [FormerlySerializedAs("driveTorque")]
    [SerializeField, Min(0f), InspectorLabel("Тяга")] private float driveTorqueFD = 650f;
    [SerializeField, Min(1f), InspectorLabel("Предел скорости, км/ч")] private float speedLimitKmh = 80f;
    [SerializeField, Range(4.5f, 25f), InspectorLabel("Угол руля на предельной скорости, °")] private float wheelHighSpeedAngle = 11f;
    [SerializeField, Min(1f), InspectorLabel("Скорость поворота колёс, град/с")] private float steeringSpeed = 180f;
    private bool reversing, wheelUsed;
    public bool Coasting { get; set; }
    private Pose startPose;
    private Rigidbody body;
    private InputActionMap driving;

    public bool AreWheelsGrounded => frontLeft.isGrounded && frontRight.isGrounded
        && rearLeft.isGrounded && rearRight.isGrounded;
    // определяем контакт любого колеса с мешем бордюров
    public bool OnKerb => IsOnKerb(frontLeft) || IsOnKerb(frontRight) || IsOnKerb(rearLeft) || IsOnKerb(rearRight);
    private static bool IsOnKerb(WheelCollider wheel) => wheel.GetGroundHit(out var hit) && hit.collider.name == "Kerbs";
    public bool InputReady { get; private set; }
    public bool UsesWheel => useWheel;
    public WheelInput Wheel => wheel;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        startPose = new Pose(body.position, body.rotation);
        driving = steering?.action?.actionMap;
    }

    private void OnEnable()
    {
        driving?.Enable();
        wheel.Bind();
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device is Keyboard or Mouse) return;
        InputReady = reversing = false;
        wheel.Bind();
    }

    private void Update()
    {
        if (useWheel && Time.timeScale == 0f)
            wheel.Calibrate();
    }

    private void OnValidate() => wheel.Reset();

    // отключаем ввод и сбрасываем воздействие на колёса
    private void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        InputReady = reversing = wheelUsed = false;
        wheel.Reset();
        driving?.Disable();
        ApplyTorque(0f, 0f);
    }

    // считываем ввод и управляем колёсами
    private void FixedUpdate()
    {
        InputReady = ReadInput(out var input);
        if (Coasting)
        {
            ApplyTorque(0f, 0f);
            return;
        }
        float speed = body.linearVelocity.magnitude * 3.6f;
        bool analog = useWheel && wheel.Connected;

        // уменьшаем угол руля с ростом скорости, чтобы машина оставалась управляемой
        float angle = input.x * Mathf.Lerp(25f, analog ? wheelHighSpeedAngle : 4.5f, speed / speedLimitKmh);
        // аналоговый руль сразу задаёт угол, клавиатура доворачивает колёса постепенно
        if (!analog)
            angle = Mathf.MoveTowards(frontLeft.steerAngle, angle, steeringSpeed * Time.fixedDeltaTime);
        frontLeft.steerAngle = frontRight.steerAngle = angle;

        // удержание тормоза после остановки включает заднюю тягу
        float gas = input.y, braking = gas > 0f ? 0f : 140f;
        if (input.z <= 0f) reversing = false;
        if (input.z > 0f)
        {
            reversing |= Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).sqrMagnitude <= 0.01f;
            bool reverse = reversing && gas == 0f;
            gas = reverse ? -input.z : 0f;
            braking = reverse ? 0f : input.z * 1800f;
        }

        ApplyTorque(InputReady && speed < speedLimitKmh ? gas * driveTorqueFD : 0f,
            InputReady ? braking : 1800f);
    }
    // возвращаем кузов на старт до следующего шага физики
    public void RestartRace()
    {
        body.position = startPose.position;
        body.rotation = startPose.rotation;
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        frontLeft.steerAngle = frontRight.steerAngle = 0f;
        reversing = Coasting = false;
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
        GetComponent<MotionFeedback>()?.ResetMotion();
#endif
        GetComponentInChildren<DriverCamera>()?.Recenter();
    }

    private void OnGUI()
    {
        if (useWheel && Time.timeScale == 0f)
            GUI.Box(new Rect(8, Screen.height - 40, 460, 32), wheel.CalibrationHint);

        if (Event.current.type != EventType.Repaint) return;
        bool analog = useWheel && (wheel.Connected || wheelUsed);
        string device = analog ? wheel.Status : "Клавиатура · " + wheel.Status;
        Vector3 axes = analog ? wheel.Normalized : ReadKeyboard();
        GUI.Box(new Rect(Screen.width - 322, 8, 314, 55),
            $"{device} · {(reversing ? "R" : "D")}\nРуль {axes.x:F2}    Газ {axes.y:F2}    Тормоз {axes.z:F2}");
    }

    private void ApplyTorque(float torque, float braking)
    {
        rearLeft.motorTorque = rearRight.motorTorque = torque;
        frontLeft.brakeTorque = frontRight.brakeTorque = braking;
        rearLeft.brakeTorque = rearRight.brakeTorque = braking;
    }

    private bool ReadInput(out Vector3 input)
    {
        if (useWheel)
        {
            bool ready = wheel.TryRead(out input);
            // клавиатура доступна при запуске без руля; при обрыве связи тормозим
            wheelUsed |= wheel.Connected;
            if (wheelUsed) return ready;
        }
        input = ReadKeyboard();
        return driving?.enabled == true;
    }

    private Vector3 ReadKeyboard() => new(ReadAction(steering), ReadAction(throttle), ReadAction(brake));

    private static float ReadAction(InputActionReference reference) => reference?.action?.ReadValue<float>() ?? 0f;
}
