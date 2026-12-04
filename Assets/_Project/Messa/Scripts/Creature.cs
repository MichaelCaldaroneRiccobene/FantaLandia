using FantaLandia.Horror.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Uno dei "figli" del mostro: piccolo (mezzo metro), pelle grigia come la creatura di Guys Night, troppe zampe
    /// sottili, una bocca tonda con i denti in cerchio, occhi lattiginosi. Corre basso e veloce (zampe animate dal
    /// codice, a due a due sfasate), salta allo stomaco di una vittima, ci si attacca dimenandosi e ci entra dentro.
    /// La regia lo comanda: <see cref="RunTo"/>, <see cref="Attack"/>, <see cref="Wander"/>.
    /// </summary>
    public class Creature : MonoBehaviour
    {
        public enum State { Idle, Run, Chase, Leap, Attached, Gone, Wander, Burning, Dead }

        [Header("Pezzi (li collega il generatore)")]
        public Transform body;
        public Transform mouth;
        public Transform[] legs = new Transform[0];   // le anche (a coppie: sinistra, destra)
        public Transform[] knees = new Transform[0];

        public float speed = 7f;
        public State Current { get; private set; } = State.Idle;

        NavMeshAgent agent;
        Vector3 target, leapFrom, wanderCenter;
        Transform victim;
        float stomach, leapT, attachedT, phase, mouthPhase, nextScreech, nextWander;
        System.Action onHit;
        bool hit;
        Quaternion[] legRest, kneeRest;
        Vector3 baseScale;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            legRest = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++) if (legs[i] != null) legRest[i] = legs[i].localRotation;
            kneeRest = new Quaternion[knees.Length];
            for (int i = 0; i < knees.Length; i++) if (knees[i] != null) kneeRest[i] = knees[i].localRotation;
            baseScale = transform.localScale;
            phase = Random.value * 10f;
        }

        /// <summary>Corre in un punto (e lì si ferma, guardandosi intorno).</summary>
        public void RunTo(Vector3 p) { target = p; Current = State.Run; }

        /// <summary>Gira a scatti attorno a un punto (annusando, in attesa).</summary>
        public void Wander(Vector3 center) { wanderCenter = center; Current = State.Wander; nextWander = 0f; }

        /// <summary>
        /// Prende fuoco: si dimena e corre a scatti di qua e di là strillando, si annerisce, poi si accartoccia a terra
        /// con le zampe chiuse sotto di sé e resta lì (morta).
        /// </summary>
        public void Burn()
        {
            if (Current == State.Burning || Current == State.Dead || Current == State.Gone) return;
            if (transform.parent != null && Current == State.Attached) transform.SetParent(null, true);
            Current = State.Burning;
            burnT = 0f;
            nextWander = 0f;
            wanderCenter = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var m = renderers[i].sharedMaterial;
                baseColors[i] = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.gray;
            }
            HorrorAudio.PlayAt(StationSounds.Screech(Random.Range(0, 3)), transform.position, 1f, Random.Range(1.1f, 1.35f), 30f);
        }
        /// <summary>Si ferma dov'è (la muove qualcun altro: la regia).</summary>
        public void Stand() { Current = State.Idle; }

        /// <summary>Colpita (un colpo di fucile): si accartoccia subito a terra, senza bruciare.</summary>
        public void Die()
        {
            if (Current == State.Dead || Current == State.Gone) return;
            if (transform.parent != null) transform.SetParent(null, true);
            Current = State.Dead;
            burnT = 0f;
            if (agent != null && agent.enabled) agent.enabled = false;
        }
        float burnT;
        Renderer[] renderers;
        Color[] baseColors;

        void Char(float k)
        {
            if (renderers == null) return;
            var mpb = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", Color.Lerp(baseColors[i], new Color(0.05f, 0.04f, 0.035f), k));
                renderers[i].SetPropertyBlock(mpb);
            }
        }

        /// <summary>Insegue la vittima e le salta allo stomaco ('stomachHeight' da terra); 'hit' quando la tocca.</summary>
        public void Attack(Transform who, float stomachHeight, System.Action hitCallback)
        {
            victim = who;
            stomach = stomachHeight;
            onHit = hitCallback;
            hit = false;
            Current = State.Chase;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float moveSpeed = 0f;
            switch (Current)
            {
                case State.Run:
                    moveSpeed = Move(target, 0.3f);
                    if (Flat(transform.position, target) < 0.4f) Current = State.Idle;
                    break;
                case State.Wander:
                    if (Time.time > nextWander) { nextWander = Time.time + Random.Range(0.6f, 1.6f); target = wanderCenter + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f)); }
                    moveSpeed = Move(target, 0.3f, 0.5f);
                    break;
                case State.Burning:
                {
                    burnT += dt;
                    if (Time.time > nextWander)
                    {
                        nextWander = Time.time + Random.Range(0.25f, 0.6f);
                        target = wanderCenter + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
                        if (Random.value < 0.5f) HorrorAudio.PlayAt(StationSounds.Screech(Random.Range(0, 3)), transform.position, 0.7f, Random.Range(1.15f, 1.4f), 25f);
                    }
                    moveSpeed = Move(target, 0.2f, Mathf.Lerp(0.9f, 0.2f, burnT / 2.6f));
                    transform.localRotation *= Quaternion.Euler(0f, Mathf.Sin(Time.time * 37f) * 6f, 0f);
                    Char(Mathf.Clamp01(burnT / 2.2f));
                    if (burnT > 2.6f)
                    {
                        Current = State.Dead;
                        burnT = 0f;
                        if (agent != null && agent.enabled) agent.enabled = false;
                    }
                    break;
                }
                case State.Dead:
                {
                    // le zampe si chiudono sotto il corpo, il corpo si abbassa e si ribalta un po' su un fianco
                    burnT += dt;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(burnT / 0.8f));
                    for (int i = 0; i < legs.Length; i++)
                    {
                        if (legs[i] == null) continue;
                        float side = i % 2 == 0 ? -1f : 1f;
                        legs[i].localRotation = legRest[i] * Quaternion.Euler(0f, 0f, -side * 70f * k);
                        if (i < knees.Length && knees[i] != null) knees[i].localRotation = kneeRest[i] * Quaternion.Euler(0f, 0f, side * 80f * k);
                    }
                    if (body != null) body.localPosition = Vector3.down * 0.12f * k;
                    Char(1f);
                    return;                                           // niente più animazione delle zampe
                }
                case State.Chase:
                    if (victim == null) { Current = State.Idle; break; }
                    moveSpeed = Move(victim.position, 0.2f);
                    if (Flat(transform.position, victim.position) < 1.5f) StartLeap();
                    break;
                case State.Leap:
                {
                    leapT += dt / 0.32f;
                    Vector3 to = StomachPoint();
                    Vector3 p = Vector3.Lerp(leapFrom, to, leapT) + Vector3.up * Mathf.Sin(Mathf.Clamp01(leapT) * Mathf.PI) * 0.45f;
                    transform.position = p;
                    Vector3 d = to - leapFrom; d.y = 0f;
                    if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(-35f, 0f, 0f);
                    if (leapT >= 1f)
                    {
                        Current = State.Attached;
                        attachedT = 0f;
                        transform.SetParent(victim, true);
                    }
                    break;
                }
                case State.Attached:
                {
                    // attaccato allo stomaco: si dimena, poi entra dentro (si rimpicciolisce e sparisce)
                    attachedT += dt;
                    if (!hit && attachedT > 0.05f) { hit = true; onHit?.Invoke(); }
                    transform.localRotation *= Quaternion.Euler(Mathf.Sin(Time.time * 40f) * 4f, Mathf.Sin(Time.time * 33f) * 5f, 0f);
                    if (attachedT > 1.4f)
                    {
                        float k = Mathf.Clamp01(1f - (attachedT - 1.4f) / 1.1f);
                        transform.localScale = baseScale * k;
                        if (k <= 0f) { Current = State.Gone; gameObject.SetActive(false); }
                    }
                    moveSpeed = 3f;   // le zampe si agitano
                    break;
                }
            }
            Animate(moveSpeed, dt);
            if ((Current == State.Chase || Current == State.Run) && Time.time > nextScreech)
            {
                nextScreech = Time.time + Random.Range(1.5f, 4f);
                HorrorAudio.PlayAt(StationSounds.Screech(Random.Range(0, 3)), transform.position, 0.35f, Random.Range(0.9f, 1.2f), 18f);
            }
        }

        Vector3 StomachPoint() => victim.position + Vector3.up * stomach + victim.forward * 0.18f;

        void StartLeap()
        {
            if (agent != null && agent.enabled) agent.enabled = false;
            leapFrom = transform.position;
            leapT = 0f;
            Current = State.Leap;
            HorrorAudio.PlayAt(StationSounds.Screech(Random.Range(0, 3)), transform.position, 0.8f, Random.Range(0.85f, 1.1f), 25f);
        }

        /// <summary>Si muove verso un punto: con la NavMesh se c'è, sennò dritto. Restituisce la velocità.</summary>
        float Move(Vector3 p, float stop, float speedK = 1f)
        {
            if (agent != null)
            {
                if (!agent.enabled && NavMesh.SamplePosition(transform.position, out NavMeshHit h, 2f, NavMesh.AllAreas)) { agent.enabled = true; agent.Warp(h.position); }
                if (agent.enabled && agent.isOnNavMesh)
                {
                    agent.speed = speed * speedK;
                    agent.stoppingDistance = stop;
                    if (Flat(agent.destination, p) > 0.3f) agent.SetDestination(p);
                    return agent.velocity.magnitude;
                }
            }
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.magnitude < stop) return 0f;
            Vector3 step = d.normalized * speed * speedK * Time.deltaTime;
            transform.position += step;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized), 720f * Time.deltaTime);
            return speed * speedK;
        }

        void Animate(float v, float dt)
        {
            // zampe a gruppi alterni (come gli insetti): 0,3,4,7 insieme, 1,2,5,6 insieme
            phase += dt * (6f + v * 3.5f);
            float k = Mathf.Clamp01(v / 2f);
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                int pair = i / 2;
                bool groupA = (pair % 2 == 0) == (i % 2 == 0);
                float p = phase + (groupA ? 0f : Mathf.PI);
                float side = i % 2 == 0 ? -1f : 1f;
                float swing = Mathf.Sin(p) * 28f * k + Mathf.Sin(Time.time * 3f + i) * 3f;     // avanti/indietro (un fremito anche da ferma)
                float lift = Mathf.Max(0f, Mathf.Cos(p)) * 25f * k;
                legs[i].localRotation = legRest[i] * Quaternion.Euler(0f, swing, side * lift);
                if (i < knees.Length && knees[i] != null) knees[i].localRotation = kneeRest[i] * Quaternion.Euler(0f, 0f, -side * lift * 0.8f);
            }
            if (body != null) body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.015f * k, 0f);
            if (mouth != null)
            {
                // la bocca tonda si apre e si chiude (i denti in cerchio si allargano)
                mouthPhase += dt * (Current == State.Attached ? 14f : 4f);
                float o = 1f + 0.18f * Mathf.Sin(mouthPhase);
                mouth.localScale = new Vector3(o, o, 1f);
            }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
