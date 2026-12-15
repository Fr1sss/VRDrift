using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[Serializable]
public sealed class WheelInput
{
    [SerializeField, Range(0f, 1f), InspectorLabel("Чувствительность руля")]
    [Tooltip("Насколько сильнее передние колёса реагируют на поворот руля около центра.")]
    private float steeringResponse = 0.75f; // чувствительность руля вблизи центра
    [SerializeField, Range(0f, 0.25f), InspectorLabel("Мёртвая зона педалей")] private float pedalDeadZone = 0.03f;

    private const string BindingKey = "MOZA.Axis."; // начало ключей калибровки в PlayerPrefs

    private readonly Dictionary<AxisControl, float> rest = new(); // оси устройств и их значения в покое
    private readonly AxisControl[] captured = new AxisControl[3]; // 3 оси, выбранные при калибровке
    private readonly float[] pressed = new float[3]; // значения этих осей в крайнем положении
    private readonly AxisControl[] bound = new AxisControl[3]; // 3 оси, которые уже назначены рулю, газу и тормозу
    private readonly Vector2[] ranges = new Vector2[3]; // покой и крайнее положение каждой оси
    private int step = -1;
    private float steeringCenter;
    private bool armed, configured;

// на Windows можем получать оси напрямую через SDK MOZA
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private static bool SdkConnected => MOZA.MozaWheelInput.IsConnected;
    private static Vector3 SdkAxes => new(MOZA.MozaWheelInput.Steering, MOZA.MozaWheelInput.Throttle, MOZA.MozaWheelInput.Brake);
#else
    private static bool SdkConnected => false;
    private static Vector3 SdkAxes => Vector3.zero;
#endif

    public bool Connected => configured ? IsBound(0) && IsBound(1) && IsBound(2)
        : SdkConnected;

    public void Reset() => armed = false;

    // восстанавливаем назначения осей и центр руля
    public void Bind()
    {
        Reset();
        configured = PlayerPrefs.HasKey(BindingKey + "0"); // проверяем наличие сохранённой калибровки
        steeringCenter = PlayerPrefs.GetFloat(CenterKey, configured ? PlayerPrefs.GetFloat(BindingKey + "0.rest") : 0f);
        if (!configured) return;

        for (int i = 0; i < bound.Length; i++) // загружаем сохранённые назначения руля, газа и тормоза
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
        // по F8 запоминаем показания при прямом руле и отпущенных педалях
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
        // по F7 обновляем только центр руля вне калибровки
        if (keyboard.f7Key.wasPressedThisFrame && step < 0 && Connected)
        {
            steeringCenter = configured ? bound[0].ReadUnprocessedValue() : SdkAxes.x;
            PlayerPrefs.SetFloat(CenterKey, steeringCenter);
            PlayerPrefs.Save();
        }
        if (step < 0) return;
        if (keyboard.escapeKey.wasPressedThisFrame) { step = -1; return; }
        if (!keyboard.f9Key.wasPressedThisFrame) return;

        // по F9 выбираем свободную ось с наибольшим отклонением от покоя
        AxisControl best = null;
        float movement = 0.2f; // игнорируем отклонения до 0,2 включительно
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

        // после трёх замеров сохраняем пути осей и их диапазоны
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

    // готовим значения руля, газа и тормоза для машины
    public bool TryRead(out Vector3 input)
    {
        input = Vector3.zero;
        if (!Connected)
        {
            Reset();
            return false;
        }

        // берём показания назначенных осей или данные SDK
        Vector3 axes = configured
            ? new Vector3(ReadAxis(0), ReadAxis(1), ReadAxis(2))
            : SdkAxes;
        // считаем поворот влево и вправо от сохранённого центра
        float center = configured ? Normalize(0, steeringCenter) : steeringCenter;
        float steering = axes.x >= center ? Mathf.InverseLerp(center, 1f, axes.x)
            : -Mathf.InverseLerp(center, -1f, axes.x);
        // усиливаем небольшие повороты, сохраняя центр и упоры
        float remaining = 1f - Mathf.Abs(steering);
        steering = Mathf.Lerp(steering, Mathf.Sign(steering) * (1f - remaining * remaining * remaining), steeringResponse);
        // убираем небольшие нажатия в мёртвой зоне педалей
        var normalized = new Vector3(steering, Mathf.InverseLerp(pedalDeadZone, 1f, axes.y),
            Mathf.InverseLerp(pedalDeadZone, 1f, axes.z));

        // ждём отпускания обеих педалей после подключения
        armed |= normalized.y == 0f && normalized.z == 0f;
        if (armed) input = normalized;
        return armed;
    }

    // храним центр отдельно для ручной калибровки и SDK
    private string CenterKey => BindingKey + (configured ? "center" : "sdkCenter");
    private bool IsBound(int i) => Available(bound[i]) && ranges[i].x != ranges[i].y;
    private float ReadAxis(int i) => Normalize(i, bound[i].ReadUnprocessedValue());
    // принимаем положение покоя за ноль, а измеренный упор за единицу
    private float Normalize(int i, float value) => (value - ranges[i].x) / (ranges[i].y - ranges[i].x);

    private static bool Available(AxisControl axis) => axis != null && axis.device.added && axis.device.enabled;
}
