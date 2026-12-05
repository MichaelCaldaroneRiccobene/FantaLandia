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

    /// <summary>Non più usato (i dialoghi ora stanno nei file di testo): resta perché i file già creati non diano errori.</summary>
    [CreateAssetMenu(menuName = "FantaLandia/Libro dei dialoghi", fileName = "Dialoghi")]
    public class DialogueBook : ScriptableObject
    {
        public string title = "Capitolo";
        public List<DialogueCharacter> characters = new List<DialogueCharacter>();
        public List<DialogueScene> scenes = new List<DialogueScene>();

        public DialogueScene Find(string key) => scenes.Find(s => s.key == key);
    }

    /// <summary>
    /// Come il gioco legge i dialoghi: dai file di testo in Resources/Dialoghi (uno per capitolo, si modificano col
    /// Blocco note), per chiave (per esempio "cap1.sermone"). Se una scena non c'è (o è vuota) si usa il testo scritto
    /// nel codice, così il gioco funziona sempre.
    ///
    /// Il file: le righe che iniziano con # sono commenti. Una scena comincia con "CHIAVE: ..."; poi "TIPO: ...",
    /// "SONO: ...", "CONTESTO: ..." (promemoria), e dopo "DIALOGO:" le battute, una per riga:
    ///   Nome: testo                  oppure      Nome → Chi guarda: testo      (anche "->" o ">")
    ///   (la gente ride)   (applauso)   (silenzio 3 secondi)          solo nel sermone
    ///   nome = testo                 nelle scene di TIPO Testi (aiuti, obiettivi, titoli)
    /// I nomi sono quelli dei personaggi ("Marilù", "Hank", "il figliolo", "la mamma"...).
    /// </summary>
    public static class Dialogues
    {
        static Dictionary<string, DialogueScene> map, mapEn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { map = null; mapEn = null; }

        /// <summary>
        /// I file italiani (Resources/Dialoghi) e quelli inglesi (Resources/Dialoghi_en, stesse chiavi). In inglese si
        /// usa la scena inglese; se manca, quella italiana.
        /// </summary>
        static void Load()
        {
            if (map == null)
            {
                map = new Dictionary<string, DialogueScene>();
                foreach (var t in Resources.LoadAll<TextAsset>("Dialoghi"))
                    foreach (var s in Parse(t.text)) map[s.key] = s;
            }
            if (mapEn == null)
            {
                mapEn = new Dictionary<string, DialogueScene>();
                foreach (var t in Resources.LoadAll<TextAsset>("Dialoghi_en"))
                    foreach (var s in Parse(t.text)) mapEn[s.key] = s;
            }
        }

        static string Plain(string s)
        {
            s = s.Trim().ToLowerInvariant();
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
            s = sb.ToString();
            foreach (string art in new[] { "il ", "la ", "lo ", "l'" }) if (s.StartsWith(art)) s = s.Substring(art.Length).Trim();
            return s;
        }

        /// <summary>Dal nome scritto nel file all'id del personaggio ("Marilù", "la mamma" → "marilu").</summary>
        public static string IdOf(string name)
        {
            string n = Plain(name);
            switch (n)
            {
                case "mamma": case "madre": return "marilu";
                case "papa": case "padre": return "giustino";
                case "protagonista": case "giocatore": case "bambino": return "figliolo";
            }
            foreach (var sp in Speakers.Builtin) if (Plain(sp.name) == n || sp.id == n) return sp.id;
            return n.Replace(' ', '_');
        }

        static List<DialogueScene> Parse(string text)
        {
            var list = new List<DialogueScene>();
            DialogueScene cur = null;
            bool inDialogue = false;
            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("===") || line.StartsWith("---")) continue;
                string up = line.ToUpperInvariant();
                if (up.StartsWith("CHIAVE:")) { cur = new DialogueScene { key = line.Substring(7).Trim() }; list.Add(cur); inDialogue = false; continue; }
                if (cur == null) continue;
                if (up.StartsWith("TIPO:"))
                {
                    string k = Plain(line.Substring(5));
                    cur.kind = k.StartsWith("principale") ? SceneKind.Principale : k.StartsWith("ambiente") ? SceneKind.Ambiente : k.StartsWith("varianti") ? SceneKind.Varianti
                             : k.StartsWith("sermone") ? SceneKind.Sermone : k.StartsWith("testi") ? SceneKind.Testi : SceneKind.Secondario;
                    continue;
                }
                if (up.StartsWith("SONO:") || up.StartsWith("CONTESTO:")) { cur.when += line + "\n"; continue; }
                if (up.StartsWith("DIALOGO:") || up.StartsWith("TESTI:")) { inDialogue = true; continue; }
                if (!inDialogue) continue;
                if (cur.kind == SceneKind.Testi)
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) cur.lines.Add(new DialogueLine { id = line.Substring(0, eq).Trim(), text = line.Substring(eq + 1).Trim(), speaker = "" });
                    continue;
                }
                if (line.StartsWith("(") && line.EndsWith(")"))
                {
                    string e = Plain(line.Substring(1, line.Length - 2));
                    if (e.Contains("rid") || e.Contains("risat")) cur.lines.Add(new DialogueLine { kind = LineKind.Risata });
                    else if (e.Contains("applaus")) cur.lines.Add(new DialogueLine { kind = LineKind.Applauso });
                    else if (e.Contains("silenzio"))
                    {
                        float sec = 3f;
                        var m = System.Text.RegularExpressions.Regex.Match(e, @"[0-9]+([.,][0-9]+)?");
                        if (m.Success) float.TryParse(m.Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sec);
                        cur.lines.Add(new DialogueLine { kind = LineKind.Silenzio, seconds = Mathf.Max(0.5f, sec) });
                    }
                    continue;
                }
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string who = line.Substring(0, colon), said = line.Substring(colon + 1).Trim(), look = "";
                foreach (string arrow in new[] { "→", "->", ">" })
                {
                    int ai = who.IndexOf(arrow, StringComparison.Ordinal);
                    if (ai > 0) { look = IdOf(who.Substring(ai + arrow.Length)); who = who.Substring(0, ai); break; }
                }
                if (said.Length > 0) cur.lines.Add(new DialogueLine { speaker = IdOf(who), lookAt = look, text = said });
            }
            return list;
        }

        public static DialogueScene Get(string key)
        {
            Load();
            if (FantaLandia.Horror.UI.Loc.English && mapEn.TryGetValue(key, out var e) && e.lines.Count > 0) return e;
            return map.TryGetValue(key, out var s) && s.lines.Count > 0 ? s : null;
        }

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
        /// Le azioni tra parentesi quadre diventano il tasto scelto, in grassetto: "Siediti [interagisci]" → "Siediti <b>E</b>".
        /// </summary>
        public static string Text(string sceneKey, string id, string fallback)
        {
            string t = fallback;
            var s = Get(sceneKey);
            if (s != null)
                foreach (var l in s.lines)
                    if (l.id == id && !string.IsNullOrEmpty(l.text)) { t = l.text; break; }
            t = FantaLandia.Core.Bindings.Expand(t);   // [interagisci] → il tasto scelto adesso
            return System.Text.RegularExpressions.Regex.Replace(t, @"\[([^\]]+)\]", "<b>$1</b>");
        }

        /// <summary>Le chiacchiere che si ripetono ("id|testo"), per NpcActor.ambientLines; null se la scena non c'è.</summary>
        public static string[] Ambient(string key)
        {
            var s = Get(key);
            if (s == null) return null;
            var list = new List<string>();
            foreach (var l in s.lines)
                if (l.kind == LineKind.Battuta && !string.IsNullOrWhiteSpace(l.text))
                    list.Add(l.speaker + (string.IsNullOrEmpty(l.lookAt) ? "" : ">" + l.lookAt) + "|" + l.text.Replace("\n", " "));
            return list.Count > 0 ? list.ToArray() : null;
        }
    }
}
