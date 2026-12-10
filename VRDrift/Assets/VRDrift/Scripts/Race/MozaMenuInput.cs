using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
using MOZA;
#endif

// обрабатываем руль после опроса MOZA и до штатного EventSystem
[RequireComponent(typeof(EventSystem)), DefaultExecutionOrder(-1100)]
public sealed class MozaMenuInput : MonoBehaviour
{
    [SerializeField, InspectorLabel("Кнопка «Назад»")] private Button backButton;
    [SerializeField, InspectorLabel("Кнопка завершения заезда")] private Button finishButton;
    public GameObject RacePanel => finishButton.transform.parent.gameObject;
    [SerializeField, Range(0.01f, 0.25f), InspectorLabel("Шаг громкости с руля")] private float volumeStep = 0.05f;

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
    private EventSystem events;
    private AxisEventData move;
    private MoveDirection heldDirection = MoveDirection.None;
    private Slider volumeSlider;
    private float nextVolumeStep;
    private bool restoreNavigation;

    private void Awake()
    {
        events = GetComponent<EventSystem>();
        move = new AxisEventData(events);
    }

    private void Update()
    {
        if (!MozaWheelInput.IsConnected)
        {
            heldDirection = MoveDirection.None;
            return;
        }

        var held = ReadDirection(false);
        var direction = held != MoveDirection.None ? held : ReadDirection(true);
        bool newPress = direction != MoveDirection.None && direction != heldDirection;
        heldDirection = held;

        bool start = MozaWheelInput.GetButtonDown(MozaButton.Start);
        bool confirm = start || MozaWheelInput.GetButtonDown(MozaButton.A) || MozaWheelInput.GetButtonDown(MozaButton.RightPaddle);
        bool back = MozaWheelInput.GetButtonDown(MozaButton.B) || MozaWheelInput.GetButtonDown(MozaButton.LeftPaddle);
        if (direction == MoveDirection.None && !confirm && !back) return;

        // на этих кадрах штатный модуль обрабатывает указатель, а навигацию ведёт руль
        restoreNavigation = events.sendNavigationEvents;
        events.sendNavigationEvents = false;
        bool settingsOpen = Available(backButton);
        if (Available(finishButton))
        {
            if (start) finishButton.onClick.Invoke();
            return;
        }
        if (back && settingsOpen)
        {
            backButton.onClick.Invoke();
            return;
        }

        var selected = events.currentSelectedGameObject?.GetComponent<Selectable>();
        if (!Available(selected))
        {
            selected = settingsOpen ? backButton : events.firstSelectedGameObject?.GetComponent<Selectable>();
            if (!Available(selected)) return;
            selected.Select();
        }
        if (confirm && selected is Button button) button.onClick.Invoke();
        else if (selected is Slider slider && direction is MoveDirection.Left or MoveDirection.Right)
        {
            // удержание меняет громкость даже при остановленной физике
            if (!newPress && (slider != volumeSlider || Time.unscaledTime < nextVolumeStep)) return;
            slider.normalizedValue += direction == MoveDirection.Right ? volumeStep : -volumeStep;
            volumeSlider = slider;
            nextVolumeStep = Time.unscaledTime + (newPress ? 0.4f : 0.12f);
        }
        else if (newPress)
        {
            move.Reset();
            move.moveDir = (settingsOpen, direction) switch
            {
                (false, MoveDirection.Up) => MoveDirection.Left,
                (false, MoveDirection.Down) => MoveDirection.Right,
                _ => direction
            };
            selected.OnMove(move);
        }
    }

    private void LateUpdate()
    {
        if (restoreNavigation) events.sendNavigationEvents = true;
        restoreNavigation = false;
    }

    private void OnDisable()
    {
        LateUpdate();
        heldDirection = MoveDirection.None;
    }

    private static bool Available(Selectable control) => control && control.isActiveAndEnabled && control.IsInteractable();

    private static MoveDirection ReadDirection(bool down)
    {
        if (ReadButton(MozaButton.DpadUp, MozaButton.RightDpadUp, down)) return MoveDirection.Up;
        if (ReadButton(MozaButton.DpadDown, MozaButton.RightDpadDown, down)) return MoveDirection.Down;
        if (ReadButton(MozaButton.DpadLeft, MozaButton.RightDpadLeft, down)) return MoveDirection.Left;
        if (ReadButton(MozaButton.DpadRight, MozaButton.RightDpadRight, down)) return MoveDirection.Right;
        return MoveDirection.None;
    }

    private static bool ReadButton(MozaButton left, MozaButton right, bool down) => down
        ? MozaWheelInput.GetButtonDown(left) || MozaWheelInput.GetButtonDown(right)
        : MozaWheelInput.GetButton(left) || MozaWheelInput.GetButton(right);
#endif
}
