using System.Collections.Generic;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.World;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// L'erba su tutto il prato, a livelli di dettaglio attorno alla camera: a blocchi quadrati che si creano quando
    /// la camera si avvicina e si buttano quando si allontana. Vicino (LOD 0) ciuffi fitti e piccoli, più in là (LOD 1)
    /// ciuffi radi e più grandi, ancora più in là niente (basta la texture). I ciuffi crescono solo sulle superfici
    /// marcate come erba (FootstepSurface = Grass) e fuori dai campi coltivati.
    /// L'ondeggiamento lo fa lo shader FantaLandia/WindVegetation (alfa del colore = quanto si piega).
    /// </summary>
    public class GrassStreamer : MonoBehaviour
    {
        public Material material;
        public float chunkSize = 16f;
        [Tooltip("Fin dove arrivano i ciuffi fitti (LOD 0) e quelli radi (LOD 1), in metri dalla camera")]
        public float lod0Distance = 60f, lod1Distance = 160f;
        public float lod0Density = 3f, lod1Density = 0.7f;
        [Tooltip("Rettangoli dove non cresce (i campi): x = x0, y = z0, z = x1, w = z1")]
        public Vector4[] excluded;
        [Tooltip("Blocchi creati al massimo per fotogramma (per non scattare)")]
        public int buildsPerFrame = 6;

        static readonly Color32[] Greens =
        {
            new Color32(80, 122, 55, 255), new Color32(95, 135, 62, 255), new Color32(70, 106, 48, 255),
            new Color32(108, 142, 68, 255), new Color32(88, 126, 52, 255),
        };

        // margherite, ranuncoli, viole, papaveri, fiordalisi, trifoglio rosa
        static readonly Color32[] Flowers =
        {
            new Color32(242, 242, 236, 255), new Color32(242, 208, 64, 255), new Color32(150, 110, 205, 255),
            new Color32(212, 52, 40, 255), new Color32(92, 132, 222, 255), new Color32(232, 142, 182, 255),
        };

        static void AddQuad(List<Vector3> v, List<Color32> c, List<Vector3> n, List<int> t, Vector3 at, float angle,
                            float wBottom, float wTop, float y0, float y1, Color32 bottom, Color32 top)
        {
            Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            int s = v.Count;
            v.Add(at - side * (wBottom * 0.5f) + Vector3.up * y0);
            v.Add(at - side * (wTop * 0.5f) + Vector3.up * y1);
            v.Add(at + side * (wTop * 0.5f) + Vector3.up * y1);
            v.Add(at + side * (wBottom * 0.5f) + Vector3.up * y0);
            c.Add(bottom); c.Add(top); c.Add(top); c.Add(bottom);
            for (int k = 0; k < 4; k++) n.Add(Vector3.up);
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            t.Add(s); t.Add(s + 2); t.Add(s + 3);
        }

        class Chunk { public GameObject go; public Mesh mesh; public int lod; }
        readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        readonly List<Vector2Int> toRemove = new List<Vector2Int>();
        readonly List<(Vector2Int key, int lod, float dist)> wanted = new List<(Vector2Int, int, float)>();

        void OnEnable() => FantaLandia.Horror.UI.GameSettings.Changed += Rebuild;
        void OnDisable() => FantaLandia.Horror.UI.GameSettings.Changed -= Rebuild;

        /// <summary>Cambiata l'impostazione "Erba e fiori": si rifà tutto con la nuova densità.</summary>
        void Rebuild()
        {
            var keys = new List<Vector2Int>(chunks.Keys);
            foreach (var k in keys) Drop(k);
        }

        // l'impostazione "Erba e fiori": poca, media, tanta
        static float DensityScale => FantaLandia.Horror.UI.GameSettings.Grass == 0 ? 0.35f : FantaLandia.Horror.UI.GameSettings.Grass == 2 ? 1.5f : 1f;
        static float DistanceScale => FantaLandia.Horror.UI.GameSettings.Grass == 0 ? 0.6f : FantaLandia.Horror.UI.GameSettings.Grass == 2 ? 1.35f : 1f;

        void Update()
        {
            Camera cam = Camera.main;
            if (cam == null || material == null) return;
            Vector3 c = cam.transform.position;
            float lod0D = lod0Distance * DistanceScale, lod1D = lod1Distance * DistanceScale;
            int r = Mathf.CeilToInt(lod1D / chunkSize) + 1;
            int ccx = Mathf.FloorToInt(c.x / chunkSize), ccz = Mathf.FloorToInt(c.z / chunkSize);

            // quale livello serve a ogni blocco (con un po' di margine per non cambiare avanti e indietro sul bordo)
            wanted.Clear();
            for (int i = -r; i <= r; i++)
                for (int j = -r; j <= r; j++)
                {
                    var key = new Vector2Int(ccx + i, ccz + j);
                    float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2((key.x + 0.5f) * chunkSize, (key.y + 0.5f) * chunkSize));
                    chunks.TryGetValue(key, out Chunk have);
                    int cur = have != null ? have.lod : -1;
                    float hyst = 6f;
                    int lod = d < lod0D + (cur == 0 ? hyst : 0f) ? 0 : d < lod1D + (cur == 1 ? hyst : 0f) ? 1 : -1;
                    if (lod != cur) wanted.Add((key, lod, d));
                }
            // via quelli troppo lontani
            toRemove.Clear();
            foreach (var kv in chunks)
            {
                float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2((kv.Key.x + 0.5f) * chunkSize, (kv.Key.y + 0.5f) * chunkSize));
                if (d > lod1D + chunkSize * 2f) toRemove.Add(kv.Key);
            }
            foreach (var key in toRemove) Drop(key);

            // prima i più vicini
            wanted.Sort((a, b) => a.dist.CompareTo(b.dist));
            int built = 0;
            foreach (var w in wanted)
            {
                if (w.lod < 0) { Drop(w.key); continue; }
                if (built >= buildsPerFrame) continue;
                Drop(w.key);
                Build(w.key, w.lod);
                built++;
            }
        }

        void Drop(Vector2Int key)
        {
            if (!chunks.TryGetValue(key, out Chunk ch)) return;
            if (ch.go != null) Destroy(ch.go);
            if (ch.mesh != null) Destroy(ch.mesh);
            chunks.Remove(key);
        }

        bool Excluded(float x, float z)
        {
            if (excluded == null) return false;
            foreach (var e in excluded) if (x > e.x && x < e.z && z > e.y && z < e.w) return true;
            return false;
        }

        void Build(Vector2Int key, int lod)
        {
            var ch = new Chunk { lod = lod };
            chunks[key] = ch;
            float x0 = key.x * chunkSize, z0 = key.y * chunkSize;
            var rng = new System.Random(key.x * 73856093 ^ key.y * 19349663 ^ lod * 83492791);
            int count = Mathf.RoundToInt(chunkSize * chunkSize * (lod == 0 ? lod0Density : lod1Density) * DensityScale);
            float hMin = lod == 0 ? 0.18f : 0.3f, hMax = lod == 0 ? 0.42f : 0.55f, width = lod == 0 ? 0.14f : 0.32f;
            Vector3 origin = new Vector3(x0 + chunkSize * 0.5f, 0f, z0 + chunkSize * 0.5f);
            var verts = new List<Vector3>(count * 8);
            var cols = new List<Color32>(count * 8);
            var norms = new List<Vector3>(count * 8);
            var tris = new List<int>(count * 12);
            for (int i = 0; i < count; i++)
            {
                float x = x0 + (float)rng.NextDouble() * chunkSize, z = z0 + (float)rng.NextDouble() * chunkSize;
                float h = Mathf.Lerp(hMin, hMax, (float)rng.NextDouble());
                float yaw = (float)rng.NextDouble() * Mathf.PI;
                Color32 col = Greens[rng.Next(Greens.Length)];
                if (Excluded(x, z)) continue;
                // il raggio parte sotto le chiome degli alberi; solo sull'erba (niente su strada, ghiaia, marciapiede, chiesa)
                if (!Physics.Raycast(new Vector3(x, GroundHeight.At(x, z) + 1.35f, z), Vector3.down, out RaycastHit hit, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                var surf = hit.collider.GetComponentInParent<FootstepSurface>();
                if (surf == null || surf.surface != Surface.Grass) continue;
                Vector3 basePos = hit.point - origin;
                // qua e là un fiore: lo stelo e la corolla (due rettangoli incrociati in cima, col centro più scuro)
                if (rng.NextDouble() < (lod == 0 ? 0.035 : 0.02))
                {
                    Color32 petal = Flowers[rng.Next(Flowers.Length)];
                    float fh = lod == 0 ? Mathf.Lerp(0.22f, 0.42f, (float)rng.NextDouble()) : 0.5f;
                    float head = lod == 0 ? 0.065f : 0.16f;
                    AddQuad(verts, cols, norms, tris, basePos, yaw, 0.012f, 0.01f, 0f, fh, new Color32(58, 96, 38, 0), new Color32(70, 115, 46, 230));
                    var heart = new Color32((byte)(petal.r * 0.75f), (byte)(petal.g * 0.65f), (byte)(petal.b * 0.4f), 255);
                    for (int q = 0; q < 2; q++)
                        AddQuad(verts, cols, norms, tris, basePos, yaw + q * Mathf.PI * 0.5f, head * 0.5f, head, fh - head * 0.3f, fh + head * 0.55f, heart, petal);
                    continue;
                }
                for (int q = 0; q < 2; q++)
                {
                    float a = yaw + q * Mathf.PI * 0.5f;
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (width * 0.5f);
                    int s = verts.Count;
                    verts.Add(basePos - side);
                    verts.Add(basePos - side * 0.6f + Vector3.up * h);
                    verts.Add(basePos + side * 0.6f + Vector3.up * h);
                    verts.Add(basePos + side);
                    Color32 bottom = new Color32((byte)(col.r * 0.7f), (byte)(col.g * 0.7f), (byte)(col.b * 0.7f), 0);
                    Color32 top = new Color32(col.r, col.g, col.b, 255);
                    cols.Add(bottom); cols.Add(top); cols.Add(top); cols.Add(bottom);
                    for (int k = 0; k < 4; k++) norms.Add(Vector3.up);
                    tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                    tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
                }
            }
            if (verts.Count == 0) return; // il blocco resta "fatto" (vuoto): non si riprova a ogni fotogramma
            var mesh = new Mesh { name = "Erba (blocco)" };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var b = mesh.bounds;
            b.Expand(new Vector3(1f, 0.5f, 1f));
            mesh.bounds = b;
            var go = new GameObject("Erba (blocco " + key.x + "," + key.y + ", LOD " + lod + ")");
            go.transform.SetParent(transform, false);
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ch.go = go;
            ch.mesh = mesh;
        }

        void OnDestroy()
        {
            foreach (var ch in chunks.Values) if (ch.mesh != null) Destroy(ch.mesh);
        }
    }
}
