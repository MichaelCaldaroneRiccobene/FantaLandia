using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Fisica
{
    public enum LabMatter { Nessuno, Acqua, Fuoco, Neve, Fango, Fisica }

    /// <summary>
    /// Una zona del laboratorio (volume trigger): dice in che "materia" si trova il personaggio. Per ora la usano
    /// la scritta in alto e il movimento (in acqua, nella neve e nel fango si va più piano); in seguito ci
    /// appoggeremo le simulazioni vere (galleggiamento, impronte, affondare, bruciare).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class LabZone : MonoBehaviour
    {
        public LabMatter kind;
        public string title = "Zona";
        [TextArea] public string description;
        [Tooltip("Moltiplicatore della velocità del personaggio dentro la zona")]
        [Range(0.1f, 1f)] public float speedFactor = 1f;
        [Tooltip("Livello della superficie (acqua, neve, fango) in coordinate del mondo")]
        public float surfaceY;

        static readonly List<LabZone> all = new List<LabZone>();
        BoxCollider box;

        void OnEnable() { all.Add(this); box = GetComponent<BoxCollider>(); box.isTrigger = true; }
        void OnDisable() => all.Remove(this);

        public bool Contains(Vector3 p)
        {
            if (box == null) return false;
            Vector3 local = transform.InverseTransformPoint(p) - box.center;
            Vector3 h = box.size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }

        /// <summary>La zona in cui si trova un punto (la più piccola, se si sovrappongono), o null.</summary>
        public static LabZone At(Vector3 p)
        {
            LabZone best = null;
            float bestSize = float.MaxValue;
            foreach (var z in all)
            {
                if (z == null || !z.Contains(p)) continue;
                Vector3 s = Vector3.Scale(z.box.size, z.transform.lossyScale);
                float size = s.x * s.y * s.z;
                if (size < bestSize) { bestSize = size; best = z; }
            }
            return best;
        }
    }
}
