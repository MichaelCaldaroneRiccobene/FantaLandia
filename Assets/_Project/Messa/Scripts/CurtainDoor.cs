using System.Collections.Generic;
using FantaLandia.Characters;
using FantaLandia.Horror.Player;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Una porta fatta di un grande tessuto che chiude tutto il vano: è divisa in strisce appese in alto; chi passa
    /// (il figliolo o un fedele) le scosta, e loro ondeggiano e tornano giù da sole. Non ha collisioni: ci si passa
    /// attraverso. Le strisce le costruisce il generatore della scena (figli di questo oggetto, con il perno in alto).
    /// Il tessuto pende lungo l'asse X locale; dall'altra parte del vano c'è +Z / −Z.
    /// </summary>
    public class CurtainDoor : MonoBehaviour
    {
        [Tooltip("Le strisce del tessuto (perni in alto)")]
        public Transform[] strips;
        public float height = 3.4f;
        [Tooltip("Distanza a cui chi passa sposta una striscia")]
        public float reach = 0.8f;
        public float maxAngle = 75f;

        float[] angle, vel;
        readonly List<Transform> movers = new List<Transform>();

        void Start()
        {
            angle = new float[strips.Length];
            vel = new float[strips.Length];
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) movers.Add(fpc.transform);
            foreach (var m in FindObjectsByType<CharacterMotor>(FindObjectsSortMode.None)) movers.Add(m.transform);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = 0; i < strips.Length; i++)
            {
                Transform s = strips[i];
                if (s == null) continue;
                // il punto a metà altezza della striscia a riposo
                Vector3 mid = s.parent.TransformPoint(s.localPosition + Vector3.down * height * 0.5f);
                float push = 0f;
                foreach (var m in movers)
                {
                    if (m == null) continue;
                    Vector3 p = m.position + Vector3.up * 0.8f;
                    Vector3 local = transform.InverseTransformPoint(p) - transform.InverseTransformPoint(mid);
                    if (Mathf.Abs(local.y) > height * 0.6f) continue;
                    float flat = new Vector2(local.x, local.z).magnitude;
                    if (flat > reach) continue;
                    // la striscia va dalla parte opposta a chi la tocca
                    float side = local.z >= 0f ? 1f : -1f; // una rotazione positiva su X porta il fondo verso −Z
                    float a = side * maxAngle * (1f - flat / reach);
                    if (Mathf.Abs(a) > Mathf.Abs(push)) push = a;
                }
                // molla smorzata: segue la spinta, poi torna giù ondeggiando
                float targetA = push;
                vel[i] += ((targetA - angle[i]) * 40f - vel[i] * 6f) * dt;
                angle[i] += vel[i] * dt;
                s.localRotation = Quaternion.Euler(angle[i], 0f, 0f);
            }
        }
    }
}
