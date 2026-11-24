using LogitechG29.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

[InputControlLayout(displayName = "Logitech G29", stateType = typeof(LogitechG29State))]
public sealed class G29Wheel : InputDevice
{
    // регистрируем схему HID до появления руля в игре и в редакторе
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        InputSystem.RegisterLayout<G29Wheel>(matches: new InputDeviceMatcher()
            .WithInterface("HID").WithCapability("vendorId", 0x046D)
            .WithCapability("productId", 0xC24F).WithCapability("usagePage", 1));
    }
}
