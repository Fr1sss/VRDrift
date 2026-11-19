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
    [Header("Управление")]
    [SerializeField, InspectorName("Максимальный угол поворота")] private float maxSteerAngle = 25f;
    [SerializeField, Min(1f), InspectorName("Скорость поворота колёс, град/с")] private float steerSpeed = 60f;
    [SerializeField, Range(0.1f, 1f), InspectorName("Доля угла на максимальной скорости")] private float highSpeedSteerFactor = 0.35f;
    [FormerlySerializedAs("driveTorque")]
    [SerializeField, InspectorName("Сила тяги вперёд")] private float driveTorqueFD = 650f;
    [SerializeField, InspectorName("Сила тяги назад")] private float driveTorqueBD = 650f;
    [SerializeField, InspectorName("Сила торможения")] private float brakeTorque = 1800f;
    [SerializeField, Min(0f), InspectorName("Замедление без газа")] private float coastBrakeTorque = 100f;
    [SerializeField, InspectorName("Ограничение скорости, км/ч")] private float speedLimitKmh = 80f;

    [Header("Дрифт")]
    [SerializeField, Min(0f), InspectorName("Минимальная скорость, км/ч")] private float minDriftSpeed = 20f;
    [SerializeField, Range(0f, 90f), InspectorName("Минимальный угол, °")] private float minDriftAngle = 10f;
    [SerializeField, Range(0f, 90f), InspectorName("Максимальный угол, °")] private float maxDriftAngle = 45f;

    private Rigidbody body;
    private InputActionMap driving;

    public float DriftAngle { get; private set; }
    public bool IsDrifting { get; private set; }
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
        IsDrifting = false;
        DriftAngle = 0f;
        ApplyTorque(0f, 0f);
    }

    // считываем ввод и управляем колёсами
    private void FixedUpdate()
    {
        InputReady = ReadInput(out var input);
        DrivingInput = input;
        Vector3 velocity = body.linearVelocity;
        float speedKmh = velocity.magnitude * 3.6f;
        UpdateDrift(velocity);

        // на скорости уменьшаем угол поворота колёс
        float steerFactor = Mathf.Lerp(1f, highSpeedSteerFactor, speedKmh / Mathf.Max(speedLimitKmh, 1f));
        frontLeft.steerAngle = frontRight.steerAngle = Mathf.MoveTowards(
            frontLeft.steerAngle, input.x * maxSteerAngle * steerFactor, steerSpeed * Time.fixedDeltaTime);

        if (!InputReady)
        {
            ApplyTorque(0f, brakeTorque);
            return;
        }

        // тормоз имеет приоритет, клавиша S может включить задний ход
        float torque = input.y * driveTorqueFD;
        float braking = input.y > 0f ? 0f : coastBrakeTorque;
        if (input.z > 0f)
        {
            bool reverse = !useWheel && Vector3.Dot(velocity, transform.forward) <= 0.1f;
            torque = reverse ? -input.z * driveTorqueBD : 0f;
            braking = reverse ? 0f : input.z * brakeTorque;
        }

        ApplyTorque(speedKmh >= speedLimitKmh ? 0f : torque, braking);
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

        input = new Vector3(steering?.action?.ReadValue<float>() ?? 0f,
            throttle?.action?.ReadValue<float>() ?? 0f, brake?.action?.ReadValue<float>() ?? 0f);
        return driving?.enabled == true;
    }

    // сравниваем направление кузова и движения в горизонтальной плоскости
    private void UpdateDrift(Vector3 velocity)
    {
        velocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
        Vector3 heading = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        DriftAngle = Vector3.Angle(heading, velocity);
        IsDrifting = velocity.magnitude * 3.6f >= minDriftSpeed
            && Vector3.Dot(heading, velocity) > 0f
            && DriftAngle >= minDriftAngle && DriftAngle <= maxDriftAngle
            && frontLeft.isGrounded && frontRight.isGrounded && rearLeft.isGrounded && rearRight.isGrounded;
    }
}
