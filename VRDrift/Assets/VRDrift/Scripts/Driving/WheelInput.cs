using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[Serializable]
public sealed class WheelInput
{
    [SerializeField, Range(0f, 1f), InspectorName("Чувствительность MOZA")]
    [Tooltip("Насколько сильнее передние колёса реагируют на поворот руля около центра.")]
    private float steeringResponse = 0.75f;
    [SerializeField, Range(0f, 0.25f), InspectorName("Мёртвая зона педалей")] private float pedalDeadZone = 0.03f;

    private const string BindingKey = "MOZA.Axis.";
    private static readonly string[] prompts = {
        "Поверните руль вправо до упора",
        "Верните руль в центр и нажмите газ до упора",
        "Отпустите газ и нажмите тормоз до упора"
    };

    private readonly Dictionary<AxisControl, float> rest = new();
    private readonly AxisControl[] captured = new AxisControl[3];
    private readonly float[] pressed = new float[3];
    private readonly AxisControl[] bound = new AxisControl[3];
    private readonly Vector2[] ranges = new Vector2[3];
    private int step = -1;
    private float steeringCenter;
    private bool armed, configured, wasConnected;

    public Vector3 Normalized { get; private set; }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private static bool SdkConnected => MOZA.MozaWheelInput.IsConnected;
    private static string SdkStatus => MOZA.MozaWheelInput.LastError.ToString();
    private static Vector3 SdkAxes => new(MOZA.MozaWheelInput.Steering, MOZA.MozaWheelInput.Throttle, MOZA.MozaWheelInput.Brake);
#else
    private static bool SdkConnected => false;
    private static string SdkStatus => "SDK доступен в Windows";
    private static Vector3 SdkAxes => Vector3.zero;
#endif

    public bool Connected => configured ? Available(bound[0]) && Available(bound[1]) && Available(bound[2])
        : SdkConnected;
    public string Status => Connected ? (configured ? "MOZA · привязки Windows" : "MOZA · SDK")
        : configured ? "MOZA · оси не найдены" : "MOZA · " + SdkStatus;
    public string CalibrationHint => step >= 0 ? prompts[step] + " · F9"
        : "F7 · центр руля   |   F8 · привязать оси";

    public void Reset() { armed = false; Normalized = Vector3.zero; }

    public void Bind()
    {
        Reset();
        configured = PlayerPrefs.HasKey(BindingKey + "0");
        steeringCenter = PlayerPrefs.GetFloat(BindingKey + (configured ? "center" : "sdkCenter"), configured ? PlayerPrefs.GetFloat(BindingKey + "0.rest") : 0f);
        if (!configured) return;

        for (int i = 0; i < bound.Length; i++)
        {
            bound[i] = InputSystem.FindControl(PlayerPrefs.GetString(BindingKey + i)) as AxisControl;
            ranges[i] = new Vector2(PlayerPrefs.GetFloat(BindingKey + i + ".rest"),
                PlayerPrefs.GetFloat(BindingKey + i + ".pressed"));
        }
    }

    // замеряем покой и крайнее положение каждой оси, в том числе на отдельных педалях USB
    public void Calibrate()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.f8Key.wasPressedThisFrame)
        {
            rest.Clear();
            Array.Clear(captured, 0, captured.Length);
            foreach (var device in InputSystem.devices)
            {
                if (device is not Joystick && !device.layout.StartsWith("HID", StringComparison.OrdinalIgnoreCase)
                    && device.description.interfaceName != "HID") continue;
                foreach (var control in device.allControls)
                    if (control is AxisControl axis && axis is not ButtonControl && Available(axis))
                        rest[axis] = axis.ReadUnprocessedValue();
            }
            step = 0;
        }
        if (keyboard.f7Key.wasPressedThisFrame && step < 0 && Connected)
        {
            steeringCenter = configured ? bound[0].ReadUnprocessedValue() : SdkAxes.x;
            PlayerPrefs.SetFloat(BindingKey + (configured ? "center" : "sdkCenter"), steeringCenter);
            PlayerPrefs.Save();
        }
        if (step < 0) return;
        if (keyboard.escapeKey.wasPressedThisFrame) { step = -1; return; }
        if (!keyboard.f9Key.wasPressedThisFrame) return;

        AxisControl best = null;
        float movement = 0.2f;
        foreach (var pair in rest)
        {
            if (!Available(pair.Key) || Array.IndexOf(captured, pair.Key) >= 0) continue;
            float delta = Mathf.Abs(pair.Key.ReadUnprocessedValue() - pair.Value);
            if (delta <= movement) continue;
            best = pair.Key;
            movement = delta;
        }
        if (best == null) return;
        captured[step] = best;
        pressed[step++] = best.ReadUnprocessedValue();
        if (step < captured.Length) return;

        for (int i = 0; i < captured.Length; i++)
        {
            var axis = captured[i];
            PlayerPrefs.SetString(BindingKey + i, axis.path);
            PlayerPrefs.SetFloat(BindingKey + i + ".rest", rest[axis]);
            PlayerPrefs.SetFloat(BindingKey + i + ".pressed", pressed[i]);
        }
        PlayerPrefs.SetFloat(BindingKey + "center", rest[captured[0]]);
        PlayerPrefs.Save();
        step = -1;
        Bind();
    }

    public bool TryRead(out Vector3 input)
    {
        input = Vector3.zero;
        bool connected = Connected;
        if (!connected || !wasConnected) Reset();
        wasConnected = connected;
        if (!connected) return false;

        Vector3 axes = configured
            ? new Vector3(ReadAxis(0), ReadAxis(1), ReadAxis(2))
            : SdkAxes;
        float center = configured ? (steeringCenter - ranges[0].x) / (ranges[0].y - ranges[0].x) : steeringCenter;
        float steering = axes.x >= center ? Mathf.InverseLerp(center, 1f, axes.x)
            : -Mathf.InverseLerp(center, -1f, axes.x);
        // усиливаем небольшие повороты, сохраняя центр и упоры
        float remaining = 1f - Mathf.Abs(steering);
        steering = Mathf.Lerp(steering, Mathf.Sign(steering) * (1f - remaining * remaining * remaining), steeringResponse);
        Normalized = new Vector3(steering, Mathf.InverseLerp(pedalDeadZone, 1f, axes.y),
            Mathf.InverseLerp(pedalDeadZone, 1f, axes.z));

        // ждём отпускания обеих педалей после подключения
        armed |= Normalized.y == 0f && Normalized.z == 0f;
        if (armed) input = Normalized;
        return armed;
    }

    private float ReadAxis(int i)
    {
        var range = ranges[i];
        return (bound[i].ReadUnprocessedValue() - range.x) / (range.y - range.x);
    }

    private static bool Available(AxisControl axis) => axis != null && axis.device.added && axis.device.enabled;
}
