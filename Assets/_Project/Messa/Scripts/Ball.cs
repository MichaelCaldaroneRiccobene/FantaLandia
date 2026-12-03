using FantaLandia.Characters.Body;
using FantaLandia.Core;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.Dialogue;
using FantaLandia.Horror.Interaction;
using FantaLandia.Horror.Player;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// La palla di Leone. Si prende da terra (o dalla bocca del cane quando te la porta) e si tiene nella mano destra,
    /// col braccio in avanti come la torcia di Guys Night. Con [interagisci] si lancia dove si guarda: il braccio va
    /// indietro e poi scatta in avanti, la palla parte alla fine del gesto. Il cane la va a prendere (Dog).
    /// Se finisce fuori dal recinto è persa.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [DefaultExecutionOrder(300)] // dopo l'animatore del corpo: la palla segue la mano nella posa finale
    public class Ball : Interactable
    {
        public enum State { Ground, Held, Flying, InMouth }

        public State state = State.Ground;
        public float throwSpeed = 10.5f;
        [Tooltip("Il cortile (x0, z0, x1, z1): se la palla finisce fuori è persa")]
        public Vector4 yard = new Vector4(-20f, -24f, 33f, 22f);
        [Tooltip("La regia può impedire di prenderla (prima che il gioco cominci, o quando è finito)")]
        public bool canTake = true;
        [Header("In mano (rispetto alla camera)")]
        public Vector3 wristFromCamera = new Vector3(0.2f, -0.22f, 0.36f);
        public float radius = 0.068f;

        public Dog dog;
        public int Throws { get; private set; }
        public bool IsOutside => transform.position.x < yard.x || transform.position.x > yard.z || transform.position.z < yard.y || transform.position.z > yard.w;
        public static Ball Held { get; private set; }
        public Vector3 Velocity => rb != null && !rb.isKinematic ? rb.linearVelocity : Vector3.zero;

        Rigidbody rb;
        Collider[] cols;
        Camera cam;
        ProceduralBodyAnimator anim;
        Transform wrist, mouth;
        float heldSince, lastBounce, throwStart = -1f;
        const float WindUp = 0.22f, Snap = 0.1f;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            cols = GetComponentsInChildren<Collider>();
        }

        public override string Prompt(Interactor who) => state == State.InMouth
            ? Dialogues.Text("cap2.testi", "palla_bocca", "Prendi la palla dalla bocca")
            : Dialogues.Text("cap2.testi", "prendi_palla", "Prendi la palla");

        public override bool CanInteract(Interactor who) =>
            enabled && canTake && Held == null && who.Held == null &&
            (state == State.Ground || (state == State.InMouth && dog != null && dog.ReadyToGive));

        public override void Interact(Interactor who)
        {
            if (dog != null && state == State.InMouth) dog.BallTaken();
            state = State.Held;
            Held = this;
            mouth = null;
            cam = who.cam;
            var fpc = who.GetComponent<FirstPersonController>();
            if (fpc != null && fpc.body != null)
            {
                anim = fpc.body.GetComponent<ProceduralBodyAnimator>();
                wrist = fpc.body.Joint(BodyPart.HandR);
            }
            Physical(false);
            heldSince = Time.time;
            throwStart = -1f;
            HorrorAudio.PlayAt(ProceduralAudio.PickUp(), transform.position, 0.5f);
        }

        void Update()
        {
            if (state == State.Held)
            {
                if (!canTake) { Drop(); return; }
                bool blocked = DialogueSystem.IsBlocking || FantaLandia.Horror.UI.NotebookMenu.IsOpen;
                if (throwStart < 0f && !blocked && Time.time - heldSince > 0.3f && GameInput.Interact) throwStart = Time.time;
                if (throwStart >= 0f && Time.time - throwStart >= WindUp + Snap) { Throw(cam != null ? cam.transform.forward : transform.forward); return; }
                ArmPose();
            }
            else if (state == State.Flying && rb.linearVelocity.sqrMagnitude < 0.04f && Time.time - heldSince > 0.8f) state = State.Ground;
        }

        /// <summary>Il braccio destro tiene la palla davanti; nel lancio va indietro sopra la spalla e poi scatta avanti.</summary>
        void ArmPose()
        {
            if (anim == null || cam == null) return;
            Vector3 local = wristFromCamera;
            if (throwStart >= 0f)
            {
                float t = Time.time - throwStart;
                Vector3 back = new Vector3(0.24f, 0.02f, -0.12f), front = new Vector3(0.12f, -0.08f, 0.5f);
                local = t < WindUp ? Vector3.Lerp(wristFromCamera, back, Smooth(t / WindUp))
                                   : Vector3.Lerp(back, front, Smooth((t - WindUp) / Snap));
            }
            else local += new Vector3(0f, Mathf.Sin(Time.time * 1.7f) * 0.006f, 0f); // la mano non è mai ferma del tutto
            Transform c = cam.transform;
            Vector3 target = c.TransformPoint(local);
            Vector3 pole = Vector3.down * 0.6f + c.right * 0.8f - c.forward * 0.3f;
            anim.SetExternalHandIK(1, target, pole, 1f, Quaternion.LookRotation(c.forward, c.up));
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void LateUpdate()
        {
            if (state == State.Held)
            {
                // nel pugno: un po' davanti al palmo
                if (wrist != null && cam != null) transform.position = wrist.position + cam.transform.forward * (radius * 0.9f) - cam.transform.up * 0.02f;
                else if (cam != null) transform.position = cam.transform.TransformPoint(wristFromCamera);
            }
            else if (state == State.InMouth && mouth != null)
                transform.SetPositionAndRotation(mouth.position, mouth.rotation);
        }

        public void Throw(Vector3 dir)
        {
            Held = null;
            throwStart = -1f;
            Physical(true);
            dir.y = Mathf.Max(dir.y, -0.1f);
            rb.linearVelocity = dir.normalized * throwSpeed + Vector3.up * 2.2f;
            rb.angularVelocity = Random.insideUnitSphere * 6f;
            state = State.Flying;
            heldSince = Time.time;
            Throws++;
        }

        /// <summary>La lascia cadere ai piedi (quando la regia toglie la palla al giocatore).</summary>
        public void Drop()
        {
            if (Held == this) Held = null;
            throwStart = -1f;
            Physical(true);
            rb.linearVelocity = Vector3.down;
            state = State.Flying;
            heldSince = Time.time;
        }

        /// <summary>Il cane la prende in bocca (la palla segue il punto 'mouth' tra le mascelle).</summary>
        public void Carry(Transform mouthPoint)
        {
            state = State.InMouth;
            mouth = mouthPoint;
            Physical(false);
            transform.SetPositionAndRotation(mouth.position, mouth.rotation);
            // in bocca: la si può "mirare" per prenderla (un grilletto più grande della palla), ma non urta niente
            foreach (var c in cols)
                if (c != null) { c.enabled = true; c.isTrigger = true; if (c is SphereCollider sc) sc.radius = 1.6f; }
        }

        /// <summary>Il cane la lascia cadere dove si trova.</summary>
        public void Release()
        {
            mouth = null;
            Physical(true);
            state = State.Flying;
            heldSince = Time.time;
        }

        void Physical(bool on)
        {
            // l'interpolazione solo quando vola: se un corpo cinematico interpolato viene spostato a mano, resta indietro
            if (!on && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            rb.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            rb.isKinematic = !on;
            foreach (var c in cols)
                if (c != null) { c.enabled = on; c.isTrigger = false; if (c is SphereCollider sc) sc.radius = 0.5f; }
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.relativeVelocity.magnitude > 1.2f && Time.time - lastBounce > 0.08f)
            {
                lastBounce = Time.time;
                HorrorAudio.PlayAt(HomeSounds.BallBounce(), transform.position, Mathf.Clamp01(c.relativeVelocity.magnitude / 8f) * 0.6f, Random.Range(0.9f, 1.15f), 15f);
                // una nuvoletta di polvere dove tocca terra (più grande se rimbalza forte)
                Vector3 at = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
                float k = Mathf.Clamp01(c.relativeVelocity.magnitude / 9f);
                MessaFx.Dust(at + Vector3.up * 0.02f, new Color(0.62f, 0.58f, 0.5f, 0.35f + 0.25f * k), 3 + Mathf.RoundToInt(5 * k), 0.25f + 0.4f * k, 0.12f + 0.12f * k, 0.9f);
            }
        }
    }
}
