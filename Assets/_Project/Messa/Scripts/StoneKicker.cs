using FantaLandia.Core;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.UI;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>Un sasso del posteggio (si può calciare).</summary>
    public class Pebble : MonoBehaviour { }

    /// <summary>
    /// Calciare i sassi: quando un sasso è davanti ai piedi del figliolo compare "Clic sinistro: calcia il sasso";
    /// col tasto sinistro del mouse il sasso vola via, con il rumore sulla ghiaia.
    /// </summary>
    public class StoneKicker : MonoBehaviour
    {
        public float reach = 1.1f;
        public float kick = 1.6f;
        [Tooltip("Quanto un sasso può stare di lato rispetto a dove si guarda (0 = solo dritto davanti)")]
        public float aim = 0.35f;

        Pebble[] pebbles;
        Rigidbody target;
        Camera cam;
        GUIStyle style;

        void Start()
        {
            pebbles = FindObjectsByType<Pebble>(FindObjectsSortMode.None);
            cam = GetComponentInChildren<Camera>();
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
            float best = reach;
            foreach (var p in pebbles)
            {
                if (p == null) continue;
                Vector3 d = p.transform.position - feet;
                if (Mathf.Abs(d.y) > 0.6f) continue;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist > best || dist < 0.05f) continue;
                if (Vector3.Dot(d / dist, look) < aim) continue;
                best = dist;
                target = p.GetComponent<Rigidbody>();
            }
            if (target != null && GameInput.LeftDown)
            {
                Vector3 dir = (look + Vector3.up * Random.Range(0.15f, 0.35f) + Random.insideUnitSphere * 0.1f).normalized;
                target.AddForce(dir * kick * Random.Range(0.85f, 1.2f), ForceMode.Impulse);
                target.AddTorque(Random.insideUnitSphere * 0.15f, ForceMode.Impulse);
                HorrorAudio.PlayAt(ChurchAudio.Pebble(), target.position, 0.4f, Random.Range(0.85f, 1.2f), 10f);
            }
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
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), "Clic sinistro: calcia il sasso", style);
            GUI.color = Color.white;
            GUI.Label(r, "Clic sinistro: calcia il sasso", style);
        }
    }
}
