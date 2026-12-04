using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Колёса")]
    [SerializeField, InspectorName("Переднее левое колесо")] private WheelCollider frontLeft;
    [SerializeField, InspectorName("Переднее правое колесо")] private WheelCollider frontRight;
    [SerializeField, InspectorName("Заднее левое колесо")] private WheelCollider rearLeft;
    [SerializeField, InspectorName("Заднее правое колесо")] private WheelCollider rearRight;
    [Header("Ввод")]
    [SerializeField, InspectorName("Действие руля")] private InputActionReference steering;
    [SerializeField, InspectorName("Действие газа")] private InputActionReference throttle;
    [SerializeField, InspectorName("Действие тормоза")] private InputActionReference brake;
    [SerializeField, InspectorName("Ввод с руля и педалей")] private bool useWheel;
    [SerializeField, InspectorName("Калибровка руля и педалей")] private WheelInput wheel = new();
    [Header("Езда")]
    [FormerlySerializedAs("driveTorque")]
    [SerializeField, Min(0f), InspectorName("Тяга")] private float driveTorqueFD = 650f;
    [SerializeField, Min(1f), InspectorName("Предел скорости, км/ч")] private float speedLimitKmh = 80f;
    [SerializeField, Range(4.5f, 25f), InspectorName("Угол от руля на предельной скорости, град")] private float wheelHighSpeedAngle = 11f;
    [SerializeField, Min(1f), InspectorName("Скорость поворота колёс, град/с")] private float steeringSpeed = 180f;
    private bool reversing, wheelWasConnected;
    private Rigidbody body;
    private InputActionMap driving;

    public bool AreWheelsGrounded => frontLeft.isGrounded && frontRight.isGrounded
        && rearLeft.isGrounded && rearRight.isGrounded;
    public bool InputReady { get; private set; }
    public bool UsesWheel => useWheel;
    public WheelInput Wheel => wheel;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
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
        ResetDrive();
        wheel.Bind();
    }

    private void Update()
    {
        if (useWheel && Time.timeScale == 0f)
            wheel.Calibrate();
    }

    private void OnValidate() => wheel.Reset();

    private void ResetDrive()
    {
        reversing = false;
        wheel.Reset();
        InputReady = false;
    }

    // отключаем ввод и сбрасываем воздействие на колёса
    private void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        ResetDrive();
        driving?.Disable();
        InputReady = false;
        ApplyTorque(0f, 0f);
    }

    // считываем ввод и управляем колёсами
    private void FixedUpdate()
    {
        InputReady = ReadInput(out var input);
        float speed = body.linearVelocity.magnitude * 3.6f;

        // уменьшаем угол руля с ростом скорости, чтобы машина оставалась управляемой
        float highSpeedAngle = wheelWasConnected ? wheelHighSpeedAngle : 4.5f;
        float angle = input.x * Mathf.Lerp(25f, highSpeedAngle, speed / speedLimitKmh);
        // аналоговый руль сразу задаёт угол, клавиатура доворачивает колёса постепенно
        if (!useWheel || !wheelWasConnected)
            angle = Mathf.MoveTowards(frontLeft.steerAngle, angle, steeringSpeed * Time.fixedDeltaTime);
        frontLeft.steerAngle = frontRight.steerAngle = angle;

        // удержание тормоза после остановки включает заднюю тягу
        float gas = input.y;
        if (input.z <= 0f || !InputReady) reversing = false;
        float braking = gas > 0f ? 0f : 140f;
        if (input.z > 0f)
        {
            reversing |= Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).sqrMagnitude <= 0.01f;
            bool reverse = reversing && input.y == 0f;
            gas = reverse ? -input.z : 0f;
            braking = reverse ? 0f : input.z * 1800f;
        }

        ApplyTorque(InputReady && speed < speedLimitKmh ? gas * driveTorqueFD : 0f,
            InputReady ? braking : 1800f);
    }
    private void OnGUI()
    {
        if (useWheel && Time.timeScale == 0f)
            GUI.Box(new Rect(8, Screen.height - 40, 460, 32), wheel.CalibrationHint);

        string device = useWheel && wheel.Connected ? wheel.Status : "Клавиатура · " + wheel.Status;
        Vector3 axes = useWheel && wheel.Connected ? wheel.Normalized
            : new Vector3(ReadAction(steering), ReadAction(throttle), ReadAction(brake));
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
            bool connected = wheel.Connected;
            if (connected != wheelWasConnected) reversing = false;
            wheelWasConnected = connected;
            if (connected) return ready;
        }
        input = new Vector3(ReadAction(steering), ReadAction(throttle), ReadAction(brake));
        return driving?.enabled == true;
    }

    private static float ReadAction(InputActionReference reference) => reference?.action?.ReadValue<float>() ?? 0f;
}
