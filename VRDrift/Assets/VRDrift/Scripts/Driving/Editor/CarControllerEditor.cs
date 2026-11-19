using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CarController))]
public class CarControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!Application.isPlaying)
            return;

        // выводим только данные текущего заезда, параметры рисует Unity
        var car = (CarController)target;
        EditorGUILayout.LabelField("Текущий угол", $"{car.DriftAngle:F1}°");
        EditorGUILayout.LabelField("Состояние", car.IsDrifting ? "В дрифте" : "Вне дрифта");
        if (!serializedObject.FindProperty("useWheel").boolValue)
            return;

        var wheel = car.Wheel;
        EditorGUILayout.LabelField("Устройство", wheel.Device?.displayName ?? "Не найдено");
        EditorGUILayout.LabelField("Оси (руль / газ / тормоз)", Format(wheel.Raw, "F4"));
        EditorGUILayout.LabelField("Ввод (руль / газ / тормоз)", Format(wheel.Normalized, "F2"));
        if (wheel.Device == null)
            EditorGUILayout.HelpBox("Проверьте подключение и название модели.", MessageType.Warning);
        else if (!wheel.AxesAssigned || !wheel.CalibrationValid)
            EditorGUILayout.HelpBox("Проверьте три независимые оси и их калибровку.", MessageType.Warning);
        else if (!car.InputReady)
            EditorGUILayout.HelpBox("Отпустите обе педали для начала движения.", MessageType.Info);
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    private static string Format(Vector3 value, string format) =>
        $"{value.x.ToString(format)} / {value.y.ToString(format)} / {value.z.ToString(format)}";
}
