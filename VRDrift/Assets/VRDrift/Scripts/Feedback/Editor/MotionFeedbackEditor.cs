using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MotionFeedback)), CanEditMultipleObjects]
public sealed class MotionFeedbackEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true))
            Draw("m_Script", "Скрипт");
        Draw("intensity", "Интенсивность");
        Draw("smoothing", "Сглаживание, с");
        Draw("pitchPerG", "Тангаж, град/G");
        Draw("rollPerG", "Крен, град/G");
        Draw("impactPitch", "Наклон от продольного удара, град на м/с");
        Draw("impactRoll", "Крен от бокового удара, град на м/с");
#if UNITY_EDITOR_WIN
        Draw("tactileGain", "Сила тактильных эффектов");
#endif
        serializedObject.ApplyModifiedProperties();
    }

    private void Draw(string path, string label) =>
        EditorGUILayout.PropertyField(serializedObject.FindProperty(path), new GUIContent(label));
}
