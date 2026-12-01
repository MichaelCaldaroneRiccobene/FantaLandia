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
        [Tooltip("Dove vanno i fedeli usciti (posteggio, davanti e accanto alla chiesa)")]
        public Transform[] outsideSpots;

        [Header("Posti e punti")]
        public Transform momSeat;          // il posto della mamma (ultima fila)
        public Seat kidSeat;               // il posto del figliolo, accanto a lei
        public Transform entranceOutside;  // davanti alla porta della chiesa
        public Transform momWaitOutside;   // dove la mamma si ferma a chiacchierare dopo la messa
        public Transform[] friendSpots;    // Jeff, Earl, Peggy attorno a lei
        public Transform carDoor;          // la portiera del passeggero
        public Transform organPoint;       // da dove viene la musica
        public Transform[] buzzingPoles;   // i pali vicino al posteggio
        public Transform crowdCenter;      // dove nascono risate e applausi

        [Header("Sermone (segnaposto)")]
        [Tooltip("Una riga per battuta: 'testo' (il pastore), 'id|testo' (un altro), '@risata', '@applauso', '@silenzio 3'")]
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
            "jeff|Marilù! Che bella messa, eh?\n" +
            "marilu|Bellissima. Il pastore oggi era ispirato.\n" +
            "peggy|E il tuo ometto si è comportato benissimo.\n" +
            "earl|Giustino non viene mai, eh?\n" +
            "marilu|Lo conosci. Ha la fattoria.\n" +
            "jeff|Prima o poi verrà anche lui.\n" +
            "peggy|Allora ci vediamo domenica.";

        FirstPersonController fpc;
        Transform player;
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
            fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) player = fpc.transform;
            if (organPoint != null)
            {
                organ = HorrorAudio.CreateLoop(organPoint, ChurchAudio.Organ(), 0.55f * GameSettings.Music, true, 140f);
                organ.minDistance = 8f;
                organ.Play();
            }
            if (buzzingPoles != null)
                foreach (var p in buzzingPoles)
                    if (p != null) HorrorAudio.CreateLoop(p, ChurchAudio.PoleBuzz(), 0.18f * GameSettings.Effects, true, 9f).Play();
            StartCoroutine(Main());
        }

        // ------------------------------------------------------------------ la storia

        IEnumerator Main()
        {
            yield return null; // gli agenti si attivano dopo la NavMesh
            yield return null;
            SeatCongregation();
            if (fpc != null) fpc.inputLocked = true;

            // --- 1. il posteggio: portiere, schermo che si apre
            HorrorAudio.Play2D(ChurchAudio.CarDoor(), 0.7f);
            yield return new WaitForSeconds(0.45f);
            HorrorAudio.Play2D(ChurchAudio.CarDoor(), 0.6f, 1.1f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 2.5f) { fade = t; yield return null; }
            fade = 0f;
            if (fpc != null) fpc.inputLocked = false;

            DialogueSystem.Bark(Speakers.Marilu, "Dai, seguimi, andiamo.", Eye(marilu));
            yield return new WaitForSeconds(1.2f);

            // --- 2. davanti alla chiesa (i fumatori salutano quando passi)
            StartCoroutine(GreetingsOnTheWay());
            yield return Lead(marilu, entranceOutside.position, 7f);
            while (Flat(player.position, entranceOutside.position) > 3f) yield return null;

            // --- 3–4. dentro, ultime file: la mamma si siede, il figliolo accanto a lei
            StartCoroutine(MomSits());
            TutorialHint.Show("Messa", "Siediti accanto alla mamma  (<b>E</b>)", 10f);
            while (fpc != null && !fpc.IsSeated) yield return null;
            fpc.canStandUp = false;
            yield return new WaitForSeconds(4f);

            // --- 5. il sermone
            yield return FadeOrgan(0f, 3f);
            yield return Sermon();
            yield return FadeOrgan(0.55f, 4f);

            // --- 6. l'uscita
            fpc.canStandUp = true;
            TutorialHint.Show("Messa", "Alzati ed esci con la mamma  (<b>WASD</b>)", 8f);
            while (fpc.IsSeated) yield return null;
            StartCoroutine(CongregationLeaves(5f));
            var mom = Actor(marilu);
            marilu.StandUp(momSeat.position + momSeat.forward * 0.7f);
            yield return new WaitForSeconds(1.2f);
            yield return Lead(marilu, momWaitOutside.position, 8f);
            while (Flat(player.position, momWaitOutside.position) > 4f) yield return null;
            DialogueSystem.Bark(Speakers.Marilu, "Aspetta qui con me, figliolo.", Eye(marilu));
            yield return mom.FaceTowards(player.position, 0.5f);

            // --- 7. gli amici della mamma: si chiacchiera; il figliolo può ascoltare o girare per il posteggio
            for (float w = 0f; w < 45f && !FriendsArrived(); w += Time.deltaTime) yield return null;
            foreach (var f in new[] { jeff, earl, peggy }) if (f != null) StartCoroutine(Actor(f).FaceTowards(marilu.transform.position, 0.6f));
            yield return mom.FaceTowards(jeff != null ? jeff.transform.position : player.position, 0.6f);
            yield return Talk(parkingTalk, marilu, 500f); // il figliolo può girare per tutto il posteggio
            yield return new WaitForSeconds(1.5f);

            // --- la fine: alla macchina
            DialogueSystem.Bark(Speakers.Marilu, "Figliolo, vai alla macchina. Ti raggiungo subito.", Eye(marilu));
            TutorialHint.Show("Messa", "Vai alla macchina", 8f);
            while (Flat(player.position, carDoor.position) > 1.6f) yield return null;
            if (fpc != null) fpc.inputLocked = true;
            HorrorAudio.Play2D(ChurchAudio.CarDoor(), 0.7f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f) { fade = t; yield return null; }
            fade = 1f;
            endTitle = "Fine del capitolo 1";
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

        IEnumerator MomSits()
        {
            yield return Actor(marilu).SitOn(momSeat, momSeat.position + momSeat.forward * 0.7f, pewSeatHeight);
        }

        /// <summary>Chi fuma davanti alla chiesa saluta mamma e figlio quando passano.</summary>
        IEnumerator GreetingsOnTheWay()
        {
            while (Flat(player.position, entranceOutside.position) > 9f) yield return null;
            var hank = NpcSpeaker.Find("hank");
            DialogueSystem.Bark(Speakers.Hank, "Buongiorno, Marilù! Ciao, giovanotto.", hank != null ? hank.EyePoint : entranceOutside.position + Vector3.up * 1.6f, true);
            yield return new WaitForSeconds(2.2f);
            DialogueSystem.Bark(Speakers.Marilu, "Buongiorno a voi!", Eye(marilu), true);
        }

        /// <summary>Un personaggio va verso 'target'; se il figliolo resta indietro si ferma e lo chiama.</summary>
        IEnumerator Lead(CharacterMotor m, Vector3 target, float waitDistance)
        {
            float nextCall = 0f;
            m.SetGait(Gait.Walk);
            while (Flat(m.transform.position, target) > 0.5f)
            {
                if (player != null && Flat(player.position, m.transform.position) > waitDistance)
                {
                    m.MoveTo(m.transform.position, false);
                    if (Time.time > nextCall)
                    {
                        nextCall = Time.time + 9f;
                        StartCoroutine(Actor(m).FaceTowards(player.position, 0.5f));
                        DialogueSystem.Bark(Speakers.Marilu, "Figliolo, dai! Non restare indietro.", Eye(m));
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
            float from = organ.volume, target = to * GameSettings.Music;
            if (to > 0f && !organ.isPlaying) organ.Play();
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { organ.volume = Mathf.Lerp(from, target, t); yield return null; }
            organ.volume = target;
            if (to <= 0f) organ.Pause();
        }

        // ------------------------------------------------------------------ sermone e conversazioni

        IEnumerator Sermon()
        {
            Vector3 pulpit = Eye(pastor);
            foreach (string raw in sermon.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("@risata")) { Crowd(ChurchAudio.Laughter(), 0.8f); yield return new WaitForSeconds(3.4f); continue; }
                if (line.StartsWith("@applauso")) { Crowd(ChurchAudio.Applause(), 0.75f); yield return new WaitForSeconds(4.6f); continue; }
                if (line.StartsWith("@silenzio"))
                {
                    float s = 3f;
                    float.TryParse(line.Substring(9).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s);
                    yield return new WaitForSeconds(Mathf.Max(0.5f, s));
                    continue;
                }
                Speaker who = Speakers.Pastore;
                Vector3 at = pulpit;
                int bar = line.IndexOf('|');
                if (bar > 0)
                {
                    who = Speakers.Find(line.Substring(0, bar));
                    line = line.Substring(bar + 1);
                    at = who == Speakers.Marilu ? Eye(marilu) : pulpit;
                }
                DialogueSystem.Bark(who, line, at);
                yield return new WaitForSeconds(2.6f + line.Length * 0.055f);
            }
        }

        void Crowd(AudioClip clip, float volume)
        {
            Vector3 p = crowdCenter != null ? crowdCenter.position : pastor.transform.position;
            HorrorAudio.PlayAt(clip, p, volume, Random.Range(0.96f, 1.04f), 90f);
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
        IEnumerator CongregationLeaves(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (congregation == null) yield break;
            var order = new List<int>();
            for (int i = 0; i < congregation.Length; i++) order.Add(i);
            // le file in fondo (le ultime del vettore) escono prima: sono più vicine alla porta
            order.Sort((a, b) => b.CompareTo(a));
            int spot = 0;
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k];
                var m = congregation[i];
                if (m == null) continue;
                Vector3 target;
                if (m == jeff && friendSpots.Length > 0) target = friendSpots[0].position;
                else if (m == earl && friendSpots.Length > 1) target = friendSpots[1].position;
                else if (m == peggy && friendSpots.Length > 2) target = friendSpots[2].position;
                else target = outsideSpots[spot++ % outsideSpots.Length].position + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
                StartCoroutine(LeaveChurch(m, congregationSeats[i], target));
                // a gruppetti: qualcuno insieme, poi una pausa
                yield return new WaitForSeconds(k % 4 == 3 ? Random.Range(1.5f, 3f) : Random.Range(0.1f, 0.5f));
            }
        }

        IEnumerator LeaveChurch(CharacterMotor m, Transform seat, Vector3 target)
        {
            m.StandUp(seat.position + seat.forward * 0.7f);
            yield return new WaitForSeconds(1.3f);
            yield return Actor(m).WalkTo(target, Gait.Walk, 90f);
            // arrivati: si girano verso chi gli sta vicino (chiacchiere)
            yield return Actor(m).FaceTowards(target + Random.insideUnitSphere * 3f, 0.6f);
        }

        // ------------------------------------------------------------------ schermo

        void OnGUI()
        {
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
