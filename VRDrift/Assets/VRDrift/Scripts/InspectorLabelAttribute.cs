using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// подставляем русскую подпись, сохраняя имя поля и стандартный редактор Unity
public sealed class InspectorLabelAttribute : PropertyAttribute
{
    public string Text { get; }

    public InspectorLabelAttribute(string text)
    {
        Text = text;
        order = -100; // задаём ранний порядок обработки атрибута
    }
}

// в редакторе меняем только подпись поля и сохраняем всплывающую подсказку
#if UNITY_EDITOR
[CustomPropertyDrawer(typeof(InspectorLabelAttribute))]
internal sealed class InspectorLabelDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
        EditorGUI.GetPropertyHeight(property, label, true);

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) =>
        EditorGUI.PropertyField(position, property, new GUIContent(((InspectorLabelAttribute)attribute).Text, label.tooltip), true);
}
#endif
