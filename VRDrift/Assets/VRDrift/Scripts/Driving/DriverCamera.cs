using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

[DisallowMultipleComponent]
[AddComponentMenu("VR Drift/Driver Camera")]
[RequireComponent(typeof(Camera))]
public sealed class DriverCamera : TrackedPoseDriver
{
    [SerializeField, InspectorName("Положение головы относительно машины")]
    private Vector3 seatPosition = new(0f, 1.25f, 0.2f);

    private Pose desktopPose;
    private bool headsetActive;
    private readonly List<XRInputSubsystem> xrInputs = new();

    protected override void Awake()
    {
        desktopPose = new Pose(transform.localPosition, transform.localRotation);
        positionInput = CreateHeadAction("centerEyePosition", "Vector3");
        rotationInput = CreateHeadAction("centerEyeRotation", "Quaternion");
        trackingStateInput = CreateHeadAction("trackingState", "Integer");
    }

    private static InputActionProperty CreateHeadAction(string control, string type)
    {
        return new InputActionProperty(new InputAction(
            control, InputActionType.Value, "<XRHMD>/" + control, expectedControlType: type));
    }

    // при появлении шлема ставим камеру на место водителя
    protected override void SetLocalTransform(Vector3 position, Quaternion rotation)
    {
        if (rotationInput.action.controls.Count == 0)
        {
            if (headsetActive)
                transform.SetLocalPositionAndRotation(desktopPose.position, desktopPose.rotation);
            headsetActive = false;
            return;
        }

        if (!headsetActive)
        {
            headsetActive = true;
            SubsystemManager.GetSubsystems(xrInputs);
            foreach (var input in xrInputs)
                if (input.running)
                    input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
            transform.SetLocalPositionAndRotation(seatPosition, Quaternion.identity);
        }

        base.SetLocalTransform(seatPosition + position, rotation);
    }

    protected override void OnDestroy()
    {
        positionInput.action?.Dispose();
        rotationInput.action?.Dispose();
        trackingStateInput.action?.Dispose();
    }
}
