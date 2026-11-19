using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DriftDetector))]
public sealed class DriftDetectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        Field("minDriftSpeed", "Минимальная скорость, км/ч");
        Field("minDriftAngle", "Минимальный угол, °");
        Field("maxDriftAngle", "Максимальный угол, °");
        serializedObject.ApplyModifiedProperties();

        // показываем результат определения дрифта во время заезда
        if (Application.isPlaying)
        {
            var drift = (DriftDetector)target;
            EditorGUILayout.LabelField("Текущий угол", $"{drift.DriftAngle:F1}°");
            EditorGUILayout.LabelField("Состояние", drift.IsDrifting ? "В дрифте" : "Вне дрифта");
        }
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    private void Field(string name, string label) =>
        EditorGUILayout.PropertyField(serializedObject.FindProperty(name), new GUIContent(label));
}
