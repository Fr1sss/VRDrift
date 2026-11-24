using UnityEngine;
using UnityEngine.InputSystem;

// на стенде окно игры часто без фокуса: оператор работает в X-DOF, Link и G HUB
public static class StandInputSettings
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        // не отключаем руль и педали, когда окно теряет фокус
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        // в Play Mode ввод с руля идёт в игру и без фокуса на Game View
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
    }
}
