using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CarController))]
public class CarControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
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

    private static string Format(Vector3 value, string format) =>
        $"{value.x.ToString(format)} / {value.y.ToString(format)} / {value.z.ToString(format)}";
}
