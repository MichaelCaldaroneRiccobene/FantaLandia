using UnityEngine;

namespace FantaLandia.Fisica
{
    /// <summary>Scritte del laboratorio: in che zona sei, i comandi (F1) e un mirino al centro in prima persona.</summary>
    public class LabHud : MonoBehaviour
    {
        public LabPlayer player;
        bool showHelp = true;
        GUIStyle title, text, small;
        LabZone lastZone;
        Wetness wet;
        float zoneShownAt = -10f;

        void Update()
        {
            if (LabInput.ToggleHelp) showHelp = !showHelp;
            if (player != null && player.CurrentZone != lastZone)
            {
                lastZone = player.CurrentZone;
                zoneShownAt = Time.time;
            }
        }

        void OnGUI()
        {
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
                text = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperCenter, wordWrap = true };
                small = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
            }
            float sw = Screen.width, sh = Screen.height;

            // la zona: il nome resta sempre in alto, la descrizione per qualche secondo quando ci si entra
            string zoneName = lastZone != null ? lastZone.title : "Laboratorio";
            Shadowed(new Rect(0f, 18f, sw, 40f), zoneName, title, 1f);
            float a = lastZone != null ? Mathf.Clamp01(1f - (Time.time - zoneShownAt - 4f)) : 0f;
            if (a > 0f && !string.IsNullOrEmpty(lastZone.description))
                Shadowed(new Rect(sw * 0.2f, 56f, sw * 0.6f, 60f), lastZone.description, text, a);

            // lo stato del personaggio (per vedere i numeri delle simulazioni)
            if (player != null)
            {
                if (wet == null) wet = player.GetComponentInChildren<Wetness>();
                string state = player.Swimming ? "Nuoto" : player.WaterDepth > 0.02f ? $"In acqua fino a {player.WaterDepth:0.00} m" : player.Grounded ? "A terra" : "In aria";
                if (wet != null && wet.Average > 0.01f) state += $"   ·   bagnato {wet.Average * 100f:0}%";
                Shadowed(new Rect(16f, 16f, sw * 0.4f, 24f), state, small, 0.85f);
            }

            if (player != null && !player.thirdPerson)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.7f);
                GUI.DrawTexture(new Rect(sw * 0.5f - 2f, sh * 0.5f - 2f, 4f, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            string help = showHelp
                ? "<b>WASD</b> muoviti   <b>Shift</b> corri   <b>C</b> abbassati   <b>Spazio</b> salta\n" +
                  "<b>V</b> prima / terza persona   <b>Rotella</b> distanza camera   <b>Esc</b> libera il mouse   <b>F1</b> nascondi"
                : "<b>F1</b> comandi";
            Shadowed(new Rect(16f, sh - 54f, sw - 32f, 50f), help, small, 0.9f);
        }

        static void Shadowed(Rect r, string s, GUIStyle st, float alpha)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.7f * alpha);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), s, st);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(r, s, st);
            GUI.color = Color.white;
        }
    }
}
