using FantaLandia.Core;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.Interaction;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// La palla di Leone. Si prende da terra (o dalla bocca del cane quando te la porta), e con [interagisci] si lancia
    /// dove si guarda. Il cane la va a prendere (Dog). Se finisce fuori dal recinto è persa.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Ball : Interactable
    {
        public enum State { Ground, Held, Flying, InMouth }

        public State state = State.Ground;
        public float throwSpeed = 10.5f;
        [Tooltip("Il cortile (x0, z0, x1, z1): se la palla finisce fuori è persa")]
        public Vector4 yard = new Vector4(-20f, -24f, 33f, 22f);
        [Tooltip("La regia può impedire di prenderla (prima che il gioco cominci, o quando è finito)")]
        public bool canTake = true;

        public Dog dog;
        public int Throws { get; private set; }
        public bool IsOutside => transform.position.x < yard.x || transform.position.x > yard.z || transform.position.z < yard.y || transform.position.z > yard.w;
        public static Ball Held { get; private set; }

        Rigidbody rb;
        Collider[] cols;
        Transform holdPoint;
        float heldSince, lastBounce;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            cols = GetComponentsInChildren<Collider>();
        }

        public override string Prompt(Interactor who) => state == State.InMouth ? "Prendi la palla dalla bocca" : "Prendi la palla";

        public override bool CanInteract(Interactor who) =>
            enabled && canTake && Held == null && who.Held == null &&
            (state == State.Ground || (state == State.InMouth && dog != null && dog.ReadyToGive));

        public override void Interact(Interactor who)
        {
            if (dog != null && state == State.InMouth) dog.BallTaken();
            state = State.Held;
            Held = this;
            holdPoint = who.holdPoint != null ? who.holdPoint : who.cam.transform;
            Physical(false);
            transform.SetParent(holdPoint, false);
            transform.localPosition = new Vector3(-0.02f, 0.02f, 0.05f);
            heldSince = Time.time;
            HorrorAudio.PlayAt(ProceduralAudio.PickUp(), transform.position, 0.5f);
        }

        void Update()
        {
            if (state == State.Held)
            {
                if (!canTake) { Drop(); return; }
                if (Time.time - heldSince > 0.3f && GameInput.Interact && holdPoint != null) Throw(holdPoint.forward);
            }
            else if (state == State.Flying && rb.linearVelocity.sqrMagnitude < 0.04f && Time.time - heldSince > 0.8f) state = State.Ground;
        }

        public void Throw(Vector3 dir)
        {
            Held = null;
            transform.SetParent(null, true);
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
            transform.SetParent(null, true);
            Physical(true);
            rb.linearVelocity = Vector3.down;
            state = State.Flying;
            heldSince = Time.time;
        }

        /// <summary>Il cane la prende in bocca.</summary>
        public void Carry(Transform mouth)
        {
            state = State.InMouth;
            Physical(false);
            transform.SetParent(mouth, false);
            transform.localPosition = Vector3.zero;
            // in bocca: la si può "mirare" per prenderla (un grilletto più grande della palla), ma non urta niente
            foreach (var c in cols)
                if (c != null) { c.enabled = true; c.isTrigger = true; if (c is SphereCollider sc) sc.radius = 1.6f; }
        }

        /// <summary>Il cane la lascia cadere dove si trova.</summary>
        public void Release()
        {
            transform.SetParent(null, true);
            Physical(true);
            state = State.Flying;
            heldSince = Time.time;
        }

        void Physical(bool on)
        {
            rb.isKinematic = !on;
            foreach (var c in cols)
                if (c != null) { c.enabled = on; c.isTrigger = false; if (c is SphereCollider sc) sc.radius = 0.5f; }
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.relativeVelocity.magnitude > 1.2f && Time.time - lastBounce > 0.08f)
            {
                lastBounce = Time.time;
                HorrorAudio.PlayAt(HomeAudio.BallBounce(), transform.position, Mathf.Clamp01(c.relativeVelocity.magnitude / 8f) * 0.6f, Random.Range(0.9f, 1.15f), 15f);
            }
        }
    }
}
