using System.Collections.Generic;
using FantaLandia.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Mesh fatte dal codice per il capitolo 1, a facce piatte (low poly, come il resto):
    /// i sassi da calciare (icosaedri suddivisi e deformati, ognuno diverso) e la catena di montagne a U
    /// attorno alla valle della chiesa (un rilievo a creste, con boschi in basso, roccia e neve in cima).
    /// Le mesh sono salvate in Messa/Generated.
    /// </summary>
    public static class MessaTerrain
    {
        const string Folder = "Assets/_Project/Messa/Generated";

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            EditorAssetUtil.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Aggiunge un triangolo a facce piatte, girato verso l'esterno (lontano da 'inside').</summary>
        static void Tri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var t = b; b = c; c = t; }
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        // ------------------------------------------------------------------ sassi

        public const int RockVariants = 8;

        /// <summary>
        /// Un sasso (largo circa 1, da scalare): icosaedro suddiviso una volta, ogni vertice spostato a caso, schiacciato
        /// e con il fondo un po' piatto, facce piatte. Ogni variante è diversa.
        /// </summary>
        public static Mesh Rock(int variant)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                        3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            // una suddivisione: ogni triangolo in quattro (i punti a metà lato condivisi)
            var mid = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (mid.TryGetValue(key, out int m)) return m;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                mid[key] = v.Count - 1;
                return v.Count - 1;
            }
            var faces = new List<int>();
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                faces.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            // la forma: raggio a caso per vertice, qualche spigolo, schiacciato, fondo piatto
            var rng = new System.Random(variant * 977 + 5);
            float sx = 0.42f + (float)rng.NextDouble() * 0.14f, sy = 0.26f + (float)rng.NextDouble() * 0.12f, sz = 0.34f + (float)rng.NextDouble() * 0.14f;
            Vector3 cut = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() * 0.6f, (float)rng.NextDouble() - 0.5f).normalized;
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 d = v[i];
                float r = 1f + ((float)rng.NextDouble() - 0.5f) * 0.38f
                          + (Mathf.PerlinNoise(d.x * 1.7f + variant * 3.1f, d.z * 1.7f + d.y) - 0.5f) * 0.3f;
                Vector3 p = new Vector3(d.x * sx, d.y * sy, d.z * sz) * r;
                p.y = Mathf.Max(p.y, -sy * 0.55f);                                  // il fondo appoggiato
                if (Vector3.Dot(d, cut) > 0.7f) p -= cut * (Vector3.Dot(d, cut) - 0.7f) * 0.25f; // una faccia spaccata
                v[i] = p;
            }
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < faces.Count; i += 3)
            {
                Vector3 a = v[faces[i]], b = v[faces[i + 1]], c = v[faces[i + 2]];
                Tri(verts, tris, a, b, c, (a + b + c) / 3f);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMesh(mesh, "Sasso " + (variant + 1));
        }

        // ------------------------------------------------------------------ montagne

        // la linea della catena: due bracci (z = ±R, verso ovest) uniti da un semicerchio a est (centro cx)
        const float URadius = 1150f, UCenterX = 700f;

        static float Ridge(float x, float z)
        {
            float n = Mathf.PerlinNoise(x, z);
            n = 1f - Mathf.Abs(n * 2f - 1f);
            return n * n;
        }

        /// <summary>L'altezza della catena in (x, z): 0 nella valle, creste a 400-750 m, un passo dove i bracci incrociano la strada.</summary>
        public static float Height(float x, float z)
        {
            float s, along;
            if (x <= UCenterX) { s = Mathf.Abs(z) - URadius; along = (UCenterX - x) + (z > 0f ? 0f : 9000f); }
            else
            {
                float rr = Mathf.Sqrt((x - UCenterX) * (x - UCenterX) + z * z);
                s = rr - URadius;
                along = Mathf.Atan2(z, x - UCenterX) * URadius + 5000f;
            }
            s += (Mathf.PerlinNoise(along * 0.004f, 1.3f) - 0.5f) * 260f;            // la cresta non è dritta
            float amp = 380f + 300f * Mathf.PerlinNoise(along * 0.0025f, 3.7f);
            float width = 300f + 160f * Mathf.PerlinNoise(along * 0.003f, 9.1f);
            float q = s / width;
            float prof = Mathf.Exp(-q * q);
            if (prof < 0.003f) return 0f;
            float detail = Ridge(x * 0.0028f + 0.5f, z * 0.0028f + 0.5f) * 0.55f
                         + Ridge(x * 0.0061f + 17f, z * 0.0061f + 5f) * 0.3f
                         + Ridge(x * 0.013f + 31f, z * 0.013f + 11f) * 0.15f;
            float h = amp * prof * (0.3f + 0.95f * detail);
            if (Mathf.Abs(z) > 500f) h *= 1f - 0.97f * Mathf.Exp(-(x / 150f) * (x / 150f)); // il passo della strada
            return h;
        }

        /// <summary>
        /// La catena di montagne a U attorno alla valle (aperta a ovest, verso la pianura): una sola mesh a facce
        /// piatte con tre materiali: bosco in basso, roccia sui pendii ripidi e in alto, neve sulle cime.
        /// </summary>
        public static GameObject Mountains(Transform parent, Material forest, Material rock, Material snow)
        {
            const float cell = 30f, x0 = -2700f, x1 = 2300f, z0 = -2100f, z1 = 2100f;
            int nx = Mathf.RoundToInt((x1 - x0) / cell), nz = Mathf.RoundToInt((z1 - z0) / cell);
            var h = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                    h[i, j] = Height(x0 + i * cell, z0 + j * cell);

            var verts = new List<Vector3>();
            var sub = new[] { new List<int>(), new List<int>(), new List<int>() };
            Vector3 P(int i, int j) => new Vector3(x0 + i * cell, h[i, j] - 1.5f, z0 + j * cell);
            void Add(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.y < 0f) n = -n;
                n.Normalize();
                Vector3 ctr = (a + b + c) / 3f;
                float snowLine = 330f + 110f * Mathf.PerlinNoise(ctr.x * 0.003f, ctr.z * 0.003f);
                float treeLine = 70f + 90f * Mathf.PerlinNoise(ctr.x * 0.005f + 7f, ctr.z * 0.005f);
                int k = ctr.y > snowLine && n.y > 0.5f ? 2 : ctr.y > treeLine || n.y < 0.62f ? 1 : 0;
                Tri(verts, sub[k], a, b, c, Vector3.up);
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float m = Mathf.Max(Mathf.Max(h[i, j], h[i + 1, j]), Mathf.Max(h[i, j + 1], h[i + 1, j + 1]));
                    if (m < 2f) continue;                                             // valle: niente
                    Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1);
                    if (((i + j) & 1) == 0) { Add(a, b, c); Add(a, c, d); }        // diagonali alternate: meno righe dritte
                    else { Add(a, b, d); Add(b, c, d); }
                }

            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 3;
            for (int k = 0; k < 3; k++) mesh.SetTriangles(sub[k], k);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, "Montagne a U");

            var go = new GameObject("Catena di montagne a U");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { forest, rock, snow };
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}
