using FantaLandia.Horror.Audio;
using FantaLandia.Horror.Interaction;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>Un cassetto che si apre e si chiude (scorre in avanti di 'travel' metri lungo la sua Z locale).</summary>
    public class Drawer : Interactable
    {
        public float travel = 0.22f;
        public float speed = 4f;
        public bool open;
        public bool playerCanUse = true;

        Vector3 closedPos;
        float t;

        void Awake()
        {
            closedPos = transform.localPosition;
            t = open ? 1f : 0f;
        }

        public override string Prompt(Interactor who) => open ? Dialogues.Text("cap2.testi", "chiudi_cassetto", "Chiudi il cassetto")
                                                              : Dialogues.Text("cap2.testi", "apri_cassetto", "Apri il cassetto");
        public override bool CanInteract(Interactor who) => enabled && playerCanUse;
        public override void Interact(Interactor who) => SetOpen(!open);

        public void SetOpen(bool value)
        {
            if (open == value) return;
            open = value;
            bool rec = HomeSounds.Instance != null && HomeSounds.Instance.drawerOpen != null;
            HorrorAudio.PlayAt(HomeSounds.DrawerOpen(), transform.position, rec ? 0.6f : 0.35f, rec ? 1f : (open ? 1.6f : 1.8f), 6f);
        }

        void Update()
        {
            float target = open ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;
            t = Mathf.MoveTowards(t, target, Time.deltaTime * speed);
            float e = t * t * (3f - 2f * t);
            transform.localPosition = closedPos + transform.localRotation * Vector3.forward * (travel * e); // avanti nel verso del cassetto
            if (!open && t <= 0f) HorrorAudio.PlayAt(HomeSounds.DrawerClose(), transform.position, 0.3f, HomeSounds.Instance != null && HomeSounds.Instance.drawerClose != null ? 1f : 1.6f, 6f);
        }
    }
}
