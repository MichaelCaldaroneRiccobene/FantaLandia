using FantaLandia.Characters.Body;
using FantaLandia.Core;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.UI;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Calciare i sassi: quando un sasso è davanti ai piedi del figliolo compare "Clic sinistro: calcia il sasso";
    /// col tasto sinistro del mouse il sasso vola via, con il rumore sulla ghiaia.
    /// </summary>
    public class StoneKicker : MonoBehaviour
    {
        public float reach = 1.4f;
        public float kick = 1.6f;
        [Tooltip("Quanto può essere lontano (in gradi) dal centro dello schermo: bisogna guardarlo")]
        public float lookAngle = 9f;
        [Tooltip("Durata del calcio (secondi): carica, colpo, ritorno")]
        public float kickTime = 0.6f;

        Pebble[] pebbles;
        Rigidbody target;
        Camera cam;
        GUIStyle style;
        ProceduralBodyAnimator body;
        float kickU = -1f;          // < 0: non sta calciando
        Rigidbody kicked;
        float nextRoll;
        bool hit;

        void Start()
        {
            pebbles = FindObjectsByType<Pebble>(FindObjectsSortMode.None);
            cam = GetComponentInChildren<Camera>();
            body = GetComponentInChildren<ProceduralBodyAnimator>();
        }

        void Update()
        {
            target = null;
            if (pebbles == null || NotebookMenu.IsOpen) return;
            Vector3 feet = transform.position;
            Vector3 look = cam != null ? cam.transform.forward : transform.forward;
            look.y = 0f;
            if (look.sqrMagnitude < 1e-4f) return;
            look.Normalize();
            // solo il sasso che si sta guardando (vicino al centro dello schermo) e a portata di piede
            Vector3 eye = cam != null ? cam.transform.position : feet + Vector3.up * 1.1f;
            Vector3 view = cam != null ? cam.transform.forward : transform.forward;
            float best = lookAngle;
            foreach (var p in pebbles)
            {
                if (p == null) continue;
                Vector3 d = p.transform.position - feet;
                if (Mathf.Abs(d.y) > 0.6f) continue;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist > reach || dist < 0.05f) continue;
                // i sassi piccoli e vicini ai piedi: un po' di tolleranza in più quando sono vicinissimi
                float angle = Vector3.Angle(view, p.transform.position - eye) - Mathf.Clamp01(0.6f - dist) * 6f;
                if (angle > best) continue;
                best = angle;
                target = p.GetComponent<Rigidbody>();
            }
            // il calcio: la gamba carica, colpisce a metà, torna giù; il sasso parte nel momento del colpo
            if (kickU < 0f && target != null && GameInput.Kick) { kickU = 0f; kicked = target; hit = false; }
            if (kickU >= 0f)
            {
                kickU += Time.deltaTime / kickTime;
                if (!hit && kickU >= 0.45f && kicked != null)
                {
                    hit = true;
                    Vector3 dir = (look + Vector3.up * Random.Range(0.15f, 0.35f) + Random.insideUnitSphere * 0.1f).normalized;
                    kicked.WakeUp();
                    InputWatcher.Rumble(0.25f, 0.5f, 0.12f);
                    kicked.AddForce(dir * kick * Random.Range(0.85f, 1.2f), ForceMode.Impulse);
                    kicked.AddTorque(Random.insideUnitSphere * 0.15f, ForceMode.Impulse);
                    HorrorAudio.PlayAt(ChurchSounds.Pebble(), kicked.position, 0.4f, Random.Range(0.85f, 1.2f), 10f);
                    // lo sbuffo di polvere e i sassolini che schizzano via col sasso
                    MessaFx.Dust(kicked.position, new Color(0.72f, 0.68f, 0.62f, 0.45f), 7, 0.7f, 0.22f, 1.3f);
                    MessaFx.Bits(kicked.position, new Color(0.42f, 0.4f, 0.37f), new Color(0.66f, 0.63f, 0.58f), 6, 1.1f, 0.5f, 0.025f, 1f, look * 1.6f);
                }
                if (kickU >= 1f) kickU = -1f;
            }
            // il sasso che rotola: lo stesso suono, più basso e più acuto, a scatti finché si muove per terra
            if (kicked != null && Time.time > nextRoll)
            {
                float v = kicked.linearVelocity.magnitude;
                bool ground = Physics.Raycast(kicked.position + Vector3.up * 0.05f, Vector3.down, 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                if (hit && kickU < 0f && v > 0.35f && ground)
                {
                    HorrorAudio.PlayAt(ChurchSounds.Pebble(), kicked.position, Mathf.Clamp(0.06f + v * 0.04f, 0.06f, 0.16f), Random.Range(1.35f, 1.75f), 8f);
                    nextRoll = Time.time + Mathf.Clamp(0.55f / v, 0.08f, 0.35f);
                }
                else nextRoll = Time.time + 0.05f;
            }
            if (body != null) body.externalKick = kickU >= 0f ? kickU : 0f;
        }

        void OnGUI()
        {
            if (target == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.022f), alignment = TextAnchor.MiddleCenter };
                if (UiStyle.Hand != null) style.font = UiStyle.Hand;
            }
            GUI.depth = -5;
            var r = new Rect(0f, Screen.height * 0.62f, Screen.width, 40f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            string key = GameInput.UsingPad ? Bindings.PadLabel(Bindings.Pad(GameAction.Kick)) : Bindings.KeyLabel(Bindings.Key(GameAction.Kick));
            string text = key + ": " + Dialogues.Text("cap1.aiuti", "calcia", "calcia il sasso");
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            GUI.color = Color.white;
            GUI.Label(r, text, style);
        }
    }
}
