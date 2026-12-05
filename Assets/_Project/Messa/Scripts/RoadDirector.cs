using System.Collections;
using System.Collections.Generic;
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
    /// Capitolo 4 – La strada. Tutta una cutscene, seduti al posto del passeggero (ci si può guardare intorno, tranne nei
    /// momenti in cui la regia ti gira la testa). Passo per passo (la trama è nel documento "Trama – Family Time"):
    ///  1. nero: il motore che tossisce e si spegne, la spia della benzina; il titolo. Dentro la macchina, ferma in mezzo
    ///     alla nebbia, i fari accesi, la pioggia sul tetto. Il papà gira la chiave: niente. Batte sul volante;
    ///  2. lo scricchiolio: sagome che attraversano i fari, unghie sul tetto, una creatura salta sul cofano e ti guarda,
    ///     un'altra si attacca al tuo finestrino;
    ///  3. il papà comincia a perdere la testa (parte la musica che cresce fino al clic) e tira fuori il revolver. Ti fa guardare lui, ti parla, punta, non ci riesce, riprova, arma il cane:
    ///     clic. Il tamburo è vuoto (i sei colpi sono finiti tra il capitolo 2 e il 3). Clic, clic;
    ///  4. lascia cadere il revolver, si prende la testa tra le mani e la scuote piano, ti chiede scusa;
    ///  5. l'elicottero, il faro dal cielo, i camion: i militari bruciano le creature col lanciafiamme, sparano alle
    ///     altre. Il fuoco tutto intorno alla macchina. La musica della salvezza;
    ///  6. i militari arrivano alla macchina. Uno apre la portiera del papà: "Grazie…". Ti guarda. La musica si
    ///     interrompe. "Mi dispiace." Spara al papà; poi gira il fucile verso di te, piano. Lo sparo: nero;
    ///  7. nel nero, attutito: la pioggia, la radio dei militari, l'ordine. Bruciano la macchina. Poi il silenzio, e
    ///     "Grazie per aver giocato." "La storia continuerà."
    /// Le battute sono nel file Dialoghi/Capitolo 4 - La strada.txt (chiavi cap4.*).
    /// </summary>
    [DefaultExecutionOrder(250)]                       // LateUpdate dopo l'animazione del corpo: il revolver segue la mano di questo fotogramma
    public class RoadDirector : MonoBehaviour
    {
        public const int Chapter = 4;

        [Header("Personaggi")]
        public CharacterMotor giustino;
        [Tooltip("0 = quello della portiera del papà, 1 = quello al finestrino del figliolo (torcia), 2 = davanti alla macchina, 3 e 4 = i lanciafiamme")]
        public SoldierGear[] soldiers = new SoldierGear[0];
        [Tooltip("Dove va ognuno dei militari quando arriva (stesso ordine)")]
        public Transform[] soldierPosts = new Transform[0];
        [Tooltip("Dove vanno vicino alla macchina, alla fine (stesso ordine)")]
        public Transform[] soldierCarPosts = new Transform[0];

        [Header("La macchina")]
        public CarRig car;
        public Seat kidSeat;
        public Transform dadSeat;
        public Light[] headlights = new Light[0];
        public Transform ignition, wheelLeft, wheelRight, wheelTop;
        public Transform hoodPoint, roofPoint, kidWindowOut, dadLap, floorPoint;

        [Header("Cose")]
        public Transform revolver;
        public Creature creatureTemplate;
        public Material bloodMaterial, flameMaterial, smokeMaterial, beamMaterial;
        public RainFx rain;

        [Header("I militari")]
        public Transform truckFront, truckBack;
        public Transform truckFrontStop, truckBackStop;
        public Light helicopterLight;
        public Transform helicopterPath0, helicopterPath1;
        [Tooltip("L'ingombro della macchina per chi cammina fuori (si accende quando il papà è seduto)")]
        public Behaviour carObstacle;

        [Header("Tempi")]
        public float calmSeconds = 12f;

        FirstPersonController fpc;
        Transform player, cam;
        AudioSource rainOut, rainRoof, creak, heart, breath, ringing, music, dreadLoop, heli;
        AudioLowPassFilter rainOutFilter, earFilter;
        float fade = 1f, titleAlpha, endAlpha1, endAlpha2, lidOverlay, shake, fear, blinkAt = -10f, fireGlow;
        string chapterTitle = "CAPITOLO 4", chapterSubtitle = "La strada", thanks = "Grazie per aver giocato.", continues = "La storia continuerà.";
        Font pixelFont;
        Transform gunHand;
        Vector3? gunAim;
        bool handsOnWheel = true, rightHandBusy, leftHandBusy, doorOpen, hugging, dadDead, over;
        float tension;                                    // quanto è forte la musica della tensione (0-1, oltre 1 il culmine)
        bool tensionCut;
        float turn;                                       // quanto il papà si gira col busto verso il figliolo (col revolver)
        readonly List<Creature> creatures = new List<Creature>();
        readonly List<FireFx> fires = new List<FireFx>();
        readonly List<Vector4> screenBlood = new List<Vector4>();   // x, y, size, rotazione (in proporzione allo schermo)
        Volume fearVolume;
        Vignette fearVignette;
        Texture2D lidTex;

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
        static NpcActor Actor(CharacterMotor m) => m.GetComponent<NpcActor>();
        static Gestures Gest(CharacterMotor m) => m.GetComponentInChildren<Gestures>();
        static CharacterMotor Motor(SoldierGear s) => s != null ? s.GetComponent<CharacterMotor>() : null;
        ProceduralBodyAnimator dadAnim;
        BodyRig dadRig;

        void Awake()
        {
            FireFx.FlameMat = flameMaterial;
            FireFx.SmokeMat = smokeMaterial;
        }

        void Start()
        {
            SaveGame.ChapterStarted(Chapter);
            chapterTitle = T("titoli", "capitolo", chapterTitle);
            chapterSubtitle = T("titoli", "sottotitolo", chapterSubtitle);
            thanks = T("titoli", "grazie", thanks);
            continues = T("titoli", "continua", continues);
            StoryDirector.Objective = "";
            fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) { player = fpc.transform; cam = fpc.cam.transform; fpc.inputLocked = true; fpc.canStandUp = false; }
            pixelFont = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            dadAnim = giustino.GetComponentInChildren<ProceduralBodyAnimator>();
            dadRig = giustino.GetComponentInChildren<BodyRig>();
            if (dadAnim != null) dadAnim.idleStyle = 0;
            if (revolver != null) revolver.gameObject.SetActive(false);
            if (creatureTemplate != null) creatureTemplate.gameObject.SetActive(false);
            foreach (var s in soldiers) if (s != null) s.gameObject.SetActive(false);
            if (helicopterLight != null) helicopterLight.gameObject.SetActive(false);
            foreach (var h in headlights) if (h != null) h.enabled = false;

            // la pioggia: fuori (si sente attutita, di più con la portiera aperta) e sul tetto della macchina
            rainOut = HorrorAudio.CreateLoop(transform, StationSounds.Rain(), 0f, false);
            rainOut.Play();
            rainOutFilter = rainOut.gameObject.AddComponent<AudioLowPassFilter>();
            rainOutFilter.cutoffFrequency = 1200f;
            rainRoof = HorrorAudio.CreateLoop(transform, RoadSounds.RainOnRoof(), 0f, false);
            rainRoof.Play();
            MakeFearEffects();
            StartCoroutine(Main());
        }

        // ------------------------------------------------------------------ la storia

        IEnumerator Main()
        {
            yield return null;
            yield return null;
            // al loro posto: il papà al volante, il figliolo seduto accanto (succede nel nero)
            // dritto sul sedile (l'agente all'inizio lo poggia sulla NavMesh: lo spegniamo e lo rimettiamo al suo posto)
            if (giustino.Agent != null && giustino.Agent.enabled) giustino.Agent.enabled = false;
            giustino.transform.SetPositionAndRotation(dadSeat.position, dadSeat.rotation);
            giustino.SitDown(dadSeat.position, dadSeat.rotation, 0.53f);
            if (fpc != null && kidSeat != null) fpc.SitOn(kidSeat);

            // --- 1. nero: il motore che muore, la spia; il titolo
            fade = 1f;
            HorrorAudio.Play2D(RoadSounds.EngineDies(), 0.9f);
            yield return new WaitForSeconds(2.6f);
            HorrorAudio.Play2D(RoadSounds.FuelChime(), 0.5f);
            yield return new WaitForSeconds(2.4f);
            var intro = HorrorAudio.CreateLoop(transform, RoadSounds.ChapterIntro(), 0.7f * GameSettings.Music, false);
            intro.loop = false;
            intro.Play();
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                titleAlpha = Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((6f - t) / 1.2f);
                if (SkipKey()) break;
                yield return null;
            }
            titleAlpha = 0f;
            for (float t = 0f; t < 1f && intro.volume > 0f; t += Time.deltaTime) { intro.volume = Mathf.Lerp(0.7f, 0f, t) * GameSettings.Music; yield return null; }
            intro.Stop();
            foreach (var h in headlights) if (h != null) h.enabled = true;
            LookAt(hoodPoint.position + Vector3.right * 6f + Vector3.up * 0.4f);
            if (fpc != null) fpc.inputLocked = false;                                   // ci si può guardare intorno da subito
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 3f) { fade = t; yield return null; }
            fade = 0f;

            // il papà gira la chiave: il motorino gira a vuoto
            yield return new WaitForSeconds(1.2f);
            for (int k = 0; k < 2; k++)
            {
                rightHandBusy = true;
                var g = Gest(giustino);
                if (g != null) g.Reach(ignition.position, 2.6f);
                yield return new WaitForSeconds(0.4f);
                HorrorAudio.PlayAt(RoadSounds.Crank(), hoodPoint.position, 0.8f, k == 0 ? 1f : 0.93f, 12f);
                foreach (var h in headlights) if (h != null) h.intensity *= 0.6f;          // i fari calano mentre gira
                yield return new WaitForSeconds(2.2f);
                foreach (var h in headlights) if (h != null) h.intensity /= 0.6f;
                rightHandBusy = false;
                if (k == 0) yield return Line("cap4.dai", Speakers.Giustino, "Dai... dai, ti prego...");
                yield return new WaitForSeconds(0.6f);
            }
            // batte sul volante
            {
                rightHandBusy = true;
                var g = Gest(giustino);
                if (g != null) g.Knock(wheelTop.position, 1.1f);
                for (int k = 0; k < 3; k++) { yield return new WaitForSeconds(0.32f); HorrorAudio.PlayAt(ProceduralAudio.Thud(), wheelTop.position, 0.5f, 1.4f, 6f); }
                Say("cap4.maledizione", Speakers.Giustino, "Maledizione!");
                yield return new WaitForSeconds(0.8f);
                rightHandBusy = false;
            }
            // poi niente: il papà respira, guarda avanti. Ci si può guardare intorno
            HoldLookAt(giustino, hoodPoint);
            if (fpc != null) fpc.inputLocked = false;
            yield return new WaitForSeconds(calmSeconds);

            // --- 2. le creature
            creak = HorrorAudio.CreateLoop(transform, StationSounds.Creak(), 0f, false);
            creak.Play();
            StartCoroutine(Fade(creak, 0.45f, 6f));
            HoldLook(giustino, null);
            // sagome che attraversano i fari, lontane nella nebbia
            for (int i = 0; i < 3; i++)
            {
                float x = Random.Range(10f, 18f), z = Random.Range(5f, 9f) * (i % 2 == 0 ? 1f : -1f);
                var c = Spawn(new Vector3(x, 0f, z));
                c.speed = Random.Range(5f, 7f);
                c.RunTo(new Vector3(x + Random.Range(-2f, 2f), 0f, -z));
                yield return new WaitForSeconds(Random.Range(1.2f, 2.4f));
            }
            Say("cap4.cosa", Speakers.Giustino, "Cos'era...?");
            yield return new WaitForSeconds(2f);
            // le unghie sul tetto
            fear = 0.3f;
            for (int k = 0; k < 3; k++) { HorrorAudio.PlayAt(RoadSounds.Claws(), roofPoint.position, 0.8f, Random.Range(0.9f, 1.1f), 8f); yield return new WaitForSeconds(Random.Range(0.9f, 1.6f)); }
            HoldLookAt(giustino, roofPoint);
            yield return new WaitForSeconds(1.5f);
            // una salta sul cofano e ti guarda dal parabrezza
            {
                var c = Spawn(hoodPoint.position + new Vector3(4f, -hoodPoint.position.y, 2.5f));
                yield return Leap(c, hoodPoint.position, Quaternion.LookRotation(Vector3.left), 0.45f);
                HorrorAudio.PlayAt(RoadSounds.HoodThump(), hoodPoint.position, 1f, 1f, 15f);
                HorrorAudio.PlayAt(StationSounds.Screech(1), hoodPoint.position, 0.9f, 1f, 20f);
                shake = 0.5f;
                fear = 0.55f;
                if (fpc != null) fpc.inputLocked = true;
                for (float t = 0f; t < 0.5f; t += Time.deltaTime) { LookAtSmooth(hoodPoint.position + Vector3.up * 0.2f, 9f); yield return null; }
                HoldLookAt(giustino, c.transform);
                for (float t = 0f; t < 2.6f; t += Time.deltaTime)
                {
                    c.transform.localRotation = Quaternion.LookRotation(Vector3.left) * Quaternion.Euler(-12f + Mathf.Sin(t * 9f) * 3f, Mathf.Sin(t * 2.3f) * 10f, 0f);
                    LookAtSmooth(c.transform.position + Vector3.up * 0.2f, 4f);
                    yield return null;
                }
                if (fpc != null) fpc.inputLocked = false;
                yield return Leap(c, c.transform.position + new Vector3(3f, -c.transform.position.y, -4f), c.transform.rotation, 0.5f);
                c.Wander(c.transform.position);
            }
            yield return new WaitForSeconds(1.2f);
            // un'altra al tuo finestrino
            {
                HorrorAudio.PlayAt(RoadSounds.Claws(), kidWindowOut.position, 0.9f, 1.2f, 8f);
                yield return new WaitForSeconds(0.8f);
                var c = Spawn(kidWindowOut.position + new Vector3(-1f, -kidWindowOut.position.y, -3f));
                yield return Leap(c, kidWindowOut.position, Quaternion.LookRotation(Vector3.forward) * Quaternion.Euler(-70f, 0f, 0f), 0.4f);
                HorrorAudio.PlayAt(RoadSounds.HoodThump(), kidWindowOut.position, 0.7f, 1.5f, 10f);
                HorrorAudio.PlayAt(StationSounds.Screech(2), kidWindowOut.position, 0.9f, 1.15f, 20f);
                shake = 0.6f;
                fear = 0.7f;
                for (float t = 0f; t < 2.2f; t += Time.deltaTime)
                {
                    c.transform.position = kidWindowOut.position + Vector3.up * Mathf.Sin(t * 13f) * 0.015f;
                    if (Random.value < 0.03f) HorrorAudio.PlayAt(RoadSounds.Claws(), kidWindowOut.position, 0.6f, 1.3f, 6f);
                    yield return null;
                }
                yield return Leap(c, c.transform.position + new Vector3(1f, -c.transform.position.y, -3.5f), Quaternion.LookRotation(Vector3.back), 0.4f);
                c.Wander(c.transform.position);
            }
            yield return new WaitForSeconds(2.5f);

            // --- 3. il revolver
            HoldLook(giustino, null);
            // comincia a perdere la testa: parte la musica, che cresce fino al clic
            music = HorrorAudio.CreateLoop(transform, RoadSounds.Tension(), 0f, false);
            music.loop = false;
            music.time = Mathf.Min(8f, music.clip.length * 0.2f);          // l'inizio del pezzo è quasi muto
            music.Play();
            tension = 0.35f;
            StartCoroutine(TensionMusic());
            yield return Line("cap4.non_guardare", Speakers.Giustino, "Non guardare fuori. Non guardare.");
            yield return new WaitForSeconds(1.5f);
            // lo tira fuori, piano, e lo tiene in grembo
            leftHandBusy = true;                                                         // il revolver nella mano sinistra
            rightHandBusy = true;                                                        // e la destra lascia il volante
            if (revolver != null) revolver.gameObject.SetActive(true);
            gunHand = dadRig != null ? dadRig.Joint(BodyPart.HandL) : null;
            gunAim = dadLap.position;
            tension = 0.5f;
            yield return new WaitForSeconds(2.5f);
            // ti fa guardare lui
            if (fpc != null) fpc.inputLocked = true;
            HoldLookPlayer(giustino);
            Transform dadEyes = Eyes(giustino);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { LookAtSmooth(dadEyes.position, 5f); yield return null; }
            StartCoroutine(KeepLooking(dadEyes, () => !hugging && gunHand != null));
            tension = 0.65f;
            yield return Script("cap4.discorso",
                "giustino>figliolo|Figliolo... guardami. Guarda me.\n" +
                "giustino>figliolo|Li hai visti, cosa fanno. Al ragazzo del negozio...\n" +
                "giustino>figliolo|Non lo lascerò fare a te. Non a te.\n" +
                "giustino>figliolo|La mamma aveva ragione. Aveva ragione, e io l'ho...\n" +
                "giustino>figliolo|Chiudi gli occhi, figliolo. Chiudi gli occhi.");
            fear = 0.8f;
            tension = 0.8f;
            // la prima volta: punta, trema, non ci riesce
            yield return AimAtKid(2.8f, 3.5f);
            yield return Line("cap4.non_ci_riesco", Speakers.Giustino, "Non ci riesco... Dio, non ci riesco...");
            gunAim = dadLap.position;
            yield return new WaitForSeconds(2.2f);
            // la seconda: arma il cane
            tension = 0.92f;
            Say("cap4.perdonami", Speakers.Giustino, "Perdonami.");
            yield return AimAtKid(1.6f, 2.2f);
            HorrorAudio.PlayAt(RoadSounds.Cock(), revolver.position, 0.8f, 1f, 5f);
            fear = 1f;
            tension = 1.15f;                                                            // il culmine
            yield return AimAtKid(0f, 3.2f);
            // clic. La musica si interrompe di colpo
            HorrorAudio.PlayAt(RoadSounds.DryFire(), revolver.position, 1f, 1f, 6f);
            tensionCut = true;
            if (music != null) { music.Stop(); music.volume = 0f; }
            blinkAt = Time.time;
            shake = 0.35f;
            yield return AimAtKid(0f, 1.8f);
            for (int k = 0; k < 2; k++)
            {
                HorrorAudio.PlayAt(RoadSounds.DryFire(), revolver.position, 1f, 1.04f, 6f);
                yield return AimAtKid(0f, 0.45f);
            }
            Say("cap4.vuoto", Speakers.Giustino, "No... no, no...");
            yield return AimAtKid(0f, 1.2f);

            // --- 4. lo lascia cadere; le mani sulla testa, le scuse
            gunHand = null;
            gunAim = null;
            StartCoroutine(DropGun());
            fear = 0.75f;
            yield return new WaitForSeconds(0.9f);
            // si prende la testa tra le mani e la scuote piano: no... no...
            hugging = true;
            StartCoroutine(HeadNo());
            StartCoroutine(HugView());
            yield return Script("cap4.scusa",
                "giustino|Scusami... scusami, figliolo...\n" +
                "giustino|Ho fatto tutto sbagliato. Tutto.\n" +
                "giustino|Ti voglio bene. Ti voglio tanto bene.");
            creak.volume *= 0.6f;
            yield return new WaitForSeconds(1.5f);

            // --- 5. arrivano i militari
            heli = HorrorAudio.CreateLoop(helicopterLight != null ? helicopterLight.transform : transform, RoadSounds.Helicopter(), 0f, true, 400f);
            heli.minDistance = 30f;
            heli.Play();
            StartCoroutine(Fade(heli, 0.9f, 7f));
            yield return new WaitForSeconds(3f);
            hugging = false;
            HoldLookAt(giustino, hoodPoint);
            Say("cap4.senti", Speakers.Giustino, "Senti...?");
            if (helicopterLight != null) { helicopterLight.gameObject.SetActive(true); StartCoroutine(Searchlight()); }
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { LookAtSmooth(hoodPoint.position + new Vector3(8f, 6f, 0f), 2.5f); yield return null; }
            if (fpc != null) fpc.inputLocked = false;
            if (carObstacle != null) carObstacle.enabled = true;
            StartCoroutine(DriveIn(truckFront, truckFrontStop, 7f));
            StartCoroutine(DriveIn(truckBack, truckBackStop, 8f));
            yield return new WaitForSeconds(1.5f);
            music = HorrorAudio.CreateLoop(transform, RoadSounds.Rescue(), 0.8f * GameSettings.Music, false);
            music.loop = false;
            music.Play();
            yield return new WaitForSeconds(5.8f);
            // scendono; le creature escono dalla nebbia e gli corrono contro
            for (int i = 0; i < soldiers.Length; i++)
            {
                if (soldiers[i] == null) continue;
                soldiers[i].gameObject.SetActive(true);
                if (i < soldierPosts.Length && soldierPosts[i] != null) StartCoroutine(Actor(Motor(soldiers[i])).WalkTo(soldierPosts[i].position, Gait.Jog, 12f));
                yield return new WaitForSeconds(0.25f);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(7f, 12f);
                var c = Spawn(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                var target = soldiers[Random.Range(0, soldiers.Length)];
                c.speed = Random.Range(5f, 7.5f);
                if (target != null) c.RunTo(target.transform.position);
            }
            Say("cap4.soldati", Speakers.Giustino, "Sono i soldati... sono i soldati! Siamo salvi, figliolo! Siamo salvi!");
            fear = 0.4f;
            yield return new WaitForSeconds(1.6f);
            // il fuoco
            for (int i = 3; i < soldiers.Length; i++) if (soldiers[i] != null) StartCoroutine(Flamer(soldiers[i], 10f, i));
            for (int i = 0; i < 3 && i < soldiers.Length; i++) if (soldiers[i] != null) StartCoroutine(Rifleman(soldiers[i], 10f));
            yield return new WaitForSeconds(11f);
            foreach (var c in creatures) if (c != null && c.gameObject.activeInHierarchy && c.Current != Creature.State.Dead) Burn(c);
            if (creak != null) StartCoroutine(Fade(creak, 0f, 3f));
            yield return new WaitForSeconds(3f);

            // --- 6. vengono alla macchina
            for (int i = 0; i < soldiers.Length; i++)
            {
                if (soldiers[i] == null) continue;
                soldiers[i].Lower();
                if (i < soldierCarPosts.Length && soldierCarPosts[i] != null) StartCoroutine(WalkAndFace(soldiers[i], soldierCarPosts[i]));
            }
            var executioner = soldiers[0];
            var torch = soldiers.Length > 1 ? soldiers[1] : null;
            yield return new WaitForSeconds(4.5f);
            // quello al tuo finestrino ti punta la torcia in faccia
            if (torch != null) torch.Aim(cam.position);
            HoldLookAt(Motor(torch), cam);
            fear = 0.55f;
            yield return new WaitForSeconds(2.5f);
            // apre la portiera del papà
            HorrorAudio.PlayAt(RoadSounds.CarDoor(), car.transform.position + Vector3.forward * 0.9f, 0.8f, 1f, 15f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { car.ApriPortiera(0, t); yield return null; }
            car.ApriPortiera(0, 1f);
            doorOpen = true;
            // fa un passo indietro (la portiera aperta, lui un po' più in là: si vede tutto, non entra nella macchina)
            StartCoroutine(StepBack(Motor(executioner), 0.75f, 0.9f));
            HoldLookAt(giustino, Eyes(Motor(executioner)));
            yield return Line("cap4.grazie", Speakers.Giustino, "Grazie... grazie. Dio vi benedica...");
            // ti guarda
            if (fpc != null) fpc.inputLocked = true;
            HoldLookAt(Motor(executioner), cam);
            for (float t = 0f; t < 2.6f; t += Time.deltaTime) { LookAtSmooth(Eyes(Motor(executioner)).position, 2.5f); yield return null; }
            // la musica si interrompe
            if (music != null) music.Stop();
            yield return new WaitForSeconds(1.6f);
            yield return Line("cap4.mi_dispiace", Speakers.Military, "Mi dispiace.");
            Say("cap4.cosa_fate", Speakers.Giustino, "Cosa...");
            executioner.Aim(Eyes(giustino).position);
            yield return new WaitForSeconds(0.55f);
            RifleShot(executioner);
            DadDies();
            HoldLook(Motor(executioner), null);
            // il ronzio nelle orecchie dopo lo sparo al papà (lo stesso del capitolo 2): forte, poi un po' meno, e resta
            ringing = HorrorAudio.CreateLoop(transform, HomeSounds.Ringing(), 0.6f * GameSettings.Effects, false);
            ringing.bypassListenerEffects = true;
            ringing.Play();
            dreadLoop = HorrorAudio.CreateLoop(transform, RoadSounds.Dread(), 0f, false);
            dreadLoop.Play();
            StartCoroutine(Fade(dreadLoop, 0.6f * GameSettings.Music, 3f));
            fear = 1f;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { LookAtSmooth(Eyes(giustino).position + Vector3.down * 0.25f, 4f); yield return null; }
            Say("cap4.papa", Speakers.Figliolo, "Papà...");
            // il fucile si gira verso di te, piano
            Vector3 from = Eyes(giustino).position, to = cam.position;
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / 3.2f);
                executioner.Aim(Vector3.Lerp(from, to, e));
                LookAtSmooth(Vector3.Lerp(Eyes(giustino).position, executioner.muzzle != null ? executioner.muzzle.position : Eyes(Motor(executioner)).position, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 2f)), 3f);
                if (ringing != null) ringing.volume = Mathf.Lerp(0.6f, 0.3f, t / 3.2f) * GameSettings.Effects;
                yield return null;
            }
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                executioner.Aim(cam.position);
                LookAtSmooth(executioner.muzzle != null ? executioner.muzzle.position : Eyes(Motor(executioner)).position, 3f);
                yield return null;
            }
            // lo sparo: nero, e niente più (anche il ronzio si interrompe di botto)
            if (ringing != null) { ringing.Stop(); ringing = null; }
            fade = 1f;
            over = true;
            AudioListener.volume = 0f;
            yield return new WaitForSeconds(3.5f);

            // --- 7. nel nero: attutito, lontano
            AudioListener.volume = 1f;
            foreach (var src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (src != rainOut && src != rainRoof && src.isPlaying && src.clip != RoadSounds.Fire() && src.clip != RoadSounds.Truck()) src.Stop();
            earFilter = cam.gameObject.AddComponent<AudioLowPassFilter>();
            earFilter.cutoffFrequency = 650f;
            rainRoof.volume = 0f;
            rainOut.volume = 0f;
            StartCoroutine(Fade(rainOut, 0.5f * GameSettings.Effects, 4f));
            yield return new WaitForSeconds(3f);
            HorrorAudio.Play2D(RoadSounds.Radio(), 0.4f);
            yield return new WaitForSeconds(1.4f);
            yield return Script("cap4.radio",
                "militare|Falco due. Settore sette, veicolo civile.\n" +
                "militare|Due civili. Neutralizzati.\n" +
                "militare|Ricevuto, Falco due. Procedete come da ordini. Bruciate tutto.\n" +
                "militare|Ricevuto.");
            HorrorAudio.Play2D(RoadSounds.Radio(), 0.35f);
            yield return new WaitForSeconds(2f);
            // il lanciafiamme sulla macchina: una luce arancione attraverso le palpebre, il fuoco che cresce
            var roar = HorrorAudio.CreateLoop(transform, RoadSounds.Flamethrower(), 0f, false);
            roar.Play();
            var burn = HorrorAudio.CreateLoop(transform, RoadSounds.Fire(), 0f, false);
            burn.Play();
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                roar.volume = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((3.2f - t) / 0.5f) * 0.7f * GameSettings.Effects;
                burn.volume = Mathf.Clamp01(t / 3f) * 0.8f * GameSettings.Effects;
                fireGlow = Mathf.Clamp01(t / 2f) * (0.7f + 0.3f * Mathf.PerlinNoise(t * 6f, 0.4f));
                yield return null;
            }
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                float k = 1f - t / 5f;
                burn.volume = 0.8f * k * GameSettings.Effects;
                rainOut.volume = 0.5f * k * GameSettings.Effects;
                fireGlow = k * (0.7f + 0.3f * Mathf.PerlinNoise(t * 6f, 0.4f));
                yield return null;
            }
            fireGlow = 0f;
            AudioListener.volume = 0f;
            yield return new WaitForSeconds(2.5f);
            SaveGame.ChapterFinished(Chapter);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { endAlpha1 = t / 1.5f; yield return null; }
            yield return new WaitForSeconds(3f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { endAlpha2 = t / 1.5f; yield return null; }
            yield return new WaitForSeconds(4f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { endAlpha1 = endAlpha2 = 1f - t / 1.5f; yield return null; }
            AudioListener.volume = 1f;
            SaveGame.BackToMenu();
        }

        // ------------------------------------------------------------------ pezzi della storia

        /// <summary>Il papà punta il revolver alla testa del figliolo: ci arriva in 'raise' secondi e ci resta 'hold', tremando.</summary>
        IEnumerator AimAtKid(float raise, float hold)
        {
            Vector3 head = cam.position;
            Vector3 start = gunAim ?? dadLap.position;
            for (float t = 0f; t < raise + hold; t += Time.deltaTime)
            {
                float e = raise > 0f ? Mathf.SmoothStep(0f, 1f, t / raise) : 1f;
                float tremble = 0.03f + 0.02f * fear;
                Vector3 jitter = new Vector3(Mathf.PerlinNoise(Time.time * 7f, 1f) - 0.5f, Mathf.PerlinNoise(2f, Time.time * 7f) - 0.5f, Mathf.PerlinNoise(Time.time * 6f, 5f) - 0.5f) * 2f * tremble;
                gunAim = Vector3.Lerp(start, head + jitter, e);
                yield return null;
            }
        }

        /// <summary>Tiene lo sguardo del figliolo su un punto (finché 'until' è vero) senza scatti.</summary>
        IEnumerator KeepLooking(Transform at, System.Func<bool> until)
        {
            while (until()) { if (fpc != null && fpc.inputLocked) LookAtSmooth(at.position, 3f); yield return null; }
        }

        /// <summary>Mentre si scusa il figliolo lo guarda (la regia tiene lo sguardo sulla sua faccia).</summary>
        IEnumerator HugView()
        {
            Transform eyes = Eyes(giustino);
            while (hugging)
            {
                if (fpc != null && fpc.inputLocked) LookAtSmooth(eyes.position + Vector3.down * 0.1f, 2f);
                yield return null;
            }
        }

        /// <summary>
        /// La testa che fa no, piano piano: lo sguardo del papà segue un punto davanti e un po' in basso che va da una
        /// parte all'altra (la testa lo insegue con calma).
        /// </summary>
        IEnumerator HeadNo()
        {
            var target = new GameObject("Il papà scuote la testa (dove guarda)").transform;
            HoldLookAt(giustino, target);
            Transform eyes = Eyes(giustino);
            for (float t = 0f; hugging; t += Time.deltaTime)
            {
                Vector3 fwd = giustino.transform.forward, right = giustino.transform.right;
                float side = Mathf.Sin(t * 2f * Mathf.PI / 2.6f);                     // un no ogni due secondi e mezzo
                target.position = eyes.position + fwd * 0.9f + right * side * 0.45f + Vector3.down * 0.45f;
                yield return null;
            }
            Destroy(target.gameObject);
        }

        /// <summary>La musica della tensione: segue 'tension' (la alza la regia passo per passo) fino al clic.</summary>
        IEnumerator TensionMusic()
        {
            while (music != null && !tensionCut)
            {
                if (!music.isPlaying)
                {
                    // il pezzo è finito prima del clic: si ricomincia dalla parte più forte
                    music.time = Mathf.Max(0f, music.clip.length - 8f);
                    music.Play();
                }
                float to = Mathf.Clamp01(tension) * 0.95f * GameSettings.Music;
                music.volume = Mathf.MoveTowards(music.volume, to, Time.deltaTime * 0.25f);
                music.pitch = 1f + Mathf.Max(0f, tension - 1f) * 0.25f;            // al culmine sale di un filo
                yield return null;
            }
        }

        /// <summary>Il revolver gli scivola di mano e cade sul tappetino.</summary>
        IEnumerator DropGun()
        {
            if (revolver == null) yield break;
            Vector3 p0 = revolver.position;
            Quaternion r0 = revolver.rotation;
            Quaternion r1 = Quaternion.Euler(0f, Random.Range(0f, 360f), 90f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                revolver.SetPositionAndRotation(Vector3.Lerp(p0, floorPoint.position, t * t), Quaternion.Slerp(r0, r1, t));
                yield return null;
            }
            revolver.SetPositionAndRotation(floorPoint.position, r1);
            HorrorAudio.PlayAt(ProceduralAudio.Thud(), floorPoint.position, 0.6f, 1.6f, 5f);
            leftHandBusy = false;
            rightHandBusy = false;
        }

        /// <summary>Una creatura salta in un punto (con un arco), e lì resta girata così.</summary>
        IEnumerator Leap(Creature c, Vector3 to, Quaternion facing, float seconds)
        {
            var agent = c.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            c.Stand();
            Vector3 from = c.transform.position;
            Quaternion r0 = c.transform.rotation;
            HorrorAudio.PlayAt(StationSounds.Screech(Random.Range(0, 3)), from, 0.6f, 1.1f, 20f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                c.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.8f;
                c.transform.rotation = Quaternion.Slerp(r0, facing, t);
                yield return null;
            }
            c.transform.SetPositionAndRotation(to, facing);
        }

        /// <summary>Il camion arriva dalla nebbia e si ferma (frena negli ultimi metri); il motore resta acceso.</summary>
        IEnumerator DriveIn(Transform truck, Transform stop, float seconds)
        {
            if (truck == null || stop == null) yield break;
            truck.gameObject.SetActive(true);
            var engine = HorrorAudio.CreateLoop(truck, RoadSounds.Truck(), 0.9f * GameSettings.Effects, true, 80f);
            engine.minDistance = 4f;
            engine.Play();
            Vector3 p0 = truck.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float e = 1f - (1f - t) * (1f - t) * (1f - t);
                truck.position = Vector3.Lerp(p0, stop.position, e);
                engine.pitch = Mathf.Lerp(1.3f, 0.9f, e);
                yield return null;
            }
            truck.position = stop.position;
            HorrorAudio.PlayAt(HomeSounds.HandBrake(), stop.position, 0.6f, 0.7f, 40f);
        }

        /// <summary>Il faro dell'elicottero: sopra la nebbia, si sposta piano da un punto all'altro e spazza il terreno.</summary>
        IEnumerator Searchlight()
        {
            Transform h = helicopterLight.transform;
            for (float t = 0f; helicopterLight != null; t += Time.deltaTime)
            {
                float u = Mathf.PingPong(t / 24f, 1f);
                h.position = Vector3.Lerp(helicopterPath0.position, helicopterPath1.position, Mathf.SmoothStep(0f, 1f, u));
                Vector3 look = new Vector3(Mathf.Sin(t * 0.4f) * 10f, 0f, Mathf.Cos(t * 0.33f) * 8f);
                h.rotation = Quaternion.Slerp(h.rotation, Quaternion.LookRotation(look - h.position), Time.deltaTime * 0.8f);
                if (heli != null) heli.transform.position = h.position;
                yield return null;
            }
        }

        /// <summary>Un lanciafiamme: spazza il terreno davanti a sé, incendia dove arriva il getto e brucia le creature.</summary>
        IEnumerator Flamer(SoldierGear s, float seconds, int seed)
        {
            yield return new WaitForSeconds(Random.Range(0f, 0.8f));
            Vector3 fwd = (Vector3.zero - s.transform.position); fwd.y = 0f; fwd.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            float nextFire = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                // un arco largo davanti a sé, mai sulla macchina
                float sweep = Mathf.Sin(t * 0.9f + seed) * 0.9f;
                Vector3 target = s.transform.position + (fwd * 6f + side * sweep * 6f);
                if (Flat(target, Vector3.zero) < 3.2f) target = s.transform.position + side * Mathf.Sign(sweep) * 6f;
                // punta verso la creatura viva più vicina davanti, se c'è
                var prey = Nearest(s.transform.position, 9f);
                if (prey != null && Flat(prey.transform.position, Vector3.zero) > 2.8f) target = Vector3.Lerp(target, prey.transform.position, 0.7f);
                s.Aim(target + Vector3.up * 0.2f);
                bool firing = t > 0.6f && (t % 3.2f) < 2.4f;
                if (s.Jet != null) s.Jet.Emit(firing);
                if (firing && Time.time > nextFire && s.muzzle != null)
                {
                    nextFire = Time.time + 0.22f;
                    Vector3 a = s.muzzle.position, dir = s.muzzle.forward;
                    float reach = Random.Range(4f, 8.5f);
                    Vector3 hit = a + dir * reach; hit.y = 0f;
                    if (fires.Count < 28 && Flat(hit, Vector3.zero) > 3f) fires.Add(FireFx.Spawn(hit, Random.Range(0.6f, 1.3f), Random.Range(18f, 30f)));
                    foreach (var c in creatures)
                    {
                        if (c == null || !c.gameObject.activeInHierarchy || c.Current == Creature.State.Burning || c.Current == Creature.State.Dead) continue;
                        Vector3 p = c.transform.position;
                        float along = Vector3.Dot(p - a, dir);
                        if (along < 0f || along > 9.5f) continue;
                        if (Vector3.Distance(p, a + dir * along) < 1.6f) Burn(c);
                    }
                }
                yield return null;
            }
            if (s.Jet != null) s.Jet.Emit(false);
            s.Lower();
        }

        /// <summary>Un fucile: mira la creatura più vicina e spara, ogni tanto.</summary>
        IEnumerator Rifleman(SoldierGear s, float seconds)
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 1.5f));
            for (float t = 0f; t < seconds;)
            {
                var prey = Nearest(s.transform.position, 22f);
                if (prey == null) { s.Lower(); yield return new WaitForSeconds(0.5f); t += 0.5f; continue; }
                for (float a = 0f; a < 0.7f; a += Time.deltaTime) { s.Aim(prey.transform.position + Vector3.up * 0.2f); yield return null; }
                t += 0.7f;
                if (prey != null && prey.Current != Creature.State.Dead && prey.Current != Creature.State.Burning)
                {
                    RifleShot(s);
                    prey.Die();
                    HorrorAudio.PlayAt(StationSounds.Screech(Random.Range(0, 3)), prey.transform.position, 0.8f, 0.85f, 25f);
                }
                float w = Random.Range(1.2f, 2.4f);
                yield return new WaitForSeconds(w);
                t += w;
            }
            s.Lower();
        }

        /// <summary>Indietreggia di qualche passo senza girarsi (guardando la macchina).</summary>
        IEnumerator StepBack(CharacterMotor m, float distance, float seconds)
        {
            if (m == null) yield break;
            Vector3 back = -m.transform.forward; back.y = 0f; back.Normalize();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Vector3 step = back * (distance / seconds) * Time.deltaTime;
                if (m.Agent != null && m.Agent.enabled) m.Agent.Move(step); else m.transform.position += step;
                m.MoveTo(m.transform.position, false);
                yield return null;
            }
        }

        IEnumerator WalkAndFace(SoldierGear s, Transform post)
        {
            var m = Motor(s);
            yield return Actor(m).WalkTo(post.position, Gait.Walk, 15f);
            yield return Actor(m).FaceTowards(post.position + post.forward, 0.4f);
        }

        Creature Nearest(Vector3 from, float range)
        {
            Creature best = null;
            float bd = range;
            foreach (var c in creatures)
            {
                if (c == null || !c.gameObject.activeInHierarchy || c.Current == Creature.State.Burning || c.Current == Creature.State.Dead) continue;
                float d = Flat(c.transform.position, from);
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        void Burn(Creature c)
        {
            c.Burn();
            FireFx.Spawn(c.transform.position, 0.45f, 4f, c.transform);
        }

        void RifleShot(SoldierGear s)
        {
            Vector3 tip = s.muzzle != null ? s.muzzle.position : s.transform.position + Vector3.up * 1.4f;
            HorrorAudio.PlayAt(RoadSounds.Rifle(), tip, 1f, Random.Range(0.96f, 1.04f), 120f);
            var flash = new GameObject("Lampo dello sparo").AddComponent<Light>();
            flash.transform.position = tip;
            flash.color = new Color(1f, 0.8f, 0.5f);
            flash.range = 9f;
            flash.intensity = 8f;
            Destroy(flash.gameObject, 0.06f);
            Vector3 fwd = s.muzzle != null ? s.muzzle.forward : s.transform.forward;
            MessaFx.Bits(tip, new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f), 14, 0.6f, 0.9f, 0.018f, 0.35f, fwd * 6f);
            MessaFx.Dust(tip, new Color(0.8f, 0.8f, 0.8f, 0.4f), 6, 0.5f, 0.14f, 1.4f);
            if (Flat(tip, player.position) < 4f) { shake = 1f; blinkAt = Time.time; }
        }

        /// <summary>Il papà colpito: si accascia sul volante, verso la portiera; il sangue schizza verso di te.</summary>
        void DadDies()
        {
            Vector3 head = Eyes(giustino).position;
            if (bloodMaterial != null)
            {
                BloodFx.Spray(bloodMaterial, head, (Vector3.back + Vector3.up * 0.15f).normalized, 70, 2.5f, 45f, 0.6f);
                BloodFx.Spray(bloodMaterial, head, Vector3.up, 20, 1.2f, 60f, 0.5f);
            }
            // qualche goccia anche sulla faccia del figliolo (sullo schermo)
            for (int i = 0; i < 9; i++)
                screenBlood.Add(new Vector4(Random.Range(0.05f, 0.65f), Random.Range(0.15f, 0.85f), Random.Range(0.04f, 0.16f), Random.Range(0f, 360f)));
            handsOnWheel = false;
            dadDead = true;
            HoldLook(giustino, null);
            foreach (var mb in giustino.GetComponentsInChildren<MonoBehaviour>())
                if (mb != null && !(mb is ProceduralBodyAnimator) && !(mb is CharacterMotor)) mb.enabled = false;
            StartCoroutine(Slump());
        }

        IEnumerator Slump()
        {
            var model = giustino.transform.Find("Modello");
            if (model == null) yield break;
            yield return new WaitForSeconds(0.05f);
            if (dadAnim != null) dadAnim.enabled = false;
            Quaternion r0 = model.localRotation;
            Vector3 p0 = model.localPosition;
            // in avanti sul volante e di lato, verso la portiera aperta
            Quaternion r1 = r0 * Quaternion.Euler(28f, 0f, 22f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                float e = t * t;
                model.localRotation = Quaternion.Slerp(r0, r1, e);
                model.localPosition = p0 + new Vector3(-0.1f, -0.06f, 0.05f) * e;
                yield return null;
            }
            HorrorAudio.PlayAt(ProceduralAudio.Thud(), wheelTop.position, 0.6f, 0.8f, 6f);
        }

        Creature Spawn(Vector3 at)
        {
            var c = Instantiate(creatureTemplate, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            c.gameObject.SetActive(true);
            creatures.Add(c);
            return c;
        }

        static Transform Eyes(CharacterMotor m)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            return sp != null && sp.LookPoint != null ? sp.LookPoint : m.transform;
        }

        Vector3 Chest(CharacterMotor m)
        {
            var rig = m.GetComponentInChildren<BodyRig>();
            var c = rig != null ? rig.Joint(BodyPart.Chest) : null;
            return c != null ? c.position : m.transform.position + Vector3.up * 1.2f;
        }

        IEnumerator Fade(AudioSource s, float to, float seconds)
        {
            if (s == null) yield break;
            float from = s.volume;
            for (float t = 0f; t < 1f && s != null; t += Time.deltaTime / seconds) { s.volume = Mathf.Lerp(from, to * GameSettings.Effects, t); yield return null; }
        }

        static bool SkipKey()
        {
#if ENABLE_INPUT_SYSTEM
            return UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        // ------------------------------------------------------------------ ogni fotogramma

        void Update()
        {
            if (player == null) return;
            if (over) return;
            // la pioggia: da dentro si sente il tetto; con la portiera aperta entra quella di fuori
            float open = doorOpen ? 1f : 0f;
            if (fade < 0.99f || doorOpen)
            {
                rainRoof.volume = Mathf.MoveTowards(rainRoof.volume, 0.55f * (1f - 0.4f * open) * GameSettings.Effects, Time.deltaTime);
                rainOut.volume = Mathf.MoveTowards(rainOut.volume, Mathf.Lerp(0.25f, 0.6f, open) * GameSettings.Effects, Time.deltaTime);
                rainOutFilter.cutoffFrequency = Mathf.Lerp(rainOutFilter.cutoffFrequency, doorOpen ? 9000f : 1200f, Time.deltaTime * 2f);
            }
            // le mani del papà sul volante (quando non le usa)
            if (dadAnim != null && dadAnim.enabled && handsOnWheel && !hugging)
            {
                Vector3 fwd = giustino.transform.forward;
                if (!leftHandBusy) dadAnim.SetExternalHandIK(-1, wheelLeft.position, Vector3.down + giustino.transform.right * -0.6f - fwd * 0.3f, 1f);
                if (!rightHandBusy) dadAnim.SetExternalHandIK(1, wheelRight.position, Vector3.down + giustino.transform.right * 0.6f - fwd * 0.3f, 1f);
            }
            // col revolver in mano si gira sul sedile verso il figliolo (così il braccio non gli entra nel petto)
            turn = Mathf.MoveTowards(turn, gunHand != null && !dadDead ? 1f : 0f, Time.deltaTime * 0.8f);
            if (!dadDead)
            {
                var body = giustino.transform.Find("Modello");
                if (body != null) body.localRotation = Quaternion.Euler(0f, 38f * Mathf.SmoothStep(0f, 1f, turn), 0f);
            }
            // il revolver nella mano sinistra: il braccio attraversa il petto, la canna verso il punto (a una spanna dalla faccia del figliolo)
            if (dadAnim != null && dadAnim.enabled && gunHand != null && gunAim.HasValue && dadRig != null)
            {
                Transform chest = dadRig.Joint(BodyPart.Chest);
                if (chest != null)
                {
                    var body = giustino.transform.Find("Modello");
                    Vector3 r = body != null ? body.right : giustino.transform.right;
                    Vector3 shoulder = chest.position - r * 0.17f + Vector3.up * 0.12f;
                    Vector3 d = (gunAim.Value - shoulder).normalized;
                    Vector3 wrist = shoulder + d * 0.4f;
                    Quaternion palm = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(0f, 0f, 90f);
                    dadAnim.SetExternalHandIK(-1, wrist, -r + Vector3.down * 0.7f, 1f, palm);
                }
            }
            // le scuse: le mani sulla testa (ai lati, sopra le orecchie), i gomiti in fuori
            if (dadAnim != null && dadAnim.enabled && hugging && dadRig != null)
            {
                Transform head = dadRig.Joint(BodyPart.Head);
                if (head != null)
                {
                    Vector3 r = giustino.transform.right, f = giustino.transform.forward;
                    Vector3 top = head.position + Vector3.up * 0.12f;
                    dadAnim.SetExternalHandIK(1, top + r * 0.13f - f * 0.02f, r * 1f + Vector3.down * 0.3f + f * 0.3f, 1f);
                    dadAnim.SetExternalHandIK(-1, top - r * 0.13f - f * 0.02f, -r * 1f + Vector3.down * 0.3f + f * 0.3f, 1f);
                }
            }
            else if (dadAnim != null && dadAnim.enabled && !dadDead)
            {
                var model = giustino.transform.Find("Modello");
                if (model != null) model.localPosition = Vector3.Lerp(model.localPosition, Vector3.zero, Time.deltaTime * 2f);
            }
            UpdateFear();
        }

        void LateUpdate()
        {
            if (shake > 0.001f && fpc != null && fpc.cam != null)
            {
                float k = shake * shake, t = Time.time * 38f;
                fpc.cam.transform.localRotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 8f * k, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 8f * k, (Mathf.PerlinNoise(t, t) - 0.5f) * 4f * k);
            }
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.6f);
            if (gunHand != null && revolver != null && revolver.gameObject.activeInHierarchy)
            {
                if (gunAim.HasValue)
                {
                    // il calcio dentro la mano: il centro della mano (dei suoi pezzi, comunque sia girata), e il
                    // revolver puntato; il calcio del revolver sta 5 cm sotto e 2 dietro il suo perno
                    Vector3 palm = HandCenter();
                    Vector3 d = (gunAim.Value - palm).normalized;
                    Quaternion rot = Quaternion.LookRotation(d, Vector3.up);
                    revolver.SetPositionAndRotation(palm + rot * new Vector3(0f, 0.05f, 0.02f), rot);
                }
            }
        }

        Renderer[] handParts;

        /// <summary>Il centro della mano che tiene il revolver (la media dei centri dei suoi pezzi).</summary>
        Vector3 HandCenter()
        {
            if (handParts == null || handParts.Length == 0) handParts = gunHand.GetComponentsInChildren<Renderer>();
            if (handParts.Length == 0) return gunHand.position;
            Vector3 c = Vector3.zero;
            int n = 0;
            foreach (var r in handParts) if (r != null && !r.transform.IsChildOf(revolver)) { c += r.bounds.center; n++; }
            return n > 0 ? c / n : gunHand.position;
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
            fearVignette = profile.Add<Vignette>(true);
            fearVignette.color.Override(Color.black);
            fearVignette.intensity.Override(0.35f);
            fearVignette.smoothness.Override(0.85f);
            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.35f);
            heart = HorrorAudio.CreateLoop(transform, HomeSounds.Heartbeat(), 0f, false);
            heart.bypassListenerEffects = true;
            var b = HomeSounds.Breathing();
            if (b != null) { breath = HorrorAudio.CreateLoop(transform, b, 0f, false); breath.bypassListenerEffects = true; }
        }

        /// <summary>La paura (0-1, la decide la regia): il cuore più forte e veloce, il respiro, il buio ai bordi.</summary>
        void UpdateFear()
        {
            float f = over ? 0f : fear;
            if (fearVolume != null)
            {
                fearVolume.weight = Mathf.MoveTowards(fearVolume.weight, f, Time.deltaTime * 0.5f);
                float beat = heart != null && heart.isPlaying && heart.clip != null ? Mathf.Exp(-(heart.time % heart.clip.length) * 7f) : 0f;
                fearVignette.intensity.value = 0.3f + 0.2f * f + 0.08f * beat * f;
            }
            if (heart != null)
            {
                heart.volume = Mathf.MoveTowards(heart.volume, (f > 0.05f ? 0.1f + 0.7f * f : 0f) * GameSettings.Effects, Time.deltaTime * 0.4f);
                heart.pitch = 1f + 0.6f * f;
                if (f > 0.05f && !heart.isPlaying) heart.Play();
            }
            if (breath != null)
            {
                breath.volume = Mathf.MoveTowards(breath.volume, (f > 0.25f ? 0.25f + 0.5f * f : 0f) * GameSettings.Effects, Time.deltaTime * 0.3f);
                breath.pitch = 1f + 0.2f * f;
                if (f > 0.25f && !breath.isPlaying) breath.Play();
            }
        }

        float Lids()
        {
            float d = Time.time - blinkAt;
            if (d < 0f || d > 0.5f) return 0f;
            if (d < 0.07f) return d / 0.07f;
            if (d < 0.22f) return 1f;
            float o = (d - 0.22f) / 0.28f;
            return 1f - o * o * (3f - 2f * o);
        }

        // ------------------------------------------------------------------ battute e sguardi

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

        IEnumerator Line(string key, Speaker who, string text)
        {
            var l = Dialogues.Pick(key);
            Say(key, who, text);
            string said = l != null ? l.text : text;
            yield return new WaitForSeconds(MessaTalk.Wait(l != null ? l.speaker : who.id, said, 0.6f + said.Length * 0.05f));
        }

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
                yield return new WaitForSeconds(MessaTalk.Wait(id, text, 0.9f + text.Length * 0.055f));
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

        static void HoldLookAt(CharacterMotor m, Transform t)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            if (sp != null) sp.holdLook = t;
        }

        void HoldLookPlayer(CharacterMotor m)
        {
            var sp = m != null ? m.GetComponent<NpcSpeaker>() : null;
            if (sp != null && cam != null) sp.holdLook = cam;
        }

        void LookAt(Vector3 p)
        {
            if (fpc == null) return;
            Vector3 d = p - fpc.cam.transform.position;
            fpc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        void LookAtSmooth(Vector3 p, float speed)
        {
            if (fpc == null) return;
            Vector3 d = p - fpc.cam.transform.position;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            float k = 1f - Mathf.Exp(-speed * Time.deltaTime);
            fpc.SetLook(Mathf.LerpAngle(fpc.Yaw, yaw, k), Mathf.LerpAngle(fpc.Pitch, pitch, k));
        }

        static string T(string group, string id, string fallback) => Dialogues.Text("cap4." + group, id, fallback);

        // ------------------------------------------------------------------ schermo

        void OnGUI()
        {
            GUI.depth = -60;
            float w = Screen.width, h = Screen.height;
            // il sangue del papà sulla faccia (sullo schermo): resta
            if (screenBlood.Count > 0 && bloodMaterial != null && bloodMaterial.mainTexture != null)
            {
                var tex = bloodMaterial.mainTexture;
                GUI.color = new Color(0.55f, 0.05f, 0.04f, 0.85f);
                for (int i = 0; i < screenBlood.Count; i++)
                {
                    var b = screenBlood[i];
                    float s = b.z * h;
                    var r = new Rect(b.x * w - s * 0.5f, b.y * h - s * 0.5f, s, s);
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(b.w, r.center);
                    GUI.DrawTextureWithTexCoords(r, tex, new Rect((i % 2) * 0.5f, ((i / 2) % 2) * 0.5f, 0.5f, 0.5f));
                    GUI.matrix = m;
                }
                GUI.color = Color.white;
            }
            float lid = Lids();
            if (lid > 0.001f)
            {
                if (lidTex == null)
                {
                    lidTex = new Texture2D(1, 32) { wrapMode = TextureWrapMode.Clamp };
                    for (int i = 0; i < 32; i++) lidTex.SetPixel(0, i, new Color(0f, 0f, 0f, Mathf.Clamp01(i / 31f * 1.6f)));
                    lidTex.Apply();
                }
                float half = h * 0.5f * lid, soft = h * 0.08f;
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0f, 0f, w, half), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, h - half, w, half), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, half, w, soft), lidTex);
                GUI.DrawTextureWithTexCoords(new Rect(0f, h - half - soft, w, soft), lidTex, new Rect(0f, 1f, 1f, -1f));
            }
            if (fade > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            }
            // il fuoco attraverso le palpebre chiuse
            if (fireGlow > 0.001f)
            {
                GUI.color = new Color(0.45f, 0.12f, 0.03f, 0.22f * fireGlow);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            if (titleAlpha > 0.001f)
            {
                var big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h * 0.065f), alignment = TextAnchor.MiddleCenter, font = pixelFont };
                var small = new GUIStyle(big) { fontSize = Mathf.RoundToInt(h * 0.03f) };
                GUI.color = new Color(1f, 0.97f, 0.9f, titleAlpha);
                GUI.Label(new Rect(0f, h * 0.36f, w, h * 0.12f), chapterTitle, big);
                GUI.color = new Color(0.85f, 0.82f, 0.75f, titleAlpha);
                GUI.Label(new Rect(0f, h * 0.48f, w, h * 0.07f), chapterSubtitle, small);
                GUI.color = Color.white;
            }
            if (endAlpha1 > 0.001f || endAlpha2 > 0.001f)
            {
                var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h * 0.045f), alignment = TextAnchor.MiddleCenter };
                if (UiStyle.Hand != null) st.font = UiStyle.Hand;
                GUI.color = new Color(1f, 1f, 1f, endAlpha1);
                GUI.Label(new Rect(0f, h * 0.38f, w, h * 0.1f), thanks, st);
                GUI.color = new Color(0.8f, 0.8f, 0.8f, endAlpha2);
                GUI.Label(new Rect(0f, h * 0.5f, w, h * 0.1f), continues, st);
                GUI.color = Color.white;
            }
        }
    }
}
