using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CarController))]
public class CarControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // показываем поля с русскими названиями
        serializedObject.Update();
        Field("frontLeft", "Переднее левое колесо");
        Field("frontRight", "Переднее правое колесо");
        Field("rearLeft", "Заднее левое колесо");
        Field("rearRight", "Заднее правое колесо");
        Field("steering", "Руль");
        Field("throttle", "Газ");
        Field("brake", "Тормоз");
        Field("maxSteerAngle", "Максимальный угол поворота");
        Field("steerSpeed", "Скорость поворота колёс, град/с");
        Field("highSpeedSteerFactor", "Доля угла на максимальной скорости");
        Field("driveTorqueFD", "Сила тяги вперёд");
        Field("driveTorqueBD", "Сила тяги назад");
        Field("brakeTorque", "Сила торможения");
        Field("coastBrakeTorque", "Замедление без газа");
        Field("speedLimitKmh", "Ограничение скорости, км/ч");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Дрифт", EditorStyles.boldLabel);
        Field("minDriftSpeed", "Минимальная скорость, км/ч");
        Field("minDriftAngle", "Минимальный угол, °");
        Field("maxDriftAngle", "Максимальный угол, °");
        if (Application.isPlaying)
        {
            var car = (CarController)target;
            EditorGUILayout.LabelField("Текущий угол", $"{car.DriftAngle:F1}°");
            EditorGUILayout.LabelField("Состояние", car.IsDrifting ? "В дрифте" : "Вне дрифта");
        }
        serializedObject.ApplyModifiedProperties();
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    private void Field(string property, string label)
    {
        EditorGUILayout.PropertyField(serializedObject.FindProperty(property), new GUIContent(label));
    }
}
