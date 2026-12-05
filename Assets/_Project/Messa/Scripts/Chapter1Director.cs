using System.Collections;
using System.Collections.Generic;
using FantaLandia.Characters;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.Dialogue;
using FantaLandia.Horror.Interaction;
using FantaLandia.Horror.Player;
using FantaLandia.Horror.Story;
using FantaLandia.Horror.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FantaLandia.Messa
{
    /// <summary>
    /// Capitolo 1 – La messa del mattino. Il figliolo arriva in macchina con la mamma (Marilù), la segue in chiesa
    /// passando davanti a chi fuma e chiacchiera, si siede con lei nelle ultime file, ascolta il sermone (risate,
    /// applausi, silenzi), esce; la mamma si ferma a parlare con Jeff, Earl e Peggy; alla fine lo manda alla macchina.
    /// Sermone e dialoghi del posteggio sono SEGNAPOSTO: li scrive l'autore (vedi 'sermon' e 'parkingTalk').
    /// </summary>
    public class Chapter1Director : MonoBehaviour
    {
        [Header("Personaggi")]
        public CharacterMotor marilu;
        public CharacterMotor jeff, earl, peggy;
        public CharacterMotor pastor;
        [Tooltip("I fedeli seduti in chiesa e i loro posti (stesso ordine)")]
        public CharacterMotor[] congregation;
        public Transform[] congregationSeats;
        public float pewSeatHeight = 0.45f;
        [Tooltip("Per ogni fedele: l'indice del genitore che segue uscendo (i bambini), o -1")]
        public int[] congregationParent;
        [Tooltip("Dove vanno i fedeli usciti (posteggio, davanti e accanto alla chiesa)")]
        public Transform[] outsideSpots;

        [Header("Posti e punti")]
        public Transform momSeat;          // il posto della mamma (ultima fila)
        public Seat kidSeat;               // il posto del figliolo, accanto a lei
        public Transform entranceOutside;  // davanti alla porta della chiesa
        public Transform momWaitOutside;   // dove la mamma si ferma a chiacchierare dopo la messa
        public Transform[] friendSpots;    // Jeff, Earl, Peggy attorno a lei
        public Vector3 chatCircleCenter;   // il centro del cerchio in cui chiacchierano
        public Transform carDoor;          // la portiera del passeggero
        [Tooltip("Dove guarda il figliolo quando gli si dà la visuale: la chiesa, a metà altezza")]
        public Vector3 churchLook = new Vector3(62f, 9f, 0f);
        [Tooltip("Le due porte (le tende): chi esce ci passa in un punto a caso della larghezza, non tutti dallo stesso")]
        public Vector3 innerDoor = new Vector3(47.6f, 0f, 0f), outerDoor = new Vector3(34.6f, 0f, 0f);
        public Transform organPoint;       // da dove viene la musica
        public Transform[] buzzingPoles;   // i pali vicino al posteggio
        public Transform crowdCenter;      // dove nascono risate e applausi
        public Transform momCarSide;       // dove aspetta la mamma alla macchina (lato guida)
        public Transform bellPoint;        // la campana, in cima al campanile
        [Tooltip("Il marciapiede dal posteggio al sagrato, in ordine (la mamma e la gente camminano lì sopra)")]
        public Transform[] sidewalk;
        [Tooltip("Il dentro della chiesa (atrio, aula, ufficio): lì i suoni di fuori non si sentono e l'organo è pieno")]
        public Bounds churchInside = new Bounds(new Vector3(66.5f, 0f, 0f), new Vector3(61f, 30f, 63f));

        [Tooltip("Dove la gente si raduna dopo la messa: lì si sente il brusio delle chiacchiere (più gente, più forte)")]
        public Vector3[] chatterSpots = { new Vector3(29f, 1.4f, 0f), new Vector3(30f, 1.4f, 24f), new Vector3(44f, 1.4f, 52f) };

        [Header("Apertura (inquadratura dall'alto con il titolo)")]
        public bool showIntro = true;
        public float introSeconds = 14f;
        public Vector3 introFrom = new Vector3(-22f, 50f, 128f), introTo = new Vector3(2f, 38f, 102f);
        public Vector3 introLook = new Vector3(62f, 0f, 10f);
        public string chapterTitle = "CAPITOLO 1", chapterSubtitle = "La Chiesa";

        [Tooltip("Oltre questa X si è passata la seconda tenda (dentro l'aula)")]
        public float hallEntranceX = 49.4f;

        /// <summary>L'area della NavMesh dei percorsi pedonali (marciapiede, sagrato, ghiaia): più economica dell'erba.</summary>
        public const int PathArea = 2;

        /// <summary>Il figliolo è dentro la chiesa (gli uccelli tacciono).</summary>
        public static bool PlayerInChurch { get; private set; }

        [Header("Sermone (segnaposto)")]
        [Tooltip("Una riga per battuta: 'testo' (il pastore), 'id|testo' (un altro), 'id>chi|testo' (detto guardando qualcuno), '@risata', '@applauso', '@silenzio 3'")]
        [TextArea(4, 20)]
        public string sermon =
            "Fratelli, sorelle. Buongiorno.\n" +
            "Vedo facce stanche stamattina. Il raccolto non aspetta, vero Harold?\n" +
            "@risata\n" +
            "Ma la domenica è nostra. La domenica si scende.\n" +
            "Ogni settimana qualcuno di noi fa un passo in giù. Più vicino. Più al sicuro.\n" +
            "@silenzio 3\n" +
            "Chi ama, prepara. Chi ama, protegge. Chi ama non aspetta che sia troppo tardi.\n" +
            "marilu|Amen.\n" +
            "E quando verrà il giorno, nessuno di noi resterà indietro.\n" +
            "@applauso\n" +
            "Andate in pace. E tenete pronti i vostri cari.\n" +
            "marilu|Amen.";

        [Header("Dialogo sul posteggio (segnaposto)")]
        [TextArea(4, 20)]
        public string parkingTalk =
            "jeff>marilu|Marilù! Che bella messa, eh?\n" +
            "marilu>jeff|Bellissima. Il pastore oggi era ispirato.\n" +
            "peggy>figliolo|E il tuo ometto si è comportato benissimo.\n" +
            "earl>marilu|Giustino non viene mai, eh?\n" +
            "marilu>earl|Lo conosci. Ha la fattoria.\n" +
            "jeff|Prima o poi verrà anche lui.\n" +
            "peggy>marilu|Allora ci vediamo domenica.";

        FirstPersonController fpc;
        AudioSource[] chatter;
        float[] chatterLevel;
        float chatterCheck;
        AudioLowPassFilter organFilter;
        float organOutside = 1f; // 0 dentro, 1 fuori (morbido)
        float organLevel = 0.55f;
        Transform player;
        AudioSource insects;
        AudioSource organ;
        float fade = 1f;
        string endTitle;

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
        static Vector3 Eye(CharacterMotor m)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            return sp != null ? sp.EyePoint : m.transform.position + Vector3.up * 1.6f;
        }
        static NpcActor Actor(CharacterMotor m) => m.GetComponent<NpcActor>();

        void Start()
        {
            // camminare sull'erba "costa" otto volte il marciapiede: si fa il giro sui percorsi invece di tagliare
            UnityEngine.AI.NavMesh.SetAreaCost(0, 8f);
            UnityEngine.AI.NavMesh.SetAreaCost(PathArea, 1f);
            SaveGame.ChapterStarted(1);                          // il salvataggio: si riparte da qui
            // i dialoghi scritti nell'editor (FantaLandia > Dialoghi); se mancano restano quelli qui sotto
            sermon = Dialogues.Script("cap1.sermone", sermon);
            parkingTalk = Dialogues.Script("cap1.posteggio", parkingTalk);
            chapterTitle = T("titoli", "capitolo", chapterTitle);
            chapterSubtitle = T("titoli", "sottotitolo", chapterSubtitle);
            Objective("");
            fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) player = fpc.transform;
            if (organPoint != null)
            {
                organ = HorrorAudio.CreateLoop(organPoint, ChurchSounds.Organ(), 0.55f * GameSettings.Music, false); // 2D: il volume lo decide Update
                organ.minDistance = 8f;
                organ.Play();
            }
            if (buzzingPoles != null)
                foreach (var p in buzzingPoles)
                    if (p != null)
                    {
                        var buzz = HorrorAudio.CreateLoop(p, ChurchSounds.PoleBuzz(), 0.18f * GameSettings.Effects, true, 9f);
                        buzz.Play();
                        OutdoorSounds.Register(buzz, 0.18f);
                    }
            var wind = HorrorAudio.CreateLoop(transform, ChurchSounds.Wind(), 0.286f * GameSettings.Effects, false);   // +30%
            wind.Play();
            OutdoorSounds.Register(wind, 0.286f);
            // gli insetti d'estate: si sentono fuori (in chiesa no)
            insects = HorrorAudio.CreateLoop(transform, ChurchSounds.Insects(), 0.14f * GameSettings.Effects, false);
            insects.timeSamples = Random.Range(0, insects.clip.samples);
            OutdoorSounds.Register(insects, 0.14f);      // partono quando ci si può muovere (Main)
            if (organ != null) organFilter = organ.gameObject.AddComponent<AudioLowPassFilter>();
            // il brusio dei gruppetti fuori (parte a zero: cresce quando la gente esce e si raduna)
            chatter = new AudioSource[chatterSpots.Length];
            for (int i = 0; i < chatterSpots.Length; i++)
            {
                var go = new GameObject("Brusio della gente " + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.position = chatterSpots[i];
                chatter[i] = HorrorAudio.CreateLoop(go.transform, ChurchSounds.Murmur(), 0f, true, 24f);
                chatter[i].minDistance = 3f;
                chatter[i].timeSamples = Random.Range(0, chatter[i].clip.samples); // non tutti in coro
                chatter[i].Play();
                OutdoorSounds.Register(chatter[i], 0f);
            }
            StartCoroutine(Main());
        }

        // ------------------------------------------------------------------ la storia

        IEnumerator Main()
        {
            var smokers = NpcSpeaker.Find("hank");
            var smokeTalk = Dialogues.Ambient("cap1.fumatori");
            if (smokers != null && smokeTalk != null) { var a = smokers.GetComponent<NpcActor>(); if (a != null) a.ambientLines = smokeTalk; }
            yield return null; // gli agenti si attivano dopo la NavMesh
            yield return null;
            // ogni agente ha i suoi costi (copiati quando nasce): vanno messi anche a loro, sennò tagliano per il prato
            // (solo a quelli già sulla NavMesh: prima Unity non lo permette)
            foreach (var ag in FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None))
                if (ag.isActiveAndEnabled && ag.isOnNavMesh)
                {
                    ag.SetAreaCost(0, 8f);
                    ag.SetAreaCost(PathArea, 1f);
                }
            SeatCongregation();
            SmokersLookAtEachOther();
            if (fpc != null) fpc.inputLocked = true;
            if (showIntro) yield return Intro();
            else LookAtChurch();

            // --- 1. il posteggio: portiere, schermo che si apre
            HorrorAudio.Play2D(ChurchSounds.CarDoorOpen(), 0.7f);           // si scende: la portiera si apre...
            yield return new WaitForSeconds(0.9f);
            HorrorAudio.Play2D(ChurchSounds.CarDoor(), 0.6f);               // ...e si chiude
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 2.5f) { fade = t; yield return null; }
            fade = 0f;
            if (fpc != null) fpc.inputLocked = false;
            if (insects != null && !insects.isPlaying) insects.Play();         // i grilli: da quando ci si muove

            Bells(true);                       // le campane chiamano alla messa
            Say("cap1.seguimi", Speakers.Marilu, "Dai, seguimi, andiamo.");
            Objective(T("obiettivi", "segui", "Segui la mamma in chiesa"));
            yield return new WaitForSeconds(1.2f);

            // --- 2. davanti alla chiesa (i fumatori salutano quando passi)
            StartCoroutine(GreetingsOnTheWay());
            yield return LeadRoute(marilu, Route(true, 0.6f, entranceOutside.position), 7f);
            while (Flat(player.position, entranceOutside.position) > 3f) yield return null;

            // --- 3–4. dentro, ultime file: la mamma si siede, il figliolo accanto a lei
            StartCoroutine(MomSits());
            StartCoroutine(ChurchNoises());
            Hint("siediti", "Siediti accanto alla mamma  ([interagisci])", 10f);
            Objective(T("obiettivi", "siediti", "Siediti accanto alla mamma"));
            while (fpc != null && !fpc.IsSeated) yield return null;
            fpc.canStandUp = false;
            // (niente più "salta la messa": la messa si ascolta tutta)
            yield return Wait(4f);

            // --- 5. il sermone
            yield return FadeOrgan(0f, 3f);
            Objective(T("obiettivi", "messa", "Ascolta la messa"));
            yield return Sermon();
            yield return FadeOrgan(0.55f, 4f);

            // --- 6. l'uscita (le campane suonano a festa)
            Bells(true);
            fpc.canStandUp = true;
            Hint("alzati", "Alzati ed esci con la mamma  ([muoviti])", 8f);
            Objective(T("obiettivi", "esci", "Esci dalla chiesa con la mamma"));
            while (fpc.IsSeated) yield return null;
            if (kidSeat != null) kidSeat.enabled = false; // la messa è finita: non ci si siede più
            churchNoises = false;
            StartCoroutine(CongregationLeaves(5f));
            StartCoroutine(FriendsLeave(0.8f)); // gli amici della mamma escono subito dietro di lei
            var mom = Actor(marilu);
            marilu.StandUp(momSeat.position + momSeat.forward * 0.7f);
            yield return new WaitForSeconds(1.2f);
            // la mamma esce e va dai suoi amici anche se il figliolo non la segue (non lo aspetta)
            yield return FollowRoute(marilu, new[] { entranceOutside.position, momWaitOutside.position });
            yield return Arrive(marilu, momWaitOutside.position);
            if (Flat(player.position, marilu.transform.position) < 8f)
            {
                Say("cap1.aspetta_fuori", Speakers.Marilu, "Aspetta qui con me, figliolo.");
                yield return mom.FaceTowards(player.position, 0.5f);
            }

            // --- 7. gli amici della mamma: si chiacchiera; il figliolo può ascoltare o girare per il posteggio
            for (float w = 0f; w < 25f && !FriendsArrived(); w += Time.deltaTime) yield return null;
            // in cerchio: il corpo verso il centro, la testa verso chi parla
            foreach (var f in new[] { jeff, earl, peggy }) if (f != null) StartCoroutine(Actor(f).FaceTowards(chatCircleCenter, 0.6f));
            yield return mom.FaceTowards(chatCircleCenter, 0.6f);
            LookAtMate(marilu, jeff); LookAtMate(jeff, marilu); LookAtMate(earl, marilu); LookAtMate(peggy, marilu);
            yield return Chat(parkingTalk); // chiacchiere di sottofondo: il figliolo può ascoltare o andarsene
            yield return new WaitForSeconds(0.4f);

            // --- la fine: la mamma va alla macchina (dal marciapiede); arrivata si gira verso il figliolo e lo chiama
            yield return mom.FaceTowards(player.position, 0.5f);
            Say("cap1.andiamo_a_casa", Speakers.Marilu, "Andiamo, figliolo. A casa.");
            if (Flat(player.position, marilu.transform.position) > 5f) yield return Beckon();
            Hint("macchina", "Vai alla macchina", 8f);
            Objective(T("obiettivi", "macchina", "Vai alla macchina con la mamma"));
            Vector3 carSide = momCarSide != null ? momCarSide.position : carDoor.position;
            yield return FollowRoute(marilu, Route(false, -0.6f, carSide));
            yield return Arrive(marilu, carSide);
            HorrorAudio.PlayAt(ChurchSounds.Keys(), marilu.transform.position + Vector3.up * 0.9f, 0.6f, 1f, 14f);   // tira fuori le chiavi
            yield return mom.FaceTowards(player.position, 0.6f);
            float nextCall = Time.time + 2.5f;
            // si chiude il capitolo quando sono alla macchina tutti e due
            while (DistanceToMomCar(player.position) > 1.6f)
            {
                if (Time.time > nextCall)
                {
                    nextCall = Time.time + Random.Range(6f, 8f);
                    StartCoroutine(TurnAndBeckon());
                }
                yield return null;
            }
            if (fpc != null) fpc.inputLocked = true;
            HorrorAudio.Play2D(ChurchSounds.CarDoorOpen(), 0.7f);           // alla fine apre la portiera per salire
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f) { fade = t; yield return null; }
            fade = 1f;
            SaveGame.ChapterFinished(1);                         // "Continua" porterà al capitolo 2
            endTitle = T("titoli", "fine", "Fine del capitolo 1");
            yield return new WaitForSeconds(4.5f);
            SaveGame.NextChapter(1);                               // subito il capitolo 2, senza passare dal menu
        }

        IEnumerator Beckon()
        {
            var g = marilu.GetComponentInChildren<Gestures>();
            if (g != null) g.Beckon(1.8f);
            yield return new WaitForSeconds(1.8f);
        }

        IEnumerator TurnAndBeckon()
        {
            yield return Actor(marilu).FaceTowards(player.position, 0.5f);
            var g = marilu.GetComponentInChildren<Gestures>();
            if (g != null) g.Beckon(1.6f);
            Say("cap1.richiamo_macchina", Speakers.Marilu, Random.value < 0.5f ? "Dai, figliolo, che si fa tardi!" : "Figliolo! Vieni, andiamo.");
        }

        /// <summary>Lo sguardo di partenza (non bloccato: poi segue chi parla).</summary>
        static void LookAtMate(CharacterMotor m, CharacterMotor other)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            var o = other != null ? other.GetComponent<NpcSpeaker>() : null;
            if (sp != null && sp.Face != null && o != null) sp.Face.lookTarget = o.LookPoint;
        }

        /// <summary>Blocca lo sguardo di un personaggio su un altro (null = libero).</summary>
        static void HoldLook(CharacterMotor m, CharacterMotor other)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            if (sp == null) return;
            var o = other != null ? other.GetComponent<NpcSpeaker>() : null;
            sp.holdLook = o != null ? o.LookPoint : null;
            sp.holdBrow = 0f;
        }

        Font pixelFont;
        float titleAlpha;
        float introFade;

        /// <summary>
        /// L'apertura: la chiesa vista dall'alto con un lento movimento di camera (per mostrarne l'architettura), la
        /// musica drammatica, "CAPITOLO 1" e sotto "La Chiesa" con il font pixelato; poi nero e si comincia.
        /// Spazio la salta.
        /// </summary>
        IEnumerator Intro()
        {
            if (fpc == null || fpc.cam == null) yield break;
            pixelFont = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            Transform cam = fpc.cam.transform;
            fpc.enabled = false; // la camera la muove l'apertura
            var music = HorrorAudio.CreateLoop(transform, ChurchSounds.ChapterIntro(), 0.8f * GameSettings.Music, false);
            music.loop = false;
            music.Play();
            fade = 1f;
            for (float t = 0f; t < introSeconds; t += Time.deltaTime)
            {
                float u = t / introSeconds;
                float e = u * u * (3f - 2f * u);
                cam.position = Vector3.Lerp(introFrom, introTo, e);
                cam.rotation = Quaternion.LookRotation(introLook - cam.position);
                fade = Mathf.Clamp01(1f - t / 2f) + Mathf.Clamp01((t - (introSeconds - 1.5f)) / 1.5f); // dal nero... e di nuovo nero
                titleAlpha = Mathf.Clamp01((t - 2.2f) / 1.5f) * Mathf.Clamp01((introSeconds - 2.2f - t) / 1.2f);
                if (SkipIntroKey()) break;
                yield return null;
            }
            titleAlpha = 0f;
            fade = 1f;
            for (float t = 0f; t < 0.6f && music.volume > 0f; t += Time.deltaTime) { music.volume = Mathf.Lerp(0.8f * GameSettings.Music, 0f, t / 0.6f); yield return null; }
            music.Stop();
            LookAtChurch();
            fpc.enabled = true; // la camera torna agli occhi del figliolo
            yield return new WaitForSeconds(0.4f);
        }

        static bool SkipIntroKey()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        /// <summary>I fedeli sono già seduti quando si arriva (i più vicini al pastore sono le file piene).</summary>
        void SeatCongregation()
        {
            if (congregation == null) return;
            for (int i = 0; i < congregation.Length && i < congregationSeats.Length; i++)
            {
                var m = congregation[i];
                var s = congregationSeats[i];
                if (m == null || s == null) continue;
                var ag = m.Agent;
                Vector3 front = s.position + s.forward * 0.7f;
                if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(front); else m.transform.position = front;
                m.transform.rotation = s.rotation;
                m.SitDown(s.position, s.rotation, pewSeatHeight);
            }
        }

        /// <summary>
        /// La mamma va davanti al suo posto e aspetta in piedi, girata verso il figliolo, seria: si siede solo quando
        /// si è seduto lui.
        /// </summary>
        IEnumerator MomSits()
        {
            var mom = Actor(marilu);
            yield return mom.WalkTo(momSeat.position + momSeat.forward * 0.7f);
            yield return mom.FaceTowards(player.position, 0.6f);
            var sp = marilu.GetComponent<NpcSpeaker>();
            if (sp != null && fpc != null && fpc.cam != null) { sp.holdLook = fpc.cam.transform; sp.holdBrow = -0.8f; }
            // appena il figliolo entra nell'aula (passata la seconda tenda) o le arriva vicino, gli dice di sedersi;
            // se non lo fa, glielo ripete ogni tanto
            float nextTell = -1f;
            while (fpc != null && !fpc.IsSeated)
            {
                bool close = Flat(player.position, marilu.transform.position) < 3f || player.position.x > hallEntranceX;
                if (close && Time.time > nextTell)
                {
                    if (nextTell < 0f) Say("cap1.siediti_prima", Speakers.Marilu, "Figliolo, vieni. Siediti qui.");
                    else Say("cap1.siediti_ancora", Speakers.Marilu, "Siediti, figliolo.");
                    nextTell = Time.time + 14f;
                }
                yield return null;
            }
            if (sp != null) { sp.holdLook = null; sp.holdBrow = 0f; }
            yield return new WaitForSeconds(0.4f);
            marilu.SitDown(momSeat.position, momSeat.rotation, pewSeatHeight);
            yield return new WaitForSeconds(0.5f);
            Creak(momSeat.position, 0.4f);
        }

        /// <summary>I fumatori davanti alla chiesa parlano tra loro: si guardano a vicenda, non il figliolo.</summary>
        void SmokersLookAtEachOther()
        {
            var hank = NpcSpeaker.Find("hank");
            var walt = NpcSpeaker.Find("walt");
            var doris = NpcSpeaker.Find("doris");
            // (non bloccati: chi parla continua a guardare chi guardava, gli altri guardano lui)
            if (hank != null && walt != null && hank.Face != null) hank.Face.lookTarget = walt.LookPoint;
            if (walt != null && doris != null && walt.Face != null) walt.Face.lookTarget = hank != null ? hank.LookPoint : doris.LookPoint;
            if (doris != null && hank != null && doris.Face != null) doris.Face.lookTarget = hank.LookPoint;
        }

        /// <summary>Chi fuma davanti alla chiesa saluta mamma e figlio quando passano.</summary>
        IEnumerator GreetingsOnTheWay()
        {
            while (Flat(player.position, entranceOutside.position) > 9f) yield return null;
            yield return Chat(Dialogues.Script("cap1.saluto_fumatori", "hank>figliolo|Buongiorno, Marilù! Ciao, giovanotto.\nmarilu>hank|Buongiorno a voi!"));
        }

        /// <summary>Un personaggio va verso 'target'; se il figliolo resta indietro si ferma e lo chiama.</summary>
        /// <summary>
        /// Il percorso lungo il marciapiede: 'toChurch' dal posteggio verso la chiesa (altrimenti al contrario),
        /// spostato di 'lateral' metri di lato (+ a destra di chi va verso la chiesa), poi la meta.
        /// </summary>
        Vector3[] Route(bool toChurch, float lateral, Vector3 goal)
        {
            var pts = new List<Vector3>();
            if (sidewalk != null && sidewalk.Length > 0)
            {
                // tornando indietro si parte dal tratto dopo il sagrato (niente giro inutile)
                for (int i = toChurch ? 0 : 1; i < sidewalk.Length; i++)
                {
                    Transform t = sidewalk[toChurch ? i : sidewalk.Length - 1 - i];
                    // il marciapiede va da nord (posteggio) a sud (sagrato): verso la chiesa la destra è −X
                    pts.Add(t.position + new Vector3(toChurch ? -lateral : lateral, 0f, 0f));
                }
            }
            pts.Add(goal);
            return pts.ToArray();
        }

        /// <summary>Accompagna lungo i punti di un percorso (senza fermarsi a ogni punto), aspettando il figliolo se resta indietro.</summary>
        IEnumerator LeadRoute(CharacterMotor m, Vector3[] points, float waitDistance)
        {
            for (int i = 0; i < points.Length; i++)
                yield return Lead(m, points[i], waitDistance, i == points.Length - 1 ? 0.5f : 1.3f, points);
        }

        /// <summary>
        /// Quanto si è avanti lungo un percorso (metri dall'inizio, sul punto del percorso più vicino) e quanto si è
        /// lontani di lato dal percorso.
        /// </summary>
        static float Progress(Vector3[] route, Vector3 p, out float off)
        {
            float best = float.MaxValue, done = 0f, at = 0f;
            off = 0f;
            for (int i = 0; i < route.Length - 1; i++)
            {
                Vector3 a = route[i], b = route[i + 1];
                a.y = b.y = p.y = 0f;
                Vector3 ab = b - a;
                float len = ab.magnitude;
                float t = len > 0.01f ? Mathf.Clamp(Vector3.Dot(p - a, ab) / (len * len), 0f, 1f) : 0f;
                float d = Vector3.Distance(p, a + ab * t);
                if (d < best) { best = d; at = done + t * len; }
                done += len;
            }
            off = best;
            return at;
        }

        /// <summary>Cammina lungo i punti di un percorso senza fermarsi a ognuno (chi esce dalla chiesa).</summary>
        IEnumerator FollowRoute(CharacterMotor m, Vector3[] points)
        {
            m.SetGait(Gait.Walk);
            for (int i = 0; i < points.Length - 1; i++)
            {
                // si passa al punto dopo appena questo è vicino (3 m) o già superato: in tanti non serve toccarlo
                Vector3 seg = points[i + 1] - points[i];
                seg.y = 0f;
                Vector3 along = seg.sqrMagnitude > 0.01f ? seg.normalized : Vector3.zero;
                for (float t = 0f; t < 12f; t += 0.25f)
                {
                    Vector3 rel = m.transform.position - points[i];
                    rel.y = 0f;
                    if (rel.magnitude < 3f || Vector3.Dot(rel, along) > -1f) break;
                    m.MoveTo(points[i], false);
                    yield return new WaitForSeconds(0.25f);
                }
            }
            // l'ultimo punto: basta passarci vicino (la meta vera, se c'è, la fa chi chiama)
            for (float t = 0f; t < 12f && Flat(m.transform.position, points[points.Length - 1]) > 2.5f; t += 0.25f)
            {
                m.MoveTo(points[points.Length - 1], false);
                yield return new WaitForSeconds(0.25f);
            }
        }

        /// <summary>
        /// La mamma cammina verso 'target' e aspetta il figliolo se resta indietro. Con il percorso ('route'): se il
        /// figliolo è più avanti di lei verso la meta (va verso la chiesa) lei non dice niente e continua a camminare;
        /// si ferma e lo chiama solo se è indietro o se si allontana dal percorso.
        /// </summary>
        IEnumerator Lead(CharacterMotor m, Vector3 target, float waitDistance, float arrive = 0.5f, Vector3[] route = null)
        {
            float nextCall = 0f;
            m.SetGait(Gait.Walk);
            while (Flat(m.transform.position, target) > arrive)
            {
                bool lagging = player != null && Flat(player.position, m.transform.position) > waitDistance;
                if (lagging && route != null && route.Length > 1)
                {
                    float momAt = Progress(route, m.transform.position, out _);
                    float kidAt = Progress(route, player.position, out float kidOff);
                    // avanti a lei sul percorso e non troppo fuori strada: sta andando verso la chiesa
                    if (kidAt > momAt - 1f && kidOff < 10f) lagging = false;
                }
                if (lagging)
                {
                    m.MoveTo(m.transform.position, false);
                    if (Time.time > nextCall)
                    {
                        nextCall = Time.time + 9f;
                        StartCoroutine(Actor(m).FaceTowards(player.position, 0.5f));
                        Say("cap1.non_restare_indietro", Speakers.Marilu, "Figliolo, dai! Non restare indietro.");
                    }
                }
                else m.MoveTo(target, false);
                yield return new WaitForSeconds(0.25f);
            }
        }

        bool FriendsArrived()
        {
            for (int i = 0; i < 3; i++)
            {
                var f = i == 0 ? jeff : i == 1 ? earl : peggy;
                if (f != null && friendSpots != null && i < friendSpots.Length && Flat(f.transform.position, friendSpots[i].position) > 1f) return false;
            }
            return true;
        }

        IEnumerator FadeOrgan(float to, float seconds)
        {
            if (organ == null) yield break;
            float from = organLevel;
            if (to > 0f && !organ.isPlaying) organ.UnPause();
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { organLevel = Mathf.Lerp(from, to, t); yield return null; }
            organLevel = to;
            if (to <= 0f) organ.Pause();
        }

        /// <summary>
        /// Dentro la chiesa i suoni di fuori (vento, ronzio dei pali, uccelli) spariscono e l'organo si sente pieno;
        /// fuori l'organo arriva ovattato e più basso, attraverso le tende dell'ingresso.
        /// </summary>
        void Update()
        {
            if (player == null) return;
            // (il tasto L per saltare la messa è stato tolto)
            // la panca scricchiola quando il figliolo si siede e quando si alza
            if (fpc != null && fpc.IsSeated != wasSeated)
            {
                wasSeated = fpc.IsSeated;
                Creak(player.position, 0.5f);
            }
            bool inside = churchInside.Contains(player.position);
            PlayerInChurch = inside;
            OutdoorSounds.Update(inside ? 1f : 0f, inside ? 0.04f : 1f, Time.deltaTime);
            organOutside = Mathf.MoveTowards(organOutside, inside ? 0f : 1f, Time.deltaTime * 1.5f);
            UpdateChatter();
            if (organ != null)
            {
                organ.volume = organLevel * Mathf.Lerp(1.35f, 0.45f, organOutside) * GameSettings.Music;
                if (organFilter != null) organFilter.cutoffFrequency = Mathf.Lerp(22000f, 900f, organOutside);
            }
        }

        /// <summary>Il brusio di ogni area segue quante persone ci sono in piedi lì attorno (fino a una decina).</summary>
        void UpdateChatter()
        {
            if (chatter == null) return;
            if (chatterLevel == null) chatterLevel = new float[chatter.Length];
            if (Time.time > chatterCheck)
            {
                chatterCheck = Time.time + 0.5f;
                for (int i = 0; i < chatter.Length; i++)
                {
                    int count = 0;
                    if (congregation != null)
                        foreach (var m in congregation)
                            if (m != null && !m.IsSeated && !m.IsSitting && Flat(m.transform.position, chatterSpots[i]) < 10f) count++;
                    chatterLevel[i] = 0.4f * Mathf.Clamp01(count / 10f);
                }
            }
            for (int i = 0; i < chatter.Length; i++)
            {
                if (chatter[i] == null) continue;
                float now = OutdoorSounds.GetBase(chatter[i]);
                OutdoorSounds.SetBase(chatter[i], Mathf.MoveTowards(now, chatterLevel[i], Time.deltaTime * 0.08f)); // sale e scende piano
            }
        }

        // ------------------------------------------------------------------ sermone e conversazioni

        bool skipMass;

        /// <summary>Un'attesa che finisce subito se si salta la messa (tasto L).</summary>
        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !skipMass; t += Time.deltaTime) yield return null;
        }

        static bool SkipKey()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.L);
#endif
        }

        IEnumerator Sermon()
        {
            Vector3 pulpit = Eye(pastor);
            string[] all = sermon.Split('\n');
            for (int li = 0; li < all.Length; li++)
            {
                if (skipMass) yield break;
                string line = all[li].Trim();
                // se dopo c'è la risata, parte appena il pastore ha finito la battuta (niente attesa)
                bool laughNext = li + 1 < all.Length && all[li + 1].Trim().StartsWith("@risata");
                if (line.Length == 0) continue;
                if (line.StartsWith("@risata")) { Crowd(ChurchSounds.Laughter(), 0.8f); yield return Wait(3.4f); continue; }
                if (line.StartsWith("@applauso")) { Crowd(ChurchSounds.Applause(), 0.75f); Gestures.ApplaudFor(4.5f); yield return Wait(4.6f); continue; }
                if (line.StartsWith("@silenzio"))
                {
                    float s = 3f;
                    float.TryParse(line.Substring(9).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s);
                    // nel silenzio qualcuno tossisce (si sente di più)
                    StartCoroutine(CoughLater(Mathf.Min(1.2f, s * 0.4f)));
                    yield return Wait(Mathf.Max(0.5f, s));
                    continue;
                }
                Speaker who = Speakers.Pastore;
                Vector3 at = pulpit;
                int bar = line.IndexOf('|');
                string lookAt = null;
                if (bar > 0)
                {
                    string id = line.Substring(0, bar);
                    int gt = id.IndexOf('>');
                    if (gt > 0) { lookAt = id.Substring(gt + 1).Trim(); id = id.Substring(0, gt).Trim(); }
                    who = Speakers.Find(id);
                    line = line.Substring(bar + 1);
                    at = who == Speakers.Marilu ? Eye(marilu) : pulpit;
                }
                NpcSpeaker.NextLookAt = lookAt;
                DialogueSystem.Bark(who, line, at);
                NpcSpeaker.NextLookAt = null;
                yield return Wait(MessaTalk.Wait(who.id, line, laughNext ? 0.4f + line.Length * 0.03f : 2.6f + line.Length * 0.055f));
            }
        }

        bool wasSeated, churchNoises = true;

        /// <summary>La campana: a festa (scampanio) o un rintocco solo. Dal campanile, si sente da tutto il posteggio.</summary>
        void Bells(bool peal)
        {
            if (bellPoint == null) return;
            var src = HorrorAudio.CreateLoop(bellPoint, peal ? ChurchSounds.BellPeal() : ChurchSounds.BellToll(), 0.85f * GameSettings.Effects, true, 260f);
            src.loop = false;
            src.minDistance = 25f;
            src.Play();
            Destroy(src, src.clip.length + 0.5f);
        }

        /// <summary>Lo scricchiolio di una panca (legno più piccolo della casa: un po' più acuto).</summary>
        static void Creak(Vector3 at, float volume) => HorrorAudio.PlayAt(ChurchSounds.PewCreak(), at + Vector3.up * 0.4f, volume, Random.Range(1.1f, 1.35f), 16f);

        /// <summary>Un punto lontano a destra o a sinistra del figliolo (tosse e starnuti: bassi e lontani, di lato).</summary>
        Vector3 FarSide()
        {
            Transform cam = fpc != null && fpc.cam != null ? fpc.cam.transform : transform;
            Vector3 right = cam.right; right.y = 0f; right.Normalize();
            Vector3 fwd = cam.forward; fwd.y = 0f; fwd.Normalize();
            float side = Random.value < 0.5f ? -1f : 1f;
            return cam.position + right * side * Random.Range(7f, 11f) + fwd * Random.Range(-3f, 5f);
        }

        IEnumerator CoughLater(float delay)
        {
            yield return new WaitForSeconds(delay);
            var m = RandomSeated();
            if (m != null) HorrorAudio.PlayAt(ChurchSounds.Cough(), FarSide(), 0.22f, Random.Range(0.92f, 1.08f), 30f);
        }

        CharacterMotor RandomSeated()
        {
            if (congregation == null || congregation.Length == 0) return null;
            for (int tries = 0; tries < 8; tries++)
            {
                var m = congregation[Random.Range(0, congregation.Length)];
                if (m != null && m.IsSeated) return m;
            }
            return null;
        }

        /// <summary>
        /// In chiesa, finché c'è la messa: ogni tanto una panca scricchiola, qualcuno tossisce, raramente uno starnuto.
        /// Solo quando il figliolo è dentro (fuori non si sente).
        /// </summary>
        IEnumerator ChurchNoises()
        {
            int sneezes = 0;
            while (churchNoises)
            {
                yield return new WaitForSeconds(Random.Range(4f, 10f));
                if (!PlayerInChurch || DialogueSystem.IsBlocking) continue;
                var m = RandomSeated();
                if (m == null) continue;
                float roll = Random.value;
                if (roll < 0.62f) Creak(m.transform.position, Random.Range(0.25f, 0.4f));
                else if (roll < 0.93f || sneezes >= 2) HorrorAudio.PlayAt(ChurchSounds.Cough(), FarSide(), Random.Range(0.14f, 0.22f), Random.Range(0.92f, 1.08f), 30f);
                else { sneezes++; HorrorAudio.PlayAt(ChurchSounds.Sneeze(), FarSide(), 0.2f, Random.Range(0.95f, 1.1f), 30f); }
            }
        }

        void Crowd(AudioClip clip, float volume)
        {
            Vector3 p = crowdCenter != null ? crowdCenter.position : pastor.transform.position;
            HorrorAudio.PlayAt(clip, p, volume, Random.Range(0.96f, 1.04f), 90f);
        }

        /// <summary>Chiacchiere tra adulti: frasi sopra la testa di chi parla (non nei sottotitoli principali), una dopo l'altra.</summary>
        IEnumerator Chat(string script)
        {
            foreach (string raw in script.Split('\n'))
            {
                string line = raw.Trim();
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                string id = line.Substring(0, bar), text = line.Substring(bar + 1), lookAt = null;
                int gt = id.IndexOf('>');
                if (gt > 0) { lookAt = id.Substring(gt + 1).Trim(); id = id.Substring(0, gt).Trim(); }
                var sp = NpcSpeaker.Find(id);
                Vector3 at = sp != null ? sp.EyePoint : marilu.transform.position + Vector3.up * 1.6f;
                // chi parla guarda chi dice il copione (o chi guardava già); gli altri del cerchio guardano chi parla
                NpcSpeaker.NextLookAt = lookAt;
                DialogueSystem.Bark(Speakers.Find(id), text, at, true);
                NpcSpeaker.NextLookAt = null;
                yield return new WaitForSeconds(MessaTalk.Wait(id, text, 0.8f + text.Length * 0.045f)); // botta e risposta, niente pause morte
            }
        }

        /// <summary>Conversazione "camminando": il figliolo può allontanarsi (entro 'radius' dalla mamma).</summary>
        IEnumerator Talk(string script, CharacterMotor near, float radius)
        {
            var c = DialogueSystem.Conversation();
            foreach (string raw in script.Split('\n'))
            {
                string line = raw.Trim();
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                c.Say(Speakers.Find(line.Substring(0, bar)), line.Substring(bar + 1));
            }
            while (DialogueSystem.IsTalking) yield return null;
            bool done = false;
            c.Near(near.transform, Speakers.Marilu, radius).OnEnd(() => done = true).Start();
            while (!done) yield return null;
        }

        // ------------------------------------------------------------------ l'uscita dei fedeli

        /// <summary>I fedeli si alzano qualche secondo dopo il figliolo, a gruppetti, ed escono sparpagliandosi fuori.</summary>
        /// <summary>Jeff, Earl e Peggy escono subito dietro la mamma e la raggiungono fuori.</summary>
        IEnumerator FriendsLeave(float delay)
        {
            yield return new WaitForSeconds(delay);
            var friends = new[] { jeff, earl, peggy };
            for (int f = 0; f < friends.Length; f++)
            {
                var m = friends[f];
                if (m == null || congregation == null) continue;
                int i = System.Array.IndexOf(congregation, m);
                if (i < 0 || friendSpots == null || f >= friendSpots.Length) continue;
                StartCoroutine(LeaveChurch(m, congregationSeats[i], friendSpots[f].position));
                yield return new WaitForSeconds(0.35f);
            }
        }

        IEnumerator CongregationLeaves(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (congregation == null) yield break;
            var order = new List<int>();
            for (int i = 0; i < congregation.Length; i++) order.Add(i);
            // le file in fondo (le ultime del vettore) escono prima: sono più vicine alla porta
            order.Sort((a, b) => b.CompareTo(a));
            var free = GatherPoints();
            Vector3 groupCenter = Vector3.zero;
            int inGroup = 0;
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k];
                var m = congregation[i];
                if (m == null || m == jeff || m == earl || m == peggy) continue; // loro escono con la mamma (FriendsLeave)
                Vector3 target;
                int parent = congregationParent != null && i < congregationParent.Length ? congregationParent[i] : -1;
                if (parent >= 0) continue; // i bambini escono insieme al genitore (vedi sotto)
                if (m == jeff && friendSpots.Length > 0) target = friendSpots[0].position;
                else if (m == earl && friendSpots.Length > 1) target = friendSpots[1].position;
                else if (m == peggy && friendSpots.Length > 2) target = friendSpots[2].position;
                else
                {
                    // ognuno il suo posto, a gruppetti di 3-4 vicini (chiacchierano tra loro)
                    if (inGroup == 0 && free.Count > 0) groupCenter = free[Random.Range(0, free.Count)];
                    inGroup = (inGroup + 1) % Random.Range(3, 5);
                    target = TakeNearest(free, groupCenter);
                }
                StartCoroutine(LeaveChurch(m, congregationSeats[i], target));
                // i suoi bambini: si alzano subito dopo e gli stanno accanto
                if (congregationParent != null)
                    for (int c = 0; c < congregationParent.Length; c++)
                        if (congregationParent[c] == i && congregation[c] != null)
                            StartCoroutine(LeaveChurch(congregation[c], congregationSeats[c], target + new Vector3(0.8f, 0f, 0.5f), 0.6f));
                // a gruppetti: qualcuno insieme, poi una pausa
                yield return new WaitForSeconds(k % 4 == 3 ? Random.Range(1.5f, 3f) : Random.Range(0.1f, 0.5f));
            }
        }

        /// <summary>
        /// I posti dove la gente si ferma dopo la messa: sagrato (lasciando libera la porta), prato lungo la chiesa e le
        /// corsie del posteggio (tra le file di macchine). Tanti punti a 1,2-1,3 m l'uno dall'altro: nessuno condiviso.
        /// </summary>
        static List<Vector3> GatherPoints()
        {
            var pts = new List<Vector3>();
            for (float x = 26f; x <= 34.6f; x += 1.2f)
                for (float z = -6f; z <= 6f; z += 1.2f)
                    if (!(x > 31.5f && Mathf.Abs(z) < 2.4f)) pts.Add(new Vector3(x, 0f, z));     // sagrato (non davanti alla porta)
            for (float x = 24f; x <= 72f; x += 1.3f) pts.Add(new Vector3(x, 0f, 38.8f));      // il bordo del posteggio (non sul prato)
            for (float x = 24f; x <= 72f; x += 1.3f)
            {
                pts.Add(new Vector3(x, 0f, 40.2f));                                                // davanti alla prima fila di macchine
                pts.Add(new Vector3(x, 0f, 51.6f));                                                // le due corsie tra le file
                pts.Add(new Vector3(x, 0f, 53f));
                pts.Add(new Vector3(x, 0f, 69.4f));
                pts.Add(new Vector3(x, 0f, 70.8f));
            }
            return pts;
        }

        static Vector3 TakeNearest(List<Vector3> pts, Vector3 near)
        {
            if (pts.Count == 0) return near + Random.insideUnitSphere.normalized * 2f;
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < pts.Count; i++)
            {
                float d = (pts[i] - near).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            Vector3 p = pts[best];
            pts.RemoveAt(best);
            return p;
        }

        /// <summary>Va verso il suo posto; se ci arriva vicino e non riesce a fare l'ultimo metro (c'è gente), si ferma lì.</summary>
        IEnumerator Arrive(CharacterMotor m, Vector3 target)
        {
            m.SetGait(Gait.Walk);
            float stuck = 0f;
            for (float t = 0f; t < 60f; t += 0.2f)
            {
                float d = Flat(m.transform.position, target);
                if (d < 0.6f) break;
                if (d < 3f && m.CurrentSpeed < 0.25f) { stuck += 0.2f; if (stuck > 1.2f) break; } else stuck = 0f;
                m.MoveTo(target, false);
                yield return new WaitForSeconds(0.2f);
            }
            m.MoveTo(m.transform.position, false); // fermo lì
        }

        /// <summary>
        /// Una battuta presa dall'editor dei dialoghi (chiave 'key': chi parla, chi guarda, il testo; a caso se ci sono
        /// più varianti). Se la scena non c'è si usa quella scritta qui. Detta coi sottotitoli, dalla testa di chi parla.
        /// </summary>
        void Say(string key, Speaker who, string text)
        {
            var l = Dialogues.Pick(key);
            string id = l != null ? l.speaker : who.id;
            Speaker sp = l != null ? Speakers.Find(l.speaker) : who;
            var head = NpcSpeaker.Find(id);
            Vector3 at = head != null ? head.EyePoint : Eye(marilu);
            bool overhead = Dialogues.Get(key)?.kind == SceneKind.Secondario;
            NpcSpeaker.NextLookAt = l != null && !string.IsNullOrWhiteSpace(l.lookAt) ? l.lookAt : null;
            DialogueSystem.Bark(sp, l != null ? l.text : text, at, overhead);
            NpcSpeaker.NextLookAt = null;
        }

        /// <summary>Una scritta a schermo del capitolo 1, dall'editor dei dialoghi (scena "cap1.&lt;gruppo&gt;", riga 'id').</summary>
        static string T(string group, string id, string fallback) => Dialogues.Text("cap1." + group, id, fallback);

        /// <summary>Un aiuto a schermo (il foglietto in alto a sinistra), dall'editor dei dialoghi.</summary>
        static void Hint(string id, string fallback, float seconds) => TutorialHint.Show(T("aiuti", "titolo", "Messa"), T("aiuti", id, fallback), seconds);

        /// <summary>Cosa c'è da fare adesso (lo scrive il quaderno del menu di pausa).</summary>
        static void Objective(string s) => FantaLandia.Horror.Story.StoryDirector.Objective = s;

        /// <summary>Il figliolo guarda la chiesa, a metà altezza (quando gli si dà la visuale).</summary>
        void LookAtChurch()
        {
            if (fpc == null || player == null) return;
            Vector3 d = churchLook - (player.position + Vector3.up * 1.1f);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            fpc.SetLook(yaw, pitch);
        }

        /// <summary>Quanto si è lontani dalla carrozzeria della macchina della mamma (un rettangolo 2 x 5,2 m, muso a sud), da qualsiasi lato.</summary>
        float DistanceToMomCar(Vector3 p)
        {
            Vector3 c = momCarSide != null ? (carDoor.position + momCarSide.position) * 0.5f : carDoor.position + Vector3.right * 1.4f;
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - c.x) - 1f), dz = Mathf.Max(0f, Mathf.Abs(p.z - c.z) - 2.6f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Passa da un punto (entro un metro), senza fermarsi; se resta bloccato tra la gente va avanti lo stesso.</summary>
        IEnumerator Through(CharacterMotor m, Vector3 p)
        {
            m.SetGait(Gait.Walk);
            float stuck = 0f;
            for (float t = 0f; t < 45f; t += 0.2f)
            {
                float d = Flat(m.transform.position, p);
                if (d < 1f) yield break;
                if (d < 3f && m.CurrentSpeed < 0.2f) { stuck += 0.2f; if (stuck > 1.5f) yield break; } else stuck = 0f;
                m.MoveTo(p, false);
                yield return new WaitForSeconds(0.2f);
            }
        }

        IEnumerator LeaveChurch(CharacterMotor m, Transform seat, Vector3 target, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            m.StandUp(seat.position + seat.forward * 0.7f);
            yield return new WaitForSeconds(1.3f);
            // fuori dalle due tende, ognuno nella sua "corsia" (non tutti dallo stesso punto)
            float lane = Random.Range(-1f, 1f);
            yield return Through(m, innerDoor + new Vector3(0f, 0f, lane * 1.5f));
            yield return Through(m, outerDoor + new Vector3(0f, 0f, lane * 1.8f));
            // verso il posteggio si passa dal marciapiede (chi al centro, chi di lato); verso il sagrato si va dritti
            if (target.z > 28f)
            {
                var route = Route(false, Random.Range(-1.3f, 1.3f), target);
                System.Array.Resize(ref route, route.Length - 1);          // il marciapiede...
                if (route.Length > 0) yield return FollowRoute(m, route);   // (senza l'ultimo tratto)
            }
            yield return Arrive(m, target);                                 // ...e poi il proprio posto
            // arrivati: si girano verso chi gli sta vicino (chiacchiere)
            yield return Actor(m).FaceTowards(target + Random.insideUnitSphere * 3f, 0.6f);
        }

        // ------------------------------------------------------------------ schermo

        /// <summary>"CAPITOLO 1" grande e sotto "La Chiesa", con il font pixelato e un'ombra netta.</summary>
        void DrawTitle()
        {
            GUI.depth = -60;
            float h = Screen.height;
            var big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h * 0.065f), alignment = TextAnchor.MiddleCenter, font = pixelFont };
            var small = new GUIStyle(big) { fontSize = Mathf.RoundToInt(h * 0.03f) };
            var r1 = new Rect(0f, h * 0.36f, Screen.width, h * 0.12f);
            var r2 = new Rect(0f, h * 0.48f, Screen.width, h * 0.07f);
            float off = Mathf.Max(2f, h * 0.004f);
            GUI.color = new Color(0f, 0f, 0f, 0.85f * titleAlpha);
            GUI.Label(new Rect(r1.x + off, r1.y + off, r1.width, r1.height), chapterTitle, big);
            GUI.Label(new Rect(r2.x + off, r2.y + off, r2.width, r2.height), chapterSubtitle, small);
            GUI.color = new Color(1f, 0.97f, 0.9f, titleAlpha);
            GUI.Label(r1, chapterTitle, big);
            GUI.color = new Color(0.85f, 0.82f, 0.75f, titleAlpha);
            GUI.Label(r2, chapterSubtitle, small);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (titleAlpha > 0.001f) DrawTitle();
            if (fade <= 0.001f && string.IsNullOrEmpty(endTitle)) return;
            GUI.depth = -50;
            GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (!string.IsNullOrEmpty(endTitle))
            {
                var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.05f), alignment = TextAnchor.MiddleCenter };
                if (UiStyle.Hand != null) st.font = UiStyle.Hand;
                GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), endTitle, st);
            }
        }
    }
}
