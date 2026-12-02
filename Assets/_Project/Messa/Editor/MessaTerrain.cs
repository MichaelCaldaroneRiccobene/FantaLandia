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

        public static Mesh SaveMesh(Mesh mesh, string name)
        {
            EditorAssetUtil.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                // (copio i dati a mano: con CopySerialized Unity a volte continua a mostrare la mesh vecchia)
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.vertices = mesh.vertices;
                if (mesh.normals.Length > 0) existing.normals = mesh.normals;
                if (mesh.tangents.Length > 0) existing.tangents = mesh.tangents;
                if (mesh.colors32.Length > 0) existing.colors32 = mesh.colors32;
                var uvs = new List<Vector4>();
                for (int ch = 0; ch < 4; ch++)
                {
                    uvs.Clear();
                    mesh.GetUVs(ch, uvs);
                    if (uvs.Count > 0) existing.SetUVs(ch, uvs);
                }
                existing.subMeshCount = mesh.subMeshCount;
                for (int s = 0; s < mesh.subMeshCount; s++) existing.SetIndices(mesh.GetIndices(s), mesh.GetTopology(s), s);
                existing.RecalculateBounds();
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

        // ------------------------------------------------------------------ il terreno ondulato

        /// <summary>
        /// Il terreno della valle (GroundHeight): una mesh a griglia su ±2600 m, con le righe fitte lungo la strada
        /// (il fosso) e davanti all'accesso al posteggio, senza il rettangolo piatto della chiesa (lì ci sono le lastre).
        /// Collisioni (ci si cammina sopra) e superficie "erba" (passi, erba, insetti).
        /// </summary>
        public static GameObject GroundMesh(Transform parent, Material grass)
        {
            const float E = GroundHeight.Extent, Cell = 20f;
            var xs = new SortedSet<float>();
            var zs = new SortedSet<float>();
            for (float v = -E; v <= E + 0.01f; v += Cell) { xs.Add(v); zs.Add(v); }
            for (float v = -14f; v <= 14f + 0.01f; v += 0.75f) xs.Add(Mathf.Round(v * 100f) / 100f);  // il fosso
            for (float v = 34f; v <= 74f + 0.01f; v += 2f) zs.Add(v);                                   // l'accesso al posteggio
            xs.Add(GroundHeight.FlatX0); xs.Add(GroundHeight.FlatX1); zs.Add(GroundHeight.FlatZ0); zs.Add(GroundHeight.FlatZ1);
            var X = new List<float>(xs);
            var Z = new List<float>(zs);
            int nx = X.Count, nz = Z.Count;
            var verts = new List<Vector3>(nx * nz);
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                    verts.Add(new Vector3(X[i], GroundHeight.At(X[i], Z[j]), Z[j]));
            var tris = new List<int>();
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    float cx = (X[i] + X[i + 1]) * 0.5f, cz = (Z[j] + Z[j + 1]) * 0.5f;
                    if (GroundHeight.InFlatRect(cx, cz)) continue;   // lì ci sono le lastre (e il buco dell'aula)
                    int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, "Terreno ondulato");

            var go = new GameObject("Terreno ondulato");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = grass;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<FantaLandia.Horror.World.FootstepSurface>().surface = FantaLandia.Horror.Audio.Surface.Grass;
            go.isStatic = true;
            return go;
        }

        /// <summary>Un rettangolo appoggiato sul terreno ondulato (un campo): griglia di 'step' metri, 'lift' sopra il terreno.</summary>
        public static Mesh Drape(float x0, float z0, float x1, float z1, float step, float lift)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / step)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step));
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz);
                    verts.Add(new Vector3(x, GroundHeight.At(x, z) + lift, z));
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                }
            var mesh = new Mesh { name = "Campo" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Aggiunge una scatola orientata (facce piatte) da 'a' a 'b' (asse lungo), larga w e alta h.</summary>
        static void Beam(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, float w, float h)
        {
            Vector3 f = b - a;
            float len = f.magnitude;
            if (len < 1e-4f) return;
            f /= len;
            Vector3 r = Vector3.Cross(Vector3.up, f);
            if (r.sqrMagnitude < 1e-4f) r = Vector3.right;
            r.Normalize();
            Vector3 u = Vector3.Cross(f, r);
            Vector3 c = (a + b) * 0.5f;
            Vector3 ex = r * (w * 0.5f), ey = u * (h * 0.5f), ez = f * (len * 0.5f);
            void Face(Vector3 normal, Vector3 du, Vector3 dv)
            {
                Vector3 o = c + normal;
                int s = v.Count;
                v.Add(o - du - dv); v.Add(o - du + dv); v.Add(o + du + dv); v.Add(o + du - dv);
                Vector3 nn = normal.normalized;
                for (int k = 0; k < 4; k++) n.Add(nn);
                // il lato davanti è quello con la normale verso chi guarda: ordine orario visto da fuori
                if (Vector3.Dot(Vector3.Cross(dv, du), nn) > 0f) { t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3); }
                else { t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s); t.Add(s + 3); t.Add(s + 2); }
            }
            Face(ex, ey, ez); Face(-ex, ey, ez); Face(ey, ex, ez); Face(-ey, ex, ez); Face(ez, ex, ey); Face(-ez, ex, ey);
        }

        /// <summary>
        /// Una staccionata di campagna (paletti ogni 3 m e due traverse) da 'a' a 'b' che segue il terreno; le aggiunge alla
        /// mesh passata (una mesh per tante staccionate).
        /// </summary>
        public static void Fence(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, System.Random rng)
        {
            Vector3 d = b - a;
            d.y = 0f;
            int posts = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 3f));
            Vector3 prevTop = Vector3.zero;
            float prevLean = 0f;
            for (int k = 0; k <= posts; k++)
            {
                Vector3 p = a + d * (k / (float)posts);
                p.y = GroundHeight.At(p.x, p.z);
                float lean = ((float)rng.NextDouble() - 0.5f) * 0.12f;                    // paletti un po' storti
                Vector3 top = p + new Vector3(lean, 1.1f, lean * 0.5f);
                Beam(v, n, t, p - Vector3.up * 0.1f, top, 0.11f, 0.11f);
                if (k > 0)
                    foreach (float hgt in new[] { 0.45f, 0.9f })
                    {
                        Vector3 r0 = Vector3.Lerp(prevTop - new Vector3(prevLean, 1.1f, prevLean * 0.5f), prevTop, hgt / 1.1f);
                        Vector3 r1 = Vector3.Lerp(p, top, hgt / 1.1f);
                        Beam(v, n, t, r0, r1, 0.05f, 0.09f);
                    }
                prevTop = top;
                prevLean = lean;
            }
        }

        public static GameObject MeshObject(Transform parent, string name, List<Vector3> v, List<Vector3> n, List<int> t, Material m)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        // ------------------------------------------------------------------ montagne

        // la linea della catena: due bracci (z = ±R, verso ovest) uniti da un semicerchio a est (centro cx)
        const float URadius = 2300f, UCenterX = 900f;

        static float Ridge(float x, float z)
        {
            float n = Mathf.PerlinNoise(x, z);
            return 1f - Mathf.Abs(n * 2f - 1f);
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
            s += (Mathf.PerlinNoise(along * 0.002f, 1.3f) - 0.5f) * 420f;            // la cresta non è dritta
            float amp = 650f + 450f * Mathf.PerlinNoise(along * 0.0013f, 3.7f);
            float width = 650f + 250f * Mathf.PerlinNoise(along * 0.0016f, 9.1f);
            float q = s / width;
            float prof = Mathf.Exp(-q * q);
            if (prof < 0.003f) return 0f;
            // dolci: rumore morbido a grande scala e creste larghe (niente punte sottili)
            float soft = Mathf.PerlinNoise(x * 0.0011f + 0.5f, z * 0.0011f + 0.5f) * 0.6f + Mathf.PerlinNoise(x * 0.0024f + 7f, z * 0.0024f + 3f) * 0.4f;
            float ridge = Ridge(x * 0.0016f + 17f, z * 0.0016f + 5f) * 0.7f + Ridge(x * 0.0035f + 31f, z * 0.0035f + 11f) * 0.3f;
            float h = amp * prof * (0.35f + 0.45f * soft + 0.35f * ridge);
            if (Mathf.Abs(z) > 900f) h *= 1f - 0.97f * Mathf.Exp(-(x / 320f) * (x / 320f)); // il passo della strada
            return h;
        }

        /// <summary>
        /// La catena di montagne a U attorno alla valle (aperta a ovest, verso la pianura): una sola mesh a facce
        /// piatte con tre materiali: bosco in basso, roccia sui pendii ripidi e in alto, neve sulle cime.
        /// </summary>
        public static GameObject Mountains(Transform parent, Material forest, Material rock, Material snow)
        {
            const float cell = 50f, x0 = -6500f, x1 = 4600f, z0 = -3900f, z1 = 3900f;
            int nx = Mathf.RoundToInt((x1 - x0) / cell), nz = Mathf.RoundToInt((z1 - z0) / cell);
            var h = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                    h[i, j] = Height(x0 + i * cell, z0 + j * cell);
            // due passate di media 3x3: pendii più morbidi, niente spigoli vivi
            for (int pass = 0; pass < 2; pass++)
            {
                var b = new float[nx + 1, nz + 1];
                for (int i = 0; i <= nx; i++)
                    for (int j = 0; j <= nz; j++)
                    {
                        float sum = 0f; int n = 0;
                        for (int di = -1; di <= 1; di++)
                            for (int dj = -1; dj <= 1; dj++)
                            {
                                int a = i + di, c = j + dj;
                                if (a < 0 || c < 0 || a > nx || c > nz) continue;
                                sum += h[a, c]; n++;
                            }
                        b[i, j] = sum / n;
                    }
                h = b;
            }

            var verts = new List<Vector3>();
            var sub = new[] { new List<int>(), new List<int>(), new List<int>() };
            Vector3 P(int i, int j) => new Vector3(x0 + i * cell, h[i, j] - 1.5f, z0 + j * cell);
            void Add(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.y < 0f) n = -n;
                n.Normalize();
                Vector3 ctr = (a + b + c) / 3f;
                float snowLine = 560f + 160f * Mathf.PerlinNoise(ctr.x * 0.0015f, ctr.z * 0.0015f);
                float treeLine = 160f + 140f * Mathf.PerlinNoise(ctr.x * 0.0025f + 7f, ctr.z * 0.0025f);
                int k = ctr.y > snowLine && n.y > 0.45f ? 2 : ctr.y > treeLine || n.y < 0.55f ? 1 : 0;
                Tri(verts, sub[k], a, b, c, Vector3.up);
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float m = Mathf.Max(Mathf.Max(h[i, j], h[i + 1, j]), Mathf.Max(h[i, j + 1], h[i + 1, j + 1]));
                    if (m < 3f) continue;                                             // valle: niente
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
