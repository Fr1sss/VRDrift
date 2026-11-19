using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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

    private AxisControl steering;
    private AxisControl throttle;
    private AxisControl brake;
    private bool needsBinding = true;
    private bool armed;

    public InputDevice Device { get; private set; }
    public Vector3 Raw { get; private set; }
    public Vector3 Normalized { get; private set; }
    public bool AxesAssigned => steering != null && throttle != null && brake != null
        && steering != throttle && steering != brake && throttle != brake;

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

    // ищем три независимые оси на одном устройстве
    private void Bind()
    {
        Device = null;
        steering = throttle = brake = null;
        string model = product?.Trim();
        if (string.IsNullOrEmpty(model))
            return;

        foreach (var device in InputSystem.devices)
        {
            if (!device.enabled || device is Keyboard || device is Pointer)
                continue;
            if (device.description.product?.Contains(model, StringComparison.OrdinalIgnoreCase) != true
                && !device.displayName.Contains(model, StringComparison.OrdinalIgnoreCase))
                continue;

            Device = device;
            steering = FindAxis(device, steeringPath);
            throttle = FindAxis(device, throttlePath);
            brake = FindAxis(device, brakePath);
            if (AxesAssigned)
                return;
        }
    }

    private static AxisControl FindAxis(InputDevice device, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        var axis = device.TryGetChildControl<AxisControl>(path.Trim());
        return axis is ButtonControl ? null : axis;
    }

    // переводим реальные отсчёты в диапазоны руля −1…1 и педалей 0…1
    public bool TryRead(out Vector3 input)
    {
        if (needsBinding)
        {
            needsBinding = false;
            Bind();
        }

        input = Vector3.zero;
        Normalized = Vector3.zero;
        Raw = ReadAxes();
        if (!AxesAssigned || !CalibrationValid || !IsFinite(Raw) || !Device.added || !Device.enabled)
        {
            armed = false;
            return false;
        }

        float left = Mathf.InverseLerp(steeringRange.y, steeringRange.x, Raw.x);
        float right = Mathf.InverseLerp(steeringRange.y, steeringRange.z, Raw.x);
        Normalized = new Vector3(ApplyDeadZone(right, steeringDeadZone) - ApplyDeadZone(left, steeringDeadZone),
            ReadPedal(Raw.y, throttleRange), ReadPedal(Raw.z, brakeRange));

        // ждём отпускания обеих педалей после подключения или настройки
        armed |= Normalized.y == 0f && Normalized.z == 0f;
        input = armed ? Normalized : Vector3.zero;
        return armed;
    }

    private Vector3 ReadAxes() => new(steering?.ReadValue() ?? 0f, throttle?.ReadValue() ?? 0f, brake?.ReadValue() ?? 0f);
    private float ReadPedal(float value, Vector2 range) => ApplyDeadZone(Mathf.InverseLerp(range.x, range.y, value), pedalDeadZone);
    private static bool IsFinite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    private static float ApplyDeadZone(float value, float deadZone) => Mathf.InverseLerp(deadZone, 1f, value);
}
