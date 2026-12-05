using FantaLandia.Horror.Audio;
using FantaLandia.Horror.World;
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
        public enum Mode { Idle, Fetch, Return, Offer, FenceBark, Kennel, Lying, GoTo, BarkAt }

        [Header("Pezzi (li collega il generatore)")]
        public Transform body;          // tutto il corpo (si abbassa, si inclina, si siede)
        public Transform chest;         // il busto (respira)
        public Transform head;
        public Transform jaw;           // la mandibola (si apre per abbaiare, ansimare, tenere la palla)
        public Transform tongue;        // la lingua (fuori quando ansima)
        public Transform[] ears = new Transform[0];
        public Transform tail, tailTip;
        public Transform mouth;         // tra le mascelle: lì sta la palla
        public Transform[] legs = new Transform[0];  // anche (anteriore sx, anteriore dx, posteriore sx, posteriore dx)
        public Transform[] knees = new Transform[0]; // ginocchia/garretti, nello stesso ordine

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
        float phase, tailPhase, wag = 1f, wagSmooth = 1f, lie, nextBark, fenceBarks, thrownAt = -1f;
        Vector3 goTo, bodyRest;
        Quaternion[] legRest, kneeRest, earRest;
        Quaternion headRest, tailRest, tailTipRest, jawRest, bodyRotRest;
        Vector3 chestScale = Vector3.one;

        // l'animazione procedurale
        float sit, sniff, bow, hop, pant, barkOpen, tilt, tiltTarget, lookAround, lean, gaitBlend, still;
        float nextIdleAct, idleActUntil;
        int idleAct;                     // 0 niente, 1 seduto, 2 annusa, 3 si guarda intorno, 4 si scrolla
        float offerBark;
        float lastYaw, shake, turnStep, earTwitch, earTwitchSide, nextTwitch;
        Vector3[] earVel;
        float[] earAng;
        Vector3 lastPos;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false; // si accende quando c'è la NavMesh (la cuoce la scena all'avvio)
            legRest = Rest(legs);
            kneeRest = Rest(knees);
            earRest = Rest(ears);
            earAng = new float[ears.Length];
            earVel = new Vector3[ears.Length];
            if (head != null) headRest = head.localRotation;
            if (tail != null) tailRest = tail.localRotation;
            if (tailTip != null) tailTipRest = tailTip.localRotation;
            if (jaw != null) jawRest = jaw.localRotation;
            if (body != null) { bodyRest = body.localPosition; bodyRotRest = body.localRotation; }
            if (chest != null) chestScale = chest.localScale;
            lastYaw = transform.eulerAngles.y;
            lastPos = transform.position;
            nextIdleAct = Time.time + Random.Range(3f, 6f);
        }

        static Quaternion[] Rest(Transform[] t)
        {
            var r = new Quaternion[t.Length];
            for (int i = 0; i < t.Length; i++) if (t[i] != null) r[i] = t[i].localRotation;
            return r;
        }

        public void GoToKennel() { State = Mode.Kennel; }
        public void GoTo(Vector3 p) { goTo = p; State = Mode.GoTo; }
        public void Stay() { State = Mode.Idle; }
        /// <summary>Porta al bambino la palla che ha in bocca (e aspetta che gliela prenda).</summary>
        public void Bring() { State = Mode.Return; }
        /// <summary>Va a prendere la palla dov'è (anche se nessuno l'ha lanciata) e la porta al bambino.</summary>
        public void FetchBall() { State = Mode.Fetch; }

        /// <summary>Corre in un punto e abbaia senza smettere verso 'target' (la porta, dopo gli spari).</summary>
        public void BarkAt(Vector3 standPoint, Vector3 target) { goTo = standPoint; barkTarget = target; playing = false; State = Mode.BarkAt; }
        Vector3 barkTarget;
        float stepDist;

        public void BallTaken()
        {
            State = Mode.Idle;
            BallBrought?.Invoke();
        }

        float lastBarkPitch = 1f;

        public void Bark(float volume = 0.8f)
        {
            AudioClip c = barks != null && barks.Length > 0 ? barks[Random.Range(0, barks.Length)] : HomeSounds.Bark();
            Vector3 at = head != null ? head.position : transform.position + Vector3.up * 0.5f;
            // ogni "bau" un po' diverso: il tono cambia ogni volta (mai uguale al precedente)
            float pitch = Random.Range(0.86f, 1.16f);
            if (Mathf.Abs(pitch - lastBarkPitch) < 0.06f) pitch = lastBarkPitch + (pitch > lastBarkPitch ? 0.08f : -0.08f);
            lastBarkPitch = Mathf.Clamp(pitch, 0.84f, 1.18f);
            HorrorAudio.PlayAt(c, at, volume, lastBarkPitch, 30f);
            barkOpen = 1f; // la bocca si apre col "bau"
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
            Kick(agent.velocity.magnitude);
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
                    if (ball.state == Ball.State.Held || ball.state == Ball.State.InMouth) { State = Mode.Idle; break; }
                    {
                        // corre dove la palla sta andando (non dove è adesso) e la prende al volo appena è bassa e vicina,
                        // anche se rotola ancora: non aspetta che si fermi
                        Vector3 bp = ball.transform.position, v = ball.Velocity;
                        v.y = 0f;
                        Vector3 lead = bp + v * Mathf.Clamp(Flat(me, bp) / runSpeed, 0f, 0.8f);
                        Move(Flat(me, bp) < 1.5f ? bp : lead, runSpeed);
                        bool low = bp.y < me.y + 0.55f;
                        if ((ball.state == Ball.State.Ground || ball.state == Ball.State.Flying) && low && Flat(me, bp) < 0.8f && v.magnitude < 8f)
                        {
                            ball.Carry(mouth);
                            State = Mode.Return;
                        }
                    }
                    wag = 1.5f;
                    break;

                case Mode.Return:
                    offerBark = 0f;
                    Move(kid + (me - kid).normalized * 0.9f, runSpeed * 0.8f);
                    if (toKid < 1.3f) State = Mode.Offer;
                    wag = 1.5f;
                    break;

                case Mode.Offer:
                    Stop();
                    Face(kid);
                    wag = 2f;
                    // ti chiede di giocare: ogni tanto un piccolo "bau" (con la palla in bocca, soffocato)
                    if (offerBark == 0f) offerBark = Time.time + Random.Range(4f, 6f);
                    if (Time.time > offerBark) { offerBark = Time.time + Random.Range(5f, 8f); Bark(0.35f); }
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

                case Mode.BarkAt:
                    Move(goTo, runSpeed);
                    if (Flat(me, goTo) < 0.6f)
                    {
                        Stop();
                        Face(barkTarget);
                        if (Time.time > nextBark) { Bark(1f); nextBark = Time.time + Random.Range(0.55f, 1.2f); }
                    }
                    wag = 0.2f;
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

        /// <summary>Le zampe sollevano fili d'erba (sul prato) o polvere (sulla ghiaia) mentre cammina e corre.</summary>
        void Kick(float speed)
        {
            if (speed < 0.5f) return;
            stepDist += speed * Time.deltaTime;
            float every = Mathf.Lerp(0.45f, 0.3f, Mathf.Clamp01(speed / runSpeed));
            if (stepDist < every) return;
            stepDist = 0f;
            Vector3 foot = transform.position + transform.forward * Random.Range(-0.25f, 0.25f) + transform.right * Random.Range(-0.1f, 0.1f);
            var surf = Physics.Raycast(foot + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.5f, ~(1 << 2), QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponent<FootstepSurface>() : null;
            float k = Mathf.Clamp01(speed / runSpeed);
            Vector3 push = -transform.forward * (0.6f * k);
            if (surf != null && surf.surface == Surface.Gravel)
                MessaFx.Dust(foot + Vector3.up * 0.03f, new Color(0.6f, 0.56f, 0.5f, 0.3f), 2, 0.3f, 0.14f, 0.8f);
            else
                MessaFx.Bits(foot, new Color(0.35f, 0.5f, 0.2f), new Color(0.5f, 0.62f, 0.28f), 1 + Mathf.RoundToInt(2 * k), 0.9f + k, 0.35f, 0.025f, 0.8f, push);
        }

        // ------------------------------------------------------------------ animazione procedurale

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static float Damp(float cur, float to, float speed) => Mathf.Lerp(cur, to, 1f - Mathf.Exp(-speed * Time.deltaTime));

        /// <summary>
        /// Tutto il corpo, ogni fotogramma: andatura (passo, trotto, galoppo) con zampe a due segmenti che si alzano e
        /// spingono, corpo che rimbalza e si inclina in curva, testa che segue il bambino o la palla, orecchie che
        /// ballonzolano (molle), coda che scodinzola secondo l'umore, respiro e fiatone dopo le corse, bocca che si apre
        /// per abbaiare o tenere la palla. Da fermo fa cose da cane: si siede, annusa per terra, si guarda intorno, si
        /// scrolla. Se hai la palla in mano si mette nell'"inchino" da gioco e saltella, impaziente.
        /// </summary>
        void Animate(float speed)
        {
            float dt = Time.deltaTime;
            // girandosi da fermo le zampe fanno qualche passo sul posto (come camminare piano)
            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, 0.0001f);
            lastYaw = yaw;
            turnStep = Damp(turnStep, Mathf.Clamp(Mathf.Abs(yawRate) * Mathf.Deg2Rad * 0.4f, 0f, 1.2f), 10f);
            speed = Mathf.Max(speed, turnStep);
            float run = Mathf.Clamp01(speed / runSpeed);
            bool moving = speed > 0.15f;
            bool lying = State == Mode.Lying;
            bool hasBall = ball != null && ball.state == Ball.State.InMouth;
            bool kidHasBall = ball != null && Ball.Held == ball && playing && (State == Mode.Idle || State == Mode.GoTo);

            // --- quanto sta fermo, e le "cose da cane" quando è fermo da un po'
            still = moving ? 0f : still + dt;
            if (moving || lying || kidHasBall || State == Mode.Offer || State == Mode.FenceBark) { idleAct = 0; nextIdleAct = Time.time + Random.Range(3f, 7f); }
            else if (idleAct == 0 && Time.time > nextIdleAct && still > 1.5f)
            {
                idleAct = 1 + Random.Range(0, 4);
                idleActUntil = Time.time + (idleAct == 1 ? Random.Range(6f, 12f) : idleAct == 4 ? 1.1f : Random.Range(2.5f, 4.5f));
                if (idleAct == 4) shake = 1f;
            }
            else if (idleAct != 0 && Time.time > idleActUntil) { idleAct = 0; nextIdleAct = Time.time + Random.Range(4f, 9f); }

            sit = Damp(sit, idleAct == 1 ? 1f : 0f, 5f);
            sniff = Damp(sniff, idleAct == 2 ? 1f : 0f, 4f);
            lookAround = Damp(lookAround, idleAct == 3 ? 1f : 0f, 3f);
            bow = Damp(bow, kidHasBall && !moving ? 1f : 0f, 6f);
            lie = Mathf.MoveTowards(lie, lying ? 1f : 0f, dt * 1.5f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 0.9f);

            // fiatone: sale correndo, scende piano da fermo
            pant = Mathf.Clamp01(pant + (run > 0.6f ? dt * 0.12f : -dt * 0.04f));
            barkOpen = Mathf.MoveTowards(barkOpen, 0f, dt * 5f);

            // --- andatura: dal passo (zampe una per volta) al trotto (diagonali insieme) al galoppo (davanti insieme, dietro insieme)
            float cadence = Mathf.Lerp(3.2f, 2.3f, run) * (0.6f + speed);
            phase += dt * cadence * Mathf.PI * 0.5f * (moving ? 1f : 0.3f);
            gaitBlend = Damp(gaitBlend, run, 4f);
            float gallop = Smooth((gaitBlend - 0.6f) / 0.3f);
            float swing = Mathf.Lerp(14f, 34f, run) * Smooth(speed / 0.4f);
            float lift = Mathf.Lerp(28f, 70f, run) * Smooth(speed / 0.4f);
            // fasi di ogni zampa: [ant sx, ant dx, post sx, post dx]
            float[] walk = { 0f, Mathf.PI, Mathf.PI * 1.5f, Mathf.PI * 0.5f };
            float[] trot = { 0f, Mathf.PI, Mathf.PI, 0f };
            float[] gal = { 0f, 0.5f, Mathf.PI, Mathf.PI + 0.5f };

            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                bool front = i < 2;
                float off = Mathf.Lerp(Mathf.Lerp(walk[i], trot[i], Smooth(run / 0.4f)), gal[i], gallop);
                float p = phase + off;
                float hip = Mathf.Sin(p) * swing;                                    // + = la zampa spinge indietro
                float knee = lift * Mathf.Max(0f, -Mathf.Cos(p));                    // si piega mentre torna avanti
                // seduto: le zampe dietro piegate sotto, quelle davanti dritte (contro l'inclinazione del corpo)
                float bodyPitch = -26f * sit;
                if (front) { hip += -bodyPitch * 1f; hip += -38f * bow; knee += 10f * bow; }
                else { hip += -62f * sit; knee += 118f * sit; hip += 8f * bow; }
                // sdraiato: zampe davanti in avanti, dietro piegate di lato
                if (front) hip += -75f * lie; else { hip += -70f * lie; knee += 120f * lie; }
                // scrollata e saltelli: le zampe si tendono un po'
                legs[i].localRotation = legRest[i] * Quaternion.Euler(hip, 0f, 0f);
                if (i < knees.Length && knees[i] != null) knees[i].localRotation = kneeRest[i] * Quaternion.Euler(knee, 0f, 0f);
            }

            // --- il corpo: rimbalzo del passo, beccheggio del galoppo, rollio, inclinazione in curva, seduto, inchino
            lean = Damp(lean, Mathf.Clamp(-yawRate * 0.04f * run, -12f, 12f), 6f);
            hop = kidHasBall && !moving ? Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.05f : Damp(hop, 0f, 8f);
            float bob = moving ? (Mathf.Cos(phase * 2f) * Mathf.Lerp(0.008f, 0.02f, run) + Mathf.Sin(phase) * 0.025f * gallop) : 0f;
            float pitch = Mathf.Sin(phase) * 7f * gallop - 26f * sit + 14f * bow + Mathf.Sin(Time.time * 7f) * 3f * (hop > 0.01f ? 1f : 0f);
            float roll = lean + Mathf.Sin(phase) * 2.5f * (1f - gallop) * Smooth(speed / 0.4f) + Mathf.Sin(Time.time * 38f) * 14f * shake;
            if (body != null)
            {
                body.localPosition = bodyRest + Vector3.up * (bob + hop - 0.11f * sit - 0.07f * bow - 0.22f * lie) + Vector3.back * (0.06f * sit);
                body.localRotation = bodyRotRest * Quaternion.Euler(pitch, 0f, roll);
            }

            // --- il respiro: il busto si gonfia piano; col fiatone veloce
            if (chest != null)
            {
                float breath = pant > 0.2f ? Mathf.Sin(Time.time * 18f) * 0.025f * pant : Mathf.Sin(Time.time * 2.4f) * 0.018f;
                chest.localScale = new Vector3(chestScale.x * (1f + breath), chestScale.y * (1f + breath * 0.6f), chestScale.z);
            }

            // --- la testa: segue il bambino (o la palla in volo), annusa per terra, si guarda intorno, inclina di lato incuriosita
            if (head != null)
            {
                Vector3 target = player != null ? player.position + Vector3.up * 1f : head.position + transform.forward;
                if (ball != null && (ball.state == Ball.State.Flying || (ball.state == Ball.State.Ground && State == Mode.Fetch))) target = ball.transform.position;
                if (kidHasBall && player != null) target = player.position + Vector3.up * 0.9f;  // fissa la mano con la palla
                Vector3 d = transform.InverseTransformDirection(target - head.position);
                float hy = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -60f, 60f);
                float hp = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -35f, 30f);
                if (moving) { hy *= 0.4f; hp = Mathf.Lerp(hp, 8f * run, 0.6f); }               // correndo guarda avanti, un po' bassa
                hy = Mathf.Lerp(hy, Mathf.Sin(Time.time * 0.9f) * 55f, lookAround);
                hp = Mathf.Lerp(hp, 48f + Mathf.Sin(Time.time * 6f) * 4f, sniff);               // il muso a terra
                hp = Mathf.Lerp(hp, 20f, lie) - pitch * 0.6f;                                    // compensa un po' il corpo
                if (Random.value < dt * 0.15f && !moving) tiltTarget = Random.value < 0.5f ? (Random.value < 0.5f ? -18f : 18f) : 0f;
                if (moving || sniff > 0.5f) tiltTarget = 0f;
                tilt = Damp(tilt, tiltTarget + (kidHasBall ? Mathf.Sin(Time.time * 2f) * 10f : 0f), 5f);
                float headBob = moving ? Mathf.Sin(phase * 2f + 0.6f) * Mathf.Lerp(2f, 5f, run) : 0f;
                Quaternion look = headRest * Quaternion.Euler(hp + headBob, hy, tilt + Mathf.Sin(Time.time * 40f) * 25f * shake);
                head.localRotation = Quaternion.Slerp(head.localRotation, look, 1f - Mathf.Exp(-8f * dt));
            }

            // --- la bocca: aperta per la palla, per il "bau", o ritmica col fiatone; la lingua fuori quando ansima
            float open = hasBall ? 22f : barkOpen * 26f + (pant > 0.25f && !hasBall ? (14f + Mathf.Sin(Time.time * 18f) * 5f) * pant : 0f);
            if (jaw != null) jaw.localRotation = Quaternion.Slerp(jaw.localRotation, jawRest * Quaternion.Euler(open, 0f, 0f), 1f - Mathf.Exp(-14f * dt));
            if (tongue != null) tongue.gameObject.SetActive(pant > 0.25f && !hasBall);

            // --- le orecchie: molle che ballonzolano col passo e coi movimenti della testa
            Vector3 vel = (transform.position - lastPos) / Mathf.Max(dt, 0.0001f);
            lastPos = transform.position;
            if (Time.time > nextTwitch)
            {
                nextTwitch = Time.time + Random.Range(1.5f, 5f);
                earTwitch = 1f;
                earTwitchSide = Random.value < 0.25f ? 0f : (Random.value < 0.5f ? -1f : 1f);
            }
            earTwitch = Mathf.MoveTowards(earTwitch, 0f, dt * 5f);
            for (int i = 0; i < ears.Length; i++)
            {
                if (ears[i] == null) continue;
                float side = i == 0 ? -1f : 1f;
                float force = -bob * 900f - vel.magnitude * 1.5f + Mathf.Sin(Time.time * 40f) * 60f * shake;
                earVel[i].x += (force - earAng[i] * 60f - earVel[i].x * 6f) * dt;
                earAng[i] += earVel[i].x * dt;
                earAng[i] = Mathf.Clamp(earAng[i], -35f, 35f);
                float alert = kidHasBall || State == Mode.FenceBark ? -15f : 0f;               // orecchie su quando è attento
                // sempre un po' vive: un dondolio lento e ogni tanto uno scatto (un orecchio alla volta)
                float sway = Mathf.Sin(Time.time * 1.3f + i * 1.7f) * 4f + Mathf.Sin(Time.time * 3.1f + i) * 1.5f;
                float twitch = (earTwitchSide == side || earTwitchSide == 0f) ? earTwitch * 22f : 0f;
                ears[i].localRotation = earRest[i] * Quaternion.Euler(earAng[i] + alert + 25f * lie - twitch, side * twitch * 0.6f, side * (earAng[i] * 0.5f + sway));
            }

            // --- la coda: scodinzola secondo l'umore (veloce e larga se felice, bassa e ferma se triste)
            float mood = kidHasBall ? 2.4f : wag;
            wagSmooth = Damp(wagSmooth, mood, 3f);
            tailPhase += dt * (5f + wagSmooth * 7f);
            float wagAmp = Mathf.Lerp(6f, 38f, Mathf.Clamp01(wagSmooth / 2f)) * (moving ? 0.6f : 1f);
            float up = Mathf.Lerp(25f, -25f, Mathf.Clamp01(wagSmooth / 1.5f));                  // + = giù
            if (tail != null) tail.localRotation = tailRest * Quaternion.Euler(up + 30f * lie - 10f * run, Mathf.Sin(tailPhase) * wagAmp, 0f);
            if (tailTip != null) tailTip.localRotation = tailTipRest * Quaternion.Euler(-8f, Mathf.Sin(tailPhase - 0.9f) * wagAmp * 0.7f, 0f);
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
