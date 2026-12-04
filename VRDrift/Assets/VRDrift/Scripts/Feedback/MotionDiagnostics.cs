#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
using _4DOF;
using UnityEngine;

internal sealed class MotionDiagnostics
{
    private readonly double[] channels = new double[MotionTelemetryData.ChannelCount];
    private float nextRefresh;
    private string lastStatus, details;

    // показываем только подтверждённую запись в общую память
    public void Refresh(MotionTelemetrySender sender, string motion)
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.25f;

        var (writes, age, error) = sender.ReadStatus(channels);
        string writer = error ?? (!sender.IsSending ? "остановлена" : writes == 0 ? "запуск"
            : age > 0.5 ? "нет свежих записей" : "работает");
        string status = $"4DOF · запись: {writer}\n{motion}";
        if (lastStatus != status)
        {
            if (error == null) Debug.Log(status);
            else Debug.LogWarning(status);
            lastStatus = status;
        }

        details = $"{status}\n{MotionTelemetrySender.MapName}\n" +
            $"Записей {writes} · последняя {age:F2} с назад\n" +
            $"Тангаж {channels[0]:F2} · крен {channels[1]:F2} · рыскание {channels[2]:F2}\n" +
            $"Вдоль {channels[3]:F2} · поперёк {channels[4]:F2} · вверх {channels[5]:F2}";
    }

    public void Draw()
    {
        if (details != null && Event.current.type == EventType.Repaint)
            GUI.Box(new Rect(Screen.width - 352, 70, 344, 110), details);
    }
}
#endif
