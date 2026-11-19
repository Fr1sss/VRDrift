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
    [SerializeField] private Transform frontLeftModel;
    [SerializeField] private Transform frontRightModel;
    [SerializeField] private Transform rearLeftModel;
    [SerializeField] private Transform rearRightModel;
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
        Vector3 velocity = body.linearVelocity;
        float speedKmh = velocity.magnitude * 3.6f;

        Steer(input.x, speedKmh);
        if (InputReady)
            Drive(input.y, input.z, velocity, speedKmh);
        else
            ApplyTorque(0f, brakeTorque);
    }

    // переносим вращение, поворот и ход подвески на модели колёс
    private void LateUpdate()
    {
        UpdateWheelModel(frontLeft, frontLeftModel);
        UpdateWheelModel(frontRight, frontRightModel);
        UpdateWheelModel(rearLeft, rearLeftModel);
        UpdateWheelModel(rearRight, rearRightModel);
    }

    private static void UpdateWheelModel(WheelCollider wheel, Transform model)
    {
        if (wheel == null || model == null)
            return;

        wheel.GetWorldPose(out var position, out var rotation);
        model.SetPositionAndRotation(position, rotation);
    }

    // на скорости уменьшаем угол поворота колёс
    private void Steer(float steeringInput, float speedKmh)
    {
        float steerFactor = Mathf.Lerp(1f, highSpeedSteerFactor, speedKmh / Mathf.Max(speedLimitKmh, 1f));
        frontLeft.steerAngle = frontRight.steerAngle = Mathf.MoveTowards(
            frontLeft.steerAngle, steeringInput * maxSteerAngle * steerFactor, steerSpeed * Time.fixedDeltaTime);
    }

    // тормоз имеет приоритет, клавиша S может включить задний ход
    private void Drive(float gas, float brakeInput, Vector3 velocity, float speedKmh)
    {
        float torque = gas * driveTorqueFD;
        float braking = gas > 0f ? 0f : coastBrakeTorque;
        if (brakeInput > 0f)
        {
            bool reverse = !useWheel && Vector3.Dot(velocity, transform.forward) <= 0.1f;
            torque = reverse ? -brakeInput * driveTorqueBD : 0f;
            braking = reverse ? 0f : brakeInput * brakeTorque;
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

        input = new Vector3(ReadAction(steering), ReadAction(throttle), ReadAction(brake));
        return driving?.enabled == true;
    }

    private static float ReadAction(InputActionReference reference) => reference?.action?.ReadValue<float>() ?? 0f;
}
