using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

[DisallowMultipleComponent]
[AddComponentMenu("VR Drift/Driver Camera")]
[RequireComponent(typeof(Camera))]
public sealed class DriverCamera : TrackedPoseDriver
{
    [SerializeField, InspectorLabel("Положение головы относительно машины")]
    private Vector3 seatPosition = new(0f, 1.25f, 0.2f);

    private Pose desktopPose;
    private Quaternion trackingRotation = Quaternion.identity;
    private Vector3 trackingPosition;
    private bool recenterPending = true;
    // откладываем центрирование до получения данных шлема
    public void Recenter() => recenterPending = true;

    // запоминаем исходный вид для игры на мониторе
    protected override void Awake()
    {
        base.Awake();
        desktopPose = new Pose(transform.localPosition, transform.localRotation);
    }

// кнопкой X на руле заново задаём центр обзора
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
    private void LateUpdate()
    {
        if (MOZA.MozaWheelInput.GetButtonDown(MOZA.MozaButton.X)) Recenter();
    }
#endif

    protected override void SetLocalTransform(Vector3 position, Quaternion rotation)
    {
        // без источника вращения возвращаем обычный вид
        if (rotationInput.action.controls.Count == 0)
        {
            recenterPending = true;
            transform.SetLocalPositionAndRotation(desktopPose.position, desktopPose.rotation);
            return;
        }

        // совмещаем текущую позу шлема с исходным видом водителя
        const InputTrackingState required = InputTrackingState.Position | InputTrackingState.Rotation;
        var tracking = (InputTrackingState)trackingStateInput.action.ReadValue<int>();
        if (recenterPending)
        {
            if ((tracking & required) != required) return; // ждём и положение, и поворот

            trackingRotation = desktopPose.rotation * Quaternion.Inverse(rotation);
            trackingPosition = desktopPose.position + seatPosition - trackingRotation * position;
            recenterPending = false;
        }

        // применяем смещение к каждому новому движению головы
        base.SetLocalTransform(trackingPosition + trackingRotation * position, trackingRotation * rotation);
    }

    // освобождаем действия ввода при удалении камеры
    protected override void OnDestroy()
    {
        base.OnDestroy();
        positionInput.action.Dispose();
        rotationInput.action.Dispose();
        trackingStateInput.action.Dispose();
    }
}
