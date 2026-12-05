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
using UnityEngine.SceneManagement;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Capitolo 3 – La stazione di servizio. La regia, passo per passo (la trama è nel documento "Trama – Family Time"):
    ///  1. l'apertura dalla strada col titolo; poi in coda col papà, notte, pioggia forte; i cassieri chiacchierano, la
    ///     ragazza passa la spesa dell'uomo davanti (bip), la radio suona rock. Il papà ti segue con gli occhi;
    ///     il portone è chiuso: si esce solo quando il papà va nel magazzino;
    ///  2. la porta sul retro sbatte: i cassieri discutono, lei manda il commesso a chiuderla;
    ///  3. la radio: edizione straordinaria su Chicago; il papà si avvicina, poi si blocca: "No… non può essere…";
    ///  4. rumori e urla dal magazzino; il papà: "Resta qui. Non muoverti." e va, lasciando la porta aperta; in fondo,
    ///     dietro il muretto, spara (colpo 3 di 6: Jeff e la mamma un colpo ciascuno nel capitolo 2);
    ///  5. corre dal figliolo: se è vicino al bancone gli si mette accanto, se no lo prende e lo trascina lì. Fino ad
    ///     allora si può scappare: se ti allontani troppo, lo scricchiolio, l'onda di creature, nero, si ricomincia;
    ///  6. il papà ti si mette davanti; il commesso esce all'indietro, cade, "No…", una creatura gli mangia la pancia;
    ///     ne escono altre due: colpi 4 e 5;
    ///  7. la fuga: la ragazza e l'uomo restano dietro il bancone e supplicano, il papà ti trascina fuori, il colpo 6 a
    ///     una creatura, la macchina; nero. Fine. Il revolver è vuoto.
    /// Le battute sono nel file Dialoghi/Capitolo 3 - La stazione di servizio.txt (chiavi cap3.*).
    /// </summary>
    public class StationDirector : MonoBehaviour
    {
        public const int Chapter = 3;

        [Header("Personaggi")]
        public CharacterMotor giustino, cassiera, commesso, cliente;

        [Header("Porte")]
        public HorrorDoor frontLeft, frontRight, sideDoor, backDoor, storeDoor;

        [Header("Cose")]
        public Transform radio;
        public Transform[] groceries = new Transform[0];   // la spesa dell'uomo in fila (a ogni bip una va nel sacchetto)
        public Transform bag, scanner;
        public Transform revolver;            // la pistola del papà (nascosta finché non la tira fuori)
        public Creature creatureTemplate;     // il modello delle creature (spento: la regia ne fa copie)
        public Material bloodMaterial;
        public RainFx rain;
        [Tooltip("Il dentro del negozio (x0, z0, x1, z1)")]
        public Vector4 shop = new Vector4(0f, 0f, 16f, 10f);

        [Header("Punti")]
        public Transform kidStart;
        public Transform dadRadio;                      // dove si avvicina il papà per sentire la radio
        public Transform storeOutside, storeInside, backDoorInside;
        public Transform storeEnd;                      // in fondo al magazzino, dietro il muretto: lì il papà spara
        public Transform storeDoorway;                  // appena dentro la porta del magazzino (da lì esce il commesso)
        public GameObject storeBlocker;                 // muro invisibile (solo per il figliolo) sulla porta del magazzino
        public Transform shieldPoint, clerkFall;
        public Transform entranceInside, entranceOutside, carPassenger, carDriver, carCorner;
        public Transform glassCashier, glassCustomer;   // dove restano la ragazza e l'uomo (dietro il bancone, impauriti)

        [Header("Tempi")]
        public float queueSeconds = 22f;
        public float choiceSeconds = 8f;
        [Tooltip("Uscito dal negozio: oltre questa distanza dall'entrata si sente lo scricchiolio (e non si torna più)")]
        public float creakDistance = 10f;

        [Header("Apertura")]
        public bool showIntro = true;
        public float introSeconds = 13f;
        public Vector3 introFrom = new Vector3(8.2f, 6.5f, -42f), introTo = new Vector3(8.2f, 4.6f, -30f);
        public Vector3 introLook = new Vector3(8.2f, 2.2f, 0f);

        FirstPersonController fpc;
        Transform player;
        AudioSource rainSound, radioSound;
        float rockTime;
        AudioLowPassFilter rainFilter;
        float inside = 1f, fade = 1f, titleAlpha;
        string chapterTitle = "CAPITOLO 3", chapterSubtitle = "La stazione di servizio", endTitle, deathTitle;
        Font pixelFont;
        bool queue, chatting, scanning, dead, doomed, wentOut;
        FaceAnimator dadFace;
        // la paura del figliolo: dal primo sparo il cuore batte (sempre più forte fino alla fuga) e il respiro è affannato;
        // a ogni sparo la visuale trema e gli occhi si chiudono per mezzo secondo
        AudioSource heart, breath;
        float fearStart = -1f, shake, blinkAt = -10f;
        bool escaped;
        Texture2D lidTex;
        Transform gunHand;
        Vector3? gunAim;
        readonly List<Creature> creatures = new List<Creature>();

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
        static NpcActor Actor(CharacterMotor m) => m.GetComponent<NpcActor>();
        static Gestures Gest(CharacterMotor m) => m.GetComponentInChildren<Gestures>();
        bool IsInside(Vector3 p) => p.x > shop.x && p.x < shop.z && p.z > shop.y && p.z < shop.w;
        /// <summary>Il figliolo è vicino al bancone (dove stava in fila)?</summary>
        bool NearCounter(Vector3 p) => IsInside(p) && kidStart != null && Flat(p, kidStart.position) < 3f;

        void Start()
        {
            SaveGame.ChapterStarted(Chapter);
            chapterTitle = T("titoli", "capitolo", chapterTitle);
            chapterSubtitle = T("titoli", "sottotitolo", chapterSubtitle);
            Objective("");
            fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) { player = fpc.transform; fpc.inputLocked = true; }
            pixelFont = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            rainSound = HorrorAudio.CreateLoop(transform, StationSounds.Rain(), 0f, false);
            rainSound.Play();
            rainFilter = rainSound.gameObject.AddComponent<AudioLowPassFilter>();
            if (radio != null)
            {
                radioSound = HorrorAudio.CreateLoop(radio, StationSounds.RockRadio(), 0.35f * GameSettings.Music, true, 9f);
                radioSound.minDistance = 1.2f;
                radioSound.Play();
            }
            if (revolver != null) revolver.gameObject.SetActive(false);
            if (creatureTemplate != null) creatureTemplate.gameObject.SetActive(false);
            if (giustino != null) dadFace = giustino.GetComponentInChildren<FaceAnimator>();
            StartCoroutine(Main());
        }

        static void Lock(HorrorDoor d, string text)
        {
            if (d == null) return;
            d.Close();
            d.locked = true;
            d.lockedText = text;
        }

        void LockFront(bool locked)
        {
            foreach (var d in new[] { frontLeft, frontRight })
            {
                if (d == null) continue;
                if (locked) Lock(d, T("testi", "resta_col_papa", "Il papà ha detto di restare vicino a lui"));
                else d.locked = false;
            }
        }

        // ------------------------------------------------------------------ la storia

        IEnumerator Main()
        {
            yield return null; // gli agenti si attivano dopo la NavMesh
            yield return null;
            LockFront(true);
            Lock(sideDoor, T("testi", "chiusa", "È chiusa"));
            Lock(backDoor, T("testi", "chiusa", "È chiusa"));
            Lock(storeDoor, T("testi", "solo_personale", "Solo personale"));

            // --- 1. l'apertura, poi la coda
            if (showIntro) yield return Intro();
            fade = 1f;
            LookAt(cassiera.transform.position + Vector3.up * 1.4f);
            yield return new WaitForSeconds(0.4f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 2f) { fade = t; yield return null; }
            fade = 0f;
            if (fpc != null) fpc.inputLocked = false;
            queue = true;
            Objective(T("obiettivi", "coda", "Aspetta in fila col papà"));
            HoldLook(cassiera, cliente);
            HoldLook(cliente, cassiera);
            chatting = true; scanning = true;
            StartCoroutine(Chatter());
            StartCoroutine(Scanner());
            yield return new WaitForSeconds(queueSeconds);

            // --- 2. la porta sul retro sbatte
            chatting = false;
            HorrorAudio.PlayAt(StationSounds.BackDoorBang(), backDoorInside.position, 0.9f, 1f, 30f);
            yield return new WaitForSeconds(1.2f);
            HoldLook(cassiera, commesso);
            HoldLook(commesso, cassiera);
            // discutono un po' su chi deve andare
            yield return Script("cap3.discussione",
                "cassiera>commesso|Hai sentito? È la porta del retro.\n" +
                "commesso>cassiera|È il vento. Ci vado dopo.\n" +
                "cassiera>commesso|Dopo si allaga il magazzino, Mike.\n" +
                "commesso>cassiera|Ci sono andato io anche l'ultima volta!\n" +
                "cassiera>commesso|E io ho pulito il bagno. Due volte.");
            yield return Line("cap3.retro", Speakers.Cassiera, "Mike, la porta del retro! Vai a chiuderla, sennò si allaga tutto.");
            HoldLook(commesso, null);
            yield return Line("cap3.vado", Speakers.Commesso, "Vado, vado...");
            HoldLook(cassiera, cliente);
            StartCoroutine(Enter(commesso, Gait.Walk));   // va nel magazzino (la porta si chiude dietro di lui)

            // --- 3. la radio: edizione straordinaria, 5 secondi dopo che il commesso si è avviato
            yield return new WaitForSeconds(5f);
            scanning = false;                             // la spesa si ferma dov'è: la ragazza alza il volume
            if (radioSound != null) { rockTime = radioSound.time; radioSound.Stop(); }   // dove si è interrotta la musica
            HorrorAudio.PlayAt(StationSounds.NewsSting(), radio.position, 0.6f, 1f, 12f);
            var g = Gest(cassiera);
            if (g != null) g.Reach(radio.position, 1.2f);                        // alza il volume
            yield return new WaitForSeconds(2.2f);
            HoldLookAt(cassiera, radio); HoldLookAt(cliente, radio); HoldLookAt(giustino, radio);
            queue = false;
            // mentre parla la radio il papà, piano, si avvicina di qualche passo per sentire meglio
            if (dadRadio != null) StartCoroutine(DadToRadio(5f));
            // la voce del giornalista (se c'è il file): tutto il notiziario, mentre scorrono i sottotitoli
            var voice = StationSounds.RadioVoice();
            if (voice != null) HorrorAudio.PlayAt(voice, radio.position, 1f, 1f, 14f);
            yield return Script("cap3.radio",
                "radio|Interrompiamo la programmazione per un'edizione straordinaria.\n" +
                "radio|Da ieri sera non riusciamo più a metterci in contatto con l'area di Chicago.\n" +
                "radio|Le autorità chiedono di restare in casa e di non avvicinarsi alla città. L'esercito ha chiuso le strade a nord e a est.\n" +
                "radio|Alcuni testimoni parlano di... di qualcosa di enorme. Restate sintonizzati.");
            if (radioSound != null) StartCoroutine(RadioAfterNews());
            // il papà capisce: si blocca e guarda nel vuoto
            var voidPoint = new GameObject("Il vuoto (dove guarda il papà)").transform;
            voidPoint.position = giustino.transform.position + giustino.transform.forward * 2.5f + Vector3.up * 0.6f;
            HoldLookAt(giustino, voidPoint);
            yield return new WaitForSeconds(1.2f);
            yield return Line("cap3.papa_capisce", Speakers.Giustino, "No... non può essere...");
            yield return new WaitForSeconds(1.5f);

            // --- 4. rumori e urla dal magazzino
            HorrorAudio.PlayAt(StationSounds.BackDoorBang(), storeInside.position, 1f, 0.8f, 30f);
            yield return new WaitForSeconds(0.8f);
            HorrorAudio.PlayAt(StationSounds.Creak(), storeInside.position, 0.7f, 1f, 25f);
            yield return Line("cap3.commesso_rumori", Speakers.Commesso, "Ehi! Che cos'è?! Che cos'è quel...");
            HorrorAudio.PlayAt(StationSounds.Scream(false), storeInside.position, 1f, 1.1f, 40f);
            HoldLook(cassiera, null); HoldLook(cliente, null);
            yield return Line("cap3.cassiera_mike", Speakers.Cassiera, "Mike?! MIKE!");
            yield return Actor(giustino).FaceTowards(player.position, 0.3f);
            HoldLookPlayer(giustino);
            yield return Line("cap3.papa_resta", Speakers.Giustino, "Resta qui. Non muoverti.");
            // l'uomo in fila guarda verso il magazzino mentre il papà ci va
            HoldLookAt(cliente, storeDoor.transform);
            StartCoroutine(Actor(cliente).FaceTowards(storeOutside.position, 0.5f));
            HoldLookAt(cassiera, storeDoor.transform);
            // appena il papà si allontana si può uscire (la scelta comincia subito)
            LockFront(false);
            queue = false;
            bool dadIn = false;
            StartCoroutine(Then(GoToBack(), () => dadIn = true));
            Objective(T("obiettivi", "resta", "Il papà ha detto di non muoverti"));
            while (!dadIn && !doomed) yield return Watch(0.1f);
            if (doomed) { yield return Doom(); yield break; }

            // in fondo al magazzino (dietro il muretto, non si vede): tira fuori il revolver e spara
            if (revolver != null) revolver.gameObject.SetActive(true);
            var dg = Gest(giustino);
            gunHand = dg != null ? dg.RightHand : null;
            gunAim = (backDoorInside != null ? backDoorInside.position : storeInside.position) + Vector3.up * 0.3f;
            if (dg != null) dg.AimAt(gunAim);
            yield return Watch(0.45f);
            if (doomed) { yield return Doom(); yield break; }
            Gunshot(revolver != null ? revolver.position : giustino.transform.position + Vector3.up * 1.3f, 1f);
            HorrorAudio.PlayAt(StationSounds.Screech(1), backDoorInside != null ? backDoorInside.position : storeInside.position, 0.9f, 0.85f, 30f);
            HorrorAudio.PlayAt(StationSounds.Scream(true), cassiera.transform.position + Vector3.up * 1.5f, 0.8f, 1f, 30f);
            yield return Watch(0.4f);
            if (doomed) { yield return Doom(); yield break; }
            if (dg != null) dg.AimAt(null);
            gunAim = null;

            // --- 5. il papà corre dal figliolo: se è vicino al bancone gli si mette accanto, sennò lo prende e ve lo trascina
            yield return DadComes();
            if (doomed) { yield return Doom(); yield break; }
            Objective("");

            // --- 6. il papà davanti al figliolo, col revolver puntato sulla porta del magazzino
            gunAim = storeOutside.position + Vector3.up * 0.4f;
            if (dg != null) dg.AimAt(gunAim);
            HoldLookAt(giustino, storeDoor.transform);
            LookAt(storeOutside.position + Vector3.up * 1f);
            if (fpc != null) fpc.inputLocked = false;
            Say("cap3.papa_dietro", Speakers.Giustino, "Dietro di me! Stai dietro di me!");
            // la ragazza e l'uomo si nascondono dietro il bancone, impauriti
            HorrorAudio.PlayAt(StationSounds.Scream(true), cassiera.transform.position + Vector3.up * 1.5f, 1f, 1.05f, 30f);
            StartCoroutine(Hide(cassiera, glassCashier.position));
            StartCoroutine(Hide(cliente, glassCustomer.position));

            // il commesso esce dalla porta all'indietro, cade sulla schiena; una creatura gli mangia la pancia
            yield return new WaitForSeconds(1f);
            storeDoor.locked = false;
            if (!storeDoor.IsOpen) storeDoor.Open(1);                              // è rimasta aperta dal papà
            Warp(commesso, storeDoorway.position);
            commesso.transform.rotation = Quaternion.LookRotation(Vector3.forward);   // guarda dentro il magazzino
            HorrorAudio.PlayAt(StationSounds.Scream(false), storeDoorway.position + Vector3.up * 1.5f, 1f, 1.1f, 30f);
            yield return Backpedal(commesso, clerkFall.position, 0.7f);
            StartCoroutine(Fall(commesso, Vector3.back, 86f));                        // sulla schiena
            yield return new WaitForSeconds(0.6f);
            Say("cap3.commesso_no", Speakers.Commesso, "No...");
            var eater = Spawn(storeDoorway.position);
            bool bitten = false;
            eater.Attack(commesso.transform, 0.18f, () => bitten = true);
            for (float t = 0f; t < 4f && !bitten; t += Time.deltaTime) yield return null;
            Blood(commesso.transform.position + Vector3.up * 0.25f, Vector3.up, 1.3f);
            var bite = StationSounds.Bite();
            if (bite != null) HorrorAudio.PlayAt(bite, commesso.transform.position + Vector3.up * 0.3f, 1f, 1f, 20f);
            HorrorAudio.PlayAt(StationSounds.Scream(false), commesso.transform.position + Vector3.up * 0.4f, 1f, 1.15f, 30f);
            yield return new WaitForSeconds(1.2f);

            // ne escono altre due che corrono verso di voi: il papà le abbatte (primo e secondo colpo)
            for (int i = 0; i < 2; i++)
            {
                var c = Spawn(storeDoorway.position + new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f));
                c.RunTo(Vector3.Lerp(storeOutside.position, giustino.transform.position, 0.75f) + new Vector3(0f, 0f, Random.Range(-0.6f, 0.6f)));
                for (float t = 0f; t < 1.6f && Flat(c.transform.position, giustino.transform.position) > 3.2f; t += Time.deltaTime)
                {
                    gunAim = c.transform.position + Vector3.up * 0.2f;
                    if (dg != null) dg.AimAt(gunAim);
                    yield return null;
                }
                Gunshot(revolver != null ? revolver.position : giustino.transform.position + Vector3.up * 1.3f, 1f);
                Blood(c.transform.position + Vector3.up * 0.2f, Vector3.up, 0.8f);
                HorrorAudio.PlayAt(StationSounds.Screech(i), c.transform.position, 0.9f, 0.8f, 25f);
                c.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.9f);
            }
            gunAim = storeOutside.position + Vector3.up * 0.4f;
            if (dg != null) dg.AimAt(gunAim);
            yield return new WaitForSeconds(0.8f);

            // --- 7. la fuga: il papà ti trascina fuori
            if (fpc != null) fpc.inputLocked = true;
            Say("cap3.papa_via", Speakers.Giustino, "Via! Andiamo, via!");
            if (dg != null) dg.AimAt(null);
            gunAim = null;
            frontLeft.locked = false; frontRight.locked = false;
            frontLeft.Open(1); frontRight.Open(-1);
            StartCoroutine(Actor(giustino).WalkTo(entranceOutside.position + Vector3.right * 0.8f, Gait.Sprint, 10f));
            // la ragazza, nascosta dietro il bancone, vi supplica e urla (il figliolo non si volta: si sente soltanto)
            StartCoroutine(CashierTerror());
            yield return Drag(new[] { entranceInside.position, entranceOutside.position });
            // una creatura esce dalla porta: il papà le spara (il terzo colpo)
            var chaser = Spawn(entranceInside.position);
            chaser.RunTo(entranceOutside.position);
            yield return new WaitForSeconds(0.6f);
            gunAim = chaser.transform.position + Vector3.up * 0.2f;
            if (dg != null) dg.AimAt(gunAim);
            yield return new WaitForSeconds(0.25f);
            Gunshot(revolver != null ? revolver.position : giustino.transform.position + Vector3.up * 1.3f, 1f);
            Blood(chaser.transform.position + Vector3.up * 0.2f, Vector3.up, 0.8f);
            chaser.gameObject.SetActive(false);
            if (dg != null) dg.AimAt(null);
            gunAim = null;
            yield return new WaitForSeconds(0.3f);
            StartCoroutine(Actor(giustino).WalkTo(carDriver.position, Gait.Sprint, 10f));
            yield return Drag(carCorner != null ? new[] { carCorner.position, carPassenger.position } : new[] { carPassenger.position });

            // arrivati alla macchina: nero, e il capitolo finisce (il cuore e il respiro sfumano col nero; la musica
            // della radio, se c'è ancora, si abbassa piano fino al capitolo dopo)
            escaped = true;
            escapedRadio = true;
            StartCoroutine(FadeOut(radioSound, 6f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { fade = t; yield return null; }
            fade = 1f;
            yield return new WaitForSeconds(1f);
            SaveGame.ChapterFinished(Chapter);
            endTitle = T("titoli", "fine", "Fine del capitolo 3");
            yield return new WaitForSeconds(4.5f);
            SaveGame.NextChapter(Chapter);                         // subito il capitolo dopo, senza passare dal menu
        }

        // ------------------------------------------------------------------ la fuga sbagliata

        /// <summary>
        /// Uscito e lontano: lo scricchiolio (la scelta è presa). Dopo 5-10 secondi il figliolo si ferma da solo, si gira, e
        /// un'onda di creature gli arriva addosso. Nero; si ricomincia il capitolo.
        /// </summary>
        IEnumerator Doom()
        {
            var creak = HorrorAudio.CreateLoop(transform, StationSounds.Creak(), 0.4f * GameSettings.Effects, false);
            creak.Play();
            float wait = Random.Range(5f, 10f);
            for (float t = 0f; t < wait; t += Time.deltaTime) { creak.volume = Mathf.Lerp(0.4f, 0.9f, t / wait) * GameSettings.Effects; yield return null; }
            if (fpc != null) fpc.inputLocked = true;
            // l'onda arriva da dietro
            Vector3 back = -fpc.cam.transform.forward; back.y = 0f; back.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, back);
            Creature first = null;
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = player.position + back * Random.Range(14f, 24f) + side * Random.Range(-7f, 7f);
                var c = Spawn(p);
                c.speed = Random.Range(6.5f, 8.5f);
                if (first == null) { first = c; c.Attack(player, 0.6f, () => dead = true); }
                else c.RunTo(player.position + side * Random.Range(-1.5f, 1.5f));
            }
            // si gira da solo
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { LookAtSmooth(player.position + back * 10f + Vector3.up * 0.5f, 4f); yield return null; }
            for (float t = 0f; t < 6f && !dead; t += Time.deltaTime) { LookAtSmooth(first.transform.position + Vector3.up * 0.3f, 6f); yield return null; }
            creak.Stop();
            HorrorAudio.Play2D(StationSounds.Screech(2), 1f, 0.8f);
            fade = 1f;                                                          // schermo nero, nessuna scritta
            yield return new WaitForSeconds(2.5f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        // ------------------------------------------------------------------ pezzi

        /// <summary>Finito il notiziario: la radio resta sulla statica per 6 secondi, poi riprende la musica da dove si era interrotta.</summary>
        IEnumerator RadioAfterNews()
        {
            var rock = radioSound.clip;
            radioSound.clip = StationSounds.RadioStatic();
            radioSound.volume = 0.08f * GameSettings.Effects;
            radioSound.Play();
            yield return new WaitForSeconds(6f);
            if (radioSound == null || escapedRadio) yield break;
            radioSound.Stop();
            radioSound.clip = StationSounds.RockRadio();
            if (radioSound.clip != null) radioSound.time = Mathf.Repeat(rockTime, radioSound.clip.length);
            radioSound.volume = 0.35f * GameSettings.Music;
            radioSound.Play();
        }
        bool escapedRadio;

        static IEnumerator FadeOut(AudioSource s, float seconds)
        {
            if (s == null) yield break;
            float from = s.volume;
            for (float t = 0f; t < 1f && s != null; t += Time.deltaTime / seconds) { s.volume = Mathf.Lerp(from, 0f, t); yield return null; }
            if (s != null) s.Stop();
        }

        /// <summary>Dopo 'delay' secondi di notiziario il papà, piano, fa qualche passo verso la radio.</summary>
        IEnumerator DadToRadio(float delay)
        {
            yield return new WaitForSeconds(delay);
            giustino.SetSpeedCap(0.55f);
            yield return Actor(giustino).WalkTo(dadRadio.position, Gait.Walk, 15f);
            giustino.SetSpeedCap(0f);
        }

        static IEnumerator Then(IEnumerator routine, System.Action done)
        {
            yield return routine;
            done?.Invoke();
        }

        /// <summary>Entra nel magazzino: la porta si apre, entra, la porta si richiude dietro di lui.</summary>
        IEnumerator Enter(CharacterMotor m, Gait gait)
        {
            yield return Actor(m).WalkTo(storeOutside.position, gait, 15f);
            storeDoor.locked = false;
            storeDoor.Open(1);                                                       // verso dentro il magazzino
            yield return Actor(m).WalkTo(storeInside.position, gait, 8f);
            yield return new WaitForSeconds(0.2f);
            storeDoor.Close();
            storeDoor.locked = true;
        }

        /// <summary>
        /// La scelta, mentre succede tutto il resto: se il figliolo esce dal negozio e si allontana troppo dall'entrata è
        /// finita (doomed). Controlla per 'seconds' secondi (0 = una volta sola).
        /// </summary>
        IEnumerator Watch(float seconds)
        {
            for (float t = 0f; ; t += Time.deltaTime)
            {
                if (!doomed && !IsInside(player.position))
                {
                    if (!wentOut) { wentOut = true; Say("cap3.forse", Speakers.Figliolo, "Forse dovrei... forse non dovrei..."); }
                    if (Flat(player.position, entranceOutside.position) > creakDistance) { doomed = true; yield break; }
                }
                if (doomed || t >= seconds) yield break;
                yield return null;
            }
        }

        /// <summary>Il papà va nel magazzino: la porta resta aperta; va in fondo, dietro il muretto, e guarda la porta sul retro.</summary>
        IEnumerator GoToBack()
        {
            yield return Actor(giustino).WalkTo(storeOutside.position, Gait.Jog, 15f);
            storeDoor.locked = false;
            storeDoor.Open(1);                                                       // verso dentro il magazzino, e resta aperta
            storeDoor.noInteract = true;
            Vector3 end = storeEnd != null ? storeEnd.position : storeInside.position;
            yield return Actor(giustino).WalkTo(end, Gait.Jog, 10f);
            if (backDoorInside != null) yield return Actor(giustino).FaceTowards(backDoorInside.position, 0.25f);
        }

        /// <summary>
        /// Dopo lo sparo il papà corre dal figliolo. Se è vicino al bancone gli arriva accanto; se no (in giro per il negozio
        /// o fuori dalla porta) lo prende per mano e lo trascina vicino al bancone. Poi si mette tra lui e il magazzino.
        /// Finché non lo raggiunge la scelta resta aperta (se scappa lontano, doomed).
        /// </summary>
        IEnumerator DadComes()
        {
            storeDoor.noInteract = false;
            giustino.SetSpeedCap(0f);
            giustino.SetGait(Gait.Sprint);
            HoldLookPlayer(giustino);
            float repath = 0f;
            for (float t = 0f; t < 25f; t += Time.deltaTime)
            {
                yield return Watch(0f);
                if (doomed) { giustino.MoveTo(giustino.transform.position, false); yield break; }
                // se il figliolo è fuori, il papà apre il portone
                if (!IsInside(player.position) && !frontLeft.IsOpen) { frontLeft.locked = false; frontRight.locked = false; frontLeft.Open(1); frontRight.Open(-1); }
                bool near = NearCounter(player.position);
                Vector3 target = near ? ShieldSpot() : player.position;
                if (Time.time > repath) { repath = Time.time + 0.2f; giustino.MoveTo(target, false); }
                if (Flat(giustino.transform.position, player.position) < (near ? 1.9f : 1.3f)) break;
                yield return null;
            }
            if (fpc != null) fpc.inputLocked = true;
            var dg = Gest(giustino);
            if (!NearCounter(player.position))
            {
                // lo prende per mano e lo trascina vicino al bancone
                yield return Actor(giustino).FaceTowards(player.position, 0.15f);
                if (dg != null) dg.Reach(player.position + Vector3.up * 0.9f, 0.6f);
                Say("cap3.papa_prende", Speakers.Giustino, "Ti avevo detto di non muoverti!");
                yield return new WaitForSeconds(0.45f);
                Vector3 dest = kidStart.position;
                var path = new List<Vector3>();
                var nav = new UnityEngine.AI.NavMeshPath();
                if (UnityEngine.AI.NavMesh.SamplePosition(player.position, out var from, 2.5f, UnityEngine.AI.NavMesh.AllAreas) &&
                    UnityEngine.AI.NavMesh.CalculatePath(from.position, dest, UnityEngine.AI.NavMesh.AllAreas, nav) && nav.corners.Length > 1)
                    for (int i = 1; i < nav.corners.Length; i++) path.Add(nav.corners[i]);
                else
                {
                    if (!IsInside(player.position)) { path.Add(entranceOutside.position); path.Add(entranceInside.position); }
                    path.Add(dest);
                }
                // il papà davanti, che tira; il figliolo dietro
                giustino.SetSpeedCap(3.6f);
                bool dragging = true;
                IEnumerator Lead()
                {
                    while (dragging)
                    {
                        Vector3 ahead = player.position + (giustino.transform.position - player.position).normalized * 0.9f;
                        int next = 0;
                        for (int i = 0; i < path.Count; i++) if (Flat(player.position, path[i]) > 0.5f) { next = i; break; }
                        Vector3 goal = path[next];
                        Vector3 dir = goal - player.position; dir.y = 0f;
                        if (dir.sqrMagnitude > 0.01f) ahead = player.position + dir.normalized * 1.0f;
                        giustino.MoveTo(Flat(player.position, dest) < 1.2f ? dest + (dest - player.position).normalized * 0.6f : ahead, false);
                        if (dg != null) dg.Reach(player.position + Vector3.up * 0.9f, 0.3f);
                        yield return new WaitForSeconds(0.15f);
                    }
                }
                StartCoroutine(Lead());
                yield return Drag(path.ToArray());
                dragging = false;
                giustino.SetSpeedCap(0f);
                LockFront(true);
            }
            else LockFront(true);
            // tra il figliolo e il magazzino
            giustino.SetGait(Gait.Sprint);
            yield return Actor(giustino).WalkTo(ShieldSpot(), Gait.Sprint, 4f);
            yield return Actor(giustino).FaceTowards(storeOutside.position, 0.25f);
        }

        /// <summary>Un passo davanti al figliolo, verso la porta del magazzino (sulla NavMesh).</summary>
        Vector3 ShieldSpot()
        {
            Vector3 d = storeOutside.position - player.position; d.y = 0f;
            Vector3 p = player.position + d.normalized * 1.2f;
            if (UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) p = hit.position;
            return p;
        }

        /// <summary>La cassiera dietro il bancone, mentre il papà vi porta via: suppliche e urla, una dopo l'altra.</summary>
        IEnumerator CashierTerror()
        {
            string script = Dialogues.Script("cap3.cassiera_aiuto",
                "cassiera|Aspettate! Non lasciateci qui!\n" +
                "cassiera|Vi prego! VI PREGO!\n" +
                "cliente|Portateci con voi!\n" +
                "cassiera|Non andate via... non andate via...");
            bool first = true;
            foreach (string raw in script.Split('\n'))
            {
                string line = raw.Trim();
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                string id = line.Substring(0, bar), text = line.Substring(bar + 1);
                int gt = id.IndexOf('>');
                if (gt > 0) id = id.Substring(0, gt).Trim();
                var sp = NpcSpeaker.Find(id);
                DialogueSystem.Bark(Speakers.Find(id), text, sp != null ? sp.EyePoint : (Vector3?)null, false);
                if (first) { first = false; HorrorAudio.PlayAt(StationSounds.Scream(true), cassiera.transform.position + Vector3.up * 1.2f, 0.7f, 1.1f, 30f); }
                yield return new WaitForSeconds(MessaTalk.Wait(id, text, 0.6f + text.Length * 0.045f));
            }
            HorrorAudio.PlayAt(StationSounds.Scream(true), cassiera.transform.position + Vector3.up * 1.2f, 0.9f, 1f, 40f);
        }

        /// <summary>Si nasconde dietro il bancone e ci resta, impaurito (rannicchiato, guarda la porta del magazzino, ogni tanto urla).</summary>
        IEnumerator Hide(CharacterMotor m, Vector3 spot)
        {
            yield return Actor(m).WalkTo(spot, Gait.Sprint, 12f);
            HoldLookAt(m, storeDoor.transform);
            yield return Actor(m).FaceTowards(storeOutside.position, 0.4f);
            var anim = m.GetComponentInChildren<ProceduralBodyAnimator>();
            if (anim != null) anim.idleStyle = 1;                                   // braccia strette al petto
            var model = m.transform.Find("Modello");                                // un po' accucciato dietro il bancone
            if (model != null) model.localPosition += Vector3.down * 0.25f;
        }

        /// <summary>Indietreggia (senza girarsi) fino a un punto, in fretta.</summary>
        IEnumerator Backpedal(CharacterMotor m, Vector3 to, float seconds)
        {
            Vector3 from = m.transform.position;
            to.y = from.y;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Vector3 p = Vector3.Lerp(from, to, t / seconds);
                if (m.Agent != null && m.Agent.enabled) m.Agent.Move(p - m.transform.position); else m.transform.position = p;
                m.MoveTo(m.transform.position, false);
                yield return null;
            }
        }

        /// <summary>Il papà ti trascina: il figliolo corre (senza comandi) lungo i punti, guardando dove va.</summary>
        IEnumerator Drag(Vector3[] path)
        {
            var cc = player != null ? player.GetComponent<CharacterController>() : null;
            foreach (var p in path)
            {
                for (float t = 0f; t < 6f; t += Time.deltaTime)
                {
                    Vector3 d = p - player.position; d.y = 0f;
                    if (d.magnitude < 0.35f) break;
                    Vector3 step = d.normalized * Mathf.Min(3.4f * Time.deltaTime, d.magnitude) + Vector3.down * 0.5f * Time.deltaTime;
                    if (cc != null) cc.Move(step); else player.position += step;
                    LookAtSmooth(p + Vector3.up * 1.0f, 6f);
                    yield return null;
                }
            }
        }

        Creature Spawn(Vector3 at)
        {
            var c = Instantiate(creatureTemplate, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            c.gameObject.SetActive(true);
            creatures.Add(c);
            return c;
        }

        void Gunshot(Vector3 at, float volume)
        {
            HorrorAudio.PlayAt(HomeSounds.Gunshot(), at, volume, Random.Range(0.96f, 1.03f), 60f);
            // il figliolo: la visuale trema, chiude gli occhi di scatto; al primo sparo parte il cuore, e il respiro
            shake = 1f;
            blinkAt = Time.time;
            if (fearStart < 0f)
            {
                fearStart = Time.time;
                heart = HorrorAudio.CreateLoop(transform, HomeSounds.Heartbeat(), 0f, false);
                heart.bypassListenerEffects = true;
                heart.Play();
                var b = HomeSounds.Breathing();
                if (b != null) { breath = HorrorAudio.CreateLoop(transform, b, 0f, false); breath.bypassListenerEffects = true; }
            }
            if (revolver != null && revolver.gameObject.activeInHierarchy)
            {
                Vector3 tip = revolver.position + revolver.forward * 0.18f;
                var flash = new GameObject("Lampo dello sparo").AddComponent<Light>();
                flash.transform.position = tip;
                flash.color = new Color(1f, 0.8f, 0.5f);
                flash.range = 7f;
                flash.intensity = 6f;
                Destroy(flash.gameObject, 0.06f);
                MessaFx.Bits(tip, new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f), 12, 0.6f, 0.9f, 0.018f, 0.35f, revolver.forward * 5f);
                MessaFx.Dust(tip, new Color(0.8f, 0.8f, 0.8f, 0.4f), 6, 0.5f, 0.14f, 1.4f);
            }
        }

        void Blood(Vector3 at, Vector3 dir, float k)
        {
            if (bloodMaterial == null) return;
            BloodFx.Spray(bloodMaterial, at, dir, Mathf.RoundToInt(60 * k), 3f * k, 70f, 1.2f);
            BloodFx.Spray(bloodMaterial, at, Vector3.down, Mathf.RoundToInt(20 * k), 1.2f, 80f, 1.3f);
            BloodFx.Pool(bloodMaterial, at + Vector3.up * 0.3f, 0.9f * k);
        }

        /// <summary>Cade (all'indietro o di lato, di 'angle' gradi) e resta a terra.</summary>
        IEnumerator Fall(CharacterMotor m, Vector3 away, float angle)
        {
            if (m.Agent != null) m.Agent.enabled = false;
            foreach (var mb in m.GetComponentsInChildren<MonoBehaviour>()) if (mb != null && !(mb is ProceduralBodyAnimator)) mb.enabled = false;
            var anim = m.GetComponentInChildren<ProceduralBodyAnimator>();
            yield return new WaitForSeconds(0.1f);
            if (anim != null) anim.enabled = false;
            Transform t = m.transform;
            away.y = 0f; away.Normalize();
            Vector3 axis = Vector3.Cross(Vector3.up, away);
            Quaternion from = t.rotation;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.4f)
            {
                t.rotation = Quaternion.AngleAxis(k * k * angle, axis) * from;
                yield return null;
            }
            t.rotation = Quaternion.AngleAxis(angle, axis) * from;
            HorrorAudio.PlayAt(StationSounds.BodyFall(), t.position, 0.8f);
        }

        static void Warp(CharacterMotor m, Vector3 p)
        {
            if (m.Agent != null && m.Agent.enabled) m.Agent.Warp(p);
            else m.transform.position = p;
            m.MoveTo(p, false);
        }

        /// <summary>I cassieri chiacchierano tra loro e con l'uomo in fila (battute sopra la testa, una dopo l'altra).</summary>
        IEnumerator Chatter()
        {
            string script = Dialogues.Script("cap3.chiacchiere",
                "cassiera>commesso|Te l'ho detto, sabato prossimo chiudo io. Tu apri.\n" +
                "commesso>cassiera|Sabato prossimo c'è la partita, Sue. Lo sai.\n" +
                "cassiera>commesso|La partita la senti alla radio, come tutti.\n" +
                "commesso>cassiera|E il sabato dopo chiudo io. Giuro.\n" +
                "cassiera>cliente|Sono diciotto e quaranta.\n" +
                "cliente>cassiera|Con 'sta pioggia sulla strada non si vede niente.\n" +
                "commesso>cliente|Ieri sera è venuto giù il cartello. Il vento.");
            while (chatting)
            {
                foreach (string raw in script.Split('\n'))
                {
                    if (!chatting) yield break;
                    string line = raw.Trim();
                    int bar = line.IndexOf('|');
                    if (bar <= 0) continue;
                    string id = line.Substring(0, bar), text = line.Substring(bar + 1), look = null;
                    int gt = id.IndexOf('>');
                    if (gt > 0) { look = id.Substring(gt + 1).Trim(); id = id.Substring(0, gt).Trim(); }
                    var sp = NpcSpeaker.Find(id);
                    NpcSpeaker.NextLookAt = look;
                    DialogueSystem.Bark(Speakers.Find(id), text, sp != null ? sp.EyePoint : (Vector3?)null, true);
                    NpcSpeaker.NextLookAt = null;
                    yield return new WaitForSeconds(MessaTalk.Wait(id, text, 1.6f + text.Length * 0.05f));
                }
                yield return new WaitForSeconds(4f);
            }
        }

        /// <summary>
        /// La ragazza passa la spesa dell'uomo davanti: prende un prodotto, lo passa sullo scanner (bip) e lo mette nel
        /// sacchetto. Finita la spesa, niente più bip.
        /// </summary>
        IEnumerator Scanner()
        {
            var g = Gest(cassiera);
            int next = 0, inBag = 0;
            while (scanning)
            {
                yield return new WaitForSeconds(Random.Range(2.8f, 4.5f));
                if (!scanning) yield break;
                Transform item = null;
                while (next < groceries.Length && item == null) item = groceries[next++];
                Vector3 scan = cassiera.transform.position + cassiera.transform.forward * 0.6f + Vector3.up * 1.05f;
                if (item == null)
                {
                    if (groceries.Length > 0) yield break;                     // la spesa è finita
                    if (g != null) g.Reach(scan, 0.6f);
                    yield return new WaitForSeconds(0.35f);
                    HorrorAudio.PlayAt(StationSounds.Beep(), scan, 0.35f, 1f, 10f);
                    continue;
                }
                // lo prende
                if (g != null) g.Reach(item.position + Vector3.up * 0.1f, 0.9f);
                yield return new WaitForSeconds(0.6f);
                // sopra lo scanner (sul bancone, sotto la mano)
                Vector3 over = scanner != null ? scanner.position + Vector3.up * 0.03f : item.position + Vector3.up * 0.06f;
                if (g != null) g.Reach(over + Vector3.up * 0.1f, 1.4f);
                yield return Slide(item, over, Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f), 0.7f, 0.08f);
                // lo gira un po' sopra lo scanner finché non legge il codice
                yield return new WaitForSeconds(Random.Range(0.3f, 0.9f));
                HorrorAudio.PlayAt(StationSounds.Beep(), over, 0.35f, 1f, 10f);
                yield return new WaitForSeconds(0.45f);
                // nel sacchetto (un po' a caso, uno sull'altro)
                Vector3 into = bag != null
                    ? bag.position + new Vector3(Random.Range(-0.07f, 0.07f), 0.01f + (inBag / 3) * 0.06f, Random.Range(-0.07f, 0.07f))
                    : item.position + Vector3.forward * 1.5f;
                inBag++;
                if (g != null) g.Reach(into + Vector3.up * 0.15f, 1f);
                yield return Slide(item, into, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), 0.8f, 0.25f);
            }
        }

        /// <summary>Sposta un oggetto in un punto con un piccolo arco ('lift' = quanto si alza a metà strada).</summary>
        static IEnumerator Slide(Transform t, Vector3 to, Quaternion rot, float seconds, float lift)
        {
            Vector3 from = t.position;
            Quaternion r0 = t.rotation;
            for (float k = 0f; k < 1f; k += Time.deltaTime / seconds)
            {
                float e = k * k * (3f - 2f * k);
                t.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * lift;
                t.rotation = Quaternion.Slerp(r0, rot, e);
                yield return null;
            }
            t.position = to;
            t.rotation = rot;
        }

        // ------------------------------------------------------------------ apertura

        IEnumerator Intro()
        {
            if (fpc == null || fpc.cam == null) yield break;
            Transform cam = fpc.cam.transform;
            fpc.enabled = false;
            var music = HorrorAudio.CreateLoop(transform, StationSounds.ChapterIntro(), 0.64f * GameSettings.Music, false);   // -20%
            music.loop = false;
            music.Play();
            fade = 1f;
            for (float t = 0f; t < introSeconds; t += Time.deltaTime)
            {
                float u = t / introSeconds, e = u * u * (3f - 2f * u);
                cam.position = Vector3.Lerp(introFrom, introTo, e);
                cam.rotation = Quaternion.LookRotation(introLook - cam.position);
                fade = Mathf.Clamp01(1f - t / 2f) + Mathf.Clamp01((t - (introSeconds - 1.5f)) / 1.5f);
                titleAlpha = Mathf.Clamp01((t - 2.2f) / 1.5f) * Mathf.Clamp01((introSeconds - 2.2f - t) / 1.2f);
                if (SkipKey()) break;
                yield return null;
            }
            titleAlpha = 0f;
            fade = 1f;
            for (float t = 0f; t < 0.6f && music.volume > 0f; t += Time.deltaTime) { music.volume = Mathf.Lerp(0.64f * GameSettings.Music, 0f, t / 0.6f); yield return null; }
            music.Stop();
            fpc.enabled = true;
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

        // ------------------------------------------------------------------ ogni fotogramma

        void Update()
        {
            if (player == null) return;
            bool isIn = IsInside(player.position);
            inside = Mathf.MoveTowards(inside, isIn ? 1f : 0f, Time.deltaTime * 1.5f);
            bool doorOpen = (frontLeft != null && frontLeft.IsOpen) || (frontRight != null && frontRight.IsOpen);
            float through = Mathf.Max(1f - inside, doorOpen ? 0.8f : 0f);
            rainSound.volume = 0.55f * Mathf.Lerp(0.55f, 1f, through) * GameSettings.Effects;
            rainFilter.cutoffFrequency = Mathf.Lerp(2000f, 22000f, through * through);

            UpdateFear();

            // in coda il papà non ti perde d'occhio: ti segue con gli occhi e la testa (fin dove si gira una testa),
            // senza voltare il corpo
            if (dadFace != null) dadFace.turnBody = !queue;
            if (queue && giustino != null) HoldLookPlayer(giustino);
        }

        /// <summary>
        /// Il cuore: parte al primo sparo e sale (volume e velocità) per una trentina di secondi; il respiro affannato arriva
        /// subito dopo. Arrivati alla macchina sfumano col nero.
        /// </summary>
        void UpdateFear()
        {
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.2f);
            if (fearStart < 0f) return;
            float t = Time.time - fearStart, k = Mathf.Clamp01(t / 30f);
            float end = escaped ? Mathf.Clamp01(1f - fade) : 1f;
            if (heart != null)
            {
                heart.volume = Mathf.Lerp(0.25f, 0.95f, k) * end * GameSettings.Effects;
                heart.pitch = Mathf.Lerp(1.05f, 1.6f, k);
            }
            if (breath != null)
            {
                if (t > 0.8f && !breath.isPlaying) breath.Play();
                breath.volume = Mathf.Clamp01((t - 0.8f) / 2f) * Mathf.Lerp(0.45f, 0.75f, k) * end * GameSettings.Effects;
            }
        }

        void Shake()
        {
            if (shake <= 0.001f || fpc == null || fpc.cam == null) return;
            float k = shake * shake, t = Time.time * 38f;
            fpc.cam.transform.localRotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 9f * k, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 9f * k, (Mathf.PerlinNoise(t, t) - 0.5f) * 5f * k);
        }

        /// <summary>Quanto sono chiusi gli occhi (0 aperti, 1 chiusi): si chiudono di scatto allo sparo, si riaprono in mezzo secondo.</summary>
        float Lids()
        {
            float d = Time.time - blinkAt;
            if (d < 0f || d > 0.5f) return 0f;
            if (d < 0.07f) return d / 0.07f;
            if (d < 0.22f) return 1f;
            float o = (d - 0.22f) / 0.28f;
            return 1f - o * o * (3f - 2f * o);
        }

        void LateUpdate()
        {
            Shake();
            // il revolver nella mano del papà
            if (gunHand != null && revolver != null && revolver.gameObject.activeInHierarchy)
            {
                Vector3 hand = gunHand.position;
                if (gunAim.HasValue)
                {
                    Vector3 d = (gunAim.Value - hand).normalized;
                    revolver.SetPositionAndRotation(hand + d * 0.06f, Quaternion.LookRotation(d, Vector3.up));
                }
                else revolver.SetPositionAndRotation(hand + Vector3.down * 0.05f, Quaternion.LookRotation(Vector3.down, giustino.transform.forward));
            }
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
            yield return new WaitForSeconds(MessaTalk.Wait(l != null ? l.speaker : who.id, said, 0.35f + said.Length * 0.042f));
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
                Vector3? at = sp != null ? sp.EyePoint : (id == "radio" && radio != null ? radio.position : (Vector3?)null);
                NpcSpeaker.NextLookAt = look;
                DialogueSystem.Bark(Speakers.Find(id), text, at, false);
                NpcSpeaker.NextLookAt = null;
                yield return new WaitForSeconds(MessaTalk.Wait(id, text, 0.5f + text.Length * 0.045f));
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
            if (sp != null && fpc != null) sp.holdLook = fpc.cam.transform;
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

        static string T(string group, string id, string fallback) => Dialogues.Text("cap3." + group, id, fallback);
        static void Objective(string s) => StoryDirector.Objective = s;

        // ------------------------------------------------------------------ schermo

        void OnGUI()
        {
            GUI.depth = -60;
            float lid = Lids();
            if (lid > 0.001f)
            {
                // le palpebre: dall'alto e dal basso, col bordo sfumato
                if (lidTex == null)
                {
                    lidTex = new Texture2D(1, 32) { wrapMode = TextureWrapMode.Clamp };
                    for (int i = 0; i < 32; i++) lidTex.SetPixel(0, i, new Color(0f, 0f, 0f, Mathf.Clamp01(i / 31f * 1.6f)));
                    lidTex.Apply();
                }
                float sh = Screen.height, half = sh * 0.5f * lid, soft = sh * 0.08f;
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, half), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, sh - half, Screen.width, half), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, half, Screen.width, soft), lidTex);                  // sfumatura sotto la palpebra di sopra
                GUI.DrawTextureWithTexCoords(new Rect(0f, sh - half - soft, Screen.width, soft), lidTex, new Rect(0f, 1f, 1f, -1f));   // e sopra quella di sotto
            }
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
            string title = !string.IsNullOrEmpty(deathTitle) ? deathTitle : endTitle;
            if (!string.IsNullOrEmpty(title))
            {
                var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h * 0.05f), alignment = TextAnchor.MiddleCenter };
                if (UiStyle.Hand != null) st.font = UiStyle.Hand;
                GUI.color = !string.IsNullOrEmpty(deathTitle) ? new Color(0.85f, 0.2f, 0.2f) : Color.white;
                GUI.Label(new Rect(0f, 0f, Screen.width, h), title, st);
                GUI.color = Color.white;
            }
        }
    }
}
