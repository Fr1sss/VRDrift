using System;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public sealed class WheelInput
{
    [SerializeField, InspectorName("Модель устройства")] private string product = "G29";
    [SerializeField, InspectorName("Путь оси руля")] private string steeringPath;
    [SerializeField, InspectorName("Путь оси газа")] private string throttlePath;
    [SerializeField, InspectorName("Путь оси тормоза")] private string brakePath;
    [SerializeField, InspectorName("Руль: слева, центр, справа")] private Vector3 steeringRange = new(-1f, 0f, 1f);
    [SerializeField, InspectorName("Газ: отпущен, нажат")] private Vector2 throttleRange = new(1f, 0f);
    [SerializeField, InspectorName("Тормоз: отпущен, нажат")] private Vector2 brakeRange = new(1f, 0f);
    [SerializeField, Range(0f, 0.25f), InspectorName("Мёртвая зона руля")] private float steeringDeadZone = 0.02f;
    [SerializeField, Range(0f, 0.25f), InspectorName("Мёртвая зона педалей")] private float pedalDeadZone = 0.03f;

    private readonly WheelAxes axes = new();
    private bool needsBinding = true;
    private bool armed;

    public InputDevice Device => axes.Device;
    public Vector3 Raw { get; private set; }
    public Vector3 Normalized { get; private set; }
    public float Clutch => ApplyDeadZone(axes.Clutch, pedalDeadZone);
    public bool AxesAssigned => axes.AxesAssigned;

    public bool CalibrationValid => IsFinite(steeringRange)
        && IsFinite(throttleRange) && IsFinite(brakeRange)
        && (steeringRange.x < steeringRange.y && steeringRange.y < steeringRange.z
        || steeringRange.x > steeringRange.y && steeringRange.y > steeringRange.z)
        && throttleRange.x != throttleRange.y && brakeRange.x != brakeRange.y;

    public void Reset()
    {
        needsBinding = true;
        armed = false;
    }

    // переводим реальные отсчёты в диапазоны руля −1…1 и педалей 0…1
    public bool TryRead(out Vector3 input)
    {
        if (needsBinding)
        {
            needsBinding = false;
            axes.Bind(product, steeringPath, throttlePath, brakePath);
        }

        input = Vector3.zero;
        Normalized = Vector3.zero;
        Raw = axes.Read();
        if (!AxesAssigned || !CalibrationValid || !IsFinite(Raw) || !Device.added || !Device.enabled)
        {
            armed = false;
            return false;
        }

        Normalized = new Vector3(
            ReadSteering(Raw.x),
            ReadPedal(Raw.y, throttleRange),
            ReadPedal(Raw.z, brakeRange));

        // ждём отпускания обеих педалей после подключения или настройки
        if (!armed && (Normalized.y != 0f || Normalized.z != 0f))
            return false;

        armed = true;
        input = Normalized;
        return true;
    }

    private float ReadSteering(float value)
    {
        float left = Mathf.InverseLerp(steeringRange.y, steeringRange.x, value);
        float right = Mathf.InverseLerp(steeringRange.y, steeringRange.z, value);
        return ApplyDeadZone(right, steeringDeadZone) - ApplyDeadZone(left, steeringDeadZone);
    }

    private float ReadPedal(float value, Vector2 range) => ApplyDeadZone(Mathf.InverseLerp(range.x, range.y, value), pedalDeadZone);
    private static bool IsFinite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    private static float ApplyDeadZone(float value, float deadZone) => Mathf.InverseLerp(deadZone, 1f, value);
}
