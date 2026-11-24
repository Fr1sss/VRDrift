using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

internal sealed class WheelAxes
{
    private AxisControl steering;
    private AxisControl throttle;
    private AxisControl brake;
    private AxisControl clutch;
    public float Clutch => clutch == null ? 0f : 1f - clutch.ReadValue();

    public InputDevice Device { get; private set; }
    public bool AxesAssigned => steering != null && throttle != null && brake != null
        && steering != throttle && steering != brake && throttle != brake;

    // ищем три независимые оси на одном устройстве
    public void Bind(string product, string steeringPath, string throttlePath, string brakePath)
    {
        Device = null;
        steering = throttle = brake = clutch = null;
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
            {
                if (device is G29Wheel)
                    clutch = FindAxis(device, "clutchAxis");
                return;
            }
        }

        // руль найден, но заданных осей на нём нет: подсказываем фактическую раскладку
        if (Device != null)
            Debug.LogWarning($"Руль {Device.displayName} (layout {Device.layout}) найден, но оси "
                + $"«{steeringPath}», «{throttlePath}», «{brakePath}» не найдены. Проверь пути в Input Debugger; "
                + "для раскладки Logitech G29 переключатель на руле должен стоять в положении PS3.");
    }

    private static AxisControl FindAxis(InputDevice device, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        var axis = device.TryGetChildControl<AxisControl>(path.Trim());
        return axis is ButtonControl ? null : axis;
    }

    public Vector3 Read() => new(
        steering?.ReadUnprocessedValue() ?? 0f,
        throttle?.ReadValue() ?? 0f,
        brake?.ReadValue() ?? 0f);
}
