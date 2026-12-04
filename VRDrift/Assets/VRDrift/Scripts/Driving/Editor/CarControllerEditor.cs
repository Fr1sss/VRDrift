using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CarController))]
public class CarControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true))
            Draw("m_Script", "Скрипт");
        Draw("frontLeft", "Переднее левое колесо");
        Draw("frontRight", "Переднее правое колесо");
        Draw("rearLeft", "Заднее левое колесо");
        Draw("rearRight", "Заднее правое колесо");
        Draw("steering", "Действие руля");
        Draw("throttle", "Действие газа");
        Draw("brake", "Действие тормоза");
        Draw("useWheel", "Ввод с руля и педалей");
        var calibration = serializedObject.FindProperty("wheel");
        calibration.isExpanded = EditorGUILayout.Foldout(calibration.isExpanded, "Калибровка руля и педалей", true);
        if (calibration.isExpanded)
        {
            using var indent = new EditorGUI.IndentLevelScope();
            Draw("wheel.steeringResponse", "Чувствительность MOZA");
            Draw("wheel.pedalDeadZone", "Мёртвая зона педалей");
        }
        Draw("driveTorqueFD", "Тяга");
        Draw("speedLimitKmh", "Предел скорости, км/ч");
        Draw("wheelHighSpeedAngle", "Угол от руля на предельной скорости, град");
        Draw("steeringSpeed", "Скорость A/D, град/с");
        serializedObject.ApplyModifiedProperties();

        if (!Application.isPlaying || !serializedObject.FindProperty("useWheel").boolValue)
            return;

        var car = (CarController)target;
        var wheel = car.Wheel;
        EditorGUILayout.LabelField("Устройство", wheel.Status);
        EditorGUILayout.LabelField("Руль / газ / тормоз", Format(wheel.Normalized, "F2"));
        if (wheel.Connected && !car.InputReady)
            EditorGUILayout.HelpBox("Отпустите обе педали для начала движения.", MessageType.Info);
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    private void Draw(string path, string label) =>
        EditorGUILayout.PropertyField(serializedObject.FindProperty(path), new GUIContent(label));

    private static string Format(Vector3 value, string format) =>
        $"{value.x.ToString(format)} / {value.y.ToString(format)} / {value.z.ToString(format)}";
}
