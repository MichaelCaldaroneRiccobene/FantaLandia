using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FantaLandia.Characters
{
    public enum TraversalKind { None, Vault, Climb, ClimbHigh, ClimbUp, Drop, GapJump }

    /// <summary>Fasi di un attraversamento (lette dall'animatore procedurale).</summary>
    public enum TraversalPhase { None, Approach, Vault, Jump, Scramble, PullUp, Mantle, Fall }

    /// <summary>Geometria e avanzamento dell'attraversamento in corso.</summary>
    public class TraversalState
    {
        public TraversalKind kind;
        public TraversalPhase phase;
        /// <summary>Avanzamento 0..1 della fase corrente.</summary>
        public float phaseT;
        public Vector3 start, end;
        /// <summary>Direzione orizzontale dell'attraversamento e il suo lato destro.</summary>
        public Vector3 dir, right;
        /// <summary>Punti a terra sulla faccia del muro dal lato di partenza e di arrivo (o il bordo del salto).</summary>
        public Vector3 nearFace, farFace;
        /// <summary>Altezza del bordo superiore dell'ostacolo.</summary>
        public float topY;
        /// <summary>true = scavalco a passo (piede sopra il muretto), false = balzo.</summary>
        public bool stepOver;
        public Vector3 Edge => new Vector3(nearFace.x, topY, nearFace.z);
    }

    /// <summary>Andatura. Lo scatto in città/insediamenti sarà sospetto per gli NPC (calo di reputazione).</summary>
    public enum Gait { Walk, Jog, Sprint }

    /// <summary>
    /// Movimento di un personaggio: cammina/corre sulla NavMesh e attraversa i NavMeshLink
    /// (scavalcare ostacoli, arrampicarsi, buttarsi giù) con movimenti procedurali.
    /// Quando arriveranno i modelli animati, qui si agganceranno le animazioni (evento TraversalStarted).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class CharacterMotor : MonoBehaviour
    {
        /// <summary>Area NavMesh predefinita "Jump": la usiamo per i salti pericolosi, consentiti solo su ordine esplicito.</summary>
        public const int DangerousJumpArea = 2;

        [Header("Velocità (m/s) — in futuro calcolate dalle statistiche del personaggio")]
        public float walkSpeed = 2.0f;
        public float jogSpeed = 4.0f;
        public float sprintSpeed = 6.5f;

        [Header("Scavalcare / arrampicarsi")]
        public float vaultUpSpeed = 6f;
        public float gravity = 20f;
        [Tooltip("Fino a questa altezza l'ostacolo si scavalca con un balzo")]
        public float lowObstacleMax = 1.0f;
        [Tooltip("Fino a questa altezza ci si arrampica velocemente; oltre è un'arrampicata alta")]
        public float mediumObstacleMax = 1.7f;

        [Header("Scelta corsia")]
        [Tooltip("Dopo quanti secondi fermo davanti a una corsia occupata ne cerca una libera")]
        public float laneWaitBeforeSwitch = 0.15f;
        [Tooltip("Distanza massima da un ingresso occupato per considerarsi in coda")]
        public float laneSearchRadius = 2.5f;

        [Header("Atterraggio")]
        [Tooltip("Da questa altezza in su l'atterraggio è duro: il personaggio resta stordito")]
        public float hardLandingHeight = 3.5f;
        public float hardLandingStun = 0.9f;

        public Gait CurrentGait { get; private set; } = Gait.Jog;
        /// <summary>Andatura che attira l'attenzione (scatto): usata più avanti dal sistema di sospetto/reputazione.</summary>
        public bool IsConspicuous => CurrentGait == Gait.Sprint && CurrentSpeed > 0.5f;
        /// <summary>Limite di velocità imposto dal movimento di gruppo (0 = nessun limite).</summary>
        public float SpeedCap { get; private set; }
        public event Action<Gait> GaitChanged;

        /// <summary>Riduzione della velocità dovuta alle ferite (la imposta BodyHealth).</summary>
        public float HealthSpeedMultiplier { get; private set; } = 1f;
        /// <summary>Con le gambe messe male non si può scattare.</summary>
        public bool CanSprint { get; private set; } = true;
        /// <summary>Seduto (su una poltrona, una sedia...): niente NavMesh, posa seduta.</summary>
        public bool IsSeated { get; private set; }
        /// <summary>Altezza del sedile rispetto ai piedi del personaggio (m).</summary>
        public float SeatHeight { get; private set; } = 0.5f;

        /// <summary>Si siede: si gira, scivola nel sedile e si abbassa. 'seatPosition' è il punto a terra sotto il sedile.</summary>
        Coroutine sitRoutine;
        /// <summary>Si sta sedendo o è seduto (l'agente è spento): per rialzarlo serve StandUp.</summary>
        public bool IsSitting { get; private set; }

        public void SitDown(Vector3 seatPosition, Quaternion facing, float seatHeight)
        {
            if (sitRoutine != null) StopCoroutine(sitRoutine);
            IsSitting = true;
            sitRoutine = StartCoroutine(SitRoutine(seatPosition, facing, seatHeight));
        }

        System.Collections.IEnumerator SitRoutine(Vector3 seatPosition, Quaternion facing, float seatHeight)
        {
            if (agent.enabled)
            {
                if (agent.isOnNavMesh) agent.ResetPath();
                agent.enabled = false;
            }
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            seatPosition.y = p0.y;
            // prima si gira, poi arretra nel sedile mentre si siede
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.9f);
                transform.rotation = Quaternion.Slerp(r0, facing, Smoother(t));
                yield return null;
            }
            SeatHeight = seatHeight;
            IsSeated = true;
            t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 1.5f);
                transform.position = Vector3.Lerp(p0, seatPosition, Smoother(t));
                yield return null;
            }
        }

        /// <summary>Accelerazione e frenata molto morbide (smootherstep).</summary>
        static float Smoother(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        /// <summary>Si alza e torna sulla NavMesh nel punto indicato.</summary>
        public void StandUp(Vector3 standPosition)
        {
            // anche se si stava ancora sedendo: interrompe il movimento e si rialza
            if (sitRoutine != null) { StopCoroutine(sitRoutine); sitRoutine = null; }
            IsSitting = false;
            if (!IsSeated || !gameObject.activeInHierarchy)
            {
                IsSeated = false;
                transform.position = standPosition;
                agent.enabled = true;
                if (NavMesh.SamplePosition(standPosition, out NavMeshHit h0, 1.5f, NavMesh.AllAreas)) agent.Warp(h0.position);
                return;
            }
            sitRoutine = StartCoroutine(StandRoutine(standPosition));
        }

        /// <summary>Si alza con calma: il bacino sale mentre il corpo avanza dal sedile al punto davanti, poi torna sulla NavMesh.</summary>
        System.Collections.IEnumerator StandRoutine(Vector3 standPosition)
        {
            IsSeated = false; // l'animazione passa alla posa in piedi: il bacino sale piano (non di colpo)
            Vector3 p0 = transform.position, p1 = standPosition;
            p1.y = p0.y;
            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.8f);
                transform.position = Vector3.Lerp(p0, p1, Smoother(t));
                yield return null;
            }
            agent.enabled = true;
            if (NavMesh.SamplePosition(standPosition, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) agent.Warp(hit.position);
            sitRoutine = null;
        }

        /// <summary>Svenuto: non si muove e non accetta ordini.</summary>
        public bool IsIncapacitated { get; private set; }

        public void SetHealthLimits(float speedMultiplier, bool canSprint)
        {
            if (Mathf.Abs(speedMultiplier - HealthSpeedMultiplier) < 0.001f && canSprint == CanSprint) return;
            HealthSpeedMultiplier = speedMultiplier;
            CanSprint = canSprint;
            ApplySpeed();
        }

        public void SetIncapacitated(bool value)
        {
            IsIncapacitated = value;
            if (agent == null || !agent.enabled) return;
            if (value)
            {
                hasPending = false;
                detouring = false;
                if (agent.isOnNavMesh && !agent.isOnOffMeshLink) agent.ResetPath();
                agent.isStopped = true;
            }
            else agent.isStopped = false;
        }
        public bool IsTraversing { get; private set; }
        public bool IsStunned { get; private set; }
        public TraversalKind CurrentTraversal { get; private set; }
        public float LastFallHeight { get; private set; }
        public float LastLandingTime { get; private set; } = -100f;
        public NavMeshAgent Agent => agent;
        public float CurrentSpeed => agent != null && agent.enabled ? agent.velocity.magnitude : 0f;

        /// <summary>Inizio di un attraversamento: punto d'aggancio per animazioni e suoni.</summary>
        public event Action<TraversalKind> TraversalStarted;
        /// <summary>Atterraggio dopo un salto, con l'altezza della caduta in metri (servirà per i danni agli arti).</summary>
        public event Action<float> Landed;

        NavMeshAgent agent;
        bool hasPending;
        Vector3 pendingDestination;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.autoTraverseOffMeshLink = false;
        }

        /// <summary>Tutti i personaggi attivi (porte, sensori, NPC li leggono da qui).</summary>
        public static readonly System.Collections.Generic.List<CharacterMotor> All = new System.Collections.Generic.List<CharacterMotor>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            // L'agente nasce disattivato: la NavMesh viene costruita a runtime (RuntimeNavMeshBaker.Awake).
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                transform.position = hit.position;
            agent.enabled = true;
            ApplySpeed();
            SetDangerousJumps(false);
        }

        int basePriority = -1, setPriority = -1;

        /// <summary>
        /// Chi sta fermo prende la precedenza più alta (numero basso): chi cammina gli gira attorno invece di
        /// trascinarlo via. Quando riparte torna alla sua (quella data da chi l'ha creato, anche se cambia dopo).
        /// </summary>
        void UpdateAvoidancePriority()
        {
            if (agent.avoidancePriority != setPriority) basePriority = agent.avoidancePriority;   // cambiata da fuori
            bool still = agent.isStopped || !agent.hasPath ||
                         (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f);
            int want = still ? Mathf.Min(basePriority, 5) : basePriority;
            if (agent.avoidancePriority != want) agent.avoidancePriority = want;
            setPriority = want;
        }

        void Update()
        {
            if (!agent.enabled || IsTraversing) return;
            if (agent.isOnNavMesh) UpdateAvoidancePriority();
            if (agent.isOnOffMeshLink)
            {
                StartCoroutine(TraverseLink());
                return;
            }
            UpdateLaneChoice();
        }

        public void MoveTo(Vector3 destination, bool allowDangerousJumps)
        {
            if (!agent.enabled || IsIncapacitated) return;
            if (detouring)
            {
                // Sta già andando verso una corsia libera: aggiorna solo la meta finale.
                detourFinal = destination;
                SetDangerousJumps(allowDangerousJumps);
                return;
            }
            if (IsTraversing)
            {
                // Finisce prima il salto/arrampicata in corso, poi esegue l'ordine.
                pendingDestination = destination;
                pendingDangerous = allowDangerousJumps;
                hasPending = true;
                return;
            }
            SetDangerousJumps(allowDangerousJumps);
            agent.SetDestination(destination);
        }

        bool pendingDangerous;

        // ------------------------------------------------------------------ scelta della corsia libera

        float waitTimer;
        bool detouring;
        Vector3 detourFinal;
        Vector3 detourTarget;

        /// <summary>
        /// Unity fa aspettare chi trova un link occupato. Se il personaggio è fermo in coda davanti
        /// a una corsia occupata, va verso l'ingresso della corsia libera più vicina dello stesso passaggio.
        /// </summary>
        void UpdateLaneChoice()
        {
            if (detouring)
            {
                if (!agent.pathPending && FlatDistance(transform.position, detourTarget) <= 0.3f)
                {
                    detouring = false;
                    agent.SetDestination(detourFinal);
                }
                return;
            }

            bool waiting = agent.hasPath && !agent.pathPending && !agent.isStopped &&
                           agent.velocity.sqrMagnitude < 0.04f &&
                           FlatDistance(transform.position, agent.destination) > 0.5f;
            waitTimer = waiting ? waitTimer + Time.deltaTime : 0f;
            if (waitTimer < laneWaitBeforeSwitch) return;
            waitTimer = 0f;

            // La corsia occupata più vicina a noi: è lì che siamo in coda.
            TraversalLink blocked = null;
            int side = 0;
            float best = laneSearchRadius;
            foreach (var lane in TraversalLink.All)
            {
                if (lane.IsFree || lane.Occupant == this) continue;
                int s = lane.NearestEntrySide(transform.position, out float d);
                if (d < best) { best = d; blocked = lane; side = s; }
            }
            if (blocked == null) return;

            TraversalLink free = null;
            float bestFree = float.MaxValue;
            foreach (var lane in blocked.Lanes)
            {
                if (!lane.IsFree) continue;
                float d = FlatDistance(transform.position, lane.Entry(side));
                if (d < bestFree) { bestFree = d; free = lane; }
            }
            if (free == null) return; // tutte occupate: si aspetta

            detouring = true;
            detourFinal = agent.destination;
            detourTarget = free.Entry(side);
            agent.SetDestination(detourTarget);
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public void SetGait(Gait gait)
        {
            if (CurrentGait == gait) return;
            CurrentGait = gait;
            ApplySpeed();
            GaitChanged?.Invoke(gait);
        }

        /// <summary>Velocità massima di questo personaggio con l'andatura data.</summary>
        public float SpeedFor(Gait gait)
        {
            float speed;
            switch (gait)
            {
                case Gait.Walk: speed = walkSpeed; break;
                case Gait.Sprint: speed = CanSprint ? sprintSpeed : jogSpeed; break;
                default: speed = jogSpeed; break;
            }
            return speed * HealthSpeedMultiplier;
        }

        /// <summary>Movimento di gruppo: nessuno supera questa velocità. 0 toglie il limite.</summary>
        public void SetSpeedCap(float cap)
        {
            SpeedCap = cap;
            ApplySpeed();
        }

        void ApplySpeed()
        {
            if (agent == null) return;
            float speed = SpeedFor(CurrentGait);
            if (SpeedCap > 0f) speed = Mathf.Min(speed, SpeedCap);
            agent.speed = speed;
        }

        void SetDangerousJumps(bool allow)
        {
            int mask = NavMesh.AllAreas;
            if (!allow) mask &= ~(1 << DangerousJumpArea);
            agent.areaMask = mask;
        }

        // ------------------------------------------------------------------ attraversamenti

        /// <summary>Stato dell'attraversamento in corso: lo legge l'animatore per mettere mani e piedi al posto giusto.</summary>
        public TraversalState Traversal { get; } = new TraversalState();

        [Header("Salto di un fosso")]
        [Tooltip("Larghezza massima di un varco che il personaggio riesce a saltare (m)")]
        public float maxGapJump = 2.2f;
        public float gapJumpSpeed = 5.5f;

        bool jumpFailed;
        Vector3 failLanding;

        [Header("Tempi dell'arrampicata alta (s)")]
        public float climbJumpTime = 0.22f;
        public float climbScrambleTime = 0.55f;
        public float climbPullUpTime = 0.45f;
        public float climbMantleTime = 0.5f;

        IEnumerator TraverseLink()
        {
            IsTraversing = true;

            OffMeshLinkData data = agent.currentOffMeshLinkData;
            Vector3 destination = agent.destination;
            Vector3 start = transform.position;
            Vector3 end = data.endPos + Vector3.up * agent.baseOffset;
            float dy = end.y - start.y;

            float obstacle = 0f;
            bool gap = false;
            TraversalLink lane = null;
            if (data.owner is Component owner && owner.TryGetComponent(out lane))
            {
                obstacle = lane.obstacleHeight;
                gap = lane.isGap;
                lane.Occupant = this;
            }
            if (!gap && obstacle <= 0f && Mathf.Abs(dy) < 0.5f)
                obstacle = ProbeObstacleHeight(start, end);

            TraversalKind kind = gap ? TraversalKind.GapJump : Classify(dy, obstacle);
            CurrentTraversal = kind;
            Measure(kind, start, end, obstacle, dy);
            TraversalStarted?.Invoke(kind);

            // Durante l'attraversamento la rotazione la decidiamo noi: sempre rivolti verso l'ostacolo.
            agent.updateRotation = false;
            FaceTraversal();

            switch (kind)
            {
                case TraversalKind.Vault:
                    // camminando ci mette un piede sopra, correndo lo salta con una mano
                    if (CurrentGait == Gait.Walk) yield return StartCoroutine(StepOver());
                    else yield return StartCoroutine(VaultOver(false));
                    break;
                case TraversalKind.Climb:
                    yield return StartCoroutine(VaultOver(true));
                    break;
                case TraversalKind.ClimbHigh:
                    yield return StartCoroutine(ClimbWall(false));
                    break;
                case TraversalKind.ClimbUp:
                    if (dy > 1.3f) yield return StartCoroutine(ClimbWall(true));
                    else yield return StartCoroutine(StepOver());
                    break;
                case TraversalKind.GapJump:
                    yield return StartCoroutine(GapJump());
                    break;
                case TraversalKind.Drop:
                    yield return StartCoroutine(DropDown(obstacle));
                    break;
            }

            bool failed = jumpFailed;
            jumpFailed = false;
            Vector3 final = failed ? failLanding : end;
            transform.position = final;
            FaceTraversal();
            agent.CompleteOffMeshLink();
            if (failed) agent.Warp(final); // caduto nel fosso: l'agente riparte da dove è atterrato
            agent.updateRotation = true;
            if (lane != null && lane.Occupant == this) lane.Occupant = null;
            CurrentTraversal = TraversalKind.None;
            Traversal.phase = TraversalPhase.None;

            if (kind == TraversalKind.Drop || failed)
            {
                LastFallHeight = start.y - final.y;
                LastLandingTime = Time.time;
                Landed?.Invoke(LastFallHeight);

                if (LastFallHeight >= hardLandingHeight)
                {
                    IsStunned = true;
                    agent.isStopped = true;
                    yield return new WaitForSeconds(hardLandingStun);
                    agent.isStopped = false;
                    IsStunned = false;
                }
            }

            IsTraversing = false;
            if (failed && !hasPending)
            {
                // riprova ad arrivare alla meta, ma stavolta a piedi
                hasPending = true;
                pendingDestination = destination;
                pendingDangerous = false;
            }
            if (hasPending)
            {
                hasPending = false;
                SetDangerousJumps(pendingDangerous);
                agent.SetDestination(pendingDestination);
            }
        }

        TraversalKind Classify(float dy, float obstacle)
        {
            if (dy > 0.5f) return TraversalKind.ClimbUp;
            if (dy < -0.5f) return TraversalKind.Drop;
            if (obstacle <= lowObstacleMax) return TraversalKind.Vault;
            if (obstacle <= mediumObstacleMax) return TraversalKind.Climb;
            return TraversalKind.ClimbHigh;
        }

        /// <summary>Misura l'ostacolo reale con dei raggi: facce del muro, altezza del bordo, punto di salto.</summary>
        void Measure(TraversalKind kind, Vector3 start, Vector3 end, float obstacle, float dy)
        {
            var t = Traversal;
            t.kind = kind;
            t.phase = TraversalPhase.None;
            t.phaseT = 0f;
            t.start = start;
            t.end = end;

            Vector3 flat = end - start;
            flat.y = 0f;
            float dist = flat.magnitude;
            t.dir = dist > 0.001f ? flat / dist : transform.forward;
            t.right = Vector3.Cross(Vector3.up, t.dir);
            t.topY = dy > 0.5f ? end.y : (dy < -0.5f ? start.y + obstacle : start.y + obstacle);

            Vector3 mid = Vector3.Lerp(start, end, 0.5f);
            if (kind == TraversalKind.GapJump)
            {
                t.topY = start.y;
                t.nearFace = FindEdge(start, t.dir, dist, mid);
                t.farFace = FindEdge(end, -t.dir, dist, mid);
                return;
            }
            if (kind == TraversalKind.Drop)
            {
                // Il bordo: primo punto lungo il percorso dove il pavimento sparisce sotto i piedi.
                t.nearFace = mid;
                t.nearFace.y = start.y;
                for (float s = 0.05f; s < dist; s += 0.05f)
                {
                    Vector3 p = start + t.dir * s + Vector3.up * 0.4f;
                    if (!Physics.Raycast(p, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        t.nearFace = start + t.dir * s;
                        break;
                    }
                }
                t.farFace = t.nearFace;
                return;
            }

            float baseY = Mathf.Min(start.y, end.y);
            float probeY = baseY + Mathf.Clamp((t.topY - baseY) * 0.5f, 0.15f, 1.0f);
            Vector3 o = new Vector3(start.x, probeY, start.z);
            t.nearFace = Physics.Raycast(o, t.dir, out RaycastHit hit, dist + 0.5f, ~0, QueryTriggerInteraction.Ignore)
                ? new Vector3(hit.point.x, start.y, hit.point.z)
                : new Vector3(mid.x, start.y, mid.z);
            Vector3 o2 = new Vector3(end.x, probeY, end.z);
            t.farFace = dy <= 0.5f && Physics.Raycast(o2, -t.dir, out hit, dist + 0.5f, ~0, QueryTriggerInteraction.Ignore)
                ? new Vector3(hit.point.x, end.y, hit.point.z)
                : t.nearFace;
        }

        /// <summary>Primo punto, partendo da 'from' lungo 'dir', dove il pavimento sparisce sotto i piedi.</summary>
        static Vector3 FindEdge(Vector3 from, Vector3 dir, float maxDist, Vector3 fallback)
        {
            for (float s = 0.05f; s < maxDist; s += 0.05f)
            {
                Vector3 p = from + dir * s + Vector3.up * 0.4f;
                if (!Physics.Raycast(p, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                    return new Vector3(from.x + dir.x * s, from.y, from.z + dir.z * s);
            }
            return new Vector3(fallback.x, from.y, fallback.z);
        }

        /// <summary>Muretto basso: un piede sopra il muretto, il corpo passa, l'altra gamba scavalca, si scende.</summary>
        IEnumerator StepOver()
        {
            var t = Traversal;
            t.stepOver = true;
            Vector3 takeoff = transform.position;
            if (FlatDistance(takeoff, t.nearFace) > 0.4f)
            {
                takeoff = t.nearFace - t.dir * 0.35f;
                takeoff.y = t.start.y;
            }
            yield return StartCoroutine(MovePhase(transform.position, takeoff,
                FlatDistance(transform.position, takeoff) / Mathf.Max(2.5f, agent.speed), TraversalPhase.Approach, Ease.None));

            float duration = Mathf.Lerp(1.0f, 0.6f, Mathf.InverseLerp(2f, 6f, agent.speed));
            float lift = Mathf.Max(0f, t.topY - Mathf.Max(t.start.y, t.end.y)) * 0.55f + Mathf.Max(0f, t.end.y - t.start.y) * 0.45f;
            Vector3 a = takeoff, b = t.end;
            t.phase = TraversalPhase.Vault;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float u = Mathf.Clamp01(time / duration);
                t.phaseT = u;
                FaceTraversal();
                float hu = u * u * (3f - 2f * u);
                float bump = Smooth01(u / 0.4f) * (1f - Smooth01((u - 0.55f) / 0.35f));
                Vector3 p = Vector3.Lerp(a, b, hu);
                p.y = Mathf.Lerp(a.y, b.y, hu) + lift * bump;
                transform.position = p;
                yield return null;
            }
        }

        static float Smooth01(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        /// <summary>
        /// Salto di un varco: rincorsa fino al bordo e salto. Se il varco è più largo di quanto il personaggio
        /// riesce a saltare, il salto è corto e cade giù.
        /// </summary>
        IEnumerator GapJump()
        {
            var t = Traversal;
            Vector3 takeoff = t.nearFace - t.dir * 0.15f;
            takeoff.y = t.start.y;
            if (Vector3.Dot(takeoff - transform.position, t.dir) > 0.05f)
                yield return StartCoroutine(MovePhase(transform.position, takeoff,
                    FlatDistance(transform.position, takeoff) / Mathf.Max(4f, agent.speed), TraversalPhase.Approach, Ease.None));

            float gapWidth = FlatDistance(t.nearFace, t.farFace);
            Vector3 from = transform.position;

            if (gapWidth <= maxGapJump)
            {
                Vector3 landing = t.farFace + t.dir * 0.4f;
                landing.y = t.end.y;
                yield return StartCoroutine(JumpArc(from, landing, 0.55f));
                yield return StartCoroutine(MovePhase(landing, t.end, FlatDistance(landing, t.end) / Mathf.Max(3f, agent.speed),
                                                      TraversalPhase.Approach, Ease.None));
                yield break;
            }

            // Troppo largo: arriva al massimo della spinta e cade nel vuoto.
            Vector3 apex = t.nearFace + t.dir * Mathf.Min(maxGapJump * 0.75f, gapWidth * 0.5f);
            apex.y = from.y + 0.5f;
            yield return StartCoroutine(JumpArc(from, apex, 0f));
            Vector3 below = apex;
            if (Physics.Raycast(apex, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
                below = hit.point;
            Vector3 landingFail = below + t.dir * 0.3f;
            if (NavMesh.SamplePosition(landingFail, out NavMeshHit nav, 2f, NavMesh.AllAreas)) landingFail = nav.position;
            jumpFailed = true;
            failLanding = landingFail;
            yield return StartCoroutine(FallPhase(apex, landingFail));
        }

        /// <summary>Arco di salto: orizzontale lineare, verticale a parabola con l'apice 'height' sopra la partenza.</summary>
        IEnumerator JumpArc(Vector3 from, Vector3 to, float height)
        {
            var t = Traversal;
            t.phase = TraversalPhase.Jump;
            float dist = FlatDistance(from, to);
            float duration = Mathf.Max(0.3f, dist / gapJumpSpeed);
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float u = Mathf.Clamp01(time / duration);
                t.phaseT = u;
                FaceTraversal();
                Vector3 p = Vector3.Lerp(from, to, u);
                // parabola da from.y a to.y con apice 'height' sopra la quota più alta (se height > 0)
                float baseY = Mathf.Lerp(from.y, to.y, u);
                p.y = height > 0f ? baseY + 4f * height * u * (1f - u) : from.y + (to.y - from.y) * (1f - (1f - u) * (1f - u));
                transform.position = p;
                yield return null;
            }
        }

        /// <summary>Muro medio: volteggio laterale stile parkour.</summary>
        IEnumerator VaultOver(bool parkour)
        {
            var t = Traversal;
            t.stepOver = false;
            float takeoffDist = parkour ? 0.7f : 0.45f;
            Vector3 takeoff = transform.position;
            if (FlatDistance(takeoff, t.nearFace) > takeoffDist + 0.05f)
            {
                takeoff = t.nearFace - t.dir * takeoffDist;
                takeoff.y = t.start.y;
            }
            float approachSpeed = Mathf.Max(3f, agent.speed);
            yield return StartCoroutine(MovePhase(transform.position, takeoff, FlatDistance(transform.position, takeoff) / approachSpeed,
                                                  TraversalPhase.Approach, Ease.None));

            // Radice (= piedi a gambe tese): le gambe raccolte passano sopra il bordo.
            float peak = Mathf.Max(t.topY - (parkour ? 0.3f : 0.25f), Mathf.Max(t.start.y, t.end.y) + 0.12f);
            float duration = parkour ? 0.6f : 0.5f;
            Vector3 a = takeoff, b = t.end;
            float h = peak - (a.y + b.y) * 0.5f;
            t.phase = TraversalPhase.Vault;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float u = Mathf.Clamp01(time / duration);
                t.phaseT = u;
                FaceTraversal();
                Vector3 p = Vector3.Lerp(a, b, u);
                p.y = Mathf.Lerp(a.y, b.y, u) + 4f * h * u * (1f - u);
                transform.position = p;
                yield return null;
            }
        }

        /// <summary>Muro alto: salto, mani sul bordo, piedi che spingono sul muro, trazione, scavalco.</summary>
        IEnumerator ClimbWall(bool endsOnTop)
        {
            var t = Traversal;
            Vector3 wallBase = t.nearFace - t.dir * 0.32f;
            wallBase.y = t.start.y;
            float approachSpeed = Mathf.Max(3f, agent.speed);
            yield return StartCoroutine(MovePhase(transform.position, wallBase, FlatDistance(transform.position, wallBase) / approachSpeed,
                                                  TraversalPhase.Approach, Ease.None));

            Vector3 hang = wallBase;
            hang.y = Mathf.Max(t.start.y, t.topY - 2.0f);
            yield return StartCoroutine(MovePhase(wallBase, hang, climbJumpTime, TraversalPhase.Jump, Ease.Out));

            Vector3 scramble = wallBase;
            scramble.y = Mathf.Max(hang.y, t.topY - 1.45f);
            yield return StartCoroutine(MovePhase(hang, scramble, climbScrambleTime, TraversalPhase.Scramble, Ease.None));

            Vector3 pull = t.nearFace - t.dir * 0.18f;
            pull.y = t.topY - 0.95f;
            yield return StartCoroutine(MovePhase(scramble, pull, climbPullUpTime, TraversalPhase.PullUp, Ease.InOut));

            Vector3 onTop = endsOnTop ? t.nearFace + t.dir * 0.45f : Vector3.Lerp(t.nearFace, t.farFace, 0.5f);
            onTop.y = t.topY;
            yield return StartCoroutine(MovePhase(pull, onTop, climbMantleTime, TraversalPhase.Mantle, Ease.InOut));

            if (endsOnTop)
            {
                yield return StartCoroutine(MovePhase(onTop, t.end, Mathf.Max(0.1f, FlatDistance(onTop, t.end) / 2.5f),
                                                      TraversalPhase.Approach, Ease.None));
            }
            else
            {
                // Giù dall'altra parte: piccolo slancio, poi caduta.
                Vector3 edge = t.farFace + t.dir * 0.1f;
                edge.y = t.topY + 0.15f;
                yield return StartCoroutine(MovePhase(onTop, edge, 0.15f, TraversalPhase.Jump, Ease.Out));
                yield return StartCoroutine(FallPhase(edge, t.end));
            }
        }

        /// <summary>Salto giù da un bordo (o oltre una ringhiera), poi caduta libera.</summary>
        IEnumerator DropDown(float railingHeight)
        {
            var t = Traversal;
            Vector3 edgeApproach = t.nearFace - t.dir * 0.2f;
            edgeApproach.y = t.start.y;
            if (Vector3.Dot(edgeApproach - transform.position, t.dir) > 0.05f)
            {
                yield return StartCoroutine(MovePhase(transform.position, edgeApproach,
                    FlatDistance(transform.position, edgeApproach) / Mathf.Max(3f, agent.speed), TraversalPhase.Approach, Ease.None));
            }
            float peakY = t.start.y + Mathf.Max(railingHeight + 0.2f, 0.35f);
            Vector3 over = t.nearFace + t.dir * 0.25f;
            over.y = peakY;
            yield return StartCoroutine(MovePhase(transform.position, over, Mathf.Max(0.12f, (peakY - t.start.y) / vaultUpSpeed),
                                                  TraversalPhase.Jump, Ease.Out));
            yield return StartCoroutine(FallPhase(over, t.end));
        }

        enum Ease { None, Out, InOut }

        void FaceTraversal()
        {
            if (Traversal.dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(Traversal.dir);
        }

        IEnumerator MovePhase(Vector3 from, Vector3 to, float duration, TraversalPhase phase, Ease ease)
        {
            Traversal.phase = phase;
            Traversal.phaseT = 0f;
            if (duration <= 0.0001f) { transform.position = to; Traversal.phaseT = 1f; yield break; }
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                Traversal.phaseT = u;
                FaceTraversal();
                float e = ease == Ease.Out ? 1f - (1f - u) * (1f - u) : ease == Ease.InOut ? u * u * (3f - 2f * u) : u;
                transform.position = Vector3.Lerp(from, to, e);
                yield return null;
            }
        }

        /// <summary>Orizzontale lineare, verticale accelerato (gravità).</summary>
        IEnumerator FallPhase(Vector3 from, Vector3 to)
        {
            Traversal.phase = TraversalPhase.Fall;
            float duration = Mathf.Sqrt(2f * Mathf.Max(0.05f, from.y - to.y) / gravity);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                Traversal.phaseT = u;
                FaceTraversal();
                Vector3 p = Vector3.Lerp(from, to, u);
                p.y = from.y + (to.y - from.y) * u * u;
                transform.position = p;
                yield return null;
            }
        }

        /// <summary>Se il link non dice quanto è alto l'ostacolo, lo misura con dei raggi verso il basso.</summary>
        static float ProbeObstacleHeight(Vector3 start, Vector3 end)
        {
            float baseY = Mathf.Min(start.y, end.y);
            float best = 0f;
            for (int i = 1; i < 8; i++)
            {
                Vector3 p = Vector3.Lerp(start, end, i / 8f);
                p.y = baseY + 2.8f;
                if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 2.8f, ~0, QueryTriggerInteraction.Ignore))
                    best = Mathf.Max(best, hit.point.y - baseY);
            }
            return best;
        }
    }
}
