using System;
using System.Collections.Generic;
using System.Text;
using FantaLandia.Horror.Dialogue;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>Cosa c'è in una riga di una scena: una battuta, oppure un evento (risata, applauso, silenzio).</summary>
    public enum LineKind { Battuta, Risata, Applauso, Silenzio }

    /// <summary>
    /// Come si dice una scena:
    /// Principale = coi sottotitoli in basso; Secondario = scritte sopra la testa di chi parla (non blocca);
    /// Ambiente = chiacchiere che si ripetono quando passi vicino; Varianti = se ne sceglie UNA a caso ogni volta;
    /// Sermone = il pastore che parla dal pulpito, con risate, applausi e silenzi.
    /// Testi = scritte a schermo che non sono battute (aiuti, obiettivi, titoli): ogni riga ha il suo nome ('id').
    /// </summary>
    public enum SceneKind { Principale, Secondario, Ambiente, Varianti, Sermone, Testi }

    [Serializable]
    public class DialogueLine
    {
        public LineKind kind = LineKind.Battuta;
        [Tooltip("Chi parla (id del personaggio)")] public string speaker = "marilu";
        [Tooltip("Chi guarda mentre parla (vuoto = chi guardava già; 'figliolo' = il giocatore)")] public string lookAt = "";
        [TextArea(1, 4)] public string text = "";
        [Tooltip("Per il silenzio: quanti secondi")] public float seconds = 3f;
        [Tooltip("Solo per i Testi: il nome con cui il gioco trova la scritta")] public string id = "";
        [Tooltip("Solo per i Testi: dove e quando compare (promemoria)")] public string note = "";
    }

    [Serializable]
    public class DialogueScene
    {
        [Tooltip("La chiave che usa il gioco (non cambiarla se non sai dove è usata)")] public string key = "";
        public string title = "";
        [Tooltip("Il gruppo nell'elenco (per esempio 'Arrivo', 'Messa', 'Dopo la messa')")] public string group = "";
        [Tooltip("Quando succede, cosa sta facendo il giocatore: un promemoria per chi scrive")] [TextArea(1, 4)] public string when = "";
        public SceneKind kind = SceneKind.Secondario;
        public List<DialogueLine> lines = new List<DialogueLine>();
    }

    [Serializable]
    public class DialogueCharacter
    {
        public string id = "nuovo";
        public string name = "Nuovo";
        [Tooltip("Chi è (per esempio 'la mamma'): si vede accanto al nome nell'editor")] public string about = "";
        public Color color = Color.white;
        [Tooltip("Tono della voce borbottata (1 = normale)")] public float pitch = 1f;
    }

    /// <summary>
    /// Un libro dei dialoghi (di solito uno per capitolo), in Resources/Dialoghi: tutte le scene con le battute, e i
    /// personaggi aggiunti o modificati. Si modifica dalla finestra FantaLandia > Dialoghi, non a mano.
    /// </summary>
    [CreateAssetMenu(menuName = "FantaLandia/Libro dei dialoghi", fileName = "Dialoghi")]
    public class DialogueBook : ScriptableObject
    {
        public string title = "Capitolo";
        public List<DialogueCharacter> characters = new List<DialogueCharacter>();
        public List<DialogueScene> scenes = new List<DialogueScene>();

        public DialogueScene Find(string key) => scenes.Find(s => s.key == key);
    }

    /// <summary>
    /// Come il gioco legge i dialoghi: per chiave (per esempio "cap1.sermone"), da tutti i libri in Resources/Dialoghi.
    /// Se una scena non c'è (o è vuota) si usa il testo scritto nel codice, così il gioco funziona sempre.
    /// </summary>
    public static class Dialogues
    {
        static Dictionary<string, DialogueScene> map;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => map = null;

        static void Load()
        {
            if (map != null) return;
            map = new Dictionary<string, DialogueScene>();
            foreach (var b in Resources.LoadAll<DialogueBook>("Dialoghi"))
            {
                foreach (var c in b.characters) Speakers.Register(new Speaker(c.id, c.name, c.color, c.pitch));
                foreach (var s in b.scenes) if (!string.IsNullOrEmpty(s.key)) map[s.key] = s;
            }
        }

        public static DialogueScene Get(string key) { Load(); return map.TryGetValue(key, out var s) && s.lines.Count > 0 ? s : null; }

        /// <summary>
        /// La scena come copione di righe ("id&gt;chi|testo", "@risata", "@applauso", "@silenzio 3"), quello che leggono
        /// il sermone e le chiacchiere; 'fallback' se la scena non c'è.
        /// </summary>
        public static string Script(string key, string fallback)
        {
            var s = Get(key);
            if (s == null) return fallback;
            var sb = new StringBuilder();
            foreach (var l in s.lines)
            {
                switch (l.kind)
                {
                    case LineKind.Risata: sb.Append("@risata"); break;
                    case LineKind.Applauso: sb.Append("@applauso"); break;
                    case LineKind.Silenzio: sb.Append("@silenzio ").Append(l.seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)); break;
                    default:
                        if (string.IsNullOrWhiteSpace(l.text)) continue;
                        sb.Append(l.speaker);
                        if (!string.IsNullOrWhiteSpace(l.lookAt)) sb.Append('>').Append(l.lookAt.Trim());
                        sb.Append('|').Append(l.text.Replace("\n", " "));
                        break;
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>Una battuta della scena (a caso, se sono varianti); null se la scena non c'è.</summary>
        public static DialogueLine Pick(string key)
        {
            var s = Get(key);
            if (s == null) return null;
            var lines = s.lines.FindAll(l => l.kind == LineKind.Battuta && !string.IsNullOrWhiteSpace(l.text));
            return lines.Count == 0 ? null : lines[UnityEngine.Random.Range(0, lines.Count)];
        }

        /// <summary>
        /// Una scritta a schermo (scena di tipo Testi, riga col nome 'id'); 'fallback' se non c'è.
        /// I tasti tra parentesi quadre diventano in grassetto: "Siediti [E]" → "Siediti <b>E</b>".
        /// </summary>
        public static string Text(string sceneKey, string id, string fallback)
        {
            string t = fallback;
            var s = Get(sceneKey);
            if (s != null)
                foreach (var l in s.lines)
                    if (l.id == id && !string.IsNullOrEmpty(l.text)) { t = l.text; break; }
            return System.Text.RegularExpressions.Regex.Replace(t, @"\[([^\]]+)\]", "<b>$1</b>");
        }

        /// <summary>Le chiacchiere che si ripetono ("id|testo"), per NpcActor.ambientLines; null se la scena non c'è.</summary>
        public static string[] Ambient(string key)
        {
            var s = Get(key);
            if (s == null) return null;
            var list = new List<string>();
            foreach (var l in s.lines) if (l.kind == LineKind.Battuta && !string.IsNullOrWhiteSpace(l.text)) list.Add(l.speaker + "|" + l.text.Replace("\n", " "));
            return list.Count > 0 ? list.ToArray() : null;
        }
    }
}
