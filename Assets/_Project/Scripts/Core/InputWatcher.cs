using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace FantaLandia.Core
{
    /// <summary>
    /// Sempre presente (si crea da solo, resta tra le scene): capisce se si sta usando il controller o tastiera e
    /// mouse (per i suggerimenti a schermo), trasforma croce e levetta in scatti per i menu (con la ripetizione se si
    /// tiene premuto), fa vibrare il controller, e mette in pausa l'audio quando la finestra non è attiva (se richiesto).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class InputWatcher : MonoBehaviour
    {
        public static bool UsingPad;
        public static bool NavUp, NavDown, NavLeft, NavRight;
        static InputWatcher inst;
        float rumbleUntil, repeatAt;
        Vector2 lastDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst != null) return;
            var go = new GameObject("Input (controller e vibrazione)");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<InputWatcher>();
        }

        public static void Rumble(float low, float high, float seconds)
        {
#if ENABLE_INPUT_SYSTEM
            if (!FantaLandia.Horror.UI.GameSettings.Vibration || inst == null) return;
            var p = Gamepad.current;
            if (p == null) return;
            p.SetMotorSpeeds(low, high);
            inst.rumbleUntil = Time.unscaledTime + seconds;
#endif
        }

        void Update()
        {
            NavUp = NavDown = NavLeft = NavRight = false;
#if ENABLE_INPUT_SYSTEM
            var p = Gamepad.current;
            if (p != null)
            {
                Vector2 s = p.leftStick.ReadValue(), d = p.dpad.ReadValue();
                Vector2 v = d.sqrMagnitude > 0.25f ? d : s;
                Vector2 dir = Vector2.zero;
                if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) { if (Mathf.Abs(v.x) > 0.55f) dir = new Vector2(Mathf.Sign(v.x), 0f); }
                else if (Mathf.Abs(v.y) > 0.55f) dir = new Vector2(0f, Mathf.Sign(v.y));
                if (dir != Vector2.zero && (dir != lastDir || Time.unscaledTime > repeatAt))
                {
                    repeatAt = Time.unscaledTime + (dir != lastDir ? 0.4f : 0.12f);
                    NavUp = dir.y > 0f; NavDown = dir.y < 0f; NavLeft = dir.x < 0f; NavRight = dir.x > 0f;
                }
                lastDir = dir;
                bool any = s.sqrMagnitude > 0.25f || p.rightStick.ReadValue().sqrMagnitude > 0.25f || d.sqrMagnitude > 0.25f;
                foreach (var b in new ButtonControl[] { p.buttonSouth, p.buttonEast, p.buttonWest, p.buttonNorth, p.startButton, p.selectButton,
                                                        p.leftShoulder, p.rightShoulder, p.leftTrigger, p.rightTrigger })
                    if (b.wasPressedThisFrame) any = true;
                if (any) UsingPad = true;
                if (rumbleUntil > 0f && Time.unscaledTime > rumbleUntil) { p.SetMotorSpeeds(0f, 0f); rumbleUntil = 0f; }
            }
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) UsingPad = false;
            var m = Mouse.current;
            if (m != null && (m.delta.ReadValue().sqrMagnitude > 9f || m.leftButton.wasPressedThisFrame)) UsingPad = false;
#endif
        }

        void OnApplicationFocus(bool focus)
        {
            if (!FantaLandia.Horror.UI.GameSettings.BackgroundAudio) AudioListener.pause = !focus;
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad.current?.SetMotorSpeeds(0f, 0f);
#endif
        }
    }
}
