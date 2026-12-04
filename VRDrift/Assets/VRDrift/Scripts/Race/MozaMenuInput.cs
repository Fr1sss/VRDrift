using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
using MOZA;
#endif

[RequireComponent(typeof(EventSystem)), DefaultExecutionOrder(-100)]
public sealed class MozaMenuInput : MonoBehaviour
{
    [SerializeField, InspectorName("Кнопка «Назад»")] private Button backButton;
    [SerializeField, InspectorName("Кнопка завершения заезда")] private Button finishButton;
    [SerializeField, Range(0.01f, 0.25f), InspectorName("Шаг громкости с руля")] private float volumeStep = 0.05f;

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
    private EventSystem events;
    private AxisEventData move;
    private BaseEventData submit;
    private MoveDirection heldDirection = MoveDirection.None;
    private Slider repeatingSlider;
    private float nextVolumeStep;
    private bool restoreNavigation;

    private void Awake()
    {
        events = GetComponent<EventSystem>();
        move = new AxisEventData(events);
        submit = new BaseEventData(events);
    }

    // передаём нажатия через штатную навигацию Unity UI
    private void Update()
    {
        if (!MozaWheelInput.IsConnected || !events.isActiveAndEnabled)
        {
            heldDirection = MoveDirection.None;
            return;
        }

        var held = ReadDirection(true);
        var direction = held != MoveDirection.None ? held : ReadDirection(false);
        bool firstPress = heldDirection == MoveDirection.None;
        bool released = !firstPress && held == MoveDirection.None;
        if (firstPress || released)
        {
            heldDirection = held;
            repeatingSlider = null;
        }

        bool back = Pressed(MozaButton.B, MozaButton.LeftPaddle);
        bool start = MozaWheelInput.GetButtonDown(MozaButton.Start);
        bool confirm = start || Pressed(MozaButton.A, MozaButton.RightPaddle);
        // на кадрах ввода MOZA штатный модуль продолжает обрабатывать указатель
        if (direction != MoveDirection.None || released || back || confirm)
        {
            restoreNavigation = events.sendNavigationEvents;
            events.sendNavigationEvents = false;
        }

        if (back && Available(backButton))
        {
            Activate(backButton.gameObject);
            return;
        }

        if (Time.timeScale > 0f)
        {
            if (start && Available(finishButton)) Activate(finishButton.gameObject);
            return;
        }

        if (direction == MoveDirection.None && !confirm)
            return;

        var selected = events.currentSelectedGameObject;
        if (!selected || !Available(selected.GetComponent<Selectable>()))
        {
            selected = Available(backButton) ? backButton.gameObject : events.firstSelectedGameObject;
            if (!selected || !Available(selected.GetComponent<Selectable>()))
                return;
            events.SetSelectedGameObject(selected);
        }

        if (confirm)
            Activate(selected);
        else if (selected.TryGetComponent(out Slider slider) && direction is MoveDirection.Left or MoveDirection.Right)
        {
            // удержание повторяется только на выбранном ползунке и работает на паузе
            if (!firstPress && (held != heldDirection || repeatingSlider != slider || Time.unscaledTime < nextVolumeStep))
                return;
            slider.normalizedValue += direction == MoveDirection.Right ? volumeStep : -volumeStep;
            repeatingSlider = slider;
            nextVolumeStep = Time.unscaledTime + (firstPress ? 0.4f : 0.12f);
        }
        else if (firstPress)
        {
            // в главном меню кнопки стоят в ряд, в настройках — в столбец
            if (!Available(backButton))
                direction = direction switch
                {
                    MoveDirection.Up => MoveDirection.Left,
                    MoveDirection.Down => MoveDirection.Right,
                    _ => direction
                };
            move.Reset();
            move.moveDir = direction;
            ExecuteEvents.Execute(selected, move, ExecuteEvents.moveHandler);
        }
    }

    private void LateUpdate()
    {
        if (restoreNavigation)
            events.sendNavigationEvents = true;
        restoreNavigation = false;
    }

    private void OnDisable()
    {
        LateUpdate();
        heldDirection = MoveDirection.None;
    }

    private void Activate(GameObject button)
    {
        submit.Reset();
        ExecuteEvents.Execute(button, submit, ExecuteEvents.submitHandler);
    }

    private static bool Available(Selectable control) => control && control.isActiveAndEnabled && control.IsInteractable();

    private static bool Pressed(MozaButton left, MozaButton right, bool held = false) => held
        ? MozaWheelInput.GetButton(left) || MozaWheelInput.GetButton(right)
        : MozaWheelInput.GetButtonDown(left) || MozaWheelInput.GetButtonDown(right);

    private static MoveDirection ReadDirection(bool held)
    {
        if (Pressed(MozaButton.DpadUp, MozaButton.RightDpadUp, held)) return MoveDirection.Up;
        if (Pressed(MozaButton.DpadDown, MozaButton.RightDpadDown, held)) return MoveDirection.Down;
        if (Pressed(MozaButton.DpadLeft, MozaButton.RightDpadLeft, held)) return MoveDirection.Left;
        if (Pressed(MozaButton.DpadRight, MozaButton.RightDpadRight, held)) return MoveDirection.Right;
        return MoveDirection.None;
    }
#endif
}

