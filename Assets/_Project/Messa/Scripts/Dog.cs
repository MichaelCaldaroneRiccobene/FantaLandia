using FantaLandia.Horror.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Leone, il cane della fattoria: un cane a blocchi (corpo, testa, quattro zampe, coda) mosso dalla NavMesh.
    /// Gioca a riportare la palla: quando la lanci corre a prenderla, te la porta e aspetta davanti a te scodinzolando
    /// finché non gliela prendi dalla bocca. Se la palla finisce oltre il recinto corre fin lì, abbaia e se ne va in
    /// cuccia (BallLost). La regia può mandarlo in cuccia, farlo andare in un punto o farlo abbaiare.
    /// </summary>
    public class Dog : MonoBehaviour
    {
        public enum Mode { Idle, Fetch, Return, Offer, FenceBark, Kennel, Lying, GoTo }

        [Header("Pezzi (li collega il generatore)")]
        public Transform body;          // tutto il corpo (si abbassa quando si sdraia)
        public Transform head;
        public Transform tail;
        public Transform mouth;
        public Transform[] legs = new Transform[0]; // anteriore sx, anteriore dx, posteriore sx, posteriore dx

        [Header("Comportamento")]
        public Ball ball;
        public Transform player;
        public Vector3 kennelPoint;      // davanti alla cuccia (dove si sdraia)
        public float kennelYaw = 90f;    // dove guarda sdraiato
        public float runSpeed = 4.6f, walkSpeed = 1.4f;
        public AudioClip[] barks;        // registrati (se ci sono), altrimenti HomeAudio.Bark
        public bool playing = true;      // se falso ignora la palla

        public Mode State { get; private set; } = Mode.Idle;
        public bool ReadyToGive => State == Mode.Offer;
        public event System.Action BallLost;
        public event System.Action BallBrought;

        NavMeshAgent agent;
        float phase, tailPhase, wag = 1f, lie, nextBark, fenceBarks, thrownAt = -1f;
        Vector3 goTo, bodyRest;
        Quaternion[] legRest;
        Quaternion headRest, tailRest;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false; // si accende quando c'è la NavMesh (la cuoce la scena all'avvio)
            legRest = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++) if (legs[i] != null) legRest[i] = legs[i].localRotation;
            if (head != null) headRest = head.localRotation;
            if (tail != null) tailRest = tail.localRotation;
            if (body != null) bodyRest = body.localPosition;
        }

        public void GoToKennel() { State = Mode.Kennel; }
        public void GoTo(Vector3 p) { goTo = p; State = Mode.GoTo; }
        public void Stay() { State = Mode.Idle; }
        /// <summary>Porta al bambino la palla che ha in bocca (e aspetta che gliela prenda).</summary>
        public void Bring() { State = Mode.Return; }

        public void BallTaken()
        {
            State = Mode.Idle;
            BallBrought?.Invoke();
        }

        public void Bark(float volume = 0.8f)
        {
            AudioClip c = barks != null && barks.Length > 0 ? barks[Random.Range(0, barks.Length)] : HomeAudio.Bark(Random.Range(0, 4));
            Vector3 at = head != null ? head.position : transform.position + Vector3.up * 0.5f;
            HorrorAudio.PlayAt(c, at, volume, Random.Range(0.95f, 1.08f), 30f);
        }

        void Update()
        {
            if (agent == null) return;
            if (!agent.enabled)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) { agent.enabled = true; agent.Warp(hit.position); }
                Animate(0f);
                return;
            }
            Think();
            Animate(agent.velocity.magnitude);
        }

        void Think()
        {
            Vector3 me = transform.position;
            Vector3 kid = player != null ? player.position : me;
            float toKid = Flat(me, kid);

            // la palla lanciata: ci si corre dietro (con un attimo di ritardo, il tempo di vederla partire)
            if (playing && ball != null && ball.state == Ball.State.Flying && (State == Mode.Idle || State == Mode.Offer || State == Mode.GoTo))
            {
                if (thrownAt < 0f) thrownAt = Time.time;
                if (Time.time - thrownAt > 0.25f) { State = Mode.Fetch; thrownAt = -1f; Bark(0.5f); }
            }

            switch (State)
            {
                case Mode.Idle:
                    // ti sta vicino, a un paio di metri; ti guarda
                    if (toKid > 3.5f) Move(kid + (me - kid).normalized * 2f, toKid > 6f ? runSpeed : walkSpeed * 1.6f);
                    else { Stop(); Face(kid); }
                    wag = 1f;
                    break;

                case Mode.Fetch:
                    if (ball == null || !playing) { State = Mode.Idle; break; }
                    if (ball.IsOutside)
                    {
                        // oltre il recinto: corre fin lì e abbaia
                        State = Mode.FenceBark;
                        goTo = ClampToYard(ball.transform.position, 1.2f);
                        fenceBarks = 0f;
                        nextBark = Time.time + 1.5f;
                        BallLost?.Invoke();
                        break;
                    }
                    Move(ball.transform.position, runSpeed);
                    if (ball.state == Ball.State.Ground && Flat(me, ball.transform.position) < 0.7f)
                    {
                        ball.Carry(mouth);
                        State = Mode.Return;
                    }
                    else if (ball.state == Ball.State.Held || ball.state == Ball.State.InMouth) State = Mode.Idle;
                    wag = 1.5f;
                    break;

                case Mode.Return:
                    Move(kid + (me - kid).normalized * 0.9f, runSpeed * 0.8f);
                    if (toKid < 1.3f) State = Mode.Offer;
                    wag = 1.5f;
                    break;

                case Mode.Offer:
                    Stop();
                    Face(kid);
                    wag = 2f;
                    if (toKid > 2.6f) State = Mode.Return; // ti sei allontanato: te la riporta
                    break;

                case Mode.FenceBark:
                    Move(goTo, runSpeed);
                    if (Flat(me, goTo) < 1f)
                    {
                        Stop();
                        if (ball != null) Face(ball.transform.position);
                        if (Time.time > nextBark)
                        {
                            Bark();
                            fenceBarks++;
                            nextBark = Time.time + Random.Range(0.9f, 1.4f);
                            if (fenceBarks >= 4) State = Mode.Kennel;
                        }
                    }
                    wag = 0.4f;
                    break;

                case Mode.Kennel:
                    Move(kennelPoint, walkSpeed);
                    wag = 0.3f;
                    if (Flat(me, kennelPoint) < 0.35f) State = Mode.Lying;
                    break;

                case Mode.Lying:
                    Stop();
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, kennelYaw, 0f), 90f * Time.deltaTime);
                    wag = 0.15f;
                    break;

                case Mode.GoTo:
                    Move(goTo, walkSpeed * 1.5f);
                    if (Flat(me, goTo) < 0.4f) { Stop(); Face(kid); }
                    wag = 1f;
                    break;
            }
        }

        Vector3 ClampToYard(Vector3 p, float margin)
        {
            Vector4 y = ball != null ? ball.yard : new Vector4(-1000f, -1000f, 1000f, 1000f);
            p.x = Mathf.Clamp(p.x, y.x + margin, y.z - margin);
            p.z = Mathf.Clamp(p.z, y.y + margin, y.w - margin);
            return p;
        }

        void Move(Vector3 target, float speed)
        {
            agent.speed = speed;
            agent.isStopped = false;
            if (Flat(agent.destination, target) > 0.3f) agent.SetDestination(target);
        }

        void Stop()
        {
            if (!agent.isStopped) { agent.isStopped = true; agent.velocity = Vector3.zero; }
        }

        void Face(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * Time.deltaTime);
        }

        void Animate(float speed)
        {
            float run = Mathf.Clamp01(speed / runSpeed);
            phase += Time.deltaTime * (4f + speed * 3.2f);
            float swing = Mathf.Lerp(8f, 38f, run) * Mathf.Clamp01(speed / 0.3f);
            bool lying = State == Mode.Lying;
            lie = Mathf.MoveTowards(lie, lying ? 1f : 0f, Time.deltaTime * 1.5f);
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                // trotto: zampe in diagonale insieme (anteriore sx con posteriore dx)
                float s = (i == 0 || i == 3) ? 1f : -1f;
                float a = Mathf.Sin(phase) * swing * s;
                float fold = lie * (i < 2 ? -80f : 80f); // sdraiato: le zampe davanti in avanti, quelle dietro piegate indietro
                legs[i].localRotation = legRest[i] * Quaternion.Euler(a + fold, 0f, 0f);
            }
            if (body != null) body.localPosition = bodyRest + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * 0.03f * run - lie * 0.22f);
            tailPhase += Time.deltaTime * (6f + wag * 8f);
            if (tail != null) tail.localRotation = tailRest * Quaternion.Euler(-15f * (1f - Mathf.Clamp01(wag)) , Mathf.Sin(tailPhase) * 12f * (0.5f + wag * 1.5f), 0f);
            if (head != null)
            {
                // la testa guarda il bambino (entro un angolo), un po' bassa quando è sdraiato
                Quaternion look = headRest;
                if (player != null && !lying)
                {
                    Vector3 d = transform.InverseTransformPoint(player.position + Vector3.up * 1f) - head.localPosition;
                    float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -50f, 50f);
                    float pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -30f, 20f);
                    look = headRest * Quaternion.Euler(pitch, yaw, 0f);
                }
                else if (lying) look = headRest * Quaternion.Euler(20f, 0f, 0f);
                head.localRotation = Quaternion.Slerp(head.localRotation, look, Time.deltaTime * 6f);
            }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
