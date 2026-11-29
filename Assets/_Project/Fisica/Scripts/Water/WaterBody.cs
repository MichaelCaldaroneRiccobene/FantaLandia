using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Fisica
{
    /// <summary>
    /// Uno specchio d'acqua rettangolare con una superficie che si muove davvero: una griglia di altezze simulata con
    /// l'equazione delle onde (ogni disturbo si allarga in cerchi, rimbalza sui bordi e si smorza), più un leggero
    /// moto ondoso di fondo. Chi entra in acqua la disturba (Disturb); chi galleggia ne legge l'altezza (HeightAt).
    /// La mesh della superficie è rifatta ogni frame dalla griglia.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaterBody : MonoBehaviour
    {
        [Header("Forma (centro = questo oggetto, superficie a riposo alla sua altezza)")]
        public Vector2 size = new Vector2(20f, 20f);
        [Tooltip("Lato di una cella della griglia (m): più piccolo = onde più fini, più calcolo")]
        public float cell = 0.25f;

        [Header("Onde")]
        [Tooltip("Velocità delle onde (m/s)")]
        public float waveSpeed = 2.2f;
        [Tooltip("Quanto in fretta si smorzano (per secondo)")]
        public float damping = 0.6f;
        [Tooltip("Ampiezza del moto ondoso di fondo (m)")]
        public float swell = 0.025f;

        [Header("Fisica")]
        [Tooltip("Densità dell'acqua (kg/m³)")]
        public float density = 1000f;
        [Tooltip("Resistenza dell'acqua al movimento degli oggetti")]
        public float drag = 1.8f;

        [Header("Schizzi")]
        public Material splashMaterial;

        static readonly List<WaterBody> all = new List<WaterBody>();
        public static IReadOnlyList<WaterBody> All => all;

        int nx, nz;
        float[] h, v;
        Mesh mesh;
        Vector3[] verts;
        float simClock;
        ParticleSystem splash;

        public float Level => transform.position.y;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Awake()
        {
            nx = Mathf.Max(2, Mathf.RoundToInt(size.x / cell) + 1);
            nz = Mathf.Max(2, Mathf.RoundToInt(size.y / cell) + 1);
            h = new float[nx * nz];
            v = new float[nx * nz];
            BuildMesh();
            BuildSplash();
        }

        void BuildMesh()
        {
            verts = new Vector3[nx * nz];
            var uv = new Vector2[nx * nz];
            var tris = new int[(nx - 1) * (nz - 1) * 6];
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int i = z * nx + x;
                    verts[i] = new Vector3(-size.x * 0.5f + x * size.x / (nx - 1), 0f, -size.y * 0.5f + z * size.y / (nz - 1));
                    uv[i] = new Vector2(x / (nx - 1f), z / (nz - 1f));
                }
            int t = 0;
            for (int z = 0; z < nz - 1; z++)
                for (int x = 0; x < nx - 1; x++)
                {
                    int a = z * nx + x, b = a + 1, c = a + nx, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            mesh = new Mesh { name = "Superficie dell'acqua" };
            if (verts.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size.x, 2f, size.y));
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void BuildSplash()
        {
            var go = new GameObject("Schizzi");
            go.transform.SetParent(transform, false);
            splash = go.AddComponent<ParticleSystem>();
            splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = splash.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startColor = new Color(0.85f, 0.93f, 1f, 0.85f);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var emission = splash.emission;
            emission.rateOverTime = 0f;
            var shape = splash.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // verso l'alto
            var col = splash.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = splashMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ interrogazioni

        /// <summary>Il punto (x, z) è sopra questo specchio d'acqua?</summary>
        public bool Covers(Vector3 p)
        {
            Vector3 l = p - transform.position;
            return Mathf.Abs(l.x) <= size.x * 0.5f && Mathf.Abs(l.z) <= size.y * 0.5f;
        }

        /// <summary>L'acqua sotto/sopra un punto (null se non c'è).</summary>
        public static WaterBody At(Vector3 p)
        {
            foreach (var w in all) if (w != null && w.Covers(p) && p.y < w.Level + 3f) return w;
            return null;
        }

        /// <summary>L'altezza della superficie in quel punto, onde comprese.</summary>
        public float HeightAt(Vector3 p)
        {
            Vector3 l = p - transform.position;
            float fx = (l.x + size.x * 0.5f) / size.x * (nx - 1), fz = (l.z + size.y * 0.5f) / size.y * (nz - 1);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, nx - 2), z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, nz - 2);
            float tx = Mathf.Clamp01(fx - x0), tz = Mathf.Clamp01(fz - z0);
            float a = h[z0 * nx + x0], b = h[z0 * nx + x0 + 1], c = h[(z0 + 1) * nx + x0], d = h[(z0 + 1) * nx + x0 + 1];
            float sim = Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
            return Level + sim + Swell(p.x, p.z, Time.time);
        }

        float Swell(float x, float z, float t) =>
            swell * (Mathf.Sin(x * 0.9f + t * 1.3f) * 0.6f + Mathf.Sin(z * 1.3f - t * 1.1f) * 0.4f + Mathf.Sin((x + z) * 2.1f + t * 2.3f) * 0.25f);

        /// <summary>
        /// Spinge giù (amount > 0) o su (amount &lt; 0) la superficie attorno a un punto: nascono le onde.
        /// 'amount' è una velocità (m/s) data alle celle entro 'radius'.
        /// </summary>
        public void Disturb(Vector3 p, float radius, float amount)
        {
            if (h == null) return;
            Vector3 l = p - transform.position;
            float fx = (l.x + size.x * 0.5f) / size.x * (nx - 1), fz = (l.z + size.y * 0.5f) / size.y * (nz - 1);
            int r = Mathf.Max(1, Mathf.CeilToInt(radius / cell));
            int cx = Mathf.RoundToInt(fx), cz = Mathf.RoundToInt(fz);
            for (int z = cz - r; z <= cz + r; z++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x <= 0 || z <= 0 || x >= nx - 1 || z >= nz - 1) continue;
                    float d = Mathf.Sqrt((x - fx) * (x - fx) + (z - fz) * (z - fz)) * cell;
                    if (d > radius) continue;
                    float w = 0.5f + 0.5f * Mathf.Cos(Mathf.PI * d / radius); // morbido sul bordo
                    v[z * nx + x] -= amount * w;
                }
        }

        /// <summary>Uno schizzo: gocce che saltano su e un'onda più forte.</summary>
        public void Splash(Vector3 p, float strength)
        {
            strength = Mathf.Clamp(strength, 0f, 3f);
            if (strength < 0.15f) return;
            Disturb(p, 0.6f + strength * 0.25f, 1.2f * strength);
            if (splash == null || splashMaterial == null) return;
            var ep = new ParticleSystem.EmitParams { position = new Vector3(p.x, HeightAt(p) + 0.05f, p.z), applyShapeToPosition = true };
            splash.Emit(ep, Mathf.RoundToInt(12f + 45f * strength));
        }

        // ------------------------------------------------------------------ simulazione

        void Update()
        {
            const float step = 1f / 60f;
            simClock += Mathf.Min(Time.deltaTime, 0.1f);
            int guard = 0;
            while (simClock >= step && guard++ < 4) { Simulate(step); simClock -= step; }
            UpdateMesh();
        }

        void Simulate(float dt)
        {
            float c2 = waveSpeed * waveSpeed / (cell * cell);
            float damp = Mathf.Exp(-damping * dt);
            for (int z = 1; z < nz - 1; z++)
            {
                int row = z * nx;
                for (int x = 1; x < nx - 1; x++)
                {
                    int i = row + x;
                    float lap = h[i - 1] + h[i + 1] + h[i - nx] + h[i + nx] - 4f * h[i];
                    v[i] = (v[i] + c2 * lap * dt) * damp;
                }
            }
            for (int i = 0; i < h.Length; i++) h[i] = Mathf.Clamp(h[i] + v[i] * dt, -0.6f, 0.6f);
        }

        void UpdateMesh()
        {
            float t = Time.time;
            Vector3 o = transform.position;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = verts[i];
                p.y = h[i] + Swell(p.x + o.x, p.z + o.z, t);
                verts[i] = p;
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
        }
    }
}
