using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FantaLandia.Fisica
{
    /// <summary>I tasti del laboratorio di fisica (nuovo Input System o vecchio Input Manager).</summary>
    public static class LabInput
    {
#if ENABLE_INPUT_SYSTEM
        static Keyboard Kb => Keyboard.current;
        static Mouse Ms => Mouse.current;
        static bool Held(Key k) => Kb != null && Kb[k].isPressed;
        static bool Pressed(Key k) => Kb != null && Kb[k].wasPressedThisFrame;

        public static Vector2 Move => new Vector2((Held(Key.D) ? 1f : 0f) - (Held(Key.A) ? 1f : 0f), (Held(Key.W) ? 1f : 0f) - (Held(Key.S) ? 1f : 0f));
        public static Vector2 Look => Ms != null ? Ms.delta.ReadValue() * 0.1f : Vector2.zero;
        public static float Zoom => Ms != null ? Ms.scroll.ReadValue().y / 120f : 0f;
        public static bool Run => Held(Key.LeftShift);
        public static bool Crouch => Held(Key.C) || Held(Key.LeftCtrl);
        public static bool Jump => Pressed(Key.Space);
        public static bool ToggleView => Pressed(Key.V);
        public static bool ToggleHelp => Pressed(Key.F1);
        public static bool ReleaseMouse => Pressed(Key.Escape);
        public static bool Click => Ms != null && Ms.leftButton.wasPressedThisFrame;
        public static bool ResetLab => Pressed(Key.R);
#else
        public static Vector2 Move => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        public static float Zoom => Input.mouseScrollDelta.y;
        public static bool Run => Input.GetKey(KeyCode.LeftShift);
        public static bool Crouch => Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
        public static bool Jump => Input.GetKeyDown(KeyCode.Space);
        public static bool ToggleView => Input.GetKeyDown(KeyCode.V);
        public static bool ToggleHelp => Input.GetKeyDown(KeyCode.F1);
        public static bool ReleaseMouse => Input.GetKeyDown(KeyCode.Escape);
        public static bool Click => Input.GetMouseButtonDown(0);
        public static bool ResetLab => Input.GetKeyDown(KeyCode.R);
#endif
    }
}
