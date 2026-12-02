using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace FantaLandia.Core
{
    /// <summary>
    /// Punto unico di lettura dell'input. Funziona sia con il nuovo Input System sia con il vecchio Input Manager.
    /// Il gameplay legge l'input solo da qui: per rimappare i tasti si tocca un solo file.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        static Keyboard Kb => Keyboard.current;
        static Mouse Ms => Mouse.current;

        static bool Held(Key k) => Kb != null && Kb[k].isPressed;
        static bool Pressed(Key k) => Kb != null && Kb[k].wasPressedThisFrame;
        static Gamepad Pad => Gamepad.current;

        // i tasti scelti dal giocatore (Bindings): un tasto, oppure "Mouse0/1/2"
        static bool BindHeld(string b, bool pressedOnly)
        {
            if (string.IsNullOrEmpty(b)) return false;
            if (b.StartsWith("Mouse"))
            {
                if (Ms == null) return false;
                var mb = b == "Mouse1" ? Ms.rightButton : b == "Mouse2" ? Ms.middleButton : Ms.leftButton;
                return pressedOnly ? mb.wasPressedThisFrame : mb.isPressed;
            }
            if (Kb == null || !System.Enum.TryParse(b, out Key k) || k == Key.None) return false;
            return pressedOnly ? Kb[k].wasPressedThisFrame : Kb[k].isPressed;
        }
        static bool PadButton(string b, bool pressedOnly)
        {
            if (Pad == null || string.IsNullOrEmpty(b)) return false;
            var c = Pad.TryGetChildControl<ButtonControl>(b);
            return c != null && (pressedOnly ? c.wasPressedThisFrame : c.isPressed);
        }
        static bool ActHeld(GameAction a) => BindHeld(Bindings.Key(a), false) || PadButton(Bindings.Pad(a), false);
        static bool ActPressed(GameAction a) => BindHeld(Bindings.Key(a), true) || PadButton(Bindings.Pad(a), true);
        static Vector2 Stick(Vector2 v)
        {
            float dz = FantaLandia.Horror.UI.GameSettings.DeadZone, m = v.magnitude;
            if (m <= dz) return Vector2.zero;
            return v / m * Mathf.Clamp01((m - dz) / (1f - dz));
        }

        /// <summary>Si sta usando il controller (per i suggerimenti a schermo).</summary>
        public static bool UsingPad => InputWatcher.UsingPad;

        public static Vector2 MousePosition => Ms != null ? Ms.position.ReadValue() : Vector2.zero;

        /// <summary>Scatti della rotellina: circa +1/-1 per scatto.</summary>
        public static float Scroll
        {
            get
            {
                if (Ms == null) return 0f;
                float y = Ms.scroll.ReadValue().y;
                return Mathf.Abs(y) > 10f ? y / 120f : y; // Windows riporta 120 per scatto
            }
        }

        public static bool LeftDown => Ms != null && Ms.leftButton.wasPressedThisFrame;
        public static bool LeftUp => Ms != null && Ms.leftButton.wasReleasedThisFrame;
        public static bool LeftHeld => Ms != null && Ms.leftButton.isPressed;
        public static bool RightDown => Ms != null && Ms.rightButton.wasPressedThisFrame;
        public static bool RightHeld => Ms != null && Ms.rightButton.isPressed;
        public static bool RightUp => Ms != null && Ms.rightButton.wasReleasedThisFrame;
        public static bool MiddleHeld => Ms != null && Ms.middleButton.isPressed;

        public static bool Shift => Kb != null && Kb.shiftKey.isPressed;
        public static bool Alt => Kb != null && Kb.altKey.isPressed;
        public static bool Ctrl => Kb != null && Kb.ctrlKey.isPressed;
        public static bool Deselect => Pressed(Key.Escape);

        public static Vector2 PanAxis
        {
            get
            {
                var v = new Vector2(
                    (Held(Key.D) || Held(Key.RightArrow) ? 1f : 0f) - (Held(Key.A) || Held(Key.LeftArrow) ? 1f : 0f),
                    (Held(Key.W) || Held(Key.UpArrow) ? 1f : 0f) - (Held(Key.S) || Held(Key.DownArrow) ? 1f : 0f));
                if (Pad != null) v += Stick(Pad.leftStick.ReadValue());
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static float RotateAxis => (Held(Key.E) ? 1f : 0f) - (Held(Key.Q) ? 1f : 0f);

        public static bool GaitCycle => Pressed(Key.R);
        public static bool GroupPaceToggle => Pressed(Key.G);
        public static bool FollowToggle => Pressed(Key.F);
        public static bool CenterCamera => Pressed(Key.Space);
        public static bool WallModeCycle => Pressed(Key.V);
        public static bool HelpToggle => Pressed(Key.F1);
        public static bool DebugSever => Pressed(Key.K);
        public static bool DebugRestore => Pressed(Key.L);
        public static bool DebugHit => Pressed(Key.J);
        public static bool DebugHeal => Pressed(Key.H);
        public static bool DebugProsthetic => Pressed(Key.P);

        // --- prima persona (horror)
        /// <summary>Quanto girare lo sguardo in questo frame (in "pixel di mouse"): il mouse, più la levetta destra del controller.</summary>
        public static Vector2 MouseDelta
        {
            get
            {
                Vector2 d = Ms != null ? Ms.delta.ReadValue() : Vector2.zero;
                if (FantaLandia.Horror.UI.GameSettings.InvertMouse) d.y = -d.y;
                if (Pad != null)
                {
                    Vector2 s = Stick(Pad.rightStick.ReadValue());
                    if (FantaLandia.Horror.UI.GameSettings.InvertStick) s.y = -s.y;
                    // la levetta: velocità che cresce verso il bordo, in pixel al secondo come un mouse
                    d += s * s.magnitude * 650f * FantaLandia.Horror.UI.GameSettings.StickSensitivity * Time.deltaTime;
                }
                return d;
            }
        }
        public static bool Interact => ActPressed(GameAction.Interact);
        /// <summary>Calciare (il sasso): di serie il clic sinistro e X sul controller.</summary>
        public static bool Kick => ActPressed(GameAction.Kick);
        public static bool FlashlightToggle => Pressed(Key.F);
        public static bool CrouchHeld => ActHeld(GameAction.Crouch) || Held(Key.LeftCtrl);
        public static bool RunHeld => ActHeld(GameAction.Run);
        public static bool AdvanceDialogue => Pressed(Key.E) || Pressed(Key.Space) || LeftDown || PadButton("buttonSouth", true);
        /// <summary>Salta la battuta in corso nei dialoghi "camminando" (E resta per interagire).</summary>
        public static bool SkipLine => Pressed(Key.Space) || PadButton("buttonNorth", true);
        // menu (taccuino, menu principale)
        public static bool MenuToggle => Pressed(Key.Escape) || Pressed(Key.Tab) || ActPressed(GameAction.Menu);
        public static bool MenuUp => Pressed(Key.W) || Pressed(Key.UpArrow) || InputWatcher.NavUp;
        public static bool MenuDown => Pressed(Key.S) || Pressed(Key.DownArrow) || InputWatcher.NavDown;
        public static bool MenuLeft => Pressed(Key.A) || Pressed(Key.LeftArrow) || InputWatcher.NavLeft;
        public static bool MenuRight => Pressed(Key.D) || Pressed(Key.RightArrow) || InputWatcher.NavRight;
        public static bool MenuConfirm => Pressed(Key.Enter) || Pressed(Key.Space) || PadButton("buttonSouth", true)
            || (!Bindings.Key(GameAction.Interact).StartsWith("Mouse") && BindHeld(Bindings.Key(GameAction.Interact), true));   // il tasto per interagire
        public static bool MenuBack => Pressed(Key.Escape) || Pressed(Key.Backspace) || PadButton("buttonEast", true);
        public static bool TabPrev => PadButton("leftShoulder", true);
        public static bool TabNext => PadButton("rightShoulder", true);
        public static bool StandUp => Pressed(Key.W) || Pressed(Key.S) || Pressed(Key.A) || Pressed(Key.D)
                                      || (Pad != null && Stick(Pad.leftStick.ReadValue()).sqrMagnitude > 0.4f);
        public static bool RetroToggle => Pressed(Key.F2);
        public static bool DropDown => Pressed(Key.Q);
        public static bool DropHeld => Held(Key.Q);

        /// <summary>Restituisce 1-9 se è stato premuto un tasto numerico in questo frame, altrimenti 0.</summary>
        public static int DigitPressed()
        {
            if (Kb == null) return 0;
            for (int i = 1; i <= 9; i++)
                if (Kb[Key.Digit1 + (i - 1)].wasPressedThisFrame) return i;
            return 0;
        }
#else
        static bool Held(KeyCode k) => Input.GetKey(k);
        static bool Pressed(KeyCode k) => Input.GetKeyDown(k);

        public static Vector2 MousePosition => Input.mousePosition;
        public static float Scroll => Input.mouseScrollDelta.y;

        public static bool LeftDown => Input.GetMouseButtonDown(0);
        public static bool LeftUp => Input.GetMouseButtonUp(0);
        public static bool LeftHeld => Input.GetMouseButton(0);
        public static bool RightDown => Input.GetMouseButtonDown(1);
        public static bool RightHeld => Input.GetMouseButton(1);
        public static bool RightUp => Input.GetMouseButtonUp(1);
        public static bool MiddleHeld => Input.GetMouseButton(2);

        public static bool Shift => Held(KeyCode.LeftShift) || Held(KeyCode.RightShift);
        public static bool Alt => Held(KeyCode.LeftAlt) || Held(KeyCode.RightAlt);
        public static bool Ctrl => Held(KeyCode.LeftControl) || Held(KeyCode.RightControl);
        public static bool Deselect => Pressed(KeyCode.Escape);

        public static Vector2 PanAxis => new Vector2(
            (Held(KeyCode.D) || Held(KeyCode.RightArrow) ? 1f : 0f) - (Held(KeyCode.A) || Held(KeyCode.LeftArrow) ? 1f : 0f),
            (Held(KeyCode.W) || Held(KeyCode.UpArrow) ? 1f : 0f) - (Held(KeyCode.S) || Held(KeyCode.DownArrow) ? 1f : 0f));

        public static float RotateAxis => (Held(KeyCode.E) ? 1f : 0f) - (Held(KeyCode.Q) ? 1f : 0f);

        public static bool GaitCycle => Pressed(KeyCode.R);
        public static bool GroupPaceToggle => Pressed(KeyCode.G);
        public static bool FollowToggle => Pressed(KeyCode.F);
        public static bool CenterCamera => Pressed(KeyCode.Space);
        public static bool WallModeCycle => Pressed(KeyCode.V);
        public static bool HelpToggle => Pressed(KeyCode.F1);
        public static bool DebugSever => Pressed(KeyCode.K);
        public static bool DebugRestore => Pressed(KeyCode.L);
        public static bool DebugHit => Pressed(KeyCode.J);
        public static bool DebugHeal => Pressed(KeyCode.H);
        public static bool DebugProsthetic => Pressed(KeyCode.P);

        // --- prima persona (horror)
        public static Vector2 MouseDelta => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
        public static bool Interact => Pressed(KeyCode.E);
        public static bool FlashlightToggle => Pressed(KeyCode.F);
        public static bool CrouchHeld => Held(KeyCode.C) || Held(KeyCode.LeftControl);
        public static bool RunHeld => Shift;
        public static bool AdvanceDialogue => Pressed(KeyCode.E) || Pressed(KeyCode.Space) || LeftDown;
        public static bool SkipLine => Pressed(KeyCode.Space);
        public static bool MenuToggle => Pressed(KeyCode.Escape) || Pressed(KeyCode.Tab);
        public static bool MenuUp => Pressed(KeyCode.W) || Pressed(KeyCode.UpArrow);
        public static bool MenuDown => Pressed(KeyCode.S) || Pressed(KeyCode.DownArrow);
        public static bool MenuLeft => Pressed(KeyCode.A) || Pressed(KeyCode.LeftArrow);
        public static bool MenuRight => Pressed(KeyCode.D) || Pressed(KeyCode.RightArrow);
        public static bool MenuConfirm => Pressed(KeyCode.E) || Pressed(KeyCode.Return) || Pressed(KeyCode.Space);
        public static bool MenuBack => Pressed(KeyCode.Escape) || Pressed(KeyCode.Backspace);
        public static bool TabPrev => false;
        public static bool TabNext => false;
        public static bool Kick => LeftDown;
        public static bool UsingPad => false;
        public static bool StandUp => Pressed(KeyCode.W) || Pressed(KeyCode.S) || Pressed(KeyCode.A) || Pressed(KeyCode.D);
        public static bool RetroToggle => Pressed(KeyCode.F2);
        public static bool DropDown => Pressed(KeyCode.Q);
        public static bool DropHeld => Held(KeyCode.Q);

        public static int DigitPressed()
        {
            for (int i = 1; i <= 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + (i - 1))) return i;
            return 0;
        }
#endif
    }
}
