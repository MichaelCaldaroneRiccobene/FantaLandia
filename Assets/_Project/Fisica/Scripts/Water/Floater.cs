using UnityEngine;

namespace FantaLandia.Fisica
{
    /// <summary>
    /// Galleggiamento di un corpo rigido. Il volume viene dal collider; la spinta di Archimede è distribuita su
    /// 9 punti (gli 8 angoli del volume, un po' rientrati, e il centro): così un oggetto storto si raddrizza e
    /// dondola sulle onde. Densità minore dell'acqua = galleggia (una cassa), maggiore = affonda (il metallo).
    /// Entrando veloce fa uno schizzo; muovendosi in superficie fa onde.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Floater : MonoBehaviour
    {
        [Tooltip("Volume (m³); 0 = calcolato dal collider")]
        public float volume;
        [Tooltip("Moltiplica la resistenza dell'acqua (oggetti piatti o con tante superfici: di più)")]
        public float dragScale = 1f;

        public float SubmergedFraction { get; private set; }

        Rigidbody rb;
        Vector3[] samples;   // in coordinate locali
        float height;        // altezza del volume (per sapere quanto è immerso ogni punto)
        bool wasInWater;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            var col = GetComponent<Collider>();
            Bounds b = LocalBounds(col);
            if (volume <= 0f) volume = ComputeVolume(col, b);
            Vector3 e = b.extents * 0.8f;
            samples = new Vector3[9];
            int k = 0;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        samples[k++] = b.center + new Vector3(x * e.x, y * e.y, z * e.z);
            samples[8] = b.center;
            height = Vector3.Scale(b.size, transform.lossyScale).y;
            height = Mathf.Max(0.05f, Mathf.Max(height, Mathf.Min(b.size.x * transform.lossyScale.x, b.size.z * transform.lossyScale.z) * 0.7f));
        }

        static Bounds LocalBounds(Collider col)
        {
            switch (col)
            {
                case BoxCollider bx: return new Bounds(bx.center, bx.size);
                case SphereCollider s: return new Bounds(s.center, Vector3.one * s.radius * 2f);
                case CapsuleCollider c:
                    Vector3 size = Vector3.one * c.radius * 2f;
                    size[c.direction] = Mathf.Max(c.height, c.radius * 2f);
                    return new Bounds(c.center, size);
                default: return new Bounds(Vector3.zero, Vector3.one);
            }
        }

        float ComputeVolume(Collider col, Bounds local)
        {
            Vector3 s = transform.lossyScale;
            Vector3 size = Vector3.Scale(local.size, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
            float box = size.x * size.y * size.z;
            if (col is SphereCollider) return box * Mathf.PI / 6f;          // sfera dentro il suo cubo
            if (col is CapsuleCollider) return box * 0.68f;                 // circa un cilindro
            return box;
        }

        void FixedUpdate()
        {
            Vector3 c = rb.worldCenterOfMass;
            WaterBody water = WaterBody.At(c);
            if (water == null) { SubmergedFraction = 0f; wasInWater = false; return; }

            float g = -Physics.gravity.y;
            float perSample = water.density * volume * g / samples.Length;
            float submerged = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                Vector3 p = transform.TransformPoint(samples[i]);
                float surface = water.HeightAt(p);
                float depth = surface - p.y;
                if (depth <= -height * 0.5f) continue;
                float f = Mathf.Clamp01(depth / height + 0.5f);
                submerged += f;
                rb.AddForceAtPosition(Vector3.up * perSample * f, p, ForceMode.Force);
                // resistenza dell'acqua sul punto (frena e smorza i rimbalzi)
                Vector3 pv = rb.GetPointVelocity(p);
                rb.AddForceAtPosition(-pv * water.drag * dragScale * rb.mass * f / samples.Length, p, ForceMode.Force);
            }
            SubmergedFraction = submerged / samples.Length;
            bool inWater = SubmergedFraction > 0.02f;

            // l'ingresso in acqua: schizzo proporzionato alla velocità di caduta
            if (inWater && !wasInWater)
            {
                float vy = -rb.GetPointVelocity(c).y;
                water.Splash(c, vy * 0.35f * Mathf.Clamp(volume * 4f, 0.3f, 2f));
            }
            // in superficie e in movimento: fa le onde
            if (inWater && SubmergedFraction < 0.98f)
            {
                Vector3 vel = rb.GetPointVelocity(c);
                float speed = new Vector2(vel.x, vel.z).magnitude + Mathf.Abs(vel.y);
                if (speed > 0.25f) water.Disturb(c, Mathf.Clamp(Mathf.Pow(volume, 1f / 3f), 0.3f, 1.2f), speed * 0.05f * Time.fixedDeltaTime * 60f);
            }
            if (inWater) rb.angularVelocity *= Mathf.Exp(-0.8f * SubmergedFraction * Time.fixedDeltaTime);
            wasInWater = inWater;
        }
    }
}
