using System;
using System.Collections;
using System.Collections.Generic;
using FantaLandia.Core;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace FantaLandia.Messa
{
    /// <summary>
    /// Il menu principale: un quaderno a quadretti aperto su un banco di scuola. Sulla pagina sinistra il menu
    /// (Continua, Nuova partita, Capitoli, Impostazioni, Esci), sulla destra quello che si è scelto. I Capitoli si
    /// possono rigiocare solo se già giocati; "Continua" c'è solo dopo il primo salvataggio.
    /// Impostazioni: Gioco, Audio, Video, Comandi (tastiera e mouse, controller; i tasti si possono cambiare).
    ///
    /// Mouse: passandoci sopra si sceglie, clic per confermare o per toccare un valore preciso, rotellina per cambiarlo.
    /// Tastiera: W/S scegli, A/D cambia (o passa tra le pagine), E/Invio conferma, Esc indietro.
    /// Controller: croce o levetta, A conferma, B indietro, LB/RB cambiano scheda.
    ///
    /// Le scritte sono una tela nel mondo appoggiata su ogni pagina (leftPage, rightPage: 900 x 1273 unità).
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public Camera cam;
        public RectTransform leftPage, rightPage;
        public Font handFont, titleFont;
        [Tooltip("Il logo 641: compare da solo sul nero all'avvio del gioco, prima del menu (solo la prima volta)")]
        public Texture2D logo;
        static bool logoShown;
        [Tooltip("Il titolo del gioco sull'etichetta (da decidere)")]
        public string gameTitle = "FAMILY TIME";

        const float PW = 900f, PH = 1273f, X0 = 150f, XR = 860f;
        static readonly Color Ink = new Color(0.11f, 0.25f, 0.56f), Pencil = new Color(0.29f, 0.29f, 0.31f), Red = new Color(0.8f, 0.24f, 0.22f),
                              Grey = new Color(0.6f, 0.64f, 0.72f), Green = new Color(0.18f, 0.49f, 0.23f), Marker = new Color(0.95f, 0.84f, 0.25f, 0.55f);

        TMP_FontAsset hand, title;
        Sprite ring, square, squareFill, keycap, dot, blob, sketch;
        Image fadeImg;
        Vector3 camBase;
        AudioSource music;
        float musicFade = 1f;   // 1 = normale, scende a 0 quando parte la partita
        Quaternion camRot;

        enum View { Main, Chapters, Settings }
        View view = View.Main;
        bool rightPane;               // le frecce e la tastiera lavorano sulla pagina destra (impostazioni)
        int cur, rcur, sec, dev;      // voce a sinistra, riga a destra, scheda, dispositivo (0 tastiera, 1 controller)
        string ask, note;             // "new" / "quit" chiede conferma; una nota sulla pagina destra
        GameAction? waiting;          // si sta aspettando il nuovo tasto per questa azione
        float waitStart;
        bool dirty = true, busy, lastPad;
        Vector2 lastMouse;

        // per il mouse: le righe (sinistra e destra) e le cose cliccabili, rifatte a ogni disegno
        readonly List<(RectTransform rt, int index)> leftRows = new List<(RectTransform, int)>();
        readonly List<(RectTransform rt, int index)> rightRows = new List<(RectTransform, int)>();
        readonly List<(RectTransform rt, Action act)> clicks = new List<(RectTransform, Action)>();

        // ------------------------------------------------------------------ avvio

        void Start()
        {
            GameSettings.Load();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (handFont != null) hand = TMP_FontAsset.CreateFontAsset(handFont);
            if (titleFont != null) title = TMP_FontAsset.CreateFontAsset(titleFont);
            MakeSprites();
            if (cam != null) { camBase = cam.transform.position; camRot = cam.transform.rotation; }
            // la dissolvenza (nero sopra tutto)
            var c = new GameObject("Dissolvenza").AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 100;
            fadeImg = new GameObject("Nero", typeof(RectTransform)).AddComponent<Image>();
            fadeImg.transform.SetParent(c.transform, false);
            fadeImg.rectTransform.anchorMin = Vector2.zero; fadeImg.rectTransform.anchorMax = Vector2.one;
            fadeImg.rectTransform.offsetMin = fadeImg.rectTransform.offsetMax = Vector2.zero;
            fadeImg.color = Color.black;
            fadeImg.raycastTarget = false;
            if (logo != null && !logoShown) StartCoroutine(Splash(c.transform));
            else StartCoroutine(Fade(1f, 0f, 1.2f));
            cur = 0;
            music = gameObject.AddComponent<AudioSource>();
            music.clip = ChurchAudio.MenuMusic();
            music.loop = true;
            music.spatialBlend = 0f;
            music.volume = 0f;
            music.Play();
        }

        /// <summary>
        /// All'avvio del gioco: solo il logo sul nero (compare in 1 s, resta 2 s, sparisce in 0.8 s), poi si apre il menu.
        /// Intanto niente comandi e niente musica.
        /// </summary>
        IEnumerator Splash(Transform canvas)
        {
            logoShown = true;
            busy = true;
            musicFade = 0f;
            var img = new GameObject("Logo 641", typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(canvas, false);
            img.texture = logo;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            float h = Screen.height * 0.42f;
            rt.sizeDelta = new Vector2(h * logo.width / (float)logo.height, h);
            img.color = new Color(1f, 1f, 1f, 0f);
            yield return new WaitForSecondsRealtime(0.5f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1f) { img.color = new Color(1f, 1f, 1f, t * t * (3f - 2f * t)); yield return null; }
            img.color = Color.white;
            yield return new WaitForSecondsRealtime(2f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f) { img.color = new Color(1f, 1f, 1f, 1f - t); yield return null; }
            Destroy(img.gameObject);
            yield return new WaitForSecondsRealtime(0.3f);
            musicFade = 1f;
            busy = false;
            yield return Fade(1f, 0f, 1.2f);
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                fadeImg.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t * t * (3f - 2f * t)));
                yield return null;
            }
            fadeImg.color = new Color(0f, 0f, 0f, to);
        }

        // ------------------------------------------------------------------ le voci

        class Row
        {
            public string label;
            public Func<int> get; public Action<int> set; public string[] options;   // scelta tra parole
            public Func<bool> getB; public Action<bool> setB;                        // sì / no
            public Func<int> getS; public Action<int> setS;                          // quadretti 0..10
            public Func<string> stepLabel; public Action<int> step;                  // ‹ valore ›
            public GameAction? bind;                                                 // un tasto
            public Action act;                                                       // azione (ripristina)
            public bool device;                                                      // tastiera / controller
        }

        (string key, string label, bool off)[] LeftItems()
        {
            var l = new List<(string, string, bool)>();
            if (view == View.Main)
            {
                if (SaveGame.HasSave) l.Add(("cont", "Continua", false));
                l.Add(("new", "Nuova partita", false));
                l.Add(("chap", "Capitoli", SaveGame.Reached == 0));
                l.Add(("set", "Impostazioni", false));
                l.Add(("quit", "Esci", false));
            }
            else if (view == View.Chapters)
            {
                for (int i = 0; i < SaveGame.Chapters.Length; i++)
                {
                    bool open = i < SaveGame.Reached;
                    l.Add(("c" + i, (i + 1) + ". " + (open ? Loc.T(SaveGame.Chapters[i].title) : "? ? ?"), !open));
                }
                l.Add(("back", "← Indietro", false));
            }
            else
            {
                string[] s = { "Gioco", "Audio", "Video", "Comandi" };
                for (int i = 0; i < s.Length; i++) l.Add(("s" + i, s[i], false));
                l.Add(("back", "← Indietro", false));
            }
            return l.ToArray();
        }

        static Row Choice(string label, string[] opts, Func<int> get, Action<int> set) => new Row { label = label, options = opts, get = get, set = v => { set(v); GameSettings.Save(); } };
        static Row YesNo(string label, Func<bool> get, Action<bool> set) => new Row { label = label, getB = get, setB = v => { set(v); GameSettings.Save(); } };
        static Row Scale(string label, Func<int> get, Action<int> set) => new Row { label = label, getS = get, setS = v => { set(Mathf.Clamp(v, 0, 10)); GameSettings.Save(); } };

        static readonly string[] Fps = { "30", "60", "120", "senza limite" };

        List<(int w, int h)> resolutions;
        List<(int w, int h)> Resolutions()
        {
            if (resolutions != null) return resolutions;
            resolutions = new List<(int, int)>();
            foreach (var r in Screen.resolutions)
                if (!resolutions.Contains((r.width, r.height))) resolutions.Add((r.width, r.height));
            if (resolutions.Count == 0) resolutions.Add((Screen.currentResolution.width, Screen.currentResolution.height));
            return resolutions;
        }
        int ResIndex()
        {
            var list = Resolutions();
            int w = GameSettings.ResW > 0 ? GameSettings.ResW : Screen.currentResolution.width, h = GameSettings.ResH > 0 ? GameSettings.ResH : Screen.currentResolution.height;
            int i = list.IndexOf((w, h));
            return i >= 0 ? i : list.Count - 1;
        }

        List<Row> RightRows()
        {
            var r = new List<Row>();
            if (view != View.Settings) return r;
            switch (sec)
            {
                case 0:
                    r.Add(Choice("Lingua", new[] { "Italiano", "English" }, () => GameSettings.Language == "en" ? 1 : 0, v => { GameSettings.Language = v == 1 ? "en" : "it"; dirty = true; }));
                    r.Add(YesNo("Sottotitoli", () => GameSettings.Subtitles, v => GameSettings.Subtitles = v));
                    r.Add(Choice("Grandezza del testo", new[] { "piccolo", "medio", "grande" }, () => GameSettings.TextSize, v => GameSettings.TextSize = v));
                    r.Add(YesNo("Voci parlate", () => GameSettings.SpokenVoices, v => GameSettings.SpokenVoices = v));
                    r.Add(YesNo("Camera che ondeggia", () => GameSettings.HeadBob, v => GameSettings.HeadBob = v));
                    break;
                case 1:
                    r.Add(Scale("Volume generale", () => Mathf.RoundToInt(GameSettings.Master * 10f), v => GameSettings.Master = v / 10f));
                    r.Add(Scale("Musica", () => Mathf.RoundToInt(GameSettings.Music * 10f), v => GameSettings.Music = v / 10f));
                    r.Add(Scale("Effetti", () => Mathf.RoundToInt(GameSettings.Effects * 10f), v => GameSettings.Effects = v / 10f));
                    r.Add(Scale("Voci", () => Mathf.RoundToInt(GameSettings.Voices * 10f), v => GameSettings.Voices = v / 10f));
                    r.Add(Scale("Ambiente (uccelli, vento)", () => Mathf.RoundToInt(GameSettings.Ambient * 10f), v => GameSettings.Ambient = v / 10f));
                    r.Add(YesNo("Suono a finestra non attiva", () => GameSettings.BackgroundAudio, v => GameSettings.BackgroundAudio = v));
                    break;
                case 2:
                    r.Add(new Row
                    {
                        label = "Risoluzione",
                        stepLabel = () => { var x = Resolutions()[ResIndex()]; return x.w + "×" + x.h; },
                        step = d => { var list = Resolutions(); int i = Mathf.Clamp(ResIndex() + d, 0, list.Count - 1); GameSettings.ResW = list[i].w; GameSettings.ResH = list[i].h; GameSettings.Save(); }
                    });
                    r.Add(Choice("Schermo", new[] { "finestra", "senza bordi", "intero" }, () => GameSettings.ScreenMode, v => GameSettings.ScreenMode = v));
                    r.Add(YesNo("Sincronia verticale", () => GameSettings.VSync, v => GameSettings.VSync = v));
                    r.Add(new Row { label = "Limite fotogrammi", stepLabel = () => Fps[GameSettings.FpsLimit], step = d => { GameSettings.FpsLimit = Mathf.Clamp(GameSettings.FpsLimit + d, 0, 3); GameSettings.Save(); } });
                    r.Add(Choice("Qualità generale", new[] { "bassa", "media", "alta", "ultra" }, () => GameSettings.Quality, v => GameSettings.Quality = v));
                    r.Add(Choice("Ombre", new[] { "basse", "medie", "alte" }, () => GameSettings.Shadows, v => GameSettings.Shadows = v));
                    r.Add(Choice("Erba e fiori", new[] { "poca", "media", "tanta" }, () => GameSettings.Grass, v => GameSettings.Grass = v));
                    r.Add(Choice("Nuvole", new[] { "spente", "leggere", "piene" }, () => GameSettings.Clouds, v => GameSettings.Clouds = v));
                    r.Add(Scale("Luminosità", () => GameSettings.Brightness + 5, v => GameSettings.Brightness = v - 5));
                    r.Add(new Row { label = "Campo visivo", stepLabel = () => GameSettings.Fov + "°", step = d => { GameSettings.Fov = Mathf.Clamp(GameSettings.Fov + d * 5, 60, 100); GameSettings.Save(); } });
                    r.Add(YesNo("Effetto retrò", () => GameSettings.Retro, v => GameSettings.Retro = v));
                    r.Add(YesNo("Sfocatura in movimento", () => GameSettings.MotionBlur, v => GameSettings.MotionBlur = v));
                    break;
                default:
                    r.Add(new Row { label = "Dispositivo", device = true });
                    r.Add(new Row { label = "Muoviti", stepLabel = () => dev == 0 ? "W A S D" : "Levetta sinistra" });
                    r.Add(new Row { label = "Guarda", stepLabel = () => dev == 0 ? "Mouse" : "Levetta destra" });
                    r.Add(new Row { label = "Corri", bind = GameAction.Run });
                    r.Add(new Row { label = "Accovacciati", bind = GameAction.Crouch });
                    r.Add(new Row { label = "Interagisci / siediti", bind = GameAction.Interact });
                    r.Add(new Row { label = "Calcia il sasso", bind = GameAction.Kick });
                    r.Add(new Row { label = "Apri il quaderno", bind = GameAction.Menu });
                    if (dev == 0)
                    {
                        r.Add(Scale("Sensibilità del mouse", () => Mathf.RoundToInt((GameSettings.Sensitivity - 0.2f) / 0.18f), v => GameSettings.Sensitivity = 0.2f + v * 0.18f));
                        r.Add(YesNo("Inverti l'asse verticale", () => GameSettings.InvertMouse, v => GameSettings.InvertMouse = v));
                    }
                    else
                    {
                        r.Add(Scale("Sensibilità delle levette", () => Mathf.RoundToInt((GameSettings.StickSensitivity - 0.2f) / 0.18f), v => GameSettings.StickSensitivity = 0.2f + v * 0.18f));
                        r.Add(Scale("Zona morta", () => Mathf.RoundToInt(GameSettings.DeadZone / 0.05f), v => GameSettings.DeadZone = Mathf.Max(0.02f, v * 0.05f)));
                        r.Add(YesNo("Inverti l'asse verticale", () => GameSettings.InvertStick, v => GameSettings.InvertStick = v));
                        r.Add(YesNo("Vibrazione", () => GameSettings.Vibration, v => { GameSettings.Vibration = v; if (v) InputWatcher.Rumble(0.4f, 0.4f, 0.25f); }));
                    }
                    r.Add(new Row { label = "Ripristina i comandi", act = () => { if (dev == 0) Bindings.ResetKeys(); else Bindings.ResetPad(); } });
                    break;
            }
            return r;
        }

        // ------------------------------------------------------------------ azioni

        void Scribble() => HorrorAudio.Play2D(ProceduralAudio.Click(), 0.22f, UnityEngine.Random.Range(0.5f, 0.75f));

        /// <summary>Il fruscio di carta stropicciata quando si passa da una voce all'altra o si cambia un valore.</summary>
        float lastRustle;
        void Rustle()
        {
            if (Time.unscaledTime - lastRustle < 0.05f) return;   // passando veloce col mouse non si accavallano
            lastRustle = Time.unscaledTime;
            HorrorAudio.Play2D(ProceduralAudio.PaperRustle(UnityEngine.Random.Range(0, 4)), 0.15f, UnityEngine.Random.Range(0.85f, 1.2f));
        }

        void ActivateLeft(int i)
        {
            var items = LeftItems();
            if (i < 0 || i >= items.Length || items[i].off) return;
            cur = i;
            string k = items[i].key;
            note = null;
            Scribble();
            if (view == View.Main)
            {
                switch (k)
                {
                    case "cont":
                        if (!StartChapter(SaveGame.Current)) note = string.Format(Loc.T("Il capitolo {0} arriva presto."), SaveGame.Current);
                        break;
                    case "new":
                        if (SaveGame.HasSave && ask != "new") ask = "new";
                        else { ask = null; SaveGame.NewGame(); StartChapter(1); }
                        break;
                    case "chap": view = View.Chapters; cur = Mathf.Clamp(SaveGame.Reached - 1, 0, SaveGame.Chapters.Length - 1); ask = null; break;
                    case "set": view = View.Settings; cur = 0; sec = 0; ask = null; break;
                    case "quit":
                        if (ask != "quit") ask = "quit";
                        else { Application.Quit(); }
                        break;
                }
            }
            else if (k == "back") Back();
            else if (view == View.Chapters)
            {
                int n = i + 1;
                if (!StartChapter(n)) note = string.Format(Loc.T("Il capitolo {0} arriva presto."), n);
            }
            else { sec = i; rightPane = true; rcur = 0; }
            dirty = true;
        }

        void ActivateRight(int i)
        {
            var rows = RightRows();
            if (i < 0 || i >= rows.Count) return;
            rcur = i;
            var r = rows[i];
            if (r.bind != null) { waiting = r.bind; waitStart = Time.unscaledTime; }
            else if (r.act != null) r.act();
            else if (r.device) dev = 1 - dev;
            else Change(r, 1, true);
            Scribble();
            dirty = true;
        }

        void Change(Row r, int d, bool wrap)
        {
            if (r.options != null) { int n = r.options.Length, v = r.get() + d; r.set(wrap ? (v % n + n) % n : Mathf.Clamp(v, 0, n - 1)); }
            else if (r.getB != null) r.setB(!r.getB());
            else if (r.getS != null) r.setS(r.getS() + (wrap && r.getS() >= 10 ? -10 : d));
            else if (r.step != null) r.step(d);
            else if (r.device) dev = 1 - dev;
            Rustle();
            dirty = true;
        }

        void Back()
        {
            if (waiting != null) { waiting = null; dirty = true; return; }
            if (ask != null || note != null) { ask = null; note = null; dirty = true; return; }
            if (view == View.Settings && rightPane) { rightPane = false; dirty = true; return; }
            if (view == View.Main) return;
            string want = view == View.Chapters ? "chap" : "set";
            view = View.Main;
            rightPane = false;
            var items = LeftItems();
            for (int i = 0; i < items.Length; i++) if (items[i].key == want) cur = i;
            Scribble();
            dirty = true;
        }

        bool StartChapter(int n)
        {
            if (!SaveGame.Available(n) || busy) return false;
            StartCoroutine(Go(n));
            return true;
        }

        IEnumerator Go(int n)
        {
            busy = true;
            HorrorAudio.Play2D(ProceduralAudio.PickUp(), 0.4f, 0.8f);   // il quaderno si chiude
            // la musica se ne va piano (più lenta del nero, poi si carica il capitolo)
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 2f)
            {
                musicFade = 1f - t;
                fadeImg.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t * 1.6f));
                yield return null;
            }
            musicFade = 0f;
            SaveGame.Load(n);
        }

        void Move(int d)
        {
            if (!rightPane)
            {
                var items = LeftItems();
                int i = cur;
                for (int k = 0; k < items.Length; k++)
                {
                    i = (i + d + items.Length) % items.Length;
                    if (!items[i].off) break;
                }
                cur = i;
                ask = null; note = null;
                if (view == View.Settings && cur < 4) sec = cur;
            }
            else
            {
                int n = RightRows().Count;
                if (n > 0) rcur = (rcur + d + n) % n;
            }
            Rustle();
            dirty = true;
        }

        void Side(int d)
        {
            if (view != View.Settings) return;
            if (!rightPane) { if (d > 0 && cur < 4) { sec = cur; rightPane = true; rcur = 0; dirty = true; } return; }
            var rows = RightRows();
            if (rcur >= rows.Count) return;
            var r = rows[rcur];
            if (r.bind != null || r.act != null || (r.stepLabel != null && r.step == null)) { if (d < 0) { rightPane = false; dirty = true; } return; }
            Change(r, d, false);
            Scribble();
        }

        // ------------------------------------------------------------------ ogni fotogramma

        void Update()
        {
            // la musica: bassa, segue il volume della musica scelto; all'avvio entra in 3 secondi
            if (music != null)
            {
                float want = 0.22f * GameSettings.Music * musicFade;
                music.volume = Mathf.MoveTowards(music.volume, want, Time.unscaledDeltaTime * (musicFade < 1f ? 1f : 0.08f));
                if (musicFade < 1f) music.volume = Mathf.Min(music.volume, want);
            }
            if (cam != null)
            {
                // la camera "respira" piano (si è seduti al banco)
                float t = Time.unscaledTime;
                cam.transform.position = camBase + new Vector3(Mathf.Sin(t * 0.31f) * 0.004f, Mathf.Sin(t * 0.47f) * 0.003f, Mathf.Sin(t * 0.23f) * 0.003f);
                cam.transform.rotation = camRot * Quaternion.Euler(Mathf.Sin(t * 0.37f) * 0.25f, Mathf.Sin(t * 0.29f) * 0.3f, 0f);
            }
            if (busy) return;
            if (waiting != null) { CaptureBinding(); if (dirty) Redraw(); return; }

            HandleMouse();
            if (GameInput.MenuDown) Move(1);
            if (GameInput.MenuUp) Move(-1);
            if (GameInput.MenuRight) Side(1);
            if (GameInput.MenuLeft) Side(-1);
            if (GameInput.TabNext && view == View.Settings) { sec = (sec + 1) % 4; cur = sec; rcur = 0; Rustle(); dirty = true; }
            if (GameInput.TabPrev && view == View.Settings) { sec = (sec + 3) % 4; cur = sec; rcur = 0; Rustle(); dirty = true; }
            if (GameInput.MenuConfirm) { if (rightPane) ActivateRight(rcur); else ActivateLeft(cur); }
            if (GameInput.MenuBack) Back();
            if (GameInput.UsingPad != lastPad) { lastPad = GameInput.UsingPad; dirty = true; }
            if (dirty) Redraw();
        }

        bool Over(RectTransform rt, Vector2 mouse) => rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, mouse, cam);

        void HandleMouse()
        {
            Vector2 m = GameInput.MousePosition;
            bool moved = (m - lastMouse).sqrMagnitude > 1f;
            lastMouse = m;
            if (moved)
            {
                foreach (var (rt, i) in leftRows)
                    if (Over(rt, m) && (i != cur || rightPane) && !LeftItems()[i].off)
                    {
                        cur = i; rightPane = false; ask = null; note = null;
                        if (view == View.Settings && cur < 4) sec = cur;
                        Rustle();
                        dirty = true;
                    }
                foreach (var (rt, i) in rightRows)
                    if (Over(rt, m) && (i != rcur || !rightPane)) { rcur = i; rightPane = true; Rustle(); dirty = true; }
            }
            float wheel = GameInput.Scroll;
            if (rightPane && Mathf.Abs(wheel) > 0.5f)
            {
                var rows = RightRows();
                if (rcur < rows.Count && rows[rcur].bind == null && rows[rcur].act == null) Change(rows[rcur], wheel > 0f ? 1 : -1, false);
            }
            if (!GameInput.LeftDown) return;
            foreach (var (rt, act) in clicks) if (Over(rt, m)) { act(); Scribble(); dirty = true; return; }
            foreach (var (rt, i) in leftRows) if (Over(rt, m)) { ActivateLeft(i); return; }
            foreach (var (rt, i) in rightRows) if (Over(rt, m)) { ActivateRight(i); return; }
        }

        /// <summary>Si sta cambiando un tasto: il primo tasto (o pulsante del controller) premuto diventa quello nuovo.</summary>
        void CaptureBinding()
        {
            if (Time.unscaledTime - waitStart < 0.2f) return; // il clic o il tasto che ha aperto l'attesa non conta
#if ENABLE_INPUT_SYSTEM
            var a = waiting.Value;
            if (dev == 0)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame && a != GameAction.Menu) { waiting = null; dirty = true; return; }
                if (kb != null)
                    foreach (var k in kb.allKeys)
                        if (k != null && k.wasPressedThisFrame) { Bindings.SetKey(a, k.keyCode.ToString()); waiting = null; dirty = true; Scribble(); return; }
                var ms = Mouse.current;
                if (ms != null)
                {
                    string mb = ms.leftButton.wasPressedThisFrame ? "Mouse0" : ms.rightButton.wasPressedThisFrame ? "Mouse1" : ms.middleButton.wasPressedThisFrame ? "Mouse2" : null;
                    if (mb != null) { Bindings.SetKey(a, mb); waiting = null; dirty = true; Scribble(); }
                }
            }
            else
            {
                var p = Gamepad.current;
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { waiting = null; dirty = true; return; }
                if (p == null) return;
                foreach (string b in Bindings.PadButtons)
                {
                    var c = p.TryGetChildControl<ButtonControl>(b);
                    if (c != null && c.wasPressedThisFrame) { Bindings.SetPad(a, b); waiting = null; dirty = true; Scribble(); return; }
                }
            }
#else
            waiting = null; dirty = true;
#endif
        }

        // ------------------------------------------------------------------ disegno

        void Redraw()
        {
            dirty = false;
            leftRows.Clear(); rightRows.Clear(); clicks.Clear();
            Clear(leftPage); Clear(rightPage);
            DrawLeft();
            DrawRight();
        }

        static void Clear(RectTransform rt)
        {
            if (rt == null) return;
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }

        void DrawLeft()
        {
            var L = leftPage;
            if (L == null) return;
            float y;
            if (view == View.Main)
            {
                // l'etichetta col titolo, nera e un po' storta
                var lab = Img(L, null, new Color(0.11f, 0.11f, 0.13f), X0 - 10f, 110f, 560f, 92f);
                lab.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 2.5f);
                Txt(L, gameTitle, 30f, new Color(0.96f, 0.95f, 0.9f), X0 + 4f, 128f, 530f, 60f, TextAlignmentOptions.Center, title);
                Txt(L, SaveGame.HasSave ? string.Format(Loc.T("Eri arrivato al capitolo {0}."), SaveGame.Current) : "Un quaderno nuovo, ancora tutto bianco.", 40f, Pencil, X0, 250f, 700f, 60f);
                y = 350f;
            }
            else
            {
                Txt(L, view == View.Chapters ? "Capitoli" : "Impostazioni", 64f, Ink, X0, 110f, 700f, 90f);
                y = 240f;
            }
            var items = LeftItems();
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                bool on = i == cur;
                var row = Slot(L, X0 - 20f, y, 740f, 84f);
                leftRows.Add((row, i));
                if (on) Highlight(L, X0 - 16f, y + 14f, 720f, 62f, !rightPane);
                string lbl = (on && !rightPane ? "<color=#CC3D38>→</color> " : "") + Loc.T(it.label);
                var t = Txt(L, lbl, 58f, it.off ? Grey : Ink, X0, y, 600f, 84f);
                if (it.off) t.fontStyle = FontStyles.Strikethrough;
                if (view == View.Chapters && i < SaveGame.Chapters.Length)
                {
                    if (i < SaveGame.Reached - 1 || SaveGame.Finished(i + 1)) Txt(L, "✓ finito", 40f, Green, 560f, y + 14f, 260f, 70f, TextAlignmentOptions.TopRight);
                    else if (i == SaveGame.Reached - 1) Txt(L, "sei qui", 40f, Red, 560f, y + 14f, 260f, 70f, TextAlignmentOptions.TopRight);
                }
                y += 84f;
            }
            Hints(L);
        }

        void Hints(RectTransform L)
        {
            float y = PH - 150f, x = X0;
            if (GameInput.UsingPad)
            {
                x = Pill(L, "Levetta", x, y); x = Word(L, " scegli    ", x, y);
                x = PadButton(L, "A", x, y); x = Word(L, " conferma    ", x, y);
                x = PadButton(L, "B", x, y); x = Word(L, " indietro", x, y);
                if (view == View.Settings) { x = X0; y += 56f; x = Pill(L, "LB", x, y); x = Pill(L, "RB", x + 6f, y); Word(L, " schede", x, y); }
            }
            else
            {
                x = Key(L, "W", x, y); x = Key(L, "S", x + 4f, y); x = Word(L, " o mouse: scegli    ", x, y);
                x = Key(L, "A", x, y); x = Key(L, "D", x + 4f, y); Word(L, " cambia", x, y);
                x = X0; y += 56f;
                string ok = Bindings.Key(GameAction.Interact).StartsWith("Mouse") ? "Invio" : Bindings.KeyLabel(Bindings.Key(GameAction.Interact));
                x = Key(L, ok, x, y); x = Word(L, " o clic: conferma    ", x, y);
                x = Key(L, "Esc", x, y); Word(L, " indietro", x, y);
            }
        }

        void DrawRight()
        {
            var R = rightPage;
            if (R == null) return;
            if (view == View.Main)
            {
                var items = LeftItems();
                string k = cur < items.Length ? items[cur].key : "";
                switch (k)
                {
                    case "cont":
                        var c = SaveGame.Chapters[SaveGame.Current - 1];
                        Txt(R, "Continua", 40f, Pencil, X0, 110f, 600f, 60f);
                        Txt(R, c.title, 80f, Ink, X0, 170f, 700f, 100f);
                        Txt(R, c.line, 46f, Ink, X0, 290f, 700f, 60f);
                        Txt(R, SaveGame.Available(SaveGame.Current) ? string.Format(Loc.T("Riparti dall'inizio del capitolo {0}."), SaveGame.Current) : "Questo capitolo arriva presto.", 38f, Pencil, X0, 370f, 700f, 60f);
                        break;
                    case "new":
                        Txt(R, "Nuova partita", 40f, Pencil, X0, 110f, 600f, 60f);
                        Txt(R, "Si ricomincia dal capitolo 1.", 48f, Ink, X0, 180f, 700f, 70f);
                        if (ask == "new")
                        {
                            Txt(R, "Sicuro? I capitoli giocati restano sbloccati.", 40f, Red, X0, 260f, 700f, 60f);
                            YesNoAsk(R, 340f);
                        }
                        else if (!SaveGame.HasSave) Txt(R, "Sabato mattina. La mamma ti aspetta in macchina.", 40f, Pencil, X0, 260f, 700f, 120f);
                        break;
                    case "chap":
                        Txt(R, "Capitoli", 40f, Pencil, X0, 110f, 600f, 60f);
                        Txt(R, "Rigioca un capitolo che hai già giocato.", 48f, Ink, X0, 180f, 700f, 70f);
                        Txt(R, string.Format(Loc.T("{0} di {1} sbloccati."), SaveGame.Reached, SaveGame.Chapters.Length), 40f, Pencil, X0, 260f, 700f, 60f);
                        break;
                    case "set":
                        Txt(R, "Impostazioni", 40f, Pencil, X0, 110f, 600f, 60f);
                        Txt(R, "Gioco · Audio · Video · Comandi", 48f, Ink, X0, 180f, 700f, 70f);
                        Txt(R, "Nei Comandi: tastiera e mouse, e il controller.", 40f, Pencil, X0, 260f, 700f, 60f);
                        break;
                    case "quit":
                        Txt(R, "Esci", 40f, Pencil, X0, 110f, 600f, 60f);
                        Txt(R, "Chiudi il quaderno?", 48f, Ink, X0, 180f, 700f, 70f);
                        if (ask == "quit") YesNoAsk(R, 260f);
                        break;
                }
                if (note != null) Txt(R, note, 42f, Red, X0, 470f, 700f, 120f);
                Sketch(R);
            }
            else if (view == View.Chapters)
            {
                int i = Mathf.Clamp(cur, 0, SaveGame.Chapters.Length - 1);
                var c = SaveGame.Chapters[i];
                bool open = i < SaveGame.Reached;
                Txt(R, string.Format(Loc.T("Capitolo {0}"), i + 1), 40f, Pencil, X0, 110f, 600f, 60f);
                if (open)
                {
                    Txt(R, c.title, 80f, Ink, X0, 170f, 700f, 100f);
                    Txt(R, c.line, 46f, Ink, X0, 290f, 700f, 120f);
                    bool done = SaveGame.Finished(i + 1);
                    Txt(R, done ? "Finito. Puoi rigiocarlo dall'inizio." : "Ci sei arrivato: riprendi da qui.", 38f, Pencil, X0, 420f, 700f, 60f);
                    if (SaveGame.Available(i + 1))
                    {
                        var btn = Txt(R, "Gioca questo capitolo", 50f, Red, X0 + 20f, 510f, 520f, 76f);
                        btn.fontStyle = FontStyles.Bold;
                        var ringImg = Img(R, ring, Red, X0 - 10f, 500f, 560f, 92f);
                        int n = i + 1;
                        clicks.Add((ringImg.rectTransform, () => StartChapter(n)));
                    }
                    else Txt(R, "Arriva presto.", 46f, Red, X0, 510f, 700f, 70f);
                }
                else
                {
                    Txt(R, "? ? ?", 80f, Grey, X0, 170f, 700f, 100f);
                    Txt(R, "Lo sblocchi giocando.", 40f, Pencil, X0, 290f, 700f, 60f);
                }
                if (note != null) Txt(R, note, 42f, Red, X0, 620f, 700f, 120f);
                Sketch(R);
            }
            else DrawSettings(R);
        }

        void YesNoAsk(RectTransform R, float y)
        {
            var yes = Txt(R, "sì", 52f, Ink, X0, y, 90f, 70f);
            var no = Txt(R, "no", 52f, Ink, X0 + 130f, y, 90f, 70f);
            Img(R, ring, Ink, X0 + 110f, y - 4f, 110f, 76f);
            clicks.Add((yes.rectTransform, () => ActivateLeft(cur)));   // la stessa voce di nuovo: con la domanda aperta, conferma
            clicks.Add((no.rectTransform, () => { ask = null; }));
        }

        void DrawSettings(RectTransform R)
        {
            string[] tabs = { "Gioco", "Audio", "Video", "Comandi" };
            float x = X0;
            for (int i = 0; i < tabs.Length; i++)
            {
                var t = Txt(R, tabs[i], 44f, i == sec ? Ink : Pencil, x, 100f, 200f, 60f);
                float w = t.GetPreferredValues(tabs[i]).x;
                if (i == sec) Img(R, square, Red, x, 152f, w, 4f);
                int s = i;
                t.rectTransform.sizeDelta = new Vector2(w + 10f, 60f);
                clicks.Add((t.rectTransform, () => { sec = s; cur = s; rcur = 0; }));
                x += w + 40f;
            }
            var rows = RightRows();
            float rowH = rows.Count > 10 ? 70f : 80f, y = 190f;
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var slot = Slot(R, X0 - 20f, y, XR - X0 + 30f, rowH);
                rightRows.Add((slot, i));
                bool on = rightPane && i == rcur;
                if (on) Highlight(R, X0 - 16f, y + 10f, XR - X0 + 24f, rowH - 14f, true);
                Txt(R, (on ? "<color=#CC3D38>→</color> " : "") + Loc.T(r.label), rows.Count > 10 ? 40f : 44f, Ink, X0, y, 480f, rowH);
                DrawValue(R, r, y + (rowH - 60f) * 0.5f);
                y += rowH;
            }
        }

        /// <summary>Il valore a destra della riga, allineato al margine destro: parole (la scelta cerchiata), quadretti, frecce, tasti.</summary>
        void DrawValue(RectTransform R, Row r, float y)
        {
            float right = XR;
            if (r.options != null || r.getB != null)
            {
                string[] opts = r.options ?? new[] { "sì", "no" };
                int sel = r.options != null ? r.get() : (r.getB() ? 0 : 1);
                for (int k = opts.Length - 1; k >= 0; k--)
                {
                    float w = Measure(opts[k], 38f);
                    float x = right - w;
                    var t = Txt(R, opts[k], 38f, k == sel ? Ink : Pencil, x, y, w + 4f, 60f);
                    if (k == sel) Img(R, ring, Ink, x - 14f, y - 2f, w + 28f, 62f);
                    int v = k;
                    clicks.Add((t.rectTransform, () => { if (r.options != null) r.set(v); else r.setB(v == 0); }));
                    right = x - 26f;
                }
            }
            else if (r.getS != null)
            {
                float x = right - 30f;
                var arR = Txt(R, "›", 46f, Red, x, y - 4f, 30f, 60f);
                clicks.Add((arR.rectTransform, () => r.setS(r.getS() + 1)));
                int val = r.getS();
                for (int k = 10; k >= 1; k--)
                {
                    x -= 30f;
                    var b = Img(R, k <= val ? squareFill : square, Ink, x, y + 14f, 24f, 24f);
                    int v = k;
                    clicks.Add((b.rectTransform, () => r.setS(v == 1 && r.getS() == 1 ? 0 : v)));
                }
                var arL = Txt(R, "‹", 46f, Red, x - 34f, y - 4f, 30f, 60f);
                clicks.Add((arL.rectTransform, () => r.setS(r.getS() - 1)));
            }
            else if (r.device)
            {
                string[] opts = { "tastiera e mouse", "controller" };
                for (int k = 1; k >= 0; k--)
                {
                    float w = Measure(opts[k], 38f), x = right - w;
                    var t = Txt(R, opts[k], 38f, k == dev ? Ink : Pencil, x, y, w + 4f, 60f);
                    if (k == dev) Img(R, ring, Ink, x - 14f, y - 2f, w + 28f, 62f);
                    int v = k;
                    clicks.Add((t.rectTransform, () => dev = v));
                    right = x - 26f;
                }
            }
            else if (r.bind != null)
            {
                var a = r.bind.Value;
                if (waiting == a) { Txt(R, dev == 0 ? "premi un tasto…" : "premi un pulsante…", 38f, Red, right - 360f, y, 360f, 60f, TextAlignmentOptions.TopRight); return; }
                if (dev == 0)
                {
                    string k = Bindings.Key(a), label = Bindings.KeyLabel(k);
                    if (k.StartsWith("Mouse")) PillRight(R, label, right, y + 6f);
                    else KeyRight(R, label, right, y + 6f);
                }
                else
                {
                    string b = Bindings.PadLabel(Bindings.Pad(a));
                    if (b == "A" || b == "B" || b == "X" || b == "Y") PadButton(R, b, right - 52f, y + 6f);
                    else PillRight(R, b, right, y + 6f);
                }
            }
            else if (r.stepLabel != null)
            {
                string s = r.stepLabel();
                float w = Measure(s, 38f);
                if (r.step != null)
                {
                    var arR = Txt(R, "›", 46f, Red, right - 26f, y - 4f, 30f, 60f);
                    clicks.Add((arR.rectTransform, () => r.step(1)));
                    right -= 40f;
                }
                Txt(R, s, 38f, r.step != null ? Ink : Pencil, right - w, y, w + 4f, 60f);
                if (r.step != null)
                {
                    var arL = Txt(R, "‹", 46f, Red, right - w - 40f, y - 4f, 30f, 60f);
                    clicks.Add((arL.rectTransform, () => r.step(-1)));
                }
            }
        }

        // ------------------------------------------------------------------ mattoncini

        float Measure(string s, float size)
        {
            var probe = Txt(rightPage, s, size, Color.clear, 0f, 0f, 1000f, 80f);
            float w = probe.GetPreferredValues(Loc.T(s)).x;
            Destroy(probe.gameObject);
            return w;
        }

        TextMeshProUGUI Txt(RectTransform parent, string s, float size, Color color, float x, float y, float w, float h,
                            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, TMP_FontAsset font = null)
        {
            var t = new GameObject("Scritta", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent, false);
            var f = font ?? hand;
            if (f != null) t.font = f;
            t.text = Loc.T(s);                                   // la lingua scelta (Resources/Lingue/en_messa)
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = h > 90f;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            Place(t.rectTransform, x, y, w, h);
            return t;
        }

        static Image Img(RectTransform parent, Sprite sprite, Color color, float x, float y, float w, float h)
        {
            var img = new GameObject("Segno", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            Place(img.rectTransform, x, y, w, h);
            return img;
        }

        static RectTransform Slot(RectTransform parent, float x, float y, float w, float h)
        {
            var rt = new GameObject("Riga", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Place(rt, x, y, w, h);
            return rt;
        }

        void Highlight(RectTransform parent, float x, float y, float w, float h, bool strong)
        {
            var img = Img(parent, blob, strong ? Marker : new Color(Marker.r, Marker.g, Marker.b, 0.25f), x, y, w, h);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 0.6f);
            img.transform.SetAsFirstSibling();
        }

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        float Word(RectTransform p, string s, float x, float y)
        {
            float w = Measure(s, 34f);
            Txt(p, s, 34f, Pencil, x, y, w + 4f, 50f);
            return x + w;
        }

        /// <summary>Un tasto disegnato (bordo blu, più spesso in basso), da x verso destra; ritorna dove finisce.</summary>
        float Key(RectTransform p, string label, float x, float y)
        {
            float w = Mathf.Max(46f, Measure(label, 32f) + 24f);
            Img(p, keycap, Ink, x, y, w, 48f);
            Txt(p, label, 32f, Ink, x, y + 2f, w, 46f, TextAlignmentOptions.Top);
            return x + w;
        }
        void KeyRight(RectTransform p, string label, float right, float y) => Key(p, label, right - Mathf.Max(46f, Measure(label, 32f) + 24f), y);

        float Pill(RectTransform p, string label, float x, float y)
        {
            float w = Measure(label, 32f) + 30f;
            Img(p, ring, Ink, x, y, w, 48f);
            Txt(p, label, 32f, Ink, x, y + 2f, w, 46f, TextAlignmentOptions.Top);
            return x + w;
        }
        void PillRight(RectTransform p, string label, float right, float y) => Pill(p, label, right - (Measure(label, 32f) + 30f), y);

        float PadButton(RectTransform p, string b, float x, float y)
        {
            Color c = b == "A" ? new Color(0.23f, 0.6f, 0.28f) : b == "B" ? new Color(0.75f, 0.22f, 0.17f) : b == "X" ? new Color(0.18f, 0.39f, 0.78f) : new Color(0.85f, 0.65f, 0.16f);
            Img(p, dot, c, x, y, 48f, 48f);
            Txt(p, b, 30f, Color.white, x, y + 4f, 48f, 44f, TextAlignmentOptions.Top).fontStyle = FontStyles.Bold;
            return x + 48f;
        }

        void Sketch(RectTransform R)
        {
            if (sketch == null) return;
            var img = Img(R, sketch, new Color(Pencil.r, Pencil.g, Pencil.b, 0.85f), PW - 520f, PH - 420f, 470f, 330f);
            img.transform.SetAsFirstSibling();
        }

        // ------------------------------------------------------------------ texture fatte dal codice

        static Sprite Spr(Texture2D t) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);

        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[w * h];
            t.SetPixels32(px);
            return t;
        }

        /// <summary>Un tratto di penna da a a b (spessore th, bordo morbido) sulla texture.</summary>
        static void Line(Color32[] px, int w, int h, Vector2 a, Vector2 b, float th, float alpha = 1f)
        {
            int x0 = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - th - 2)), x1 = Mathf.Min(w - 1, (int)(Mathf.Max(a.x, b.x) + th + 2));
            int y0 = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - th - 2)), y1 = Mathf.Min(h - 1, (int)(Mathf.Max(a.y, b.y) + th + 2));
            Vector2 ab = b - a;
            float len2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    float d = Vector2.Distance(p, a + ab * t);
                    float k = Mathf.Clamp01(th * 0.5f + 0.7f - d) * alpha;
                    if (k <= 0f) continue;
                    int i = y * w + x;
                    byte na = (byte)Mathf.Max(px[i].a, k * 255f);
                    px[i] = new Color32(255, 255, 255, na);
                }
        }

        static void Ellipse(Color32[] px, int w, int h, Vector2 c, float rx, float ry, float th, float wobble)
        {
            Vector2 prev = Vector2.zero;
            for (int k = 0; k <= 72; k++)
            {
                float a = k / 72f * Mathf.PI * 2f + 0.3f;
                float r = 1f + Mathf.Sin(a * 3f) * wobble;
                Vector2 p = c + new Vector2(Mathf.Cos(a) * rx * r, Mathf.Sin(a) * ry * r);
                if (k > 0) Line(px, w, h, prev, p, th);
                prev = p;
            }
        }

        void MakeSprites()
        {
            // cerchio a penna (un ovale un po' storto)
            var t = NewTex(256, 128); var px = t.GetPixels32();
            Ellipse(px, 256, 128, new Vector2(128, 64), 118, 54, 5f, 0.03f);
            t.SetPixels32(px); t.Apply(true); ring = Spr(t);
            // quadretto vuoto e pieno
            t = NewTex(64, 64); px = t.GetPixels32();
            Line(px, 64, 64, new Vector2(6, 6), new Vector2(58, 6), 5); Line(px, 64, 64, new Vector2(58, 6), new Vector2(58, 58), 5);
            Line(px, 64, 64, new Vector2(58, 58), new Vector2(6, 58), 5); Line(px, 64, 64, new Vector2(6, 58), new Vector2(6, 6), 5);
            t.SetPixels32(px); t.Apply(true); square = Spr(t);
            t = NewTex(64, 64); px = t.GetPixels32();
            for (int y = 4; y < 60; y++) for (int x = 4; x < 60; x++) px[y * 64 + x] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply(true); squareFill = Spr(t);
            // tasto: rettangolo arrotondato, più spesso in basso
            t = NewTex(128, 96); px = t.GetPixels32();
            Line(px, 128, 96, new Vector2(14, 10), new Vector2(114, 10), 9); Line(px, 128, 96, new Vector2(14, 88), new Vector2(114, 88), 5);
            Line(px, 128, 96, new Vector2(6, 18), new Vector2(6, 80), 5); Line(px, 128, 96, new Vector2(122, 18), new Vector2(122, 80), 5);
            Line(px, 128, 96, new Vector2(6, 18), new Vector2(14, 10), 5); Line(px, 128, 96, new Vector2(114, 10), new Vector2(122, 18), 5);
            Line(px, 128, 96, new Vector2(6, 80), new Vector2(14, 88), 5); Line(px, 128, 96, new Vector2(114, 88), new Vector2(122, 80), 5);
            t.SetPixels32(px); t.Apply(true); keycap = Spr(t);
            // pallino pieno (pulsanti del controller)
            t = NewTex(64, 64); px = t.GetPixels32();
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)); px[y * 64 + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(30.5f - d) * 255)); }
            t.SetPixels32(px); t.Apply(true); dot = Spr(t);
            // passata di evidenziatore: bordi irregolari
            t = NewTex(256, 64); px = t.GetPixels32();
            var rng = new System.Random(5);
            for (int x = 0; x < 256; x++)
            {
                int top = 8 + rng.Next(5), bottom = 56 - rng.Next(5);
                float edge = x < 8 ? x / 8f : x > 247 ? (255 - x) / 8f : 1f;
                for (int y = top; y < bottom; y++) px[y * 256 + x] = new Color32(255, 255, 255, (byte)(255 * edge * (0.85f + 0.15f * (float)rng.NextDouble())));
            }
            t.SetPixels32(px); t.Apply(true); blob = Spr(t);
            sketch = Spr(ChurchSketch());
        }

        /// <summary>Lo schizzo a matita della chiesa (facciata, campanile, aula tonda con le vetrate, un albero), ripassato due volte.</summary>
        public static Texture2D ChurchSketch()
        {
            const int W = 690, H = 480;
            var t = NewTex(W, H);
            var px = t.GetPixels32();
            // coordinate come nel disegno di prova (230 x 160, y in giù), ingrandite 3 volte
            Vector2 P(float x, float y) => new Vector2(x * 3f, H - (y + 8f) * 3f);
            void L(float ax, float ay, float bx, float by, float th = 4.5f) { Line(px, W, H, P(ax, ay), P(bx, by), th); Line(px, W, H, P(ax + 0.6f, ay + 0.5f), P(bx + 0.6f, by + 0.5f), th * 0.6f, 0.35f); }
            void Q(float ax, float ay, float cx, float cy, float bx, float by, float th = 4.5f)
            {
                float px0 = ax, py0 = ay;
                for (int k = 1; k <= 14; k++)
                {
                    float u = k / 14f, x = (1 - u) * (1 - u) * ax + 2 * (1 - u) * u * cx + u * u * bx, y = (1 - u) * (1 - u) * ay + 2 * (1 - u) * u * cy + u * u * by;
                    L(px0, py0, x, y, th);
                    px0 = x; py0 = y;
                }
            }
            void Poly(float th, params float[] p) { for (int i = 0; i + 3 < p.Length; i += 2) L(p[i], p[i + 1], p[i + 2], p[i + 3], th); }
            // terra
            Q(6, 133, 60, 130, 118, 133); Q(118, 133, 170, 134, 226, 132);
            // aula tonda, tetto a gradoni
            L(92, 132, 92, 84); L(202, 86, 202, 132);
            Q(90, 84, 147, 68, 204, 82); Q(98, 76, 147, 62, 196, 74); Q(110, 68, 147, 57, 184, 66); Q(124, 61, 147, 53, 170, 59);
            Q(92, 84, 147, 72, 202, 86, 3f);
            foreach (float wx in new[] { 106f, 126f, 146f, 166f, 186f })
            {
                L(wx, 96, wx, 114, 3.5f); L(wx + 10, 96, wx + 10, 114, 3.5f); Q(wx, 96, wx + 5, 89, wx + 10, 96, 3.5f); L(wx + 5, 98, wx + 5, 114, 2f);
            }
            // facciata col timpano, rosone, portale con i gradini
            Poly(4.5f, 40, 132, 40, 64, 66, 42, 92, 64, 92, 132);
            Poly(3.5f, 38, 66, 66, 40, 94, 66);
            for (int k = 0; k <= 36; k++) { float a0 = k / 36f * Mathf.PI * 2f, a1 = (k + 1) / 36f * Mathf.PI * 2f; L(66 + Mathf.Cos(a0) * 8, 74 + Mathf.Sin(a0) * 8, 66 + Mathf.Cos(a1) * 8, 74 + Mathf.Sin(a1) * 8, 3.5f); }
            L(58, 74, 74, 74, 2f); L(66, 66, 66, 82, 2f); L(60.5f, 68.5f, 71.5f, 79.5f, 2f); L(71.5f, 68.5f, 60.5f, 79.5f, 2f);
            L(56, 132, 56, 106); L(76, 106, 76, 132); Q(56, 106, 66, 92, 76, 106); L(66, 100, 66, 132, 2.5f);
            L(50, 132, 82, 132, 3.5f); L(48, 135, 84, 135, 3.5f);
            // campanile: cella, orologio, guglia, croce
            Poly(4.5f, 58, 44, 58, 18, 82, 18, 82, 44);
            L(56, 18, 84, 18, 3.5f); L(56, 15, 84, 15, 3.5f);
            L(62, 30, 62, 22, 3f); Q(62, 22, 66, 17, 70, 22, 3f); L(70, 22, 70, 30, 3f); L(72, 30, 72, 22, 3f); Q(72, 22, 75, 18, 78, 22, 3f); L(78, 22, 78, 30, 3f);
            Poly(4.5f, 56, 15, 70, 2, 84, 15);
            L(70, 2, 70, -6, 4f); L(66, -2, 74, -2, 4f);
            for (int k = 0; k <= 24; k++) { float a0 = k / 24f * Mathf.PI * 2f, a1 = (k + 1) / 24f * Mathf.PI * 2f; L(70 + Mathf.Cos(a0) * 3.5f, 34 + Mathf.Sin(a0) * 3.5f, 70 + Mathf.Cos(a1) * 3.5f, 34 + Mathf.Sin(a1) * 3.5f, 2.5f); }
            // tratteggio delle ombre (lato destro del campanile e dell'aula)
            for (int k = 0; k < 6; k++) L(76 + k * 1.2f, 44, 82, 44 - 14 + k * 2.2f, 1.6f);
            for (int k = 0; k < 12; k++) L(170 + k * 3f, 132, 182 + k * 2f, 96, 1.6f);
            // albero e uccellini
            L(214, 132, 214, 112, 5f);
            Q(214, 114, 198, 108, 206, 94); Q(206, 94, 204, 82, 220, 86); Q(220, 86, 232, 90, 224, 104); Q(224, 104, 226, 114, 214, 114);
            Q(130, 22, 134, 18, 138, 22, 3f); Q(138, 22, 142, 18, 146, 22, 3f); Q(150, 30, 153, 27, 156, 30, 3f); Q(156, 30, 159, 27, 162, 30, 3f);
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }
    }
}
