#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.XInput;

namespace SpaceGirl
{
    /// <summary>Recognizes the Bluetooth Xbox Series pad even when macOS supplies a personalized name.</summary>
    internal static class MacXboxController
    {
        /// <summary>Match the Series controller's 17-byte HID report before the UI and gameplay resolve controls.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            InputSystem.RegisterLayoutMatcher(nameof(XboxGamepadMacOSWireless),
                new InputDeviceMatcher().WithInterface("HID").WithManufacturer("Microsoft")
                    .WithCapability("vendorId", 0x045E).WithCapability("productId", 0x0B13)
                    .WithCapability("usagePage", 1).WithCapability("usage", 5)
                    .WithCapability("inputReportSize", 17));
        }
    }
}
#endif
