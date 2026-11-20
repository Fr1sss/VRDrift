using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DriftDetector))]
public sealed class DriftDetectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        // показываем результат определения дрифта во время заезда
        if (Application.isPlaying)
        {
            var drift = (DriftDetector)target;
            EditorGUILayout.LabelField("Текущий угол", $"{drift.DriftAngle:F1}°");
            EditorGUILayout.LabelField("Состояние", drift.IsDrifting ? "В дрифте" : "Вне дрифта");
        }
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;
}
