using System.Collections.Generic;
using System.Linq;
using FantaLandia.Horror.Dialogue;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// L'editor dei dialoghi: FantaLandia > Dialoghi.
    /// A sinistra le scene del capitolo divise per gruppi (cerca per titolo, personaggio o testo); a destra la scena
    /// scelta: titolo, quando succede, come si dice (principale coi sottotitoli, sopra la testa, chiacchiere che si
    /// ripetono, varianti a caso, sermone), e le battute una sotto l'altra: chi parla, chi guarda, cosa dice. Si
    /// trascinano per cambiare l'ordine. Sotto, l'anteprima come in gioco. Nella scheda Personaggi si aggiungono
    /// personaggi nuovi o si cambiano nome, colore e voce di quelli che ci sono.
    /// I dialoghi stanno in un "libro" per capitolo (Resources/Dialoghi): il gioco li legge da lì.
    /// </summary>
    public class DialogueEditorWindow : EditorWindow
    {
        const string Folder = "Assets/_Project/Messa/Resources/Dialoghi";

        DialogueBook book;
        int sceneIndex = -1, tab;
        string search = "";
        Vector2 leftScroll, rightScroll;
        ReorderableList list;
        readonly Dictionary<string, bool> foldouts = new Dictionary<string, bool>();

        static readonly Color[] KindColors =
        {
            new Color(0.35f, 0.6f, 1f), new Color(0.45f, 0.8f, 0.5f), new Color(0.85f, 0.75f, 0.35f), new Color(0.8f, 0.5f, 0.85f), new Color(0.95f, 0.55f, 0.45f), new Color(0.6f, 0.6f, 0.6f),
        };
        static readonly string[] KindNames = { "Principale", "Secondario", "Ambiente", "Varianti", "Sermone", "Testi" };
        static readonly string[] KindHelp =
        {
            "Principale: le battute compaiono coi sottotitoli in basso, una dopo l'altra.",
            "Secondario: le battute compaiono sopra la testa di chi parla; il gioco non si ferma.",
            "Ambiente: chiacchiere che si ripetono quando il giocatore passa vicino (una battuta ogni tanto, in ordine).",
            "Varianti: ogni volta se ne sceglie UNA a caso (per esempio i richiami della mamma).",
            "Sermone: il pastore dal pulpito; si possono mettere risate, applausi e silenzi tra le battute.",
            "Testi: scritte a schermo che non sono battute (aiuti, obiettivi, titoli). Cambia solo il testo; i tasti tra parentesi quadre, come [E], vengono in grassetto.",
        };

        [MenuItem("FantaLandia/Dialoghi %#d", priority = 0)]
        [MenuItem("FantaLandia Messa/Dialoghi…", priority = 0)]
        public static void Open()
        {
            var w = GetWindow<DialogueEditorWindow>();
            w.titleContent = new GUIContent("Dialoghi", EditorGUIUtility.IconContent("d_TextAsset Icon").image);
            w.minSize = new Vector2(820f, 480f);
            w.Show();
        }

        void OnEnable()
        {
            Undo.undoRedoPerformed += Repaint;
            // il libro del capitolo 1 c'è sempre (se manca si crea coi dialoghi scritti finora) e si apre per primo
            var ch1 = Chapter1Dialogues.Ensure();
            if (book == null) book = ch1;
        }

        void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        static List<DialogueBook> Books() =>
            AssetDatabase.FindAssets("t:DialogueBook").Select(g => AssetDatabase.LoadAssetAtPath<DialogueBook>(AssetDatabase.GUIDToAssetPath(g))).Where(b => b != null).ToList();

        // ------------------------------------------------------------------ personaggi

        /// <summary>
        /// I personaggi per i menu: prima quelli di questo capitolo ("Marilù — la mamma"), poi gli altri del gioco in un
        /// sottomenu, e in fondo la voce per aggiungerne uno nuovo (id vuoto).
        /// </summary>
        List<(string id, string label, Color color)> Characters()
        {
            var res = new List<(string, string, Color)>();
            var seen = new HashSet<string>();
            if (book != null)
                foreach (var c in book.characters)
                {
                    res.Add((c.id, string.IsNullOrEmpty(c.about) ? c.name : c.name + "  —  " + c.about, c.color));
                    seen.Add(c.id);
                }
            foreach (var s in Speakers.Builtin) if (!seen.Contains(s.id)) res.Add((s.id, "Altri personaggi del gioco/" + s.name, s.color));
            return res;
        }

        Color ColorOf(string id)
        {
            foreach (var c in Characters()) if (c.id == id) return c.color;
            return Color.white;
        }

        string NameOf(string id)
        {
            if (book != null) foreach (var c in book.characters) if (c.id == id) return c.name;
            foreach (var s in Speakers.Builtin) if (s.id == id) return s.name;
            return id;
        }

        // ------------------------------------------------------------------ disegno

        void OnGUI()
        {
            Toolbar();
            if (book == null)
            {
                EditorGUILayout.Space(30f);
                EditorGUILayout.HelpBox("Non c'è ancora nessun libro dei dialoghi.", MessageType.Info);
                if (GUILayout.Button("Crea i dialoghi del capitolo 1 (la chiesa)", GUILayout.Height(34f))) { book = Chapter1Dialogues.Ensure(); sceneIndex = 0; list = null; }
                return;
            }
            if (tab == 1) { CharactersTab(); return; }
            EditorGUILayout.BeginHorizontal();
            SceneList();
            SceneEditor();
            EditorGUILayout.EndHorizontal();
        }

        void Toolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            var books = Books();
            int bi = Mathf.Max(0, books.IndexOf(book));
            if (books.Count > 0)
            {
                int nb = EditorGUILayout.Popup(bi, books.Select(b => b.title + "  (" + b.name + ")").ToArray(), EditorStyles.toolbarPopup, GUILayout.Width(240f));
                if (nb != bi || book == null) { book = books[nb]; sceneIndex = -1; list = null; }
            }
            if (GUILayout.Button("Nuovo libro", EditorStyles.toolbarButton, GUILayout.Width(90f))) NewBook();
            GUILayout.Space(10f);
            tab = GUILayout.Toolbar(tab, new[] { "Scene", "Personaggi" }, EditorStyles.toolbarButton, GUILayout.Width(180f));
            GUILayout.FlexibleSpace();
            if (tab == 0)
            {
                GUILayout.Label("Cerca", GUILayout.Width(38f));
                search = GUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.Width(220f));
            }
            if (book != null && GUILayout.Button("Mostra il file", EditorStyles.toolbarButton, GUILayout.Width(90f))) { Selection.activeObject = book; EditorGUIUtility.PingObject(book); }
            EditorGUILayout.EndHorizontal();
        }

        void NewBook()
        {
            EditorAssetUtilFolder();
            string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Capitolo nuovo.asset");
            var b = CreateInstance<DialogueBook>();
            b.title = "Capitolo nuovo";
            AssetDatabase.CreateAsset(b, path);
            AssetDatabase.SaveAssets();
            book = b; sceneIndex = -1; list = null;
        }

        static void EditorAssetUtilFolder() => FantaLandia.EditorTools.EditorAssetUtil.EnsureFolder(Folder);

        bool Matches(DialogueScene s)
        {
            if (string.IsNullOrEmpty(search)) return true;
            string q = search.ToLowerInvariant();
            if ((s.title ?? "").ToLowerInvariant().Contains(q) || (s.key ?? "").ToLowerInvariant().Contains(q) || (s.group ?? "").ToLowerInvariant().Contains(q)) return true;
            foreach (var l in s.lines)
                if ((l.text ?? "").ToLowerInvariant().Contains(q) || NameOf(l.speaker).ToLowerInvariant().Contains(q)) return true;
            return false;
        }

        void SceneList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(280f));
            leftScroll = EditorGUILayout.BeginScrollView(leftScroll);
            var groups = book.scenes.Select((s, i) => (s, i)).Where(p => Matches(p.s)).GroupBy(p => string.IsNullOrEmpty(p.s.group) ? "Senza gruppo" : p.s.group);
            foreach (var g in groups)
            {
                if (!foldouts.TryGetValue(g.Key, out bool open)) open = true;
                open = EditorGUILayout.Foldout(open, g.Key + "  (" + g.Count() + ")", true, EditorStyles.foldoutHeader);
                foldouts[g.Key] = open;
                if (!open) continue;
                foreach (var (s, i) in g)
                {
                    var r = GUILayoutUtility.GetRect(10f, 26f, GUILayout.ExpandWidth(true));
                    if (i == sceneIndex) EditorGUI.DrawRect(r, new Color(0.25f, 0.45f, 0.8f, 0.35f));
                    else if (r.Contains(Event.current.mousePosition)) EditorGUI.DrawRect(r, new Color(1f, 1f, 1f, 0.05f));
                    EditorGUI.DrawRect(new Rect(r.x + 6f, r.y + 6f, 4f, r.height - 12f), KindColors[(int)s.kind]);
                    GUI.Label(new Rect(r.x + 16f, r.y + 4f, r.width - 70f, 18f), string.IsNullOrEmpty(s.title) ? "(senza titolo)" : s.title);
                    GUI.Label(new Rect(r.xMax - 54f, r.y + 4f, 50f, 18f), s.lines.Count + " righe", EditorStyles.miniLabel);
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                    {
                        sceneIndex = i; list = null; GUI.FocusControl(null); Event.current.Use();
                    }
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Nuova scena", GUILayout.Height(26f)))
            {
                Undo.RecordObject(book, "Nuova scena");
                string grp = sceneIndex >= 0 && sceneIndex < book.scenes.Count ? book.scenes[sceneIndex].group : "";
                book.scenes.Add(new DialogueScene { key = "scena." + (book.scenes.Count + 1), title = "Nuova scena", group = grp, kind = SceneKind.Secondario });
                sceneIndex = book.scenes.Count - 1; list = null; Dirty();
            }
            GUI.enabled = sceneIndex >= 0;
            if (GUILayout.Button("Duplica", GUILayout.Height(26f), GUILayout.Width(70f)))
            {
                Undo.RecordObject(book, "Duplica scena");
                var copy = JsonUtility.FromJson<DialogueScene>(JsonUtility.ToJson(book.scenes[sceneIndex]));
                copy.key += ".copia"; copy.title += " (copia)";
                book.scenes.Insert(sceneIndex + 1, copy);
                sceneIndex++; list = null; Dirty();
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        void SceneEditor()
        {
            EditorGUILayout.BeginVertical();
            if (sceneIndex < 0 || sceneIndex >= book.scenes.Count)
            {
                EditorGUILayout.Space(40f);
                EditorGUILayout.HelpBox("Scegli una scena a sinistra (o creane una nuova).\n\nOgni scena ha le sue battute: chi parla, chi guarda, cosa dice. Il gioco le legge dal libro del capitolo: le modifiche valgono alla prossima partita, senza toccare il codice.", MessageType.None);
                EditorGUILayout.EndVertical();
                return;
            }
            var s = book.scenes[sceneIndex];
            rightScroll = EditorGUILayout.BeginScrollView(rightScroll);
            EditorGUI.BeginChangeCheck();
            var big = new GUIStyle(EditorStyles.textField) { fontSize = 16, fixedHeight = 26f };
            string title = EditorGUILayout.TextField(s.title, big, GUILayout.Height(26f));
            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Gruppo", GUILayout.Width(60f));
            string group = EditorGUILayout.TextField(s.group);
            EditorGUILayout.LabelField("Chiave", GUILayout.Width(50f));
            string key = EditorGUILayout.TextField(s.key, GUILayout.Width(200f));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Come si dice", GUILayout.Width(80f));
            var old = GUI.backgroundColor;
            int kind = (int)s.kind;
            for (int k = 0; k < KindNames.Length; k++)
            {
                GUI.backgroundColor = k == kind ? KindColors[k] : old;
                if (GUILayout.Toggle(k == kind, KindNames[k], EditorStyles.miniButton)) kind = k;
            }
            GUI.backgroundColor = old;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox(KindHelp[kind], MessageType.None);
            EditorGUILayout.LabelField("Quando succede (promemoria per chi scrive)");
            string when = EditorGUILayout.TextArea(s.when, EditorStyles.textArea, GUILayout.MinHeight(38f));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(book, "Modifica scena");
                s.title = title; s.group = group; s.key = key; s.kind = (SceneKind)kind; s.when = when;
                Dirty();
            }
            if (!s.key.StartsWith("scena.")) EditorGUILayout.LabelField("La chiave è quella che usa il gioco per trovare la scena: se la cambi, il gioco non la trova più.", EditorStyles.miniLabel);

            EditorGUILayout.Space(8f);
            Lines(s);
            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            if (s.kind != SceneKind.Testi && GUILayout.Button("+ Battuta", GUILayout.Height(28f))) AddLine(s, LineKind.Battuta);
            if (s.kind == SceneKind.Testi) { /* le scritte le aggiunge chi programma: hanno un nome che il gioco cerca */ }
            if (s.kind == SceneKind.Sermone)
            {
                if (GUILayout.Button("+ Risata", GUILayout.Height(28f))) AddLine(s, LineKind.Risata);
                if (GUILayout.Button("+ Applauso", GUILayout.Height(28f))) AddLine(s, LineKind.Applauso);
                if (GUILayout.Button("+ Silenzio", GUILayout.Height(28f))) AddLine(s, LineKind.Silenzio);
            }
            GUILayout.FlexibleSpace();
            var del = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button("Elimina la scena", GUILayout.Height(28f), GUILayout.Width(130f)) &&
                EditorUtility.DisplayDialog("Eliminare la scena?", "\"" + s.title + "\" e tutte le sue battute.", "Elimina", "Annulla"))
            {
                Undo.RecordObject(book, "Elimina scena");
                book.scenes.RemoveAt(sceneIndex);
                sceneIndex = -1; list = null; Dirty();
                GUI.backgroundColor = del;
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
                return;
            }
            GUI.backgroundColor = del;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10f);
            Preview(s);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        void AddLine(DialogueScene s, LineKind k)
        {
            Undo.RecordObject(book, "Aggiungi riga");
            string who = s.lines.Count > 0 ? s.lines[s.lines.Count - 1].speaker : s.kind == SceneKind.Sermone ? "pastore" : "marilu";
            // nelle chiacchiere a due, la battuta nuova è dell'altro
            if (s.lines.Count > 1 && k == LineKind.Battuta) who = s.lines[s.lines.Count - 2].speaker;
            s.lines.Add(new DialogueLine { kind = k, speaker = who, seconds = 3f });
            list = null; Dirty();
        }

        void Lines(DialogueScene s)
        {
            if (list == null || list.list != s.lines)
            {
                list = new ReorderableList(s.lines, typeof(DialogueLine), true, true, false, false);
                list.drawHeaderCallback = r => EditorGUI.LabelField(r, "Battute (trascina dalle righette a sinistra per cambiare l'ordine)");
                list.elementHeightCallback = i => LineHeight(s.lines[i]);
                list.drawElementCallback = (r, i, active, focused) => DrawLine(s, r, i);
                list.onReorderCallback = l => Dirty();
            }
            list.DoLayoutList();
        }

        float LineHeight(DialogueLine l)
        {
            if (l.kind != LineKind.Battuta) return 30f;
            if (string.IsNullOrEmpty(l.speaker) && !string.IsNullOrEmpty(l.id)) return 34f + 40f;
            float w = Mathf.Max(200f, position.width - 340f);
            return 34f + Mathf.Max(36f, EditorStyles.textArea.CalcHeight(new GUIContent(l.text), w)) + 6f;
        }

        void DrawLine(DialogueScene s, Rect r, int i)
        {
            var l = s.lines[i];
            r.y += 3f;
            var chars = Characters();
            if (l.kind != LineKind.Battuta)
            {
                string label = l.kind == LineKind.Risata ? "— la gente ride —" : l.kind == LineKind.Applauso ? "— applauso —" : "— silenzio —";
                EditorGUI.LabelField(new Rect(r.x, r.y, 220f, 22f), label, EditorStyles.boldLabel);
                if (l.kind == LineKind.Silenzio)
                {
                    EditorGUI.BeginChangeCheck();
                    float sec = EditorGUI.FloatField(new Rect(r.x + 230f, r.y + 2f, 50f, 18f), l.seconds);
                    EditorGUI.LabelField(new Rect(r.x + 284f, r.y + 2f, 60f, 18f), "secondi");
                    if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(book, "Silenzio"); l.seconds = Mathf.Max(0.5f, sec); Dirty(); }
                }
                RowButtons(s, r, i);
                return;
            }
            if (s.kind == SceneKind.Testi)
            {
                // una scritta a schermo: il nome (che usa il gioco), dove compare, il testo
                EditorGUI.LabelField(new Rect(r.x + 10f, r.y + 2f, r.width - 150f, 20f), "<b>" + (string.IsNullOrEmpty(l.note) ? l.id : l.note) + "</b>", new GUIStyle(EditorStyles.label) { richText = true });
                EditorGUI.BeginChangeCheck();
                string tt = EditorGUI.TextArea(new Rect(r.x + 10f, r.y + 26f, r.width - 10f, r.height - 34f), l.text, new GUIStyle(EditorStyles.textArea) { wordWrap = true, fontSize = 13 });
                if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(book, "Modifica testo"); l.text = tt; Dirty(); }
                return;
            }
            // chi parla: nome colorato (prima quelli del capitolo, con chi sono)
            int si = chars.FindIndex(c => c.id == l.speaker);
            var color = si >= 0 ? chars[si].color : Color.white;
            EditorGUI.DrawRect(new Rect(r.x, r.y + 2f, 4f, r.height - 8f), color);
            var names = chars.Select(c => c.label).ToList();
            names.Add("");
            names.Add("+ Aggiungi un personaggio…");
            EditorGUI.BeginChangeCheck();
            EditorGUI.LabelField(new Rect(r.x + 10f, r.y + 2f, 40f, 20f), "parla");
            int nsi = EditorGUI.Popup(new Rect(r.x + 48f, r.y + 2f, 230f, 20f), si, names.ToArray());
            EditorGUI.LabelField(new Rect(r.x + 286f, r.y + 2f, 50f, 20f), "guarda");
            var lookIds = new List<string> { "", "figliolo" };
            lookIds.AddRange(chars.Select(c => c.id).Where(id => id != "figliolo"));
            var lookLabels = new List<string> { "chi guardava già", "il figliolo (il giocatore)" };
            lookLabels.AddRange(chars.Where(c => c.id != "figliolo").Select(c => c.label));
            int li = Mathf.Max(0, lookIds.IndexOf(l.lookAt ?? ""));
            int nli = EditorGUI.Popup(new Rect(r.x + 336f, r.y + 2f, 200f, 20f), li, lookLabels.ToArray());
            if (nsi == names.Count - 1)
            {
                // un personaggio nuovo: si va alla scheda Personaggi con la riga pronta da compilare
                Undo.RecordObject(book, "Nuovo personaggio");
                book.characters.Add(new DialogueCharacter { id = "nuovo" + (book.characters.Count + 1), name = "Nuovo", about = "" });
                tab = 1; Dirty();
                GUIUtility.ExitGUI();
            }
            if (nsi >= chars.Count) nsi = si;
            var ts = new GUIStyle(EditorStyles.textArea) { wordWrap = true, fontSize = 13 };
            float th = r.height - 34f;
            string text = EditorGUI.TextArea(new Rect(r.x + 10f, r.y + 26f, r.width - 10f, th), l.text, ts);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(book, "Modifica battuta");
                if (nsi >= 0) l.speaker = chars[nsi].id;
                l.lookAt = lookIds[nli];
                l.text = text;
                Dirty();
            }
            RowButtons(s, r, i);
        }

        void RowButtons(DialogueScene s, Rect r, int i)
        {
            if (s.kind == SceneKind.Testi) return;
            if (GUI.Button(new Rect(r.xMax - 128f, r.y + 2f, 62f, 20f), "Duplica", EditorStyles.miniButton))
            {
                Undo.RecordObject(book, "Duplica riga");
                s.lines.Insert(i + 1, JsonUtility.FromJson<DialogueLine>(JsonUtility.ToJson(s.lines[i])));
                list = null; Dirty();
                GUIUtility.ExitGUI();
            }
            if (GUI.Button(new Rect(r.xMax - 62f, r.y + 2f, 62f, 20f), "Elimina", EditorStyles.miniButton))
            {
                Undo.RecordObject(book, "Elimina riga");
                s.lines.RemoveAt(i);
                list = null; Dirty();
                GUIUtility.ExitGUI();
            }
        }

        /// <summary>L'anteprima: le battute come compaiono in gioco (nome colorato, testo), gli eventi in corsivo.</summary>
        void Preview(DialogueScene s)
        {
            EditorGUILayout.LabelField("Anteprima", EditorStyles.boldLabel);
            var box = new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(12, 12, 10, 10) };
            EditorGUILayout.BeginVertical(box);
            if (s.kind == SceneKind.Varianti) EditorGUILayout.LabelField("(il gioco ne sceglie una a caso ogni volta)", EditorStyles.miniLabel);
            if (s.kind == SceneKind.Ambiente) EditorGUILayout.LabelField("(una ogni tanto, quando si passa vicino; poi ricomincia)", EditorStyles.miniLabel);
            var rich = new GUIStyle(EditorStyles.label) { richText = true, wordWrap = true, fontSize = 13 };
            foreach (var l in s.lines)
            {
                if (l.kind == LineKind.Risata) { EditorGUILayout.LabelField("<i>— la gente ride —</i>", rich); continue; }
                if (l.kind == LineKind.Applauso) { EditorGUILayout.LabelField("<i>— applauso —</i>", rich); continue; }
                if (l.kind == LineKind.Silenzio) { EditorGUILayout.LabelField("<i>— silenzio, " + l.seconds + " s —</i>", rich); continue; }
                if (s.kind == SceneKind.Testi) { EditorGUILayout.LabelField("<color=#888>" + l.note + ":</color>  " + System.Text.RegularExpressions.Regex.Replace(l.text ?? "", @"\[([^\]]+)\]", "<b>$1</b>"), rich); continue; }
                string hex = ColorUtility.ToHtmlStringRGB(ColorOf(l.speaker) * 0.8f);
                string look = string.IsNullOrEmpty(l.lookAt) ? "" : "  <size=10><color=#888>(guardando " + (l.lookAt == "figliolo" ? "il figliolo" : NameOf(l.lookAt)) + ")</color></size>";
                EditorGUILayout.LabelField("<b><color=#" + hex + ">" + NameOf(l.speaker) + "</color></b>  " + l.text + look, rich);
            }
            if (s.lines.Count == 0) EditorGUILayout.LabelField("(vuota: il gioco userà il testo scritto nel codice, se c'è)", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        // ------------------------------------------------------------------ scheda personaggi

        Vector2 charScroll;

        void CharactersTab()
        {
            charScroll = EditorGUILayout.BeginScrollView(charScroll);
            EditorGUILayout.HelpBox("I personaggi di questo capitolo: sono quelli che compaiono per primi nel menu \"parla\" delle battute, con scritto chi sono. " +
                                    "Il nome è quello che si vede in gioco; \"chi è\" è solo un promemoria; l'id (corto, senza spazi) non va cambiato se il personaggio è già nelle battute.", MessageType.None);
            EditorGUILayout.Space(4f);
            for (int i = 0; i < book.characters.Count; i++)
            {
                var c = book.characters[i];
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.LabelField("id", GUILayout.Width(18f));
                string id = EditorGUILayout.TextField(c.id, GUILayout.Width(110f));
                EditorGUILayout.LabelField("nome", GUILayout.Width(36f));
                string nm = EditorGUILayout.TextField(c.name, GUILayout.Width(130f));
                EditorGUILayout.LabelField("chi è", GUILayout.Width(36f));
                string about = EditorGUILayout.TextField(c.about, GUILayout.Width(160f));
                EditorGUILayout.LabelField("colore", GUILayout.Width(42f));
                Color col = EditorGUILayout.ColorField(c.color, GUILayout.Width(70f));
                EditorGUILayout.LabelField("voce", GUILayout.Width(34f));
                float pitch = EditorGUILayout.Slider(c.pitch, 0.5f, 2f, GUILayout.Width(170f));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(book, "Modifica personaggio");
                    c.id = id.Trim().Replace(" ", "_").ToLowerInvariant(); c.name = nm; c.about = about; c.color = col; c.pitch = pitch;
                    Dirty();
                }
                if (GUILayout.Button("Elimina", GUILayout.Width(60f)))
                {
                    Undo.RecordObject(book, "Elimina personaggio");
                    book.characters.RemoveAt(i);
                    Dirty();
                    GUIUtility.ExitGUI();
                }
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("+ Nuovo personaggio", GUILayout.Height(26f)))
            {
                Undo.RecordObject(book, "Nuovo personaggio");
                book.characters.Add(new DialogueCharacter { id = "nuovo" + (book.characters.Count + 1), name = "Nuovo" });
                Dirty();
            }
            EditorGUILayout.Space(14f);
            EditorGUILayout.LabelField("Personaggi del gioco (clic su \"Personalizza\" per cambiarne nome, colore o voce in questo libro)", EditorStyles.boldLabel);
            foreach (var s in Speakers.Builtin)
            {
                if (book.characters.Any(c => c.id == s.id)) continue;
                EditorGUILayout.BeginHorizontal();
                EditorGUI.DrawRect(GUILayoutUtility.GetRect(12f, 16f, GUILayout.Width(12f)), s.color);
                EditorGUILayout.LabelField(s.name + "   (" + s.id + ")");
                if (GUILayout.Button("Personalizza", EditorStyles.miniButton, GUILayout.Width(90f)))
                {
                    Undo.RecordObject(book, "Personalizza personaggio");
                    book.characters.Add(new DialogueCharacter { id = s.id, name = s.name, color = s.color, pitch = s.pitch });
                    Dirty();
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        void Dirty()
        {
            EditorUtility.SetDirty(book);
            Repaint();
        }

        void OnLostFocus() { if (book != null) AssetDatabase.SaveAssetIfDirty(book); }
        void OnDestroy() { if (book != null) AssetDatabase.SaveAssetIfDirty(book); }
    }

    /// <summary>I dialoghi di partenza del capitolo 1 (quelli scritti finora): il libro si crea una volta sola.</summary>
    public static class Chapter1Dialogues
    {
        const string Path = "Assets/_Project/Messa/Resources/Dialoghi/Capitolo 1 - La Chiesa.asset";

        public static DialogueBook Ensure()
        {
            var b = AssetDatabase.LoadAssetAtPath<DialogueBook>(Path);
            if (b != null) { if (AddMissing(b)) { EditorUtility.SetDirty(b); AssetDatabase.SaveAssets(); } return b; }
            FantaLandia.EditorTools.EditorAssetUtil.EnsureFolder("Assets/_Project/Messa/Resources/Dialoghi");
            b = ScriptableObject.CreateInstance<DialogueBook>();
            b.title = "Capitolo 1 – La Chiesa";
            AddMissing(b);
            void Scene(string key, string group, string title, SceneKind kind, string when, string script, string defaultSpeaker = "marilu")
            {
                var s = new DialogueScene { key = key, group = group, title = title, kind = kind, when = when };
                foreach (string raw in script.Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (line.StartsWith("@risata")) { s.lines.Add(new DialogueLine { kind = LineKind.Risata }); continue; }
                    if (line.StartsWith("@applauso")) { s.lines.Add(new DialogueLine { kind = LineKind.Applauso }); continue; }
                    if (line.StartsWith("@silenzio"))
                    {
                        float.TryParse(line.Substring(9).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sec);
                        s.lines.Add(new DialogueLine { kind = LineKind.Silenzio, seconds = sec > 0f ? sec : 3f });
                        continue;
                    }
                    var l = new DialogueLine { speaker = defaultSpeaker };
                    int bar = line.IndexOf('|');
                    if (bar > 0)
                    {
                        string id = line.Substring(0, bar);
                        int gt = id.IndexOf('>');
                        if (gt > 0) { l.lookAt = id.Substring(gt + 1).Trim(); id = id.Substring(0, gt); }
                        l.speaker = id.Trim();
                        line = line.Substring(bar + 1);
                    }
                    l.text = line;
                    s.lines.Add(l);
                }
                b.scenes.Add(s);
            }
            Scene("cap1.seguimi", "Arrivo", "La mamma: seguimi", SceneKind.Principale,
                  "Appena scesi dalla macchina, nel posteggio. La mamma si avvia verso la chiesa.", "marilu|Dai, seguimi, andiamo.");
            Scene("cap1.non_restare_indietro", "Arrivo", "La mamma: non restare indietro", SceneKind.Varianti,
                  "Camminando verso la chiesa, se il figliolo resta troppo indietro (ogni 9 secondi al massimo).", "marilu|Figliolo, dai! Non restare indietro.");
            Scene("cap1.saluto_fumatori", "Arrivo", "I fumatori salutano", SceneKind.Secondario,
                  "Passando davanti ai fumatori fuori dalla chiesa (Hank, Walt, Doris).",
                  "hank>figliolo|Buongiorno, Marilù! Ciao, giovanotto.\nmarilu>hank|Buongiorno a voi!");
            Scene("cap1.fumatori", "Arrivo", "Chiacchiere dei fumatori", SceneKind.Ambiente,
                  "Sempre, quando si passa vicino ai fumatori davanti alla chiesa: una battuta ogni 4-7 secondi, in ordine.",
                  "hank|Dicono che martedì piove.\nwalt|Speriamo. Il mais ne ha bisogno.\ndoris|Avete visto il nuovo negozio sulla statale?\nwalt|Prezzi da città, Doris.\n" +
                  "hank|Non sento più quelli di Chicago, chissà cosa gli sarà successo.\nwalt|Sarà il telefono. Qui funziona quando gli pare.\ndoris|Mio nipote ha fatto il primo fuoricampo sabato.\nhank|Bravo ragazzo.");
            Scene("cap1.siediti_prima", "In chiesa", "La mamma: siediti (la prima volta)", SceneKind.Principale,
                  "Dentro la chiesa: la mamma è in piedi davanti al suo posto, seria, e chiama il figliolo quando passa la seconda tenda o è vicino.",
                  "marilu>figliolo|Figliolo, vieni. Siediti qui.");
            Scene("cap1.siediti_ancora", "In chiesa", "La mamma: siediti (se non si siede)", SceneKind.Varianti,
                  "Se il figliolo non si siede, ogni 14 secondi.", "marilu>figliolo|Siediti, figliolo.");
            Scene("cap1.sermone", "In chiesa", "Il sermone", SceneKind.Sermone,
                  "Seduti in fondo, accanto alla mamma. Il pastore parla dal pulpito; la gente ride, applaude, sta in silenzio. (L salta la messa, per le prove.)",
                  "pastore|Fratelli, sorelle. Buongiorno.\npastore|Vedo facce stanche stamattina. Il raccolto non aspetta, vero Harold?\n@risata\n" +
                  "pastore|Ma la domenica è nostra. La domenica si scende.\npastore|Ogni settimana qualcuno di noi fa un passo in giù. Più vicino. Più al sicuro.\n@silenzio 3\n" +
                  "pastore|Chi ama, prepara. Chi ama, protegge. Chi ama non aspetta che sia troppo tardi.\nmarilu|Amen.\n" +
                  "pastore|E quando verrà il giorno, nessuno di noi resterà indietro.\n@applauso\npastore|Andate in pace. E tenete pronti i vostri cari.\nmarilu|Amen.", "pastore");
            Scene("cap1.aspetta_fuori", "Dopo la messa", "La mamma: aspetta qui", SceneKind.Principale,
                  "Fuori dalla chiesa, sul prato: la mamma si ferma ad aspettare gli amici (solo se il figliolo è vicino).", "marilu>figliolo|Aspetta qui con me, figliolo.");
            Scene("cap1.posteggio", "Dopo la messa", "La mamma chiacchiera con gli amici", SceneKind.Secondario,
                  "Sul prato davanti alla chiesa, in cerchio: la mamma, Jeff, Earl e Peggy. Il figliolo può ascoltare o andare in giro.",
                  "jeff>marilu|Marilù! Che bella messa, eh?\nmarilu>jeff|Bellissima. Il pastore oggi era ispirato.\npeggy>figliolo|E il tuo ometto si è comportato benissimo.\n" +
                  "earl>marilu|Giustino non viene mai, eh?\nmarilu>earl|Lo conosci. Ha la fattoria.\njeff|Prima o poi verrà anche lui.\npeggy>marilu|Allora ci vediamo domenica.");
            Scene("cap1.andiamo_a_casa", "Dopo la messa", "La mamma: andiamo a casa", SceneKind.Principale,
                  "Finite le chiacchiere: la mamma si gira verso il figliolo e va alla macchina.", "marilu>figliolo|Andiamo, figliolo. A casa.");
            Scene("cap1.richiamo_macchina", "Dopo la messa", "La mamma chiama dalla macchina", SceneKind.Varianti,
                  "La mamma è alla macchina e il figliolo non arriva: ogni 6-8 secondi si gira e lo chiama (una a caso).",
                  "marilu>figliolo|Dai, figliolo, che si fa tardi!\nmarilu>figliolo|Figliolo! Vieni, andiamo.");
            AssetDatabase.CreateAsset(b, Path);
            AssetDatabase.SaveAssets();
            return b;
        }

        /// <summary>
        /// Aggiunge al libro (anche già creato) quello che manca: i personaggi del capitolo con chi sono, e le scritte a
        /// schermo (aiuti, obiettivi, titoli). Non tocca niente di quello che c'è già. Ritorna true se ha aggiunto qualcosa.
        /// </summary>
        static bool AddMissing(DialogueBook b)
        {
            bool changed = false;
            void Who(string id, string about)
            {
                if (b.characters.Exists(c => c.id == id)) return;
                var sp = Speakers.Find(id);
                b.characters.Add(new DialogueCharacter { id = id, name = sp.name, about = about, color = sp.color, pitch = sp.pitch });
                changed = true;
            }
            Who("figliolo", "il protagonista (il giocatore)");
            Who("marilu", "la mamma");
            Who("giustino", "il papà");
            Who("jeff", "amico della mamma, della chiesa");
            Who("earl", "amico della mamma");
            Who("peggy", "amica della mamma");
            Who("pastore", "il pastore della chiesa");
            Who("hank", "fumatore davanti alla chiesa");
            Who("walt", "fumatore davanti alla chiesa");
            Who("doris", "fumatrice davanti alla chiesa");
            Who("fedele", "un fedele qualunque (uomo)");
            Who("fedela", "una fedele qualunque (donna)");

            void Texts(string key, string title, string when, params (string id, string note, string text)[] rows)
            {
                var s = b.Find(key);
                if (s == null) { s = new DialogueScene { key = key, title = title, group = "Testi a schermo", kind = SceneKind.Testi, when = when }; b.scenes.Add(s); changed = true; }
                foreach (var r in rows)
                    if (!s.lines.Exists(l => l.id == r.id)) { s.lines.Add(new DialogueLine { kind = LineKind.Battuta, speaker = "", id = r.id, note = r.note, text = r.text }); changed = true; }
            }
            Texts("cap1.aiuti", "Aiuti a schermo", "Il foglietto in alto a sinistra con il consiglio su cosa fare, e la scritta per calciare i sassi.",
                  ("titolo", "Titolo del foglietto", "Messa"),
                  ("siediti", "Dentro la chiesa, per sedersi", "Siediti accanto alla mamma  ([E])"),
                  ("salta_messa", "Seduti: solo per le prove", "(Prova) [L]: salta la messa"),
                  ("alzati", "Finita la messa", "Alzati ed esci con la mamma  ([WASD])"),
                  ("macchina", "Alla fine, verso la macchina", "Vai alla macchina"),
                  ("calcia", "Guardando un sasso (dopo il tasto)", "calcia il sasso"));
            Texts("cap1.obiettivi", "Obiettivi del quaderno", "Il \"da fare\" scritto sul quaderno di pausa (Esc): cambia man mano che si va avanti.",
                  ("segui", "Appena scesi dalla macchina", "Segui la mamma in chiesa"),
                  ("siediti", "Entrati in chiesa", "Siediti accanto alla mamma"),
                  ("messa", "Durante la messa", "Ascolta la messa"),
                  ("esci", "Finita la messa", "Esci dalla chiesa con la mamma"),
                  ("macchina", "Alla fine", "Vai alla macchina con la mamma"));
            Texts("cap1.titoli", "Titoli", "Le scritte grandi: all'inizio sopra la chiesa e alla fine del capitolo.",
                  ("capitolo", "Inizio, scritta grande", "CAPITOLO 1"),
                  ("sottotitolo", "Inizio, sotto", "La Chiesa"),
                  ("fine", "Fine del capitolo", "Fine del capitolo 1"));
            return changed;
        }
    }
}
