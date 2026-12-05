using System.Collections;
using FantaLandia.Characters;
using FantaLandia.Characters.Body;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.Dialogue;
using FantaLandia.Horror.Interaction;
using FantaLandia.Horror.Player;
using FantaLandia.Horror.Story;
using FantaLandia.Horror.UI;
using FantaLandia.Horror.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Capitolo 2 – Casa. La regia, passo per passo (la trama è nel documento "Trama – nuovo horror"):
    ///  1. schermo nero col titolo, frenata, freno a mano, portiere; la mamma chiude il cancello;
    ///  2. Giustino saluta il figliolo ("Ehi campione") e accarezza Leone, poi guarda la mamma a braccia conserte;
    ///     la mamma: "Gioca pure con il cane…"; salgono litigando, da sopra arrivano borbottii;
    ///  3. il gioco della palla con Leone: se la palla finisce oltre il recinto, il cane abbaia e va in cuccia
    ///     ("Vado a guardare i cartoni"); se si continua a giocare arrivano i nuvoloni neri e si rientra;
    ///  4. in casa (la porta si chiude, non si esce più): un minuto e mezzo; il divano coi cartoni (seduti non ci si
    ///     alza finché non bussano) o in giro per il piano terra a guardare gli indizi;
    ///  5. arriva Jeff: frenata, cancello, tuoni, poi pioggia leggera; bussa forte;
    ///  6. apre il figliolo (se va alla porta) o Giustino; la mamma scende: "Sta succedendo…", "il bunker";
    ///  7. Giustino prova a ragionare, Jeff risponde sereno; 8. il revolver dal mobile della cucina; la mamma scende,
    ///     tre colpi (uno a Jeff, due alla mamma); 9. il figliolo paralizzato, "Adesso ce ne andiamo via", nero.
    /// Le battute sono nel file Dialoghi/Capitolo 2 - Casa.txt (chiavi cap2.*); qui ci sono quelle di riserva.
    /// </summary>
    public class HomeDirector : MonoBehaviour
    {
        public const int Chapter = 2;

        [Header("Personaggi")]
        public CharacterMotor marilu;
        public CharacterMotor giustino;
        public CharacterMotor jeff;
        public Dog leone;
        public Ball ball;

        [Header("Porte")]
        public HorrorDoor gateLeft, gateRight, frontDoor, backDoor, stairGate;

        [Header("Casa")]
        public CrtTv tv;
        public Seat sofa;
        public Transform revolver;            // nel cassetto del mobile della cucina
        public GameObject jeffCar;            // fuori dal cancello, compare quando arriva
        public Material bloodMaterial, rainMaterial, splashMaterial;
        public AudioClip heartbeatClip;       // registrato (Guys Night), altrimenti generato
        [Tooltip("Il dentro della casa (x0, z0, x1, z1)")]
        public Vector4 house = new Vector4(0f, 0f, 13f, 8f);

        [Header("Punti")]
        public Transform momGate;             // dove la mamma chiude il cancello
        public Transform porch;               // davanti al portone, fuori
        public Transform hallInside;          // appena dentro il portone
        public Transform doorOutside;         // fuori dal portone (dove bussa Jeff)
        public Transform jeffInside;          // dove si ferma Jeff dentro casa
        public Transform dadTalk;             // dove sta Giustino quando parla con Jeff
        public Transform stairsBottom;        // davanti al cancelletto delle scale
        public Transform upstairs;            // in cima alle scale
        public Transform bedroom;             // la camera dei genitori (di sopra, non si vede)
        public Transform drawer;              // davanti al mobile del revolver
        public Transform jeffStart;           // dove scende dalla macchina
        public Transform dadAim;              // dove sta Giustino quando punta il revolver
        public Transform dadOpen;             // a sinistra della porta (da dentro): lì Giustino apre a Jeff
        public Transform momDoor;             // dove sta la mamma quando scende (davanti alla porta)
        public Transform upstairsHidden;      // di sopra, dietro le scale: lì i genitori compaiono e spariscono
        public Drawer gunDrawer;              // il cassetto del revolver (chiuso; il figliolo lo può aprire)
        public GameObject stairBlocker;       // muro invisibile (solo per il figliolo) in fondo alle scale
        public GameObject[] exitBlockers;     // muri invisibili alle porte di casa, una volta dentro
        public Transform upstairsWindow;      // da dove arrivano i borbottii
        public Transform kidStart;

        [Header("Tempi")]
        public float insideSeconds = 30f;      // quanto si sta in casa prima che arrivi Jeff
        [Tooltip("Quanto dura il gioco col cane, da quando i genitori chiudono la porta (intanto si formano i nuvoloni)")]
        public float playSeconds = 60f;
        [Tooltip("Quanti secondi prima dell'arrivo al cancello la macchina di Jeff compare in fondo alla strada")]
        public float carApproachSeconds = 10f;
        public float carStartDistance = 230f;

        [Header("Apertura (la fattoria dall'alto, col titolo)")]
        public bool showIntro = true;
        public float introSeconds = 14f;
        public Vector3 introFrom = new Vector3(40f, 22f, -38f), introTo = new Vector3(21f, 9f, -16f);
        public Vector3 introLook = new Vector3(6f, 1.5f, 2f);

        [Header("Ambiente")]
        public float windVolume = 0.3f, insectsVolume = 0.14f;
        [Range(0f, 1f)] public float indoors = 0.25f;
        public AudioClip[] knockClips;          // registrati: i colpi forti alla porta

        FirstPersonController fpc;
        Transform player;
        AudioSource wind, insects, rain;
        AudioLowPassFilter rainFilter;
        float doorOpenSmooth;
        Light lightning;
        // la paura del figliolo: vista offuscata, battito, visuale che trema agli spari
        Volume fearVolume;
        DepthOfField fearBlur;
        Vignette fearVignette;
        AudioSource heart, tension;
        float fear, shotBlur, shake;
        bool gunSeen, shotsFired;
        ParticleSystem rainFx;
        float inside, fade = 1f, titleAlpha, storm, rainLevel;
        bool mumbling, paralyzed, kidOpened, knocking;
        string chapterTitle = "CAPITOLO 2", chapterSubtitle = "La casa", endTitle;
        Font pixelFont;
        Light sun;
        Material sky;
        float sunBase, skyExposureBase, ambientBase, fogBase;
        Color skyTintBase;
        Color sunColorBase, fogColorBase;
        Transform gunHand, doorCenter;
        Vector3? gunAim;

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
        static NpcActor Actor(CharacterMotor m) => m.GetComponent<NpcActor>();
        static Gestures Gest(CharacterMotor m) => m.GetComponentInChildren<Gestures>();
        bool IsInside(Vector3 p) => p.x > house.x && p.x < house.z && p.z > house.y && p.z < house.w;

        void Start()
        {
            SaveGame.ChapterStarted(Chapter);
            chapterTitle = T("titoli", "capitolo", chapterTitle);
            chapterSubtitle = T("titoli", "sottotitolo", chapterSubtitle);
            Objective("");
            fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) { player = fpc.transform; fpc.inputLocked = true; }
            pixelFont = Resources.Load<Font>("Fonts/PressStart2P-Regular");

            wind = HorrorAudio.CreateLoop(transform, HomeSounds.Wind(), windVolume * GameSettings.Effects, false);
            wind.Play();
            insects = HorrorAudio.CreateLoop(transform, HomeSounds.Insects(), insectsVolume * GameSettings.Effects, false);
            insects.timeSamples = Random.Range(0, insects.clip.samples);      // partono quando ci si può muovere
            rain = HorrorAudio.CreateLoop(transform, HomeSounds.Rain(), 0f, false);

            // il cielo si può scurire senza toccare il materiale salvato (se ne usa una copia)
            sun = RenderSettings.sun;
            if (sun != null) { sunBase = sun.intensity; sunColorBase = sun.color; }
            if (RenderSettings.skybox != null)
            {
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
                skyExposureBase = sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : 1f;
                skyTintBase = sky.HasProperty("_SkyTint") ? sky.GetColor("_SkyTint") : Color.gray;
            }
            ambientBase = RenderSettings.ambientIntensity;
            fogBase = RenderSettings.fogDensity;
            fogColorBase = RenderSettings.fogColor;
            storm = 0.12f;      // già qualche nuvola in più: il temporale si prepara
            ApplySky();

            MakeFearEffects();
            if (leone != null) { leone.player = player; leone.ball = ball; leone.playing = false; }
            if (ball != null) { ball.dog = leone; ball.canTake = false; }
            if (tv != null) tv.SetChannel(TvChannel.Off);
            if (sofa != null) { sofa.enabled = false; sofa.label = T("testi", "siediti_divano", "Siediti sul divano"); }
            if (jeffCar != null) jeffCar.SetActive(false);
            if (jeff != null) jeff.gameObject.SetActive(false);
            Lock(frontDoor, T("testi", "gioca_fuori", "La mamma ha detto di giocare fuori"));
            Lock(backDoor, T("testi", "gioca_fuori", "La mamma ha detto di giocare fuori"));
            Lock(stairGate, T("testi", "cancelletto", "Il cancelletto è chiuso"));
            StartCoroutine(Main());
        }

        static void Lock(HorrorDoor d, string text)
        {
            if (d == null) return;
            d.Close();
            d.locked = true;
            d.lockedText = text;
        }

        // ------------------------------------------------------------------ la storia

        IEnumerator Main()
        {
            yield return null; // gli agenti si attivano dopo la NavMesh
            yield return null;
            OpenGate();

            // --- 1. l'apertura: la fattoria dall'alto col titolo (come il capitolo 1), poi sul nero frenata, freno a mano, portiere
            Vector3 car = kidStart != null ? kidStart.position : player.position;
            if (showIntro) yield return Intro();
            fade = 1f;
            HorrorAudio.Play2D(HomeSounds.Brake(), 0.55f);
            yield return new WaitForSeconds(1.6f);
            HorrorAudio.Play2D(HomeSounds.HandBrake(), 0.6f);
            yield return new WaitForSeconds(1.6f);
            HorrorAudio.Play2D(HomeSounds.CarDoor(), 0.7f);
            yield return new WaitForSeconds(0.5f);
            HorrorAudio.Play2D(HomeSounds.CarDoor(), 0.6f, 1.1f);
            yield return new WaitForSeconds(0.6f);
            LookAt(momGate != null ? momGate.position + Vector3.up : car + Vector3.forward);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 2.2f) { fade = t; yield return null; }
            fade = 0f;
            if (fpc != null) fpc.inputLocked = false;
            if (insects != null && !insects.isPlaying) insects.Play();         // i grilli: da quando ci si muove
            Objective("");

            // la mamma è già al cancello e lo chiude (alto quanto il figliolo: oltre non si vede); il papà è davanti al
            // portone, ti parla da lì e non si muove finché non arriva lei
            var mom = Actor(marilu);
            var dad = Actor(giustino);
            StartCoroutine(MomClosesGate());

            // --- 2. il papà: prima un momento suo col figliolo e col cane
            yield return dad.FaceTowards(player.position, 0.4f);
            HoldLookPlayer(giustino);
            yield return new WaitForSeconds(0.6f);
            Say("cap2.papa_saluta", Speakers.Giustino, "Ehi, campione!");
            var g = Gest(giustino);
            bool ruffled = false;
            if (leone != null)
            {
                yield return new WaitForSeconds(1.6f);
                leone.GoTo(giustino.transform.position + giustino.transform.forward * 0.7f + giustino.transform.right * 0.35f);
                for (float t = 0f; t < 4f && Flat(leone.transform.position, giustino.transform.position) > 1.1f; t += Time.deltaTime) yield return null;
                if (g != null && leone.head != null) g.Reach(leone.head.position + Vector3.up * 0.05f, 1.8f);
                Say("cap2.papa_cane", Speakers.Giustino, "E tu, Leone? Hai fatto la guardia?");
                yield return new WaitForSeconds(2.2f);
                leone.Stay();
            }
            // appena il papà ha salutato si può già giocare: la palla è per terra lì vicino
            StartCoroutine(PlayWithLeone());
            // finché la mamma non arriva: ti guarda, e se ti avvicini ti scompiglia i capelli
            while (Flat(marilu.transform.position, porch.position) > 2.2f)
            {
                if (!ruffled && g != null && Flat(player.position, giustino.transform.position) < 1.4f)
                {
                    ruffled = true;
                    g.Reach(player.position + Vector3.up * 1.18f, 1.6f);
                }
                yield return dad.FaceTowards(player.position, 0.3f);
                yield return null;
            }
            // poi guarda la mamma: braccia conserte, severo
            SetArms(giustino, 1);
            yield return dad.FaceTowards(marilu.transform.position, 0.6f);
            HoldLook(giustino, marilu);
            yield return mom.FaceTowards(player.position, 0.5f);
            Say("cap2.mamma_gioca", Speakers.Marilu, "Gioca pure con il cane, io devo andare a parlare con papà di sopra.");
            yield return new WaitForSeconds(3.6f);

            // salgono litigando: dentro casa, la porta si chiude
            StartCoroutine(Bicker());
            SetArms(giustino, 0);
            HoldLook(giustino, null);
            yield return GoInside(marilu, giustino);

            // --- 3. il gioco della palla con Leone (il cane gliela porta in bocca); da qui parte il minuto
            float playStart = Time.time;
            StartCoroutine(Storm(0.92f, playSeconds));                           // prima della pioggia il cielo si copre quasi tutto
            // niente borbottii da sopra (tolti: si sente solo la casa)
            Objective(T("obiettivi", "gioca", "Gioca con Leone"));

            // un minuto di gioco da quando si è chiusa la porta: intanto, piano piano, si formano i nuvoloni grigi
            bool lost = false;
            if (leone != null) leone.BallLost += () => lost = true;
            while (!lost && Time.time - playStart < playSeconds) yield return null;

            if (lost)
            {
                // la palla oltre il recinto: Leone abbaia e se ne torna in cuccia
                yield return new WaitForSeconds(5f);
                Say("cap2.palla_persa", Speakers.Figliolo, "Uffa... Vado a guardare i cartoni.");
            }
            else
            {
                // i nuvoloni ormai coprono il cielo: un tuono lontano
                HorrorAudio.Play2D(HomeSounds.Thunder(1), 0.35f);
                yield return new WaitForSeconds(2.5f);
                Say("cap2.nuvoloni", Speakers.Figliolo, "Che nuvoloni... Meglio tornare dentro prima che piova.");
                if (leone != null) leone.GoToKennel();
            }
            if (ball != null) ball.canTake = false;
            if (leone != null) { leone.playing = false; leone.GoToKennel(); }   // quando si torna a casa Leone va sempre a cuccia
            if (frontDoor != null) frontDoor.locked = false;
            Objective(T("obiettivi", "entra", "Entra in casa"));
            Hint("entra", "Entra in casa", 6f);

            // --- 4. in casa: la porta si chiude e non si esce più
            while (!IsInside(player.position) || Flat(player.position, frontDoor.transform.position) < 1.2f) yield return null;
            Lock(frontDoor, T("testi", "resta_dentro", "Meglio restare in casa"));
            Lock(backDoor, T("testi", "resta_dentro", "Meglio restare in casa"));
            if (exitBlockers != null) foreach (var b in exitBlockers) if (b != null) b.SetActive(true);
            if (tv != null) tv.SetChannel(TvChannel.Cartoon);
            if (sofa != null) sofa.enabled = true;
            Objective(T("obiettivi", "cartoni", "Guarda i cartoni sul divano, o gira per casa"));
            Hint("divano", "Siediti sul divano a guardare i cartoni  ([interagisci])", 8f);
            bool carComing = false;
            for (float t = 0f; t < insideSeconds; t += Time.deltaTime)
            {
                if (fpc != null && fpc.IsSeated) fpc.canStandUp = false;   // seduto: non ci si alza finché non bussano
                if (!carComing && t >= insideSeconds - carApproachSeconds) { carComing = true; StartCoroutine(JeffCarApproaches(carApproachSeconds)); }
                yield return null;
            }

            // --- 5. arriva Jeff: frenata al cancello, tuoni, poi pioggia leggera; di sopra smettono di litigare
            mumbling = false;
            Vector3 gate = momGate != null ? momGate.position : porch.position;
            HorrorAudio.PlayAt(HomeSounds.Brake(), gate + Vector3.back * 5f, 0.9f, 1f, 60f);
            StartCoroutine(Storm(1f, 4f));
            yield return new WaitForSeconds(1.4f);
            HorrorAudio.Play2D(HomeSounds.Thunder(0), 0.8f);
            yield return new WaitForSeconds(1f);
            HorrorAudio.PlayAt(HomeSounds.CarDoor(), gate + Vector3.back * 5f, 0.8f, 1f, 60f);
            jeff.gameObject.SetActive(true);
            yield return null;
            if (jeff.Agent != null && jeffStart != null) { jeff.Agent.enabled = true; jeff.Agent.Warp(jeffStart.position); }
            var jf = Actor(jeff);
            OpenGate();
            StartCoroutine(RainIn(3f, 6f));
            yield return jf.WalkTo(doorOutside.position, Gait.Sprint, 30f);
            doorCenter = new GameObject("Il portone (dove guarda Jeff)").transform;
            doorCenter.position = frontDoor.transform.position + frontDoor.transform.right * 0.45f + Vector3.up * 1.45f;
            yield return jf.FaceTowards(doorCenter.position, 0.3f);

            // bussa forte; seduto ci si può alzare adesso
            if (fpc != null) fpc.canStandUp = true;
            frontDoor.locked = false;
            Objective(T("obiettivi", "porta", "Qualcuno bussa alla porta"));
            knocking = true;
            StartCoroutine(Knock());
            Say("cap2.jeff_bussa", Speakers.Jeff, "Marilù! Marilù, apri!");
            float knockStart = Time.time;
            float nextGlance = Time.time + Random.Range(3f, 5f), glanceEnd = 0f;
            var jsp = jeff.GetComponent<NpcSpeaker>();
            while (!frontDoor.IsOpen && Time.time - knockStart < 9f)
            {
                // guarda la porta; ogni tanto si gira a guardare te (dalla finestra o dalla porta)
                if (Time.time > nextGlance) { glanceEnd = Time.time + 1.2f; nextGlance = Time.time + Random.Range(3.5f, 5.5f); }
                if (jsp != null) jsp.holdLook = Time.time < glanceEnd && fpc != null ? fpc.cam.transform : doorCenter;
                yield return null;
            }
            kidOpened = frontDoor.IsOpen;
            knocking = false;
            frontDoor.locked = true; // non si chiude più (né si esce)
            frontDoor.lockedText = "";
            frontDoor.noInteract = true;

            // --- 6. alla porta (durante i dialoghi, ogni tanto un fulmine)
            StartCoroutine(Lightning(4, 5f, 9f));
            if (kidOpened)
            {
                yield return jf.FaceTowards(player.position, 0.3f);
                HoldLookPlayer(jeff);
                yield return Line("cap2.jeff_figliolo", Speakers.Jeff, "Figliolo! Dov'è tua mamma?");
                // il papà scende: a metà strada (sulle scale) chiede chi è, e riconosce Jeff
                bool down = false;
                StartCoroutine(Then(ComeDown(giustino, dadTalk.position), () => down = true));
                yield return null;
                for (float t = 0f; t < 12f && Flat(giustino.transform.position, upstairs.position) > 1.2f && !down; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.8f);
                yield return Script("cap2.papa_scende_figliolo", "giustino>figliolo|Figliolo, chi è?... Oh, sei tu, Jeff.\njeff>giustino|Dov'è Marilù? Devo parlarle, subito.");
                while (!down) yield return null;
            }
            else
            {
                // scende, va a sinistra della porta (da dentro) e apre
                yield return ComeDown(giustino, dadOpen.position);
                yield return Actor(giustino).FaceTowards(frontDoor.transform.position, 0.3f);
                frontDoor.locked = false;
                frontDoor.Open(1);
                yield return new WaitForSeconds(0.6f);
                yield return Actor(giustino).FaceTowards(jeff.transform.position, 0.3f);
                yield return Script("cap2.papa_apre", "giustino>jeff|Che diavolo succede, Jeff?\njeff>giustino|Dov'è Marilù? Devo parlarle, subito.");
            }
            // Jeff resta sulla porta, il papà va in cucina
            yield return jf.WalkTo(jeffInside.position, Gait.Walk, 10f);
            yield return Actor(giustino).WalkTo(dadTalk.position, Gait.Walk, 10f);
            yield return Actor(giustino).FaceTowards(jeff.transform.position, 0.3f);
            HoldLook(jeff, giustino);
            HoldLook(giustino, jeff);
            Objective("");

            // la mamma scende e va davanti alla porta, da Jeff
            yield return ComeDown(marilu, momDoor.position);
            yield return Actor(marilu).FaceTowards(jeff.transform.position, 0.3f);
            HoldLook(marilu, jeff);
            yield return Script("cap2.mamma_scende",
                "marilu>jeff|Che succede?\n" +
                "jeff>marilu|Sta succedendo. A Chicago è successo. Dobbiamo andare, abbiamo poche ore di vantaggio.\n" +
                "giustino>jeff|Che cosa?\n" +
                "marilu>giustino|Dobbiamo andare nel bunker. È il momento. Il pastore l'aveva detto.\n" +
                "marilu>giustino|Vado a preparare la roba per me e per il figliolo. Se vuoi venire anche tu, puoi farlo.");
            HoldLook(marilu, null);
            StartCoroutine(GoUpstairs(marilu));

            // --- 7. il papà prova a ragionare; Jeff guarda l'orologio, risponde sereno
            yield return Script("cap2.ragionare",
                "giustino>jeff|Senti, Jeff. È un sabato qualunque.\n" +
                "jeff>giustino|Lo capirai.\n" +
                "giustino>jeff|A Chicago non è successo niente. Il vostro pastore vi sta prendendo in giro.\n" +
                "jeff>giustino|Non c'è tempo.\n" +
                "giustino>jeff|Lascia in pace la mia famiglia. Vattene da casa mia.\n" +
                "jeff>giustino|Lei ha scelto.");
            HoldLook(giustino, null); // non lo guarda più negli occhi

            // --- 8. il revolver dal mobile della cucina
            yield return Actor(giustino).WalkTo(drawer.position, Gait.Jog, 12f);
            yield return Actor(giustino).FaceTowards(revolver.position, 0.3f);
            var dg = Gest(giustino);
            if (gunDrawer != null)
            {
                gunDrawer.playerCanUse = false;
                if (!gunDrawer.open) { if (dg != null) dg.Reach(gunDrawer.transform.position + Vector3.up * 0.08f + gunDrawer.transform.forward * 0.45f, 0.6f); yield return new WaitForSeconds(0.35f); gunDrawer.SetOpen(true); yield return new WaitForSeconds(0.5f); }
            }
            if (dg != null) dg.Reach(revolver.position, 0.8f);                  // la mano dentro il cassetto
            yield return new WaitForSeconds(0.7f);
            HorrorAudio.PlayAt(ProceduralAudio.PickUp(), revolver.position, 0.7f, 0.8f);
            revolver.SetParent(null, true);
            gunHand = dg != null ? dg.RightHand : null;
            StartCoroutine(TensionMusic());
            if (gunDrawer != null) gunDrawer.SetOpen(false);
            yield return Actor(giustino).WalkTo(dadAim.position, Gait.Jog, 12f);
            yield return Actor(giustino).FaceTowards(jeff.transform.position, 0.3f);
            Aim(jeff);
            HoldLook(giustino, jeff);
            // il papà urla; Jeff gli risponde calmo
            yield return Script("cap2.pistola",
                "giustino>jeff|VATTENE! Vattene da casa mia, hai capito?!\n" +
                "jeff>giustino|Giustino. Calmati.\n" +
                "giustino>jeff|MIO FIGLIO NON LO PORTI DA NESSUNA PARTE!\n" +
                "jeff>giustino|Nessuno vuole farti del male. Metti giù la pistola.");

            // la mamma sente le urla e scende: con calma, cerca di farlo ragionare
            yield return ComeDown(marilu, momDoor.position, Gait.Jog);
            HoldLook(marilu, giustino);
            yield return Script("cap2.mamma_calma",
                "marilu>giustino|Giustino... Tesoro, guardami.\n" +
                "marilu>giustino|Va tutto bene. Posa la pistola.\n" +
                "giustino>marilu|NON VA TUTTO BENE! Tu e la tua chiesa avete rovinato tutto!\n" +
                "jeff>giustino|Ascolta Marilù. Posala, e ne parliamo.\n" +
                "marilu>giustino|Dobbiamo andare, amore. Tutti e tre. Posala.\n" +
                "giustino>marilu|Tu non vai da nessuna parte!");

            // il papà indietreggia, col revolver puntato, e spara a Jeff
            Paralyze();
            Aim(jeff);
            HoldLook(giustino, jeff);
            yield return StepBack(giustino, 0.8f, 0.9f);
            yield return new WaitForSeconds(0.2f);
            Shoot(jeff, 1);
            yield return new WaitForSeconds(0.7f);

            // la mamma gli urla contro; non finisce la frase: lui spara
            Aim(marilu);
            HoldLook(giustino, marilu);
            StartCoroutine(Actor(giustino).FaceTowards(marilu.transform.position, 0.3f));
            Say("cap2.mamma_insulta", Speakers.Marilu, "Sei un pezzo di merda! Sei solo un pezzo di.....");
            yield return new WaitForSeconds(2.1f);
            Shoot(marilu, 1);                                // un colpo solo (sei in tutto nel revolver: vedi la trama)
            yield return new WaitForSeconds(1.25f);
            HoldLookPlayer(giustino);                        // ora guarda il figliolo
            // Leone, fuori, si mette ad abbaiare contro la porta
            if (leone != null && doorOutside != null)
                leone.BarkAt(doorOutside.position + Vector3.back * 0.9f + Vector3.right * 0.4f, frontDoor.transform.position + Vector3.up * 0.6f);
            gunAim = null;
            var dg2 = Gest(giustino);
            if (dg2 != null) dg2.AimAt(null);
            yield return Actor(giustino).FaceTowards(player.position, 0.6f);
            yield return new WaitForSeconds(1.2f);

            // --- 9. il papà viene dal figliolo
            gunAim = null;
            if (dg != null) dg.AimAt(null);
            HoldLook(giustino, null);
            yield return Actor(giustino).WalkTo(player.position + (giustino.transform.position - player.position).normalized * 0.8f, Gait.Walk, 15f);
            yield return Actor(giustino).FaceTowards(player.position, 0.4f);
            HoldLookPlayer(giustino);
            yield return Line("cap2.fine", Speakers.Giustino, "Adesso ce ne andiamo via.");
            if (dg != null) dg.Reach(player.position + Vector3.up * 0.9f, 3f);   // lo prende
            yield return new WaitForSeconds(0.8f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.8f) { fade = t; yield return null; }
            fade = 1f;
            // appena è nero il capitolo finisce (niente portiere né macchina che parte): subito il capitolo 3
            SaveGame.ChapterFinished(Chapter);
            yield return new WaitForSeconds(0.3f);
            SaveGame.NextChapter(Chapter);                         // subito il capitolo dopo, senza passare dal menu
        }

        // ------------------------------------------------------------------ pezzi della storia

        /// <summary>
        /// La macchina di Jeff compare in fondo alla strada, piccolissima (scala 0.1), e arriva al cancello in
        /// 'seconds' secondi crescendo con una curva esponenziale (0.1 → 1); si sente il motore avvicinarsi.
        /// </summary>
        IEnumerator JeffCarApproaches(float seconds)
        {
            if (jeffCar == null) yield break;
            Transform car = jeffCar.transform;
            Vector3 end = car.position, start = end + Vector3.back * carStartDistance;
            Vector3 fullScale = car.localScale;
            jeffCar.SetActive(true);
            var engine = HorrorAudio.CreateLoop(car, HomeSounds.Engine(), 0f, true, 120f);
            engine.Play();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds;
                float k = Mathf.Pow(10f, u - 1f);                              // 0.1 → 1, esponenziale
                car.localScale = fullScale * k;
                car.position = Vector3.Lerp(start, end, 1f - (1f - u) * (1f - u));   // rallenta arrivando
                engine.volume = Mathf.Lerp(0.015f, 0.21f, u) * GameSettings.Effects;     // -70%
                yield return null;
            }
            car.localScale = fullScale;
            car.position = end;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { engine.volume = Mathf.Lerp(0.21f, 0f, t / 1.5f) * GameSettings.Effects; yield return null; }
            engine.Stop();
        }

        /// <summary>Indietreggia di 'distance' metri senza girarsi (guardando sempre avanti).</summary>
        /// <summary>Esegue una coroutine e poi chiama 'done'.</summary>
        static IEnumerator Then(IEnumerator routine, System.Action done)
        {
            yield return routine;
            done?.Invoke();
        }

        IEnumerator StepBack(CharacterMotor m, float distance, float seconds)
        {
            Vector3 back = -m.transform.forward; back.y = 0f; back.Normalize();
            m.MoveTo(m.transform.position, false);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Vector3 step = back * (distance / seconds) * Time.deltaTime;
                if (m.Agent != null && m.Agent.enabled) m.Agent.Move(step); else m.transform.position += step;
                m.MoveTo(m.transform.position, false);   // la meta è dove si trova: non si gira per tornare indietro
                yield return null;
            }
        }

        /// <summary>
        /// Il gioco con Leone comincia subito dopo il saluto del papà: la palla è per terra, la prendi e la lanci.
        /// Se non la prendi, dopo qualche secondo la prende Leone e ti viene dietro con la palla in bocca, chiedendoti di
        /// giocare (finché non gliela prendi).
        /// </summary>
        IEnumerator PlayWithLeone()
        {
            if (leone == null || ball == null) yield break;
            ball.canTake = true;
            leone.playing = true;
            Objective(T("obiettivi", "gioca", "Gioca con Leone"));
            Hint("palla_terra", "Prendi la palla e giocaci con Leone  ([interagisci])", 8f);
            for (float t = 0f; t < 6f && Ball.Held == null && ball.Throws == 0; t += Time.deltaTime) yield return null;
            if (Ball.Held == null && ball.Throws == 0)
            {
                leone.FetchBall();   // la va a prendere lui e te la porta
                while (ball.state != Ball.State.InMouth && Ball.Held == null) yield return null;
                if (Ball.Held == null) Hint("palla", "Leone vuole giocare: prendi la palla dalla sua bocca  ([interagisci])", 8f);
            }
            while (Ball.Held == null) yield return null;
            Hint("lancia", "Lanciala dove guardi  ([interagisci])", 8f);
        }

        /// <summary>
        /// L'apertura, come nel capitolo 1: la fattoria vista dall'alto con un lento movimento di camera, la musica
        /// drammatica, "CAPITOLO 2" e sotto "La casa"; poi nero. Spazio la salta.
        /// </summary>
        IEnumerator Intro()
        {
            if (fpc == null || fpc.cam == null) yield break;
            Transform cam = fpc.cam.transform;
            fpc.enabled = false; // la camera la muove l'apertura
            var music = HorrorAudio.CreateLoop(transform, HomeSounds.ChapterIntro(), 0.8f * GameSettings.Music, false);
            music.loop = false;
            music.Play();
            fade = 1f;
            for (float t = 0f; t < introSeconds; t += Time.deltaTime)
            {
                float u = t / introSeconds;
                float e = u * u * (3f - 2f * u);
                cam.position = Vector3.Lerp(introFrom, introTo, e);
                cam.rotation = Quaternion.LookRotation(introLook - cam.position);
                fade = Mathf.Clamp01(1f - t / 2f) + Mathf.Clamp01((t - (introSeconds - 1.5f)) / 1.5f);
                titleAlpha = Mathf.Clamp01((t - 2.2f) / 1.5f) * Mathf.Clamp01((introSeconds - 2.2f - t) / 1.2f);
                if (SkipKey()) break;
                yield return null;
            }
            titleAlpha = 0f;
            fade = 1f;
            for (float t = 0f; t < 0.6f && music.volume > 0f; t += Time.deltaTime) { music.volume = Mathf.Lerp(0.8f * GameSettings.Music, 0f, t / 0.6f); yield return null; }
            music.Stop();
            fpc.enabled = true; // la camera torna agli occhi del figliolo
            yield return new WaitForSeconds(0.3f);
        }

        static bool SkipKey()
        {
#if ENABLE_INPUT_SYSTEM
            return UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        IEnumerator MomClosesGate()
        {
            var mom = Actor(marilu);
            if (momGate != null)
            {
                yield return mom.WalkTo(momGate.position, Gait.Walk, 25f);
                yield return mom.FaceTowards(momGate.position + Vector3.back * 2f, 0.5f);
                yield return new WaitForSeconds(0.4f);
                if (gateLeft != null) gateLeft.Close();
                yield return new WaitForSeconds(0.35f);
                if (gateRight != null) gateRight.Close();
                HorrorAudio.PlayAt(ProceduralAudio.DoorShut(), momGate.position + Vector3.up, 0.5f, 1.2f, 30f);
                yield return new WaitForSeconds(0.6f);
            }
            yield return mom.WalkTo(porch.position + Vector3.left * 1.1f, Gait.Walk, 40f);
        }

        /// <summary>
        /// I due genitori entrano dal portone (che si richiude), salgono le scale (il cancelletto si apre e si richiude
        /// dietro di loro) e di sopra, dietro le scale, spariscono nella loro camera.
        /// </summary>
        IEnumerator GoInside(CharacterMotor first, CharacterMotor second)
        {
            // il figliolo non li può seguire dentro (muro invisibile sul portone, solo per lui), poi si toglie
            GameObject block = exitBlockers != null && exitBlockers.Length > 0 ? exitBlockers[0] : null;
            if (block != null) block.SetActive(true);
            frontDoor.locked = false;
            frontDoor.Open(1);
            StartCoroutine(Actor(second).WalkTo(hallInside.position + Vector3.right * 0.6f, Gait.Walk, 20f));
            yield return Actor(first).WalkTo(hallInside.position, Gait.Walk, 20f);
            for (float t = 0f; t < 6f && Flat(second.transform.position, hallInside.position) > 1.2f; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.3f);
            frontDoor.Close();
            HorrorAudio.PlayAt(ProceduralAudio.DoorShut(), frontDoor.transform.position, 0.6f, 1f, 25f);
            frontDoor.locked = true;
            if (block != null) block.SetActive(false);   // la porta è chiusa a chiave: il muro non serve più (torna quando sei dentro)
            StartCoroutine(GoUpstairs(second, 0.9f));
            yield return GoUpstairs(first, 0f);
        }

        /// <summary>Compare di sopra, dietro le scale (non lo si vede comparire), scende dal cancelletto e va in un punto.</summary>
        IEnumerator ComeDown(CharacterMotor m, Vector3 to, Gait gait = Gait.Walk)
        {
            Warp(m, upstairsHidden != null ? upstairsHidden.position : upstairs.position);
            yield return null;
            yield return Actor(m).WalkTo(upstairs.position, gait, 15f);
            OpenStairGate();
            yield return Actor(m).WalkTo(stairsBottom.position, gait, 15f);
            yield return Actor(m).WalkTo(to, gait, 15f);
            CloseStairGate();
        }

        /// <summary>Sale le scale (il cancelletto si apre e si richiude) e sparisce di sopra, dietro le scale.</summary>
        IEnumerator GoUpstairs(CharacterMotor m, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            yield return Actor(m).WalkTo(stairsBottom.position, Gait.Walk, 15f);
            OpenStairGate();
            yield return Actor(m).WalkTo(upstairs.position, Gait.Walk, 15f);
            CloseStairGate();
            if (upstairsHidden != null) yield return Actor(m).WalkTo(upstairsHidden.position, Gait.Walk, 8f);
            Warp(m, bedroom.position);
        }

        /// <summary>Apre le due ante del cancello verso la strada (l'anta destra è girata: si apre col verso opposto).</summary>
        void OpenGate()
        {
            if (gateLeft != null) { gateLeft.locked = false; gateLeft.Open(1); }
            if (gateRight != null) { gateRight.locked = false; gateRight.Open(-1); }
        }

        int gateUsers;
        void OpenStairGate()
        {
            gateUsers++;
            stairGate.locked = false;
            stairGate.Open(1);
        }

        void CloseStairGate()
        {
            gateUsers = Mathf.Max(0, gateUsers - 1);
            if (gateUsers > 0) return;
            stairGate.Close();
            stairGate.locked = true;
        }

        static void Warp(CharacterMotor m, Vector3 p)
        {
            if (m.Agent != null && m.Agent.enabled) m.Agent.Warp(p);
            else m.transform.position = p;
            m.MoveTo(p, false);
        }

        /// <summary>Litigano mentre salgono: battute sopra la testa, che si sentono appena.</summary>
        IEnumerator Bicker()
        {
            string script = Dialogues.Script("cap2.litigio",
                "giustino>marilu|Ancora quella chiesa, Marilù?\n" +
                "marilu>giustino|Non qui. Di sopra.\n" +
                "giustino>marilu|Ogni volta la stessa storia.");
            foreach (string raw in script.Split('\n'))
            {
                string line = raw.Trim();
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                string id = line.Substring(0, bar), text = line.Substring(bar + 1);
                int gt = id.IndexOf('>');
                string look = null;
                if (gt > 0) { look = id.Substring(gt + 1).Trim(); id = id.Substring(0, gt).Trim(); }
                var sp = NpcSpeaker.Find(id);
                NpcSpeaker.NextLookAt = look;
                DialogueSystem.Bark(Speakers.Find(id), text, sp != null ? sp.EyePoint : (Vector3?)null, true);
                NpcSpeaker.NextLookAt = null;
                yield return new WaitForSeconds(MessaTalk.Wait(id, text, 1f + text.Length * 0.05f));
            }
        }

        /// <summary>Ogni tanto, dalla finestra di sopra, le voci dei genitori che litigano (non si capisce cosa dicono).</summary>
        IEnumerator Mumbles()
        {
            int v = 0;
            while (mumbling)
            {
                yield return new WaitForSeconds(Random.Range(5f, 11f));
                if (!mumbling) yield break;
                Vector3 at = upstairsWindow != null ? upstairsWindow.position : transform.position;
                HorrorAudio.PlayAt(HomeSounds.Mumble(v), at, 0.75f, 1f, 30f);
                v++;
                if (Random.value < 0.4f)
                {
                    yield return new WaitForSeconds(Random.Range(0.4f, 1.2f));
                    HorrorAudio.PlayAt(HomeSounds.Mumble(v), at, 0.75f, 1f, 30f);
                    v++;
                }
            }
        }

        IEnumerator Knock()
        {
            var g = jeff != null ? Gest(jeff) : null;
            while (knocking)
            {
                if (g != null && doorCenter != null) g.Knock(doorCenter.position + (jeff.transform.position - doorCenter.position).normalized * 0.05f, 0.9f);
                yield return new WaitForSeconds(0.12f);
                AudioClip c = knockClips != null && knockClips.Length > 0 && (HomeSounds.Instance == null || HomeSounds.Instance.knocks == null || HomeSounds.Instance.knocks.Length == 0) ? knockClips[Random.Range(0, knockClips.Length)] : HomeSounds.Knock();
                HorrorAudio.PlayAt(c, frontDoor.transform.position + Vector3.up * 1.4f, 1f, Random.Range(0.92f, 1.05f), 30f);
                yield return new WaitForSeconds(Random.Range(1.4f, 2.1f));
            }
        }

        /// <summary>Il cielo si chiude: sole, cielo, luce e nebbia verso il temporale ('to' 0 sereno, 1 temporale).</summary>
        IEnumerator Storm(float to, float seconds)
        {
            float from = storm;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { storm = Mathf.Lerp(from, to, t); ApplySky(); yield return null; }
            storm = to;
            ApplySky();
        }

        void ApplySky()
        {
            float s = storm;
            CloudDome.Storm = s;                                               // le nuvole: più fitte e grigie
            if (sun != null)
            {
                sun.intensity = Mathf.Lerp(sunBase, sunBase * 0.4f, s);
                sun.color = Color.Lerp(sunColorBase, new Color(0.7f, 0.73f, 0.78f), s);
            }
            if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", Mathf.Lerp(skyExposureBase, skyExposureBase * 0.6f, s));
            if (sky != null && sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", Color.Lerp(skyTintBase, new Color(0.46f, 0.48f, 0.5f), s));
            if (sky != null && sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", Mathf.Lerp(0.045f, 0.01f, s)); // il sole dietro le nuvole
            RenderSettings.ambientIntensity = Mathf.Lerp(ambientBase, ambientBase * 0.7f, s);
            RenderSettings.fogColor = Color.Lerp(fogColorBase, new Color(0.55f, 0.57f, 0.6f), s);
            RenderSettings.fogDensity = Mathf.Lerp(fogBase, Mathf.Max(fogBase, 0.0012f), s * s);
        }

        /// <summary>
        /// 'count' fulmini a distanza di 'minGap'-'maxGap' secondi: un lampo bianco (due o tre guizzi di luce dal cielo,
        /// il cielo che si illumina) e il tuono che arriva dopo un secondo o due.
        /// </summary>
        IEnumerator Lightning(int count, float minGap, float maxGap)
        {
            if (lightning == null)
            {
                lightning = new GameObject("Lampo").AddComponent<Light>();
                lightning.type = LightType.Directional;
                lightning.color = new Color(0.85f, 0.9f, 1f);
                lightning.shadows = LightShadows.None;
                lightning.transform.rotation = Quaternion.Euler(50f, 160f, 0f);
                lightning.enabled = false;
            }
            for (int i = 0; i < count && !paralyzed; i++)
            {
                yield return new WaitForSeconds(Random.Range(minGap, maxGap));
                if (paralyzed) yield break;
                float exposure = sky != null && sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : 1f;
                int flickers = Random.Range(2, 4);
                for (int f = 0; f < flickers; f++)
                {
                    lightning.intensity = Random.Range(2.2f, 3.5f);
                    lightning.enabled = true;
                    if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", exposure * 3f);
                    yield return new WaitForSeconds(Random.Range(0.04f, 0.09f));
                    lightning.enabled = false;
                    if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", exposure);
                    yield return new WaitForSeconds(Random.Range(0.05f, 0.14f));
                }
                yield return new WaitForSeconds(Random.Range(0.8f, 2f));
                HorrorAudio.Play2D(HomeSounds.Thunder(Random.Range(0, 3)), Random.Range(0.45f, 0.75f));
            }
        }

        /// <summary>Comincia la pioggia leggera (gocce attorno al figliolo e il suo fruscio).</summary>
        IEnumerator RainIn(float delay, float seconds)
        {
            yield return new WaitForSeconds(delay);
            MakeRain();
            rain.Play();
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { rainLevel = t; yield return null; }
            rainLevel = 1f;
            float nextThunder = Time.time + Random.Range(12f, 20f);
            while (true)
            {
                if (Time.time > nextThunder && !paralyzed)
                {
                    nextThunder = Time.time + Random.Range(14f, 24f);
                    HorrorAudio.Play2D(HomeSounds.Thunder(Random.Range(1, 3)), 0.4f);
                }
                yield return null;
            }
        }

        /// <summary>
        /// La pioggia attorno al figliolo: uno strato vicino fitto (gocce sottili e allungate, un po' inclinate dal vento)
        /// che a terra fa gli spruzzi, e uno strato lontano più rado che riempie la vista fino al grano.
        /// </summary>
        void MakeRain()
        {
            if (rainFx != null || rainMaterial == null) return;
            var go = new GameObject("Pioggia");
            go.transform.SetParent(transform, false);
            // la casa: le gocce che ci entrano spariscono (sotto il tetto non piove)
            var roof = new GameObject("Sotto il tetto (niente pioggia)");
            roof.transform.SetParent(transform, false);
            roof.layer = 2;
            roof.transform.position = new Vector3((house.x + house.z) * 0.5f, 3.4f, (house.y + house.w) * 0.5f);
            var box = roof.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(house.z - house.x + 0.8f, 7f, house.w - house.y + 0.8f);   // tetto compreso (sporge)
            rainFx = RainLayer(go.transform, "Pioggia vicina", 26f, 1600f, true, box);
            RainLayer(go.transform, "Pioggia lontana", 80f, 2200f, false, box);
            rainFx.Play(true);
        }

        ParticleSystem RainLayer(Transform parent, string name, float size, float rate, bool splashes, Collider noRain)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.3f;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.008f, 0.016f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSizeZ = 0.01f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.77f, 0.85f, 0.18f), new Color(0.8f, 0.84f, 0.9f, 0.34f));
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.6f, -1.1f);       // il vento le piega un po'
            vel.y = new ParticleSystem.MinMaxCurve(-13f, -11f);
            vel.z = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size, 0.1f, size);
            if (noRain != null)
            {
                var trig = ps.trigger;
                trig.enabled = true;
                trig.AddCollider(noRain);
                trig.enter = ParticleSystemOverlapAction.Kill;
                trig.inside = ParticleSystemOverlapAction.Kill;
                trig.outside = ParticleSystemOverlapAction.Ignore;
                trig.exit = ParticleSystemOverlapAction.Ignore;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 1.2f;
            r.sharedMaterial = rainMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (splashes)
            {
                var col = ps.collision;
                col.enabled = true;
                col.type = ParticleSystemCollisionType.World;
                col.quality = ParticleSystemCollisionQuality.Medium;
                col.lifetimeLoss = 1f;
                col.bounce = 0f;
                // lo spruzzo: tre goccioline che saltano su e ricadono
                var sgo = new GameObject("Spruzzi");
                sgo.transform.SetParent(go.transform, false);
                var sp = sgo.AddComponent<ParticleSystem>();
                sp.Stop();
                var sm = sp.main;
                sm.loop = false;
                sm.playOnAwake = false;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.045f);
                sm.startColor = new Color(0.82f, 0.86f, 0.92f, 0.45f);
                sm.gravityModifier = 1.2f;
                sm.simulationSpace = ParticleSystemSimulationSpace.World;
                sm.maxParticles = 3000;
                var sem = sp.emission;
                sem.rateOverTime = 0f;
                sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 2, 4) });
                var ssh = sp.shape;
                ssh.shapeType = ParticleSystemShapeType.Hemisphere;
                ssh.radius = 0.03f;
                ssh.rotation = new Vector3(-90f, 0f, 0f);
                var sr = sgo.GetComponent<ParticleSystemRenderer>();
                sr.sharedMaterial = splashMaterial != null ? splashMaterial : rainMaterial;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                var sub = ps.subEmitters;
                sub.enabled = true;
                sub.AddSubEmitter(sp, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
            }
            return ps;
        }

        // ------------------------------------------------------------------ la paura

        void MakeFearEffects()
        {
            var go = new GameObject("La paura del figliolo (post-processing)");
            go.transform.SetParent(transform, false);
            fearVolume = go.AddComponent<Volume>();
            fearVolume.isGlobal = true;
            fearVolume.priority = 40f;
            fearVolume.weight = 0f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            fearVolume.sharedProfile = profile;
            fearBlur = profile.Add<DepthOfField>(true);
            fearBlur.mode.Override(DepthOfFieldMode.Gaussian);
            fearBlur.gaussianStart.Override(0.4f);
            fearBlur.gaussianEnd.Override(4f);
            fearBlur.gaussianMaxRadius.Override(1.2f);
            fearVignette = profile.Add<Vignette>(true);
            fearVignette.color.Override(Color.black);
            fearVignette.intensity.Override(0.4f);
            fearVignette.smoothness.Override(0.9f);
            heart = HorrorAudio.CreateLoop(transform, heartbeatClip != null ? heartbeatClip : HomeSounds.Heartbeat(), 0f, false);
        }

        /// <summary>
        /// La musica quando il papà prende il revolver: parte bassissima e cresce (volume e tensione) fino allo sparo,
        /// dove si interrompe di colpo (lo fa Shoot).
        /// </summary>
        IEnumerator TensionMusic()
        {
            tension = HorrorAudio.CreateLoop(transform, HomeSounds.Tension(), 0f, false);
            tension.loop = false;
            tension.Play();
            float t = 0f;
            while (tension != null && tension.isPlaying)
            {
                t += Time.deltaTime;
                tension.volume = Mathf.Lerp(0.04f, 0.85f, Mathf.Clamp01(t / 35f)) * GameSettings.Music;
                yield return null;
            }
        }

        /// <summary>
        /// Ogni fotogramma: se il figliolo vede la pistola in mano al papà la paura sale (il cuore batte più forte e più
        /// veloce, la vista si offusca un po'); agli spari la vista si offusca a metà e la visuale trema.
        /// </summary>
        void UpdateFear()
        {
            if (fpc == null || fpc.cam == null) return;
            Transform cam = fpc.cam.transform;
            if (gunHand != null && revolver != null)
            {
                Vector3 to = revolver.position - cam.position;
                bool seen = to.magnitude < 14f && Vector3.Dot(cam.forward, to.normalized) > 0.75f &&
                            !Physics.Linecast(cam.position, revolver.position, ~((1 << 2) | (1 << 6) | (1 << 7)), QueryTriggerInteraction.Ignore);
                if (seen) gunSeen = true;
                if (gunSeen) fear = Mathf.MoveTowards(fear, 1f, Time.deltaTime / 14f);
            }
            shotBlur = Mathf.MoveTowards(shotBlur, 0.5f, Time.deltaTime * 0.25f) * (shotBlur > 0f ? 1f : 0f);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.5f);
            float blur = Mathf.Max(0.35f * fear, shotBlur > 0f ? Mathf.Max(0.5f, shotBlur) : 0f);
            if (fearVolume != null)
            {
                fearVolume.weight = blur;
                fearBlur.gaussianMaxRadius.value = 0.6f + 1.2f * blur;
                float beat = heart != null && heart.isPlaying && heart.clip != null ? Mathf.Exp(-(heart.time % heart.clip.length) * 7f) : 0f;
                fearVignette.intensity.value = 0.3f + 0.15f * fear + 0.06f * beat * fear;
            }
            if (heart != null)
            {
                float f = Mathf.Max(fear, paralyzed ? 1f : 0f);
                heart.volume = (f > 0.01f ? 0.15f + 0.65f * f : 0f) * GameSettings.Effects;
                heart.pitch = 1f + 0.55f * f;
                if (f > 0.01f && !heart.isPlaying) heart.Play();
            }
        }

        /// <summary>
        /// Dopo il primo sparo: il fischio nelle orecchie (forte, poi sfuma in una decina di secondi) e il respiro
        /// affannato del figliolo, che resta fino alla fine.
        /// </summary>
        IEnumerator AfterShots()
        {
            var ring = HorrorAudio.CreateLoop(transform, HomeSounds.Ringing(), 0f, false);
            ring.bypassListenerEffects = true;
            ring.Play();
            AudioSource breath = null;
            AudioClip b = HomeSounds.Breathing();
            if (b != null) { breath = HorrorAudio.CreateLoop(transform, b, 0f, false); breath.bypassListenerEffects = true; }
            for (float t = 0f; t < 11f; t += Time.deltaTime)
            {
                ring.volume = Mathf.Clamp01(1f - t / 11f) * 0.22f * GameSettings.Effects;
                if (breath != null)
                {
                    if (t > 1.2f && !breath.isPlaying) breath.Play();
                    breath.volume = Mathf.Clamp01((t - 1.2f) / 2f) * 0.7f * GameSettings.Effects;
                }
                yield return null;
            }
            ring.Stop();
        }

        void Shake()
        {
            if (shake <= 0.001f || fpc == null || fpc.cam == null) return;
            float k = shake * shake;
            float t = Time.time * 38f;
            fpc.cam.transform.localRotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 9f * k, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 9f * k, (Mathf.PerlinNoise(t, t) - 0.5f) * 5f * k);
        }

        // ------------------------------------------------------------------ la pistola

        void Aim(CharacterMotor target)
        {
            var sp = target.GetComponent<NpcSpeaker>();
            gunAim = sp != null ? sp.EyePoint + Vector3.down * 0.25f : target.transform.position + Vector3.up * 1.3f;
            var g = Gest(giustino);
            if (g != null) g.AimAt(gunAim);
        }

        void Shoot(CharacterMotor target, int shot)
        {
            Vector3 tip = revolver != null ? revolver.position + revolver.forward * 0.18f : giustino.transform.position + Vector3.up * 1.4f;
            HorrorAudio.PlayAt(HomeSounds.Gunshot(), tip, 1f, Random.Range(0.96f, 1.03f), 60f);
            var flash = new GameObject("Lampo dello sparo").AddComponent<Light>();
            flash.transform.position = tip;
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.8f, 0.5f);
            flash.range = 7f;
            flash.intensity = 6f;
            Destroy(flash.gameObject, 0.06f);
            MessaFx.Dust(tip, new Color(0.8f, 0.8f, 0.8f, 0.4f), 8, 0.5f, 0.14f, 1.4f);
            // le scintille dalla canna
            Vector3 fwd = revolver != null ? revolver.forward : giustino.transform.forward;
            MessaFx.Bits(tip, new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f), 14, 0.6f, 0.9f, 0.018f, 0.35f, fwd * 5f);
            Vector3 chest = target.transform.position + Vector3.up * 1.25f;
            Vector3 away = (target.transform.position - giustino.transform.position); away.y = 0f; away.Normalize();
            if (bloodMaterial != null)
            {
                // schizzi potenti: dietro la vittima (sul muro e sulla porta), in avanti, in alto, e giù a terra
                BloodFx.Spray(bloodMaterial, chest, away + Vector3.up * 0.15f, 70, 4.5f, 40f, 1.2f);
                BloodFx.Spray(bloodMaterial, chest, away + Vector3.up * 0.6f, 35, 3f, 70f);
                BloodFx.Spray(bloodMaterial, chest, -away + Vector3.up * 0.3f, 15, 1.5f, 60f);
                BloodFx.Spray(bloodMaterial, chest, Vector3.down, 25, 1.4f, 70f, 1.4f);
            }
            if (tension != null && tension.isPlaying) tension.Stop();     // la musica si interrompe di colpo
            shotBlur = 1f;
            shake = 1f;
            if (!shotsFired) { shotsFired = true; StartCoroutine(AfterShots()); }
            if (shot == 1) StartCoroutine(Fall(target, away));
        }

        /// <summary>Cade all'indietro (lontano da chi spara) e resta a terra, con la pozza di sangue.</summary>
        IEnumerator Fall(CharacterMotor m, Vector3 away)
        {
            var sp = m.GetComponent<NpcSpeaker>();
            if (sp != null) sp.holdLook = null;
            if (m.Agent != null) m.Agent.enabled = false;
            // si ferma tutto quello che muove il corpo (camminare, guardare, gesti, animazione): resta a terra
            foreach (var mb in m.GetComponentsInChildren<MonoBehaviour>()) if (mb != null && !(mb is ProceduralBodyAnimator)) mb.enabled = false;
            var anim = m.GetComponentInChildren<ProceduralBodyAnimator>();
            yield return new WaitForSeconds(0.15f);
            if (anim != null) anim.enabled = false;
            Transform t = m.transform;
            Vector3 axis = Vector3.Cross(Vector3.up, away);
            Quaternion from = t.rotation;
            Vector3 pivot = t.position;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
            {
                float e = k * k;
                t.rotation = Quaternion.AngleAxis(e * 86f, axis) * from;
                t.position = pivot + Vector3.up * (e * 0.12f);
                yield return null;
            }
            t.rotation = Quaternion.AngleAxis(86f, axis) * from;
            HorrorAudio.PlayAt(HomeSounds.BodyFall(), pivot, 0.8f);
            if (bloodMaterial != null) BloodFx.Pool(bloodMaterial, pivot + away * 0.6f + Vector3.up * 0.5f, 1.1f);
        }

        /// <summary>Il figliolo non si può più muovere (né alzare): resta a guardare il papà.</summary>
        void Paralyze()
        {
            paralyzed = true;
            if (fpc != null) { fpc.inputLocked = true; fpc.canStandUp = false; }
            HorrorAudio.Play2D(HomeSounds.Heartbeat(), 0.5f);
        }

        void LateUpdate()
        {
            Shake();
            // il revolver nella mano del papà (puntato, se sta mirando)
            if (gunHand != null && revolver != null)
            {
                Vector3 hand = gunHand.position;
                if (gunAim.HasValue)
                {
                    Vector3 d = (gunAim.Value - hand).normalized;
                    revolver.SetPositionAndRotation(hand + d * 0.06f, Quaternion.LookRotation(d, Vector3.up));
                }
                else revolver.SetPositionAndRotation(hand + Vector3.down * 0.05f, Quaternion.LookRotation(Vector3.down, giustino.transform.forward));
            }
            // paralizzato: lo sguardo va da solo sul papà
            if (paralyzed && fpc != null && giustino != null)
            {
                Vector3 eye = fpc.cam.transform.position;
                Vector3 d = giustino.transform.position + Vector3.up * 1.5f - eye;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                fpc.SetLook(Mathf.LerpAngle(fpc.Yaw, yaw, Time.deltaTime * 2.5f), Mathf.LerpAngle(fpc.Pitch, pitch, Time.deltaTime * 2.5f));
            }
        }

        // ------------------------------------------------------------------ ambiente

        void Update()
        {
            if (player == null) return;
            bool isIn = IsInside(player.position);
            inside = Mathf.MoveTowards(inside, isIn ? 1f : 0f, Time.deltaTime * 1.5f);
            float k = Mathf.Lerp(1f, indoors, inside);
            float calm = 1f - storm * 0.8f;                                     // col temporale gli insetti tacciono
            if (wind != null) wind.volume = windVolume * (1f + storm * 0.8f) * k * GameSettings.Effects;
            if (insects != null) insects.volume = insectsVolume * calm * k * GameSettings.Effects;
            // la pioggia: dentro casa ovattata (bassa e cupa); se il portone è aperto entra forte
            doorOpenSmooth = Mathf.MoveTowards(doorOpenSmooth, frontDoor != null && frontDoor.IsOpen ? 1f : 0f, Time.deltaTime * 2f);
            float through = Mathf.Lerp(1f - inside, 1f, doorOpenSmooth * inside + (1f - inside));
            if (rain != null)
            {
                // a porta chiusa si sente lo stesso, un po' più piano e attutita (il tetto e i vetri)
                // in casa +20% (a porta chiusa e a porta aperta)
                rain.volume = 0.45f * rainLevel * Mathf.Lerp(0.55f, 1f, through) * (1f + 0.2f * inside) * GameSettings.Effects;
                if (rainFilter == null) rainFilter = rain.gameObject.AddComponent<AudioLowPassFilter>();
                rainFilter.cutoffFrequency = Mathf.Lerp(2200f, 22000f, through * through);
            }
            if (rainFx != null) rainFx.transform.parent.position = player.position + Vector3.up * 11f;
            UpdateFear();
        }

        // ------------------------------------------------------------------ battute

        /// <summary>Una battuta coi sottotitoli (dall'editor dei dialoghi, chiave 'key'), senza aspettare.</summary>
        void Say(string key, Speaker who, string text)
        {
            var l = Dialogues.Pick(key);
            string id = l != null ? l.speaker : who.id;
            Speaker sp = l != null ? Speakers.Find(l.speaker) : who;
            var head = NpcSpeaker.Find(id);
            Vector3? at = head != null ? head.EyePoint : (Vector3?)null;
            bool overhead = Dialogues.Get(key)?.kind == SceneKind.Secondario;
            NpcSpeaker.NextLookAt = l != null && !string.IsNullOrWhiteSpace(l.lookAt) ? l.lookAt : null;
            DialogueSystem.Bark(sp, l != null ? l.text : text, at, overhead);
            NpcSpeaker.NextLookAt = null;
        }

        /// <summary>Una battuta coi sottotitoli, aspettando che finisca (il tempo di leggerla).</summary>
        IEnumerator Line(string key, Speaker who, string text)
        {
            var l = Dialogues.Pick(key);
            Say(key, who, text);
            string said = l != null ? l.text : text;
            yield return new WaitForSeconds(MessaTalk.Wait(l != null ? l.speaker : who.id, said, 0.35f + said.Length * 0.042f));
        }

        /// <summary>Un dialogo di più battute ("id&gt;chi|testo" per riga), coi sottotitoli, una dopo l'altra.</summary>
        IEnumerator Script(string key, string fallback)
        {
            string script = Dialogues.Script(key, fallback);
            foreach (string raw in script.Split('\n'))
            {
                string line = raw.Trim();
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                string id = line.Substring(0, bar), text = line.Substring(bar + 1), look = null;
                int gt = id.IndexOf('>');
                if (gt > 0) { look = id.Substring(gt + 1).Trim(); id = id.Substring(0, gt).Trim(); }
                var sp = NpcSpeaker.Find(id);
                NpcSpeaker.NextLookAt = look;
                DialogueSystem.Bark(Speakers.Find(id), text, sp != null ? sp.EyePoint : (Vector3?)null, false);
                NpcSpeaker.NextLookAt = null;
                yield return new WaitForSeconds(MessaTalk.Wait(id, text, 0.35f + text.Length * 0.042f));   // botta e risposta: pause brevi
            }
        }

        static void HoldLook(CharacterMotor m, CharacterMotor other)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            if (sp == null) return;
            var o = other != null ? other.GetComponent<NpcSpeaker>() : null;
            sp.holdLook = o != null ? o.LookPoint : null;
            sp.holdBrow = 0f;
        }

        void HoldLookPlayer(CharacterMotor m)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            if (sp != null && fpc != null) sp.holdLook = fpc.cam.transform;
        }

        static void SetArms(CharacterMotor m, int style)
        {
            var anim = m.GetComponentInChildren<ProceduralBodyAnimator>();
            if (anim != null) anim.idleStyle = style;
        }

        void LookAt(Vector3 p)
        {
            if (fpc == null) return;
            Vector3 d = p - fpc.cam.transform.position;
            fpc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        static string T(string group, string id, string fallback) => Dialogues.Text("cap2." + group, id, fallback);
        static void Hint(string id, string fallback, float seconds) => TutorialHint.Show(T("aiuti", "titolo", "Casa"), T("aiuti", id, fallback), seconds);
        static void Objective(string s) => StoryDirector.Objective = s;

        // ------------------------------------------------------------------ schermo

        void OnGUI()
        {
            // prima il nero, poi il titolo sopra (nello stesso OnGUI conta l'ordine in cui si disegna)
            GUI.depth = -60;
            if (fade > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            float h = Screen.height;
            if (titleAlpha > 0.001f)
            {
                var big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h * 0.065f), alignment = TextAnchor.MiddleCenter, font = pixelFont };
                var small = new GUIStyle(big) { fontSize = Mathf.RoundToInt(h * 0.03f) };
                GUI.color = new Color(1f, 0.97f, 0.9f, titleAlpha);
                GUI.Label(new Rect(0f, h * 0.36f, Screen.width, h * 0.12f), chapterTitle, big);
                GUI.color = new Color(0.85f, 0.82f, 0.75f, titleAlpha);
                GUI.Label(new Rect(0f, h * 0.48f, Screen.width, h * 0.07f), chapterSubtitle, small);
                GUI.color = Color.white;
            }
            if (!string.IsNullOrEmpty(endTitle))
            {
                var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h * 0.05f), alignment = TextAnchor.MiddleCenter };
                if (UiStyle.Hand != null) st.font = UiStyle.Hand;
                GUI.Label(new Rect(0f, 0f, Screen.width, h), endTitle, st);
            }
        }
    }
}
