using UnityEngine;
using UnityEngine.InputSystem;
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
    private InputAction recenter;

    protected override void Awake()
    {
        base.Awake();
        desktopPose = new Pose(transform.localPosition, transform.localRotation);
        positionInput = CreateHeadAction("centerEyePosition", "Vector3");
        rotationInput = CreateHeadAction("centerEyeRotation", "Quaternion");
        trackingStateInput = CreateHeadAction("trackingState", "Integer");
        recenter = new InputAction("Recenter", InputActionType.Button,
            "<OculusTouchController>{LeftHand}/primaryButton");
        recenter.performed += _ => recenterPending = true;
        recenter.Enable();
    }

    private static InputActionProperty CreateHeadAction(string control, string type) =>
        new(new InputAction(control, binding: "<XRHMD>/" + control, expectedControlType: type));

    protected override void SetLocalTransform(Vector3 position, Quaternion rotation)
    {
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
            if ((tracking & required) != required) return;

            trackingRotation = desktopPose.rotation * Quaternion.Inverse(rotation);
            trackingPosition = desktopPose.position + seatPosition - trackingRotation * position;
            recenterPending = false;
        }

        base.SetLocalTransform(trackingPosition + trackingRotation * position, trackingRotation * rotation);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        recenter.Dispose();
        positionInput.action.Dispose();
        rotationInput.action.Dispose();
        trackingStateInput.action.Dispose();
    }
}
