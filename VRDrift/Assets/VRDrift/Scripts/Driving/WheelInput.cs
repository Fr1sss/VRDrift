using System;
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

    private readonly AxisControl[] bound = new AxisControl[3]; // 3 оси, которые уже назначены рулю, газу и тормозу
    private readonly Vector2[] ranges = new Vector2[3]; // покой и крайнее положение каждой оси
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

    // учитываем калибровку из прошлых версий, если она сохранилась
    public void Bind()
    {
        Reset();
        configured = PlayerPrefs.HasKey(BindingKey + "0"); // проверяем наличие сохранённой калибровки
        steeringCenter = PlayerPrefs.GetFloat(CenterKey, configured ? PlayerPrefs.GetFloat(BindingKey + "0.rest") : 0f);
        if (!configured) return;

        for (int i = 0; i < bound.Length; i++) // загружаем сохранённые назначения руля, газа и тормоза
        {
            bound[i] = InputSystem.FindControl(PlayerPrefs.GetString(BindingKey + i)) as AxisControl; //ищем ось как ввод
            ranges[i] = new Vector2(PlayerPrefs.GetFloat(BindingKey + i + ".rest"),
                PlayerPrefs.GetFloat(BindingKey + i + ".pressed"));                    //сохр. 2 значения оси
        }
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
