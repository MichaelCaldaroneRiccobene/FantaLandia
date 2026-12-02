using UnityEngine;

namespace FantaLandia.Core
{
    /// <summary>Le azioni che si possono rimappare (tastiera e mouse, e controller).</summary>
    public enum GameAction { Interact, Run, Crouch, Kick, Menu }

    /// <summary>
    /// I tasti scelti dal giocatore per ogni azione, salvati (PlayerPrefs). Tastiera: il nome di un tasto dell'Input
    /// System ("E", "LeftShift", "Escape"...) oppure "Mouse0/1/2". Controller: il nome di un pulsante del gamepad
    /// ("buttonSouth", "leftStickPress", "start"...). Muoversi e guardarsi intorno restano fissi (WASD e mouse, levette).
    /// </summary>
    public static class Bindings
    {
        public static readonly string[] DefaultKeys = { "E", "LeftShift", "C", "Mouse0", "Escape" };
        public static readonly string[] DefaultPad = { "buttonSouth", "leftStickPress", "buttonEast", "buttonWest", "start" };
        static string[] keys, pad;

        static void Load()
        {
            if (keys != null) return;
            keys = new string[DefaultKeys.Length];
            pad = new string[DefaultPad.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = PlayerPrefs.GetString("fl_bind_k" + i, DefaultKeys[i]);
                pad[i] = PlayerPrefs.GetString("fl_bind_p" + i, DefaultPad[i]);
            }
        }

        public static string Key(GameAction a) { Load(); return keys[(int)a]; }
        public static string Pad(GameAction a) { Load(); return pad[(int)a]; }

        public static void SetKey(GameAction a, string k) { Load(); keys[(int)a] = k; PlayerPrefs.SetString("fl_bind_k" + (int)a, k); PlayerPrefs.Save(); }
        public static void SetPad(GameAction a, string b) { Load(); pad[(int)a] = b; PlayerPrefs.SetString("fl_bind_p" + (int)a, b); PlayerPrefs.Save(); }

        public static void ResetKeys() { for (int i = 0; i < DefaultKeys.Length; i++) SetKey((GameAction)i, DefaultKeys[i]); }
        public static void ResetPad() { for (int i = 0; i < DefaultPad.Length; i++) SetPad((GameAction)i, DefaultPad[i]); }

        /// <summary>Il tasto scelto per un'azione, scritto per lo schermo: della tastiera, o del controller se si usa quello.</summary>
        public static string Label(GameAction a) => InputWatcher.UsingPad ? PadLabel(Pad(a)) : KeyLabel(Key(a));

        /// <summary>
        /// Sostituisce nei testi i nomi delle azioni tra parentesi quadre col tasto scelto adesso (o il pulsante del
        /// controller): [interagisci], [corri], [abbassati], [calcia], [menu], [muoviti]. Le parentesi restano (chi
        /// mostra il testo le usa per il grassetto). Per i testi vecchi vale anche [E] (interagisci) e [WASD] (muoviti).
        /// </summary>
        public static string Expand(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('[') < 0) return text;
            return System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]+)\]", m =>
            {
                switch (m.Groups[1].Value.Trim().ToLowerInvariant())
                {
                    case "interagisci": case "e": return "[" + Label(GameAction.Interact) + "]";
                    case "corri": return "[" + Label(GameAction.Run) + "]";
                    case "abbassati": case "accucciati": return "[" + Label(GameAction.Crouch) + "]";
                    case "calcia": return "[" + Label(GameAction.Kick) + "]";
                    case "menu": case "quaderno": return "[" + Label(GameAction.Menu) + "]";
                    case "muoviti": case "wasd": return InputWatcher.UsingPad ? "[levetta sinistra]" : "[WASD]";
                    default: return m.Value;
                }
            });
        }

        /// <summary>Come si scrive un tasto della tastiera sul quaderno.</summary>
        public static string KeyLabel(string k)
        {
            switch (k)
            {
                case "Mouse0": return "Clic sinistro";
                case "Mouse1": return "Clic destro";
                case "Mouse2": return "Clic centrale";
                case "LeftShift": case "RightShift": return "Shift";
                case "LeftCtrl": case "RightCtrl": return "Ctrl";
                case "LeftAlt": case "RightAlt": return "Alt";
                case "Escape": return "Esc";
                case "Space": return "Spazio";
                case "Enter": return "Invio";
                case "Backspace": return "Canc";
                case "UpArrow": return "↑";
                case "DownArrow": return "↓";
                case "LeftArrow": return "←";
                case "RightArrow": return "→";
            }
            if (k.StartsWith("Digit")) return k.Substring(5);
            return k;
        }

        /// <summary>Come si chiama un pulsante del controller (nomi da controller Xbox).</summary>
        public static string PadLabel(string b)
        {
            switch (b)
            {
                case "buttonSouth": return "A";
                case "buttonEast": return "B";
                case "buttonWest": return "X";
                case "buttonNorth": return "Y";
                case "leftShoulder": return "LB";
                case "rightShoulder": return "RB";
                case "leftTrigger": return "LT";
                case "rightTrigger": return "RT";
                case "leftStickPress": return "L3";
                case "rightStickPress": return "R3";
                case "start": return "Start";
                case "select": return "Select";
            }
            return b;
        }

        /// <summary>I pulsanti del controller che si possono scegliere (nell'ordine in cui si cercano quando si rimappa).</summary>
        public static readonly string[] PadButtons =
            { "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger", "leftStickPress", "rightStickPress", "start", "select" };
    }
}
