using System.Collections.Generic;
using FantaLandia.EditorTools;
using FantaLandia.Horror.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Una berlina squadrata anni '70-'80 fatta dal codice, a poligoni morbidi (non a cubetti): la carrozzeria è il
    /// profilo laterale (coi passaruota) estruso per la larghezza con gli spigoli smussati; sopra l'abitacolo più
    /// stretto (montanti) con parabrezza, lunotto e finestrini scuri; paraurti cromati, mascherina a listelli, fari
    /// rettangolari, frecce, fanali, targhe, linee delle portiere, maniglie, specchietti, modanatura; ruote con la gomma
    /// arrotondata, il cerchio e il copriruota. Il muso guarda +X, il perno è a terra al centro.
    /// Menu: FantaLandia Messa > Crea scena di prova: la macchina.
    /// </summary>
    public static class CarBuilder
    {
        const string Gen = "Assets/_Project/Messa/Generated/Auto";
        const string ScenePath = "Assets/_Project/Messa/Scenes/Prova macchina.unity";

        [MenuItem("FantaLandia Messa/Crea scena di prova: la macchina")]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            EditorAssetUtil.EnsureFolder(Gen);

            var sun = new GameObject("Sole").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            RenderSettings.sun = sun;
            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Messa/Generated/Cielo del mattino.mat");
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            DynamicGI.UpdateEnvironment();

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Piazzale";
            floor.transform.localScale = Vector3.one * 6f;
            floor.GetComponent<MeshRenderer>().sharedMaterial = HouseKit.MT("Prova macchina asfalto", "#4a4a4e", ProceduralTextures.Kind.Asphalt, 3f, 0.2f, 0.1f);

            // le tre macchine: gialla sulla pedana che gira, bianca e azzurra ferme
            var yellow = Place(Sedan("Berlina gialla", new Color(0.93f, 0.68f, 0.08f)), new Vector3(0f, 0f, 0f), 30f);
            yellow.AddComponent<Turntable>();
            Place(Sedan("Berlina bianca", new Color(0.9f, 0.88f, 0.82f)), new Vector3(-1.2f, 0f, 4.2f), 200f);
            Place(Sedan("Berlina azzurra", new Color(0.45f, 0.62f, 0.78f)), new Vector3(3.6f, 0f, 3.4f), 160f);

            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.gameObject.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(5.2f, 2.2f, -5f);
            cam.transform.LookAt(new Vector3(0.4f, 0.6f, 1f));
            cam.fieldOfView = 38f;
            HorrorVisuals.SetupCamera(cam);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.3f);
            var vol = new GameObject("Post-processing").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            System.IO.Directory.CreateDirectory("Assets/_Project/Messa/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[FantaLandia Messa] Scena di prova della macchina: " + ScenePath);
        }

        static GameObject Place(GameObject prefab, Vector3 at, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }

        // ------------------------------------------------------------------ materiali

        static Material Paint(Color c)
        {
            var m = EditorAssetUtil.Mat("Auto vernice " + ColorUtility.ToHtmlStringRGB(c), c, 0.78f);
            return m;
        }

        static Material Mat(string name, Color c, float smooth, float metal = 0f)
        {
            var m = EditorAssetUtil.Mat("Auto " + name, c, smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ geometria

        /// <summary>Una mesh in costruzione: vertici, normali, triangoli (girati verso la normale data).</summary>
        class MB
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<int> t = new List<int>();

            public int Vert(Vector3 p, Vector3 normal) { v.Add(p); n.Add(normal.normalized); return v.Count - 1; }

            public void Tri(int a, int b, int c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), outward) < 0f) { int x = b; b = c; c = x; }
                t.Add(a); t.Add(b); t.Add(c);
            }

            public void Quad(int a, int b, int c, int d, Vector3 outward) { Tri(a, b, c, outward); Tri(a, c, d, outward); }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return MessaTerrain.SaveMesh(m, "Auto " + name);
            }
        }

        static float Area(List<Vector2> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++) { var q = p[i]; var r = p[(i + 1) % p.Count]; a += q.x * r.y - r.x * q.y; }
            return a * 0.5f;
        }

        /// <summary>Il poligono spostato verso l'interno di 'd' (per lo smusso), con i vertici lungo la bisettrice.</summary>
        static List<Vector2> Inset(List<Vector2> p, float d)
        {
            var res = new List<Vector2>();
            int count = p.Count;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = p[(i - 1 + count) % count], b = p[i], c = p[(i + 1) % count];
                Vector2 e1 = (b - a).normalized, e2 = (c - b).normalized;
                Vector2 n1 = new Vector2(-e1.y, e1.x), n2 = new Vector2(-e2.y, e2.x);   // a sinistra = dentro (antiorario)
                Vector2 bis = (n1 + n2);
                if (bis.sqrMagnitude < 1e-6f) bis = n1;
                bis.Normalize();
                float k = Mathf.Clamp(1f / Mathf.Max(0.35f, Vector2.Dot(bis, n1)), 1f, 2.5f);
                res.Add(b + bis * d * k);
            }
            return res;
        }

        /// <summary>Triangolazione "a orecchie" di un poligono semplice antiorario (anche concavo): indici nel poligono.</summary>
        static List<int> Triangulate(List<Vector2> p)
        {
            var idx = new List<int>();
            for (int i = 0; i < p.Count; i++) idx.Add(i);
            var res = new List<int>();
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool clipped = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int ia = idx[(k - 1 + idx.Count) % idx.Count], ib = idx[k], ic = idx[(k + 1) % idx.Count];
                    Vector2 a = p[ia], b = p[ib], c = p[ic];
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (Mathf.Abs(cross) <= 1e-8f) { idx.RemoveAt(k); clipped = true; break; }   // tre punti in fila: quello in mezzo non serve
                    if (cross < 0f) continue;   // concavo
                    bool inside = false;
                    foreach (int j in idx)
                    {
                        if (j == ia || j == ib || j == ic) continue;
                        if (InTri(p[j], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    res.Add(ia); res.Add(ib); res.Add(ic);
                    idx.RemoveAt(k);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>
        /// Estrude un profilo (nel piano X-Y, antiorario) per la larghezza 'width' lungo Z, centrato, con gli spigoli
        /// smussati di 'bevel': le due facce piatte di lato, lo smusso, e la fascia attorno con le normali morbide (gli
        /// angoli più vivi di 'hardAngle' restano netti).
        /// </summary>
        static void Extrude(MB mb, List<Vector2> prof, float width, float bevel, float hardAngle = 38f, float zOffset = 0f)
        {
            if (Area(prof) < 0f) prof.Reverse();
            int count = prof.Count;
            var inner = Inset(prof, bevel);
            float zf = width * 0.5f - bevel, zc = width * 0.5f;
            // normali del profilo per segmento (verso fuori) e per vertice (morbide se l'angolo è piccolo)
            var segN = new Vector2[count];
            for (int i = 0; i < count; i++) { Vector2 e = (prof[(i + 1) % count] - prof[i]).normalized; segN[i] = new Vector2(e.y, -e.x); }
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                // la fascia e lo smusso del segmento i → j
                Vector2 na = segN[i], nb = segN[i];
                Vector2 prevN = segN[(i - 1 + count) % count], nextN = segN[j];
                if (Vector2.Angle(prevN, segN[i]) < hardAngle) na = (prevN + segN[i]).normalized;
                if (Vector2.Angle(segN[i], nextN) < hardAngle) nb = (segN[i] + nextN).normalized;
                Vector3 A = prof[i], B = prof[j], Ai = inner[i], Bi = inner[j];
                Vector3 nA = new Vector3(na.x, na.y, 0f), nB = new Vector3(nb.x, nb.y, 0f), mid = new Vector3(segN[i].x, segN[i].y, 0f);
                int a0 = mb.Vert(new Vector3(A.x, A.y, -zf + zOffset), nA), b0 = mb.Vert(new Vector3(B.x, B.y, -zf + zOffset), nB);
                int a1 = mb.Vert(new Vector3(A.x, A.y, zf + zOffset), nA), b1 = mb.Vert(new Vector3(B.x, B.y, zf + zOffset), nB);
                mb.Quad(a0, b0, b1, a1, mid);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 sideN = new Vector3(0f, 0f, side);
                    int c0 = mb.Vert(new Vector3(A.x, A.y, side * zf + zOffset), nA * 0.75f + sideN * 0.35f);
                    int d0 = mb.Vert(new Vector3(B.x, B.y, side * zf + zOffset), nB * 0.75f + sideN * 0.35f);
                    int c1 = mb.Vert(new Vector3(Ai.x, Ai.y, side * zc + zOffset), nA * 0.3f + sideN * 0.95f);
                    int d1 = mb.Vert(new Vector3(Bi.x, Bi.y, side * zc + zOffset), nB * 0.3f + sideN * 0.95f);
                    mb.Quad(c0, d0, d1, c1, mid * 0.6f + sideN * 0.8f);
                }
            }
            // le facce di lato
            var tris = Triangulate(inner);
            foreach (int side in new[] { -1, 1 })
            {
                var sideN = new Vector3(0f, 0f, side);
                int baseIdx = mb.v.Count;
                foreach (var q in inner) mb.Vert(new Vector3(q.x, q.y, side * zc + zOffset), sideN);
                for (int k = 0; k < tris.Count; k += 3) mb.Tri(baseIdx + tris[k], baseIdx + tris[k + 1], baseIdx + tris[k + 2], sideN);
            }
        }

        /// <summary>Una scatola con gli spigoli smussati (per paraurti, fari, mascherina...): centro e misure.</summary>
        static void RoundBox(MB mb, Vector3 c, Vector3 size, float bevel)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, b = Mathf.Min(bevel, Mathf.Min(hx, hy) * 0.8f);
            var prof = new List<Vector2>
            {
                new Vector2(c.x - hx + b, c.y - hy), new Vector2(c.x + hx - b, c.y - hy), new Vector2(c.x + hx, c.y - hy + b), new Vector2(c.x + hx, c.y + hy - b),
                new Vector2(c.x + hx - b, c.y + hy), new Vector2(c.x - hx + b, c.y + hy), new Vector2(c.x - hx, c.y + hy - b), new Vector2(c.x - hx, c.y - hy + b),
            };
            Extrude(mb, prof, size.z, Mathf.Min(bevel, size.z * 0.3f), 50f, c.z);
        }

        /// <summary>Un poligono piatto (finestrino, linea della portiera) sul piano z, visto da 'side'.</summary>
        static void Flat(MB mb, List<Vector2> poly, float z, int side)
        {
            if (Area(poly) < 0f) poly.Reverse();
            var tris = Triangulate(poly);
            var nrm = new Vector3(0f, 0f, side);
            int baseIdx = mb.v.Count;
            foreach (var q in poly) mb.Vert(new Vector3(q.x, q.y, z), nrm);
            for (int k = 0; k < tris.Count; k += 3) mb.Tri(baseIdx + tris[k], baseIdx + tris[k + 1], baseIdx + tris[k + 2], nrm);
        }

        /// <summary>Un solido di rotazione attorno all'asse Z (le ruote): profilo (raggio, profondità), 'seg' spicchi.</summary>
        static void Lathe(MB mb, Vector3 center, List<Vector2> prof, int seg)
        {
            int baseIdx = mb.v.Count;
            int count = prof.Count;
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int i = 0; i < count; i++)
                {
                    // normale dal profilo: perpendicolare al tratto (media dei due vicini)
                    Vector2 prev = prof[Mathf.Max(0, i - 1)], next = prof[Mathf.Min(count - 1, i + 1)];
                    Vector2 tng = (next - prev).normalized;
                    Vector2 n2 = new Vector2(tng.y, -tng.x);   // (radiale, assiale)
                    var nrm = dir * n2.x + new Vector3(0f, 0f, n2.y);
                    mb.Vert(center + dir * prof[i].x + new Vector3(0f, 0f, prof[i].y), nrm);
                }
            }
            for (int s = 0; s < seg; s++)
                for (int i = 0; i < count - 1; i++)
                {
                    int a = baseIdx + s * count + i, b = a + 1, c = a + count + 1, d = a + count;
                    Vector3 outN = mb.n[a] + mb.n[c];
                    mb.Quad(a, b, c, d, outN);
                }
        }

        static void Arc(List<Vector2> p, Vector2 c, float r, float fromDeg, float toDeg, int steps)
        {
            for (int k = 0; k <= steps; k++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, k / (float)steps) * Mathf.Deg2Rad;
                p.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
        }

        // ------------------------------------------------------------------ la berlina

        public static GameObject Sedan(string name, Color paintColor)
        {
            const float W = 1.66f, Wc = 1.46f, WheelR = 0.3f, ArchR = 0.37f, WheelY = 0.3f;
            float rearX = -1.25f, frontX = 1.22f;

            // --- carrozzeria: profilo di lato con i passaruota
            var body = new List<Vector2> { new Vector2(-2.1f, 0.3f) };
            body.Add(new Vector2(rearX - ArchR, 0.3f));
            Arc(body, new Vector2(rearX, WheelY), ArchR, 180f, 0f, 12);
            body.Add(new Vector2(frontX - ArchR, 0.3f));
            Arc(body, new Vector2(frontX, WheelY), ArchR, 180f, 0f, 12);
            body.AddRange(new[]
            {
                new Vector2(2.08f, 0.3f), new Vector2(2.17f, 0.4f), new Vector2(2.18f, 0.7f), new Vector2(2.12f, 0.79f), new Vector2(1.6f, 0.83f),
                new Vector2(0.72f, 0.86f), new Vector2(-1.25f, 0.86f), new Vector2(-1.65f, 0.85f), new Vector2(-2.07f, 0.82f), new Vector2(-2.15f, 0.75f), new Vector2(-2.16f, 0.4f),
            });
            // togli i punti doppi dove l'arco tocca la linea di sotto
            for (int i = body.Count - 1; i > 0; i--) if ((body[i] - body[i - 1]).sqrMagnitude < 1e-6f) body.RemoveAt(i);
            var bodyMB = new MB();
            Extrude(bodyMB, body, W, 0.06f);
            // --- abitacolo (più stretto): parabrezza, tetto, lunotto
            var cabin = new List<Vector2> { new Vector2(0.74f, 0.85f), new Vector2(0.06f, 1.33f), new Vector2(-0.93f, 1.35f), new Vector2(-1.38f, 0.87f), new Vector2(-1.38f, 0.85f) };
            Extrude(bodyMB, cabin, Wc, 0.07f, 25f);

            // --- vetri
            var glassMB = new MB();
            Vector3 GlassQuad(Vector2 a, Vector2 b, float halfW)
            {
                Vector2 e = (b - a).normalized;
                Vector3 nrm = new Vector3(e.y, -e.x, 0f);
                if (nrm.y < 0f) nrm = -nrm;
                Vector3 off = nrm * 0.006f;
                int i0 = glassMB.Vert(new Vector3(a.x, a.y, -halfW) + off, nrm), i1 = glassMB.Vert(new Vector3(b.x, b.y, -halfW) + off, nrm);
                int i2 = glassMB.Vert(new Vector3(b.x, b.y, halfW) + off, nrm), i3 = glassMB.Vert(new Vector3(a.x, a.y, halfW) + off, nrm);
                glassMB.Quad(i0, i1, i2, i3, nrm);
                return nrm;
            }
            GlassQuad(new Vector2(0.68f, 0.9f), new Vector2(0.1f, 1.3f), 0.63f);     // parabrezza
            GlassQuad(new Vector2(-0.96f, 1.31f), new Vector2(-1.33f, 0.91f), 0.61f); // lunotto
            foreach (int side in new[] { -1, 1 })
            {
                float z = side * (Wc * 0.5f + 0.004f);
                Flat(glassMB, new List<Vector2> { new Vector2(0.6f, 0.92f), new Vector2(0.07f, 1.28f), new Vector2(-0.36f, 1.29f), new Vector2(-0.36f, 0.92f) }, z, side);
                Flat(glassMB, new List<Vector2> { new Vector2(-0.46f, 0.92f), new Vector2(-0.46f, 1.29f), new Vector2(-0.9f, 1.3f), new Vector2(-1.26f, 0.93f) }, z, side);
            }

            // --- cromature: paraurti, cornici dei fari, listelli della mascherina, maniglie, modanatura, cerchi
            var chromeMB = new MB();
            RoundBox(chromeMB, new Vector3(2.22f, 0.42f, 0f), new Vector3(0.12f, 0.15f, 1.74f), 0.04f);
            RoundBox(chromeMB, new Vector3(-2.2f, 0.42f, 0f), new Vector3(0.12f, 0.15f, 1.74f), 0.04f);
            foreach (int side in new[] { -1, 1 })
            {
                RoundBox(chromeMB, new Vector3(2.15f, 0.42f, side * 0.84f), new Vector3(0.2f, 0.14f, 0.1f), 0.04f);        // angoli del paraurti
                RoundBox(chromeMB, new Vector3(-2.13f, 0.42f, side * 0.84f), new Vector3(0.2f, 0.14f, 0.1f), 0.04f);
                RoundBox(chromeMB, new Vector3(2.185f, 0.6f, side * 0.6f), new Vector3(0.03f, 0.17f, 0.34f), 0.012f);     // cornice del faro
                RoundBox(chromeMB, new Vector3(0.05f, 0.76f, side * (W * 0.5f + 0.01f)), new Vector3(0.17f, 0.03f, 0.035f), 0.01f); // maniglie
                RoundBox(chromeMB, new Vector3(-0.82f, 0.76f, side * (W * 0.5f + 0.01f)), new Vector3(0.17f, 0.03f, 0.035f), 0.01f);
                RoundBox(chromeMB, new Vector3(-0.05f, 0.62f, side * (W * 0.5f + 0.008f)), new Vector3(3.6f, 0.028f, 0.03f), 0.01f);  // modanatura
                RoundBox(chromeMB, new Vector3(0.56f, 0.9f, side * (W * 0.5f + 0.02f)), new Vector3(0.05f, 0.03f, 0.06f), 0.01f);    // braccio dello specchietto
                RoundBox(chromeMB, new Vector3(0.56f, 0.93f, side * (W * 0.5f + 0.07f)), new Vector3(0.07f, 0.08f, 0.11f), 0.02f);   // specchietto
            }
            for (int k = 0; k < 4; k++) RoundBox(chromeMB, new Vector3(2.19f, 0.53f + k * 0.04f, 0f), new Vector3(0.02f, 0.012f, 0.78f), 0.005f);
            for (int k = -1; k <= 1; k += 2) RoundBox(chromeMB, new Vector3(2.19f, 0.6f, k * 0.395f), new Vector3(0.02f, 0.17f, 0.015f), 0.005f);

            // --- parti scure: mascherina, linee delle portiere, passaruota, gomme
            var darkMB = new MB();
            RoundBox(darkMB, new Vector3(2.178f, 0.6f, 0f), new Vector3(0.02f, 0.16f, 0.8f), 0.01f);
            foreach (int side in new[] { -1, 1 })
            {
                float z = side * (W * 0.5f + 0.0015f);
                foreach (float x in new[] { 0.64f, -0.4f, -1.32f })
                    Flat(darkMB, new List<Vector2> { new Vector2(x - 0.004f, 0.36f), new Vector2(x + 0.004f, 0.36f), new Vector2(x + 0.004f, 0.85f), new Vector2(x - 0.004f, 0.85f) }, z, side);
            }
            foreach (float x in new[] { rearX, frontX }) RoundBox(darkMB, new Vector3(x, 0.47f, 0f), new Vector3(0.78f, 0.42f, 1.2f), 0.02f);   // il fondo scuro del passaruota (dentro la gomma)

            var tyreMB = new MB();
            var rimMB = new MB();
            var tyreProf = new List<Vector2>();
            // la gomma: dal fianco interno alla spalla, il battistrada, la spalla e il fianco esterno (arrotondata)
            tyreProf.Add(new Vector2(0.19f, -0.1f)); tyreProf.Add(new Vector2(0.26f, -0.105f));
            Arc(tyreProf, new Vector2(0.26f, -0.065f), 0.04f, -90f, 0f, 4);
            Arc(tyreProf, new Vector2(0.26f, 0.065f), 0.04f, 0f, 90f, 4);
            tyreProf.Add(new Vector2(0.19f, 0.1f));
            // il cerchio: dal bordo verso il centro (così la faccia guarda fuori), con il copriruota bombato in mezzo
            var rimProf = new List<Vector2> { new Vector2(0.195f, 0.06f), new Vector2(0.195f, 0.1f), new Vector2(0.18f, 0.095f), new Vector2(0.15f, 0.09f),
                                              new Vector2(0.13f, 0.098f), new Vector2(0.1f, 0.108f), new Vector2(0.06f, 0.115f), new Vector2(0f, 0.117f) };
            foreach (float x in new[] { rearX, frontX })
                foreach (int side in new[] { -1, 1 })
                {
                    var c = new Vector3(x, WheelY, side * 0.72f);
                    if (side < 0)
                    {
                        // il lato sinistro: lo stesso profilo specchiato (il copriruota guarda fuori)
                        var tp = new List<Vector2>(); foreach (var q in tyreProf) tp.Add(new Vector2(q.x, -q.y)); tp.Reverse();
                        var rp = new List<Vector2>(); foreach (var q in rimProf) rp.Add(new Vector2(q.x, -q.y)); rp.Reverse();
                        Lathe(tyreMB, c, tp, 28);
                        Lathe(rimMB, c, rp, 28);
                    }
                    else { Lathe(tyreMB, c, tyreProf, 28); Lathe(rimMB, c, rimProf, 28); }
                }

            // --- luci: fari (lente chiara), frecce, fanali dietro, targhe
            var lightMB = new MB(); var amberMB = new MB(); var redMB = new MB(); var plateMB = new MB();
            foreach (int side in new[] { -1, 1 })
            {
                RoundBox(lightMB, new Vector3(2.19f, 0.6f, side * 0.6f), new Vector3(0.02f, 0.13f, 0.3f), 0.01f);
                RoundBox(amberMB, new Vector3(2.2f, 0.465f, side * 0.66f), new Vector3(0.03f, 0.05f, 0.16f), 0.01f);
                RoundBox(redMB, new Vector3(-2.165f, 0.64f, side * 0.58f), new Vector3(0.03f, 0.13f, 0.34f), 0.012f);
                RoundBox(amberMB, new Vector3(-2.17f, 0.64f, side * 0.8f), new Vector3(0.03f, 0.13f, 0.08f), 0.01f);
            }
            RoundBox(plateMB, new Vector3(2.29f, 0.42f, 0f), new Vector3(0.012f, 0.1f, 0.42f), 0.004f);
            RoundBox(plateMB, new Vector3(-2.165f, 0.56f, 0f), new Vector3(0.012f, 0.1f, 0.42f), 0.004f);

            // --- l'oggetto: una parte per materiale, il collider, il prefab
            var root = new GameObject(name);
            void Part(string pn, MB mb, Material m)
            {
                if (mb.v.Count == 0) return;
                var go = new GameObject(pn);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mb.Build(name + " " + pn);
                go.AddComponent<MeshRenderer>().sharedMaterial = m;
            }
            Part("carrozzeria", bodyMB, Paint(paintColor));
            Part("vetri", glassMB, Mat("vetro", new Color(0.1f, 0.16f, 0.18f), 0.93f));
            Part("cromature", chromeMB, Mat("cromo", new Color(0.86f, 0.87f, 0.88f), 0.88f, 1f));
            Part("parti scure", darkMB, Mat("plastica scura", new Color(0.05f, 0.05f, 0.055f), 0.25f));
            Part("gomme", tyreMB, Mat("gomma", new Color(0.07f, 0.07f, 0.07f), 0.18f));
            Part("cerchi", rimMB, Mat("cerchio", new Color(0.75f, 0.76f, 0.78f), 0.8f, 0.9f));
            Part("fari", lightMB, EditorAssetUtil.Emissive("Auto faro", new Color(0.95f, 0.95f, 0.88f), 0.4f));
            Part("frecce", amberMB, Mat("freccia", new Color(0.95f, 0.55f, 0.12f), 0.8f));
            Part("fanali", redMB, Mat("fanale", new Color(0.72f, 0.06f, 0.06f), 0.85f));
            Part("targhe", plateMB, Mat("targa", new Color(0.92f, 0.92f, 0.88f), 0.3f));
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(4.45f, 1.3f, 1.76f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Gen + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
