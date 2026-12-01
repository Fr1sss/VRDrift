#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System.ComponentModel;
using System.Diagnostics;
using _4DOF;
using UnityEngine;
using Debug = UnityEngine.Debug;

internal sealed class MotionDiagnostics
{
    private readonly double[] channels = new double[MotionTelemetryData.ChannelCount];
    private GUIStyle headingStyle, bodyStyle;
    private float nextRefresh, nextProcessCheck;
    private string receiver, lastStatus, details;

    // обновляем панель и пишем в Player.log только изменения состояния
    public void Refresh(MotionTelemetrySender sender, string motion)
    {
        float now = Time.unscaledTime;
        if (now < nextRefresh)
            return;
        nextRefresh = now + 0.25f;

        if (now >= nextProcessCheck)
        {
            receiver = XdofProcessStatus();
            nextProcessCheck = now + 1f;
        }

        var (writes, age, error) = sender.ReadStatus(channels);
        string writer = error != null ? "ошибка записи, повторяем попытку"
            : !sender.IsSending ? "остановлена"
            : writes == 0 ? "запуск"
            : age > 0.5 ? "нет свежих записей" : "работает";
        string status = $"Запись в память: {writer}\n{receiver}\n{motion}";
        if (error != null)
            status += $"\n{error}";

        if (lastStatus != status)
        {
            if (error != null)
                Debug.LogWarning($"[4DOF] {MotionTelemetrySender.MapName}\n{status}");
            else
                Debug.Log($"[4DOF] {MotionTelemetrySender.MapName}\n{status}");
            lastStatus = status;
        }

        details = $"{status}\nПриём данных и состояние кресла: неизвестны\n{MotionTelemetrySender.MapName}";
        if (writes == 0)
        {
            details += "\nУспешных записей пока нет";
            return;
        }

        details += $"\nЗаписей: {writes}  ·  Последняя: {age:F2} с назад" +
            $"\nТангаж {channels[0]:F2}°   Рыскание {channels[1]:F2}°   Крен {channels[2]:F2}°" +
            $"\nСкорость XYZ, м/с: {channels[3]:F2} / {channels[4]:F2} / {channels[5]:F2}";
    }

    // рисуем поверх окна игрока, не перехватывая управление меню
    public void Draw()
    {
        if (details == null || Event.current.type != EventType.Repaint)
            return;

        headingStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
        bodyStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = false };
        const float margin = 12f;
        float width = Mathf.Min(424f, Screen.width - margin * 2f);
        float x = Screen.width - width - margin;
        var content = new GUIContent(details);
        var body = new Rect(x + 10f, margin + 34f, width - 20f, bodyStyle.CalcHeight(content, width - 20f));

        Color oldColor = GUI.color;
        GUI.color = new Color(0.06f, 0.08f, 0.12f, 0.94f);
        GUI.DrawTexture(new Rect(x, margin, width, body.height + 45f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(body.x, margin + 7f, body.width, 25f), "4DOF / ДИАГНОСТИКА", headingStyle);
        GUI.Label(body, content, bodyStyle);
        GUI.color = oldColor;
    }

    private static string XdofProcessStatus()
    {
        try
        {
            return HasProcess("X-DOF") || HasProcess("XDOF")
                ? "X-DOF: процесс запущен"
                : "X-DOF: процесс не найден";
        }
        catch (Win32Exception error)
        {
            return $"X-DOF: ошибка поиска процесса ({error.NativeErrorCode})";
        }
    }

    private static bool HasProcess(string name)
    {
        Process[] processes = Process.GetProcessesByName(name);
        foreach (Process process in processes)
            process.Dispose();
        return processes.Length > 0;
    }
}
#endif
