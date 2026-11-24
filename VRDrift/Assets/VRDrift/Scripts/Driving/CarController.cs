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
    private Rigidbody body;
    private InputActionMap driving;

    public bool AreWheelsGrounded => frontLeft.isGrounded && frontRight.isGrounded
        && rearLeft.isGrounded && rearRight.isGrounded;
    public Vector3 DrivingInput { get; private set; }
    public bool InputReady { get; private set; }
    public WheelInput Wheel => wheel;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        driving = steering?.action?.actionMap;
    }

    private void OnEnable()
    {
        driving?.Enable();
        wheel.Reset();
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    private void OnValidate() => wheel.Reset();

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device == wheel.Device || !wheel.AxesAssigned && change is InputDeviceChange.Added or InputDeviceChange.Enabled)
            wheel.Reset();
    }

    // отключаем ввод и сбрасываем воздействие на колёса
    private void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        driving?.Disable();
        InputReady = false;
        DrivingInput = Vector3.zero;
        ApplyTorque(0f, 0f);
    }

    // считываем ввод и управляем колёсами
    private void FixedUpdate()
    {
        InputReady = ReadInput(out var input);
        DrivingInput = input;
        float speed = body.linearVelocity.magnitude * 3.6f;

        // уменьшаем угол руля с ростом скорости, чтобы машина оставалась управляемой
        float angle = input.x * Mathf.Lerp(25f, 4.5f, speed / speedLimitKmh);
        frontLeft.steerAngle = frontRight.steerAngle = Mathf.MoveTowards(
            frontLeft.steerAngle, angle, 67f * Time.fixedDeltaTime);

        // при потере ввода тормозим; задний ход доступен только с клавиатуры
        float gas = input.y * (useWheel ? 1f - wheel.Clutch : 1f);
        float braking = gas > 0f ? 0f : 140f;
        if (input.z > 0f)
        {
            bool reverse = !useWheel && Vector3.Dot(body.linearVelocity, transform.forward) <= 0.1f;
            gas = reverse ? -input.z : 0f;
            braking = reverse ? 0f : input.z * 1800f;
        }

        ApplyTorque(InputReady && speed < speedLimitKmh ? gas * driveTorqueFD : 0f,
            InputReady ? braking : 1800f);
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
            return wheel.TryRead(out input);

        input = new Vector3(ReadAction(steering), ReadAction(throttle), ReadAction(brake));
        return driving?.enabled == true;
    }

    private static float ReadAction(InputActionReference reference) => reference?.action?.ReadValue<float>() ?? 0f;
}
