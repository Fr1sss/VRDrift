using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [SerializeField, InspectorName("Переднее левое колесо")] private WheelCollider frontLeft;
    [SerializeField, InspectorName("Переднее правое колесо")] private WheelCollider frontRight;
    [SerializeField, InspectorName("Заднее левое колесо")] private WheelCollider rearLeft;
    [SerializeField, InspectorName("Заднее правое колесо")] private WheelCollider rearRight;
    [SerializeField, InspectorName("Руль")] private InputActionReference steering;
    [SerializeField, InspectorName("Газ")] private InputActionReference throttle;
    [SerializeField, InspectorName("Тормоз")] private InputActionReference brake;
    [SerializeField, InspectorName("Максимальный угол поворота")] private float maxSteerAngle = 25f;
    [SerializeField, Min(1f), InspectorName("Скорость поворота колёс, град/с")] private float steerSpeed = 60f;
    [SerializeField, Range(0.1f, 1f), InspectorName("Доля угла на максимальной скорости")] private float highSpeedSteerFactor = 0.35f;
    [FormerlySerializedAs("driveTorque")]
    [SerializeField, InspectorName("Сила тяги вперед")] private float driveTorqueFD = 650f;
    [SerializeField, InspectorName("Сила тяги назад")] private float driveTorqueBD = 650f;
    [SerializeField, InspectorName("Сила торможения")] private float brakeTorque = 1800f;
    [SerializeField, Min(0f), InspectorName("Замедление без газа")] private float coastBrakeTorque = 100f;
    [SerializeField, InspectorName("Ограничение скорости, км/ч")] private float speedLimitKmh = 80f;

    private Rigidbody body;
    [SerializeField, Min(0f)] private float minDriftSpeed = 20f;
    [SerializeField, Range(0f, 90f)] private float minDriftAngle = 10f;
    [SerializeField, Range(0f, 90f)] private float maxDriftAngle = 45f;
    public float DriftAngle { get; private set; }
    public bool IsDrifting { get; private set; }
    private InputActionMap driving;

    // находим физическое тело и карту управления
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        driving = steering.action.actionMap;
    }

    private void OnEnable() => driving.Enable();

    // отключаем ввод и сбрасываем воздействие на колёса
    private void OnDisable()
    {
        driving.Disable();
        IsDrifting = false;
        DriftAngle = 0f;
        rearLeft.motorTorque = rearRight.motorTorque = 0f;
        frontLeft.brakeTorque = frontRight.brakeTorque = 0f;
        rearLeft.brakeTorque = rearRight.brakeTorque = 0f;
    }

    // считываем ввод и управляем колёсами
    private void FixedUpdate()
    {
        float backward = brake.action.ReadValue<float>();
        float forward = throttle.action.ReadValue<float>();
        // без газа слегка тормозим колёса для плавного замедления
        float braking = forward <= 0f && backward <= 0f ? coastBrakeTorque : 0f;
        float speedKmh = body.linearVelocity.magnitude * 3.6f;
        UpdateDrift();
        // на скорости уменьшаем угол и плавно доворачиваем колёса
        float steerFactor = Mathf.Lerp(1f, highSpeedSteerFactor, speedKmh / Mathf.Max(speedLimitKmh, 1f));
        float targetAngle = steering.action.ReadValue<float>() * maxSteerAngle * steerFactor;
        float angle = Mathf.MoveTowards(frontLeft.steerAngle, targetAngle, steerSpeed * Time.fixedDeltaTime);
        float forwardSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
        float torque = forward * driveTorqueFD;

        // при движении вперёд S тормозит, после остановки включает задний ход
        if (backward > 0f)
        {
            torque = 0f;
            if (forwardSpeed > 0.1f)
                braking = backward * brakeTorque;
            else
                torque = -backward * driveTorqueBD;
        }

        if (speedKmh >= speedLimitKmh)
            torque = 0f;

        frontLeft.steerAngle = frontRight.steerAngle = angle;
        rearLeft.motorTorque = rearRight.motorTorque = torque;
        frontLeft.brakeTorque = frontRight.brakeTorque = braking;
        rearLeft.brakeTorque = rearRight.brakeTorque = braking;
    }
    // сравниваем направление кузова и движения в горизонтальной плоскости
    private void UpdateDrift()
    {
        Vector3 velocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        Vector3 heading = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        DriftAngle = Vector3.Angle(heading, velocity);
        IsDrifting = velocity.magnitude * 3.6f >= minDriftSpeed
            && Vector3.Dot(heading, velocity) > 0f
            && DriftAngle >= minDriftAngle && DriftAngle <= maxDriftAngle
            && frontLeft.isGrounded && frontRight.isGrounded && rearLeft.isGrounded && rearRight.isGrounded;
    }
}
