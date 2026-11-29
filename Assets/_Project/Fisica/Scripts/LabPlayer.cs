using System.Collections.Generic;
using FantaLandia.Characters;
using FantaLandia.Characters.Body;
using UnityEngine;

namespace FantaLandia.Fisica
{
    /// <summary>
    /// Il personaggio del laboratorio: si muove in modo semplice (cammina, corre, si abbassa, salta) e spinge
    /// gli oggetti fisici che urta. La camera passa dalla terza alla prima persona con V; la rotella avvicina
    /// e allontana la camera in terza persona. Dentro una LabZone la velocità cambia (acqua, neve, fango).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class LabPlayer : MonoBehaviour
    {
        [Header("Riferimenti")]
        public Camera cam;
        [Tooltip("Il modello del corpo (con BodyRig e ProceduralBodyAnimator), figlio di questo oggetto")]
        public BodyRig body;

        [Header("Movimento")]
        public float walkSpeed = 1.8f;
        public float runSpeed = 4.4f;
        public float crouchSpeed = 1.0f;
        public float jumpSpeed = 4.6f;
        public float gravity = 18f;
        [Tooltip("Quanto in fretta il corpo si gira verso dove si cammina (terza persona)")]
        public float turnSharpness = 10f;

        [Header("Camera")]
        public bool thirdPerson = true;
        public float sensitivity = 1.6f;
        public float eyeHeight = 1.66f;
        public float distance = 3.4f;
        public float minDistance = 1.4f, maxDistance = 7f;
        public float shoulder = 0.45f;

        [Header("Spinta sugli oggetti")]
        [Tooltip("Forza (newton) con cui il personaggio spinge un corpo rigido che urta camminando")]
        public float pushForce = 450f;

        public float Yaw => yaw;
        public float Pitch => pitch;
        public LabZone CurrentZone { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool Grounded => controller != null && controller.isGrounded;
        public Vector3 Velocity => velocity;

        CharacterController controller;
        ProceduralBodyAnimator animator;
        readonly List<Renderer> headRenderers = new List<Renderer>();
        float yaw, pitch = 12f, bodyYaw;
        float verticalSpeed;
        Vector3 velocity;
        float crouchT;
        float camDistance;
        float airTime;
        bool lastThirdPerson;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (body != null) animator = body.GetComponent<ProceduralBodyAnimator>();
            yaw = bodyYaw = transform.eulerAngles.y;
            camDistance = distance;
        }

        void Start()
        {
            LockMouse(true);
            if (body != null)
            {
                foreach (BodyPart p in new[] { BodyPart.Head, BodyPart.Neck })
                {
                    Transform j = body.Joint(p);
                    if (j == null) continue;
                    foreach (Transform child in j)
                        if (child.name == "Pelle" || child.name == "Intimo" || child.name == "Abbigliamento")
                            headRenderers.AddRange(child.GetComponentsInChildren<Renderer>(true));
                }
                // il corpo non deve fermare i raggi della camera né i propri piedi
                foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            }
            ApplyView();
        }

        static void LockMouse(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>In prima persona testa e collo fanno solo ombra (la camera è dentro la testa).</summary>
        void ApplyView()
        {
            var mode = thirdPerson ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            foreach (var r in headRenderers) if (r != null) r.shadowCastingMode = mode;
            if (cam != null) cam.nearClipPlane = thirdPerson ? 0.1f : 0.03f;
            lastThirdPerson = thirdPerson;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (LabInput.ReleaseMouse) LockMouse(false);
            if (LabInput.Click && Cursor.lockState != CursorLockMode.Locked) LockMouse(true);
            bool mouseLocked = Cursor.lockState == CursorLockMode.Locked;

            if (LabInput.ToggleView) thirdPerson = !thirdPerson;
            if (thirdPerson != lastThirdPerson) ApplyView();

            // --- sguardo
            if (mouseLocked)
            {
                Vector2 look = LabInput.Look * sensitivity;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, thirdPerson ? -35f : -80f, thirdPerson ? 70f : 82f);
                if (thirdPerson) distance = Mathf.Clamp(distance - LabInput.Zoom * 0.6f, minDistance, maxDistance);
            }

            // --- dove sono (acqua, neve, fango...)
            CurrentZone = LabZone.At(transform.position + Vector3.up * 0.3f);
            float zoneFactor = CurrentZone != null ? CurrentZone.speedFactor : 1f;
            UpdateWater();

            // --- movimento, rispetto alla direzione della camera
            Vector2 input = mouseLocked ? Vector2.ClampMagnitude(LabInput.Move, 1f) : Vector2.zero;
            IsCrouching = LabInput.Crouch && controller.isGrounded && !Swimming;
            IsRunning = LabInput.Run && !IsCrouching && input.y > 0.1f;
            float speed;
            if (Swimming) speed = IsRunning ? swimFastSpeed : swimSpeed;
            else
            {
                // guadando si va sempre più piano man mano che l'acqua sale
                float wade = Mathf.Lerp(1f, 0.42f, Mathf.Clamp01(WaterDepth / 1.3f));
                speed = (IsCrouching ? crouchSpeed : IsRunning ? runSpeed : walkSpeed) * zoneFactor * wade;
            }
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 wish = yawRot * new Vector3(input.x, 0f, input.y) * speed;
            float accel = Swimming ? 2.5f : controller.isGrounded ? 14f : 3f;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            flat = Vector3.MoveTowards(flat, wish, accel * Mathf.Max(speed, 1f) * dt + 0.0001f);

            if (Swimming)
            {
                // a galla: la testa resta fuori; C va sotto, Spazio torna su
                float target = water.HeightAt(transform.position) - swimFloat - (LabInput.Crouch ? 1.2f : 0f);
                verticalSpeed = Mathf.Clamp((target - transform.position.y) * 3f, -1.6f, 1.6f);
                if (LabInput.Jump && mouseLocked) verticalSpeed = 2.2f;
            }
            else if (controller.isGrounded)
            {
                verticalSpeed = -2f; // resta incollato al terreno in discesa
                if (LabInput.Jump && !IsCrouching && mouseLocked) verticalSpeed = jumpSpeed * Mathf.Lerp(0.6f, 1f, zoneFactor) * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(WaterDepth));
            }
            else verticalSpeed -= gravity * (WaterDepth > 0.6f ? 0.35f : 1f) * dt; // in acqua si cade piano

            velocity = new Vector3(flat.x, verticalSpeed, flat.z);
            bool wasGrounded = controller.isGrounded;
            controller.Move(velocity * dt);
            // scendendo scale e pendenze il controller si stacca da terra per un attimo: lo si riattacca al gradino sotto
            if (wasGrounded && !controller.isGrounded && verticalSpeed <= 0f && !Swimming)
            {
                float down = GroundDistance(0.6f);
                if (down > 0.001f && down < 0.55f) controller.Move(Vector3.down * (down + 0.02f));
            }
            WaterEffects(flat, dt);

            // --- il corpo: in prima persona guarda dove guarda la camera; in terza si gira verso dove si muove
            if (!thirdPerson) bodyYaw = yaw;
            else if (flat.sqrMagnitude > 0.04f)
            {
                float target = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                bodyYaw = Mathf.LerpAngle(bodyYaw, target, 1f - Mathf.Exp(-turnSharpness * dt));
            }
            transform.rotation = Quaternion.Euler(0f, bodyYaw, 0f);

            // nuotando il corpo si stende in avanti (ruota attorno al bacino)
            swimT = Mathf.MoveTowards(swimT, Swimming ? 1f : 0f, dt * 1.8f);
            if (body != null)
            {
                Vector3 hip = new Vector3(0f, 0.95f, 0f);
                Quaternion tilt = Quaternion.Euler(72f * swimT * swimT * (3f - 2f * swimT), 0f, 0f);
                body.transform.localRotation = tilt;
                body.transform.localPosition = hip - tilt * hip;
            }

            crouchT = Mathf.MoveTowards(crouchT, IsCrouching ? 1f : 0f, dt * 4f);
            // in aria da più di un attimo (non per un gradino): il corpo salta davvero, non resta coi piedi a terra
            airTime = controller.isGrounded ? 0f : airTime + dt;
            if (animator != null)
            {
                animator.externalSwim = Swimming;
                animator.swimRate = 0.45f + flat.magnitude * 0.35f;
                // in aria davvero: staccato da un po' e con il suolo lontano (non per un gradino), oppure in salita dopo un salto
                bool farFromGround = airTime > 0.1f && GroundDistance(0.7f) > 0.45f;
                animator.externalAirborne = !Swimming && (farFromGround || verticalSpeed > 0.5f) && WaterDepth < 1f;
                animator.gaitOverride = IsRunning ? Gait.Jog : Gait.Walk;
                animator.speedOverride = Mathf.Max(0.5f, speed);
                animator.externalCrouch = crouchT * 0.5f;
            }
        }

        /// <summary>Distanza dai piedi al suolo sotto (fino a 'max'; oltre restituisce un valore grande).</summary>
        float GroundDistance(float max)
        {
            float r = controller.radius * 0.8f;
            Vector3 o = transform.position + Vector3.up * 0.3f;
            // la sfera parte con il fondo 0.3 - r sopra i piedi: il suolo è a (distanza + r - 0.3) sotto i piedi
            if (Physics.SphereCast(o, r, Vector3.down, out RaycastHit hit, 0.3f + max, ~(1 << 2), QueryTriggerInteraction.Ignore))
                return Mathf.Max(0f, hit.distance + r - 0.3f);
            return 99f;
        }

        // ------------------------------------------------------------------ acqua

        [Header("Acqua")]
        public float swimSpeed = 1.3f;
        public float swimFastSpeed = 2.3f;
        [Tooltip("Nuotando, quanto stanno i piedi (l'origine) sotto il pelo dell'acqua")]
        public float swimFloat = 1.25f;
        [Tooltip("Si nuota quando l'acqua sopra il fondo è più alta di così")]
        public float swimDepth = 1.4f;

        /// <summary>Quanta acqua c'è sopra i piedi (0 = asciutto).</summary>
        public float WaterDepth { get; private set; }
        public bool Swimming { get; private set; }

        WaterBody water;
        float swimT, wadeSplashAt;
        bool wasInWater;

        void UpdateWater()
        {
            water = WaterBody.At(transform.position);
            if (water == null) { WaterDepth = 0f; Swimming = false; return; }
            float surface = water.HeightAt(transform.position);
            WaterDepth = Mathf.Max(0f, surface - transform.position.y);
            // quanto è profondo qui: dal fondo (raggio verso il basso) al pelo dell'acqua
            float bottom = transform.position.y - 50f;
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 50f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                bottom = hit.point.y;
            float deep = surface - bottom;
            Swimming = Swimming ? deep > swimDepth - 0.15f : deep > swimDepth && WaterDepth > swimDepth - 0.3f;
        }

        void WaterEffects(Vector3 flat, float dt)
        {
            bool inWater = WaterDepth > 0.05f;
            if (water != null)
            {
                // caduta in acqua: schizzo
                if (inWater && !wasInWater) water.Splash(transform.position + Vector3.up * WaterDepth, Mathf.Max(0.4f, -velocity.y * 0.35f));
                float sp = flat.magnitude;
                if (inWater && sp > 0.2f)
                {
                    // onde davanti a chi cammina o nuota
                    Vector3 at = transform.position + flat.normalized * 0.35f;
                    water.Disturb(at, Swimming ? 0.7f : 0.45f, sp * (Swimming ? 0.05f : 0.035f) * dt * 60f);
                    // guadando con l'acqua bassa, ogni tanto uno spruzzo ai piedi
                    if (!Swimming && WaterDepth < 0.8f && Time.time > wadeSplashAt)
                    {
                        wadeSplashAt = Time.time + Mathf.Lerp(0.5f, 0.28f, sp / runSpeed);
                        water.Splash(transform.position + flat.normalized * 0.2f, 0.18f + sp * 0.06f);
                    }
                    if (Swimming && Time.time > wadeSplashAt)
                    {
                        wadeSplashAt = Time.time + 0.6f / Mathf.Max(0.5f, animator != null ? animator.swimRate : 1f);
                        water.Splash(transform.position + flat.normalized * 0.8f + Vector3.up * swimFloat, 0.22f);
                    }
                }
            }
            wasInWater = inWater;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Quaternion look = Quaternion.Euler(pitch, yaw, 0f);
            float eye = eyeHeight - crouchT * 0.55f;
            if (!thirdPerson)
            {
                cam.transform.position = transform.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, eye, 0.12f);
                cam.transform.rotation = look;
                return;
            }
            // terza persona: dietro la spalla destra; se c'è un muro in mezzo la camera si avvicina
            Vector3 pivot = transform.position + Vector3.up * (eye - 0.1f);
            Vector3 offset = look * new Vector3(shoulder, 0f, -distance);
            float want = offset.magnitude;
            if (Physics.SphereCast(pivot, 0.2f, offset.normalized, out RaycastHit hit, want, ~(1 << 2), QueryTriggerInteraction.Ignore))
                want = Mathf.Max(0.3f, hit.distance - 0.05f);
            // si avvicina subito, si allontana con calma
            camDistance = want < camDistance ? want : Mathf.Lerp(camDistance, want, 1f - Mathf.Exp(-4f * Time.deltaTime));
            cam.transform.position = pivot + offset.normalized * camDistance;
            cam.transform.rotation = look;
        }

        /// <summary>Camminando contro un corpo rigido lo si spinge (i pesanti si muovono meno).</summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody rb = hit.rigidbody;
            if (rb == null || rb.isKinematic) return;
            if (hit.moveDirection.y < -0.3f) return; // ci si sta sopra, non lo si spinge
            Vector3 dir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            if (dir.sqrMagnitude < 0.001f) return;
            float strength = pushForce * (IsRunning ? 1.6f : 1f);
            rb.AddForceAtPosition(dir.normalized * strength * Time.deltaTime, hit.point, ForceMode.Impulse);
        }
    }
}
