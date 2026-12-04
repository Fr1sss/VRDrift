using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

[DisallowMultipleComponent]
[AddComponentMenu("VR Drift/Driver Camera")]
[RequireComponent(typeof(Camera))]
public sealed class DriverCamera : TrackedPoseDriver
{
    [SerializeField, InspectorLabel("Положение головы относительно машины")]
    private Vector3 seatPosition = new(0f, 1.25f, 0.2f);

    private Pose desktopPose;

    protected override void Awake()
    {
        base.Awake();
        desktopPose = new Pose(transform.localPosition, transform.localRotation);
        positionInput = CreateHeadAction("centerEyePosition", "Vector3");
        rotationInput = CreateHeadAction("centerEyeRotation", "Quaternion");
        trackingStateInput = CreateHeadAction("trackingState", "Integer");
    }

    private static InputActionProperty CreateHeadAction(string control, string type) =>
        new(new InputAction(control, binding: "<XRHMD>/" + control, expectedControlType: type));

    // при появлении шлема ставим камеру на место водителя
    protected override void SetLocalTransform(Vector3 position, Quaternion rotation)
    {
        if (rotationInput.action.controls.Count > 0)
            base.SetLocalTransform(seatPosition + position, rotation);
        else
            transform.SetLocalPositionAndRotation(desktopPose.position, desktopPose.rotation);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        positionInput.action.Dispose();
        rotationInput.action.Dispose();
        trackingStateInput.action.Dispose();
    }
}
