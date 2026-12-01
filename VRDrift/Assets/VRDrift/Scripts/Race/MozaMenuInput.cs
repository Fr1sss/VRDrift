using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(EventSystem))]
public sealed class MozaMenuInput : MonoBehaviour
{
    [SerializeField, InspectorName("Кнопка «Назад»")] private Button backButton;
    [SerializeField, InspectorName("Кнопка завершения заезда")] private Button finishButton;

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
    private EventSystem events;
    private AxisEventData move;
    private BaseEventData submit;

    private void Awake()
    {
        events = GetComponent<EventSystem>();
        move = new AxisEventData(events);
        submit = new BaseEventData(events);
    }

    // передаём нажатия через штатную навигацию Unity UI
    private void Update()
    {
        if (!MOZA.MozaWheelInput.IsConnected || !events.isActiveAndEnabled)
            return;

        if (Pressed(MOZA.MozaButton.B, MOZA.MozaButton.LeftPaddle) && Available(backButton))
        {
            Activate(backButton.gameObject);
            return;
        }

        var direction = ReadDirection();
        bool confirm = Pressed(MOZA.MozaButton.A, MOZA.MozaButton.RightPaddle);
        if (direction == MoveDirection.None && !confirm)
            return;

        var selected = events.currentSelectedGameObject;
        if (!selected || !Available(selected.GetComponent<Selectable>()))
        {
            selected = Available(finishButton) ? finishButton.gameObject : events.firstSelectedGameObject;
            if (!selected || !Available(selected.GetComponent<Selectable>()))
                return;
            events.SetSelectedGameObject(selected);
            if (!Available(finishButton))
                return;
        }

        if (confirm)
            Activate(selected);
        else
        {
            move.Reset();
            move.moveDir = direction;
            ExecuteEvents.Execute(selected, move, ExecuteEvents.moveHandler);
        }
    }

    private void Activate(GameObject button)
    {
        submit.Reset();
        ExecuteEvents.Execute(button, submit, ExecuteEvents.submitHandler);
    }

    private static bool Available(Selectable control) => control && control.isActiveAndEnabled && control.IsInteractable();

    private static bool Pressed(MOZA.MozaButton left, MOZA.MozaButton right) =>
        MOZA.MozaWheelInput.GetButtonDown(left) || MOZA.MozaWheelInput.GetButtonDown(right);

    private static MoveDirection ReadDirection()
    {
        if (Pressed(MOZA.MozaButton.DpadUp, MOZA.MozaButton.RightDpadUp)) return MoveDirection.Up;
        if (Pressed(MOZA.MozaButton.DpadDown, MOZA.MozaButton.RightDpadDown)) return MoveDirection.Down;
        if (Pressed(MOZA.MozaButton.DpadLeft, MOZA.MozaButton.RightDpadLeft)) return MoveDirection.Left;
        if (Pressed(MOZA.MozaButton.DpadRight, MOZA.MozaButton.RightDpadRight)) return MoveDirection.Right;
        return MoveDirection.None;
    }
#endif
}

