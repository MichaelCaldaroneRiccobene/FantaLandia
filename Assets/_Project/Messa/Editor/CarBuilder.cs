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

        /// <summary>
        /// Il vetro: trasparente, poco tinto, visibile dai due lati, e coi riflessi che seguono la trasparenza (con
        /// "preserve specular" di URP i riflessi del cielo restano pieni e il vetro di sbieco sembra bianco e opaco).
        /// </summary>
        static Material CarGlass()
        {
            var m = EditorAssetUtil.Glass("Auto vetro trasparente", new Color(0.42f, 0.52f, 0.55f), 0.16f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.72f);
            if (m.HasProperty("_BlendModePreserveSpecular")) m.SetFloat("_BlendModePreserveSpecular", 0f);
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            EditorUtility.SetDirty(m);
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
        static void Extrude(MB mb, List<Vector2> prof, float width, float bevel, float hardAngle = 38f, float zOffset = 0f, System.Func<Vector2, Vector2, bool> openTop = null)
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
                if (openTop == null || !openTop(prof[i], prof[j])) mb.Quad(a0, b0, b1, a1, mid);   // (aperto sopra l'abitacolo)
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

        /// <summary>Una scatola smussata ruotata ('rot') e messa al centro 'c'.</summary>
        static void OBox(MB mb, Vector3 c, Vector3 size, Quaternion rot, float bevel)
        {
            int start = mb.v.Count;
            RoundBox(mb, Vector3.zero, size, bevel);
            for (int i = start; i < mb.v.Count; i++) { mb.v[i] = rot * mb.v[i] + c; mb.n[i] = rot * mb.n[i]; }
        }

        /// <summary>Una trave da a a b, larga w e spessa h (montanti, cornici, piantone, leva del cambio).</summary>
        static void Beam(MB mb, Vector3 a, Vector3 b, float w, float h)
        {
            Vector3 d = b - a;
            var rot = Quaternion.LookRotation(d.normalized, Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up);
            // la scatola di RoundBox è lunga su X: la giro perché la lunghezza vada lungo la trave (Z della rotazione)
            OBox(mb, (a + b) * 0.5f, new Vector3(h, w, d.magnitude), rot, Mathf.Min(w, h) * 0.3f);
        }

        /// <summary>Un solido di rotazione come Lathe, ma con l'asse girato ('rot') e messo in 'c' (volante, strumenti).</summary>
        static void LatheAt(MB mb, Vector3 c, Quaternion rot, List<Vector2> prof, int seg)
        {
            int start = mb.v.Count;
            Lathe(mb, Vector3.zero, prof, seg);
            for (int i = start; i < mb.v.Count; i++) { mb.v[i] = rot * mb.v[i] + c; mb.n[i] = rot * mb.n[i]; }
        }

        /// <summary>
        /// Gli interni: moquette, pannelli delle portiere coi braccioli e le maniglie, cruscotto con la palpebra degli
        /// strumenti (due quadranti con le lancette), la radio, il cassetto, il volante a tre razze col piantone, i pedali,
        /// la leva del cambio, i sedili davanti (seduta, schienale, poggiatesta) e il divano dietro, la cappelliera,
        /// il cielo (rivestimento del tetto), le alette parasole e lo specchietto. Guida a sinistra (lato +Z).
        /// </summary>
        static void Interior(MB seat, MB trim, MB dash, MB carpet, MB head, MB gauge, MB chrome, float W, float Wc)
        {
            float zin = W * 0.5f - 0.08f;   // dove stanno i pannelli delle portiere
            var id = Quaternion.identity;
            // pavimento e tunnel
            OBox(carpet, new Vector3(-0.3f, 0.33f, 0f), new Vector3(2.1f, 0.06f, 2f * zin), id, 0.01f);
            OBox(carpet, new Vector3(-0.2f, 0.4f, 0f), new Vector3(1.7f, 0.1f, 0.22f), id, 0.03f);
            // pannelli delle portiere, braccioli, maniglie interne
            foreach (int side in new[] { -1, 1 })
            {
                OBox(trim, new Vector3(-0.32f, 0.6f, side * (zin + 0.015f)), new Vector3(2.1f, 0.5f, 0.03f), id, 0.008f);
                foreach (float x in new[] { 0.12f, -0.82f })
                {
                    OBox(trim, new Vector3(x, 0.66f, side * (zin - 0.03f)), new Vector3(0.42f, 0.05f, 0.07f), id, 0.015f);   // bracciolo
                    OBox(chrome, new Vector3(x + 0.18f, 0.76f, side * (zin - 0.005f)), new Vector3(0.08f, 0.02f, 0.015f), id, 0.005f); // maniglia
                    for (int k = 0; k < 4; k++) OBox(dash, new Vector3(x, 0.47f + k * 0.03f, side * (zin - 0.002f)), new Vector3(0.38f, 0.006f, 0.008f), id, 0.002f); // tasca
                }
            }
            // cruscotto: base, imbottitura sopra, palpebra degli strumenti, radio, cassetto, bocchette
            OBox(dash, new Vector3(0.6f, 0.68f, 0f), new Vector3(0.32f, 0.3f, 2f * zin), id, 0.03f);
            OBox(dash, new Vector3(0.56f, 0.83f, 0f), new Vector3(0.34f, 0.07f, 2f * zin), Quaternion.Euler(0f, 0f, -8f), 0.03f);
            OBox(dash, new Vector3(0.45f, 0.8f, 0.36f), new Vector3(0.12f, 0.14f, 0.42f), id, 0.03f);
            var faceRot = Quaternion.LookRotation(Vector3.left);   // i quadranti guardano chi guida (verso -X)
            foreach (float z in new[] { 0.27f, 0.45f })
            {
                LatheAt(gauge, new Vector3(0.387f, 0.79f, z), faceRot, new List<Vector2> { new Vector2(0.065f, 0f), new Vector2(0f, 0.002f) }, 20);
                LatheAt(chrome, new Vector3(0.388f, 0.79f, z), faceRot, new List<Vector2> { new Vector2(0.07f, -0.004f), new Vector2(0.078f, 0.004f), new Vector2(0.065f, 0.006f) }, 20);
                OBox(dash, new Vector3(0.383f, 0.805f, z + 0.01f), new Vector3(0.004f, 0.045f, 0.006f), Quaternion.Euler(25f, 0f, 0f), 0.001f); // lancetta
            }
            OBox(dash, new Vector3(0.43f, 0.66f, 0f), new Vector3(0.06f, 0.12f, 0.24f), id, 0.01f);              // console
            OBox(chrome, new Vector3(0.4f, 0.69f, 0f), new Vector3(0.012f, 0.05f, 0.18f), id, 0.004f);           // radio
            foreach (float z in new[] { -0.05f, 0.05f }) LatheAt(chrome, new Vector3(0.395f, 0.65f, z), faceRot, new List<Vector2> { new Vector2(0.015f, 0f), new Vector2(0.015f, 0.012f), new Vector2(0f, 0.014f) }, 12);
            OBox(dash, new Vector3(0.44f, 0.72f, -0.4f), new Vector3(0.01f, 0.11f, 0.34f), id, 0.004f);           // sportello del cassetto
            OBox(chrome, new Vector3(0.436f, 0.75f, -0.4f), new Vector3(0.008f, 0.012f, 0.06f), id, 0.003f);
            foreach (float z in new[] { -0.62f, 0.62f, -0.12f, 0.12f }) OBox(chrome, new Vector3(0.44f, 0.79f, z), new Vector3(0.01f, 0.05f, 0.09f), id, 0.006f); // bocchette
            // volante a tre razze, piantone, pedali, leva del cambio
            Vector3 wheelC = new Vector3(0.3f, 0.82f, 0.36f);
            var wheelRot = Quaternion.LookRotation(new Vector3(-0.92f, 0.38f, 0f).normalized);
            var ring = new List<Vector2>();
            for (int k = 0; k <= 16; k++) { float a = k / 16f * Mathf.PI * 2f; ring.Add(new Vector2(0.19f + Mathf.Cos(a) * 0.018f, Mathf.Sin(a) * 0.018f)); }
            LatheAt(dash, wheelC, wheelRot, ring, 32);
            LatheAt(chrome, wheelC, wheelRot, new List<Vector2> { new Vector2(0.05f, -0.02f), new Vector2(0.05f, 0.01f), new Vector2(0f, 0.025f) }, 16);  // il clacson
            foreach (float ang in new[] { 0f, 120f, 240f })
            {
                Vector3 dir = wheelRot * (Quaternion.Euler(0f, 0f, ang + 90f) * Vector3.right);
                Beam(dash, wheelC + dir * 0.04f, wheelC + dir * 0.18f, 0.03f, 0.012f);
            }
            Beam(dash, wheelC + wheelRot * Vector3.forward * 0.03f, new Vector3(0.5f, 0.72f, 0.36f), 0.05f, 0.05f);
            foreach (float z in new[] { 0.24f, 0.36f, 0.48f }) OBox(dash, new Vector3(0.58f, 0.42f, z), new Vector3(0.02f, 0.07f, 0.06f), Quaternion.Euler(0f, 0f, 25f), 0.006f);
            Beam(dash, new Vector3(0.18f, 0.44f, 0f), new Vector3(0.13f, 0.64f, 0f), 0.012f, 0.012f);
            LatheAt(dash, new Vector3(0.125f, 0.66f, 0f), Quaternion.LookRotation(Vector3.up), new List<Vector2> { new Vector2(0f, -0.022f), new Vector2(0.02f, -0.012f), new Vector2(0.022f, 0.008f), new Vector2(0f, 0.022f) }, 12);
            OBox(dash, new Vector3(0.18f, 0.45f, 0f), new Vector3(0.12f, 0.03f, 0.1f), id, 0.01f);               // cuffia della leva
            // sedili davanti: seduta, schienale inclinato con le cuciture, poggiatesta
            foreach (float z in new[] { 0.36f, -0.36f })
            {
                OBox(seat, new Vector3(-0.05f, 0.47f, z), new Vector3(0.5f, 0.12f, 0.52f), Quaternion.Euler(0f, 0f, 3f), 0.04f);
                var back = Quaternion.Euler(0f, 0f, 14f);
                OBox(seat, new Vector3(-0.33f, 0.78f, z), new Vector3(0.12f, 0.58f, 0.52f), back, 0.04f);
                for (int k = 0; k < 4; k++) OBox(trim, new Vector3(-0.275f + k * 0.011f, 0.64f + k * 0.11f, z), new Vector3(0.012f, 0.006f, 0.48f), back, 0.002f);
                OBox(seat, new Vector3(-0.42f, 1.12f, z), new Vector3(0.1f, 0.16f, 0.28f), back, 0.04f);
                Beam(chrome, new Vector3(-0.41f, 1.03f, z - 0.08f), new Vector3(-0.42f, 1.07f, z - 0.08f), 0.01f, 0.01f);
                Beam(chrome, new Vector3(-0.41f, 1.03f, z + 0.08f), new Vector3(-0.42f, 1.07f, z + 0.08f), 0.01f, 0.01f);
            }
            // le gobbe dei passaruota dietro, ai lati del divano (da fuori fanno da fondo scuro del passaruota)
            foreach (int side in new[] { -1, 1 }) OBox(carpet, new Vector3(-1.25f, 0.44f, side * 0.515f), new Vector3(0.78f, 0.36f, 0.17f), id, 0.03f);
            // il divano dietro e la cappelliera
            OBox(seat, new Vector3(-0.92f, 0.47f, 0f), new Vector3(0.5f, 0.14f, 0.84f), Quaternion.Euler(0f, 0f, 4f), 0.05f);   // (tra i passaruota)
            OBox(seat, new Vector3(-1.2f, 0.74f, 0f), new Vector3(0.14f, 0.5f, 2f * zin - 0.06f), Quaternion.Euler(0f, 0f, 18f), 0.05f);
            OBox(trim, new Vector3(-1.2f, 0.9f, 0f), new Vector3(0.14f, 0.025f, Wc - 0.1f), id, 0.008f);   // (dentro il lunotto)
            // il cielo, le alette parasole, lo specchietto
            OBox(head, new Vector3(-0.42f, 1.282f, 0f), new Vector3(1.0f, 0.02f, Wc - 0.08f), id, 0.008f);
            foreach (float z in new[] { 0.36f, -0.36f }) OBox(head, new Vector3(0.0f, 1.26f, z), new Vector3(0.16f, 0.012f, 0.36f), Quaternion.Euler(0f, 0f, -12f), 0.005f);
            OBox(dash, new Vector3(0.03f, 1.22f, 0f), new Vector3(0.02f, 0.06f, 0.2f), id, 0.008f);
            OBox(chrome, new Vector3(0.018f, 1.22f, 0f), new Vector3(0.004f, 0.045f, 0.18f), id, 0.002f);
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
            const float W = 1.66f, Wc = 1.52f, WheelR = 0.3f, ArchR = 0.37f, WheelY = 0.3f;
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
                new Vector2(0.72f, 0.86f), new Vector2(-1.36f, 0.86f), new Vector2(-1.65f, 0.85f), new Vector2(-2.07f, 0.82f), new Vector2(-2.15f, 0.75f), new Vector2(-2.16f, 0.4f),
            });
            // togli i punti doppi dove l'arco tocca la linea di sotto
            for (int i = body.Count - 1; i > 0; i--) if ((body[i] - body[i - 1]).sqrMagnitude < 1e-6f) body.RemoveAt(i);
            var bodyMB = new MB();
            // la carrozzeria è aperta sopra l'abitacolo (tra il parabrezza e il lunotto): dentro si vedono gli interni
            Extrude(bodyMB, body, W, 0.06f, 38f, 0f, (a, b) => a.y > 0.855f && b.y > 0.855f && a.x <= 0.73f && b.x >= -1.37f && a.x >= -1.37f && b.x <= 0.73f);
            // --- l'abitacolo è un telaio: tetto sottile, montanti, cornici di parabrezza e lunotto, davanzali delle portiere
            Extrude(bodyMB, new List<Vector2> { new Vector2(0.1f, 1.295f), new Vector2(0.06f, 1.335f), new Vector2(-0.93f, 1.355f), new Vector2(-0.97f, 1.31f) }, Wc, 0.03f, 25f);
            foreach (int side in new[] { -1, 1 })
            {
                float zp = side * (Wc * 0.5f - 0.03f);
                Beam(bodyMB, new Vector3(0.74f, 0.86f, zp), new Vector3(0.07f, 1.31f, zp), 0.07f, 0.06f);    // montante A
                Beam(bodyMB, new Vector3(-0.41f, 0.86f, zp), new Vector3(-0.41f, 1.32f, zp), 0.08f, 0.06f);  // montante B
                Beam(bodyMB, new Vector3(-1.37f, 0.86f, zp), new Vector3(-0.95f, 1.32f, zp), 0.09f, 0.06f);  // montante C
                OBox(bodyMB, new Vector3(-0.32f, 0.875f, side * (W * 0.5f - 0.07f)), new Vector3(2.12f, 0.03f, 0.14f), Quaternion.identity, 0.012f); // davanzale
            }
            Beam(bodyMB, new Vector3(0.74f, 0.865f, -Wc * 0.5f + 0.02f), new Vector3(0.74f, 0.865f, Wc * 0.5f - 0.02f), 0.05f, 0.04f);  // sotto il parabrezza
            Beam(bodyMB, new Vector3(0.08f, 1.305f, -Wc * 0.5f + 0.02f), new Vector3(0.08f, 1.305f, Wc * 0.5f - 0.02f), 0.05f, 0.04f);  // sopra il parabrezza
            Beam(bodyMB, new Vector3(-0.95f, 1.315f, -Wc * 0.5f + 0.02f), new Vector3(-0.95f, 1.315f, Wc * 0.5f - 0.02f), 0.05f, 0.04f); // sopra il lunotto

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
                // la modanatura: interrotta dove passano i passaruota (non resta sospesa sopra le ruote)
                RoundBox(chromeMB, new Vector3(-0.02f, 0.62f, side * (W * 0.5f + 0.008f)), new Vector3(1.96f, 0.028f, 0.03f), 0.01f);
                RoundBox(chromeMB, new Vector3(1.69f, 0.62f, side * (W * 0.5f + 0.008f)), new Vector3(0.46f, 0.028f, 0.03f), 0.01f);
                RoundBox(chromeMB, new Vector3(-1.75f, 0.62f, side * (W * 0.5f + 0.008f)), new Vector3(0.5f, 0.028f, 0.03f), 0.01f);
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
                {
                    float y0 = x < -1f ? 0.68f : 0.36f;   // la linea dietro si ferma sul passaruota
                    Flat(darkMB, new List<Vector2> { new Vector2(x - 0.004f, y0), new Vector2(x + 0.004f, y0), new Vector2(x + 0.004f, 0.85f), new Vector2(x - 0.004f, 0.85f) }, z, side);
                }
            }
            // il fondo scuro del passaruota (dentro la gomma): davanti tutto largo (è nel vano motore); dietro sono le gobbe
            // ai lati del divano, rivestite di moquette (negli interni)
            RoundBox(darkMB, new Vector3(frontX, 0.47f, 0f), new Vector3(0.78f, 0.42f, 1.2f), 0.02f);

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

            // --- gli interni
            var seatMB = new MB(); var trimMB = new MB(); var dashMB = new MB(); var carpetMB = new MB(); var headMB = new MB(); var gaugeMB = new MB();
            Interior(seatMB, trimMB, dashMB, carpetMB, headMB, gaugeMB, chromeMB, W, Wc);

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
            Part("vetri", glassMB, CarGlass());
            Part("interni (sedili)", seatMB, Mat("sedili", new Color(0.42f, 0.27f, 0.17f), 0.45f));
            Part("interni (pannelli)", trimMB, Mat("pannelli interni", new Color(0.62f, 0.52f, 0.4f), 0.3f));
            Part("interni (cruscotto)", dashMB, Mat("cruscotto", new Color(0.1f, 0.09f, 0.085f), 0.35f));
            Part("interni (moquette)", carpetMB, Mat("moquette", new Color(0.16f, 0.12f, 0.1f), 0.05f));
            Part("interni (cielo)", headMB, Mat("cielo dell'auto", new Color(0.78f, 0.75f, 0.68f), 0.1f));
            Part("strumenti", gaugeMB, EditorAssetUtil.Emissive("Auto quadranti", new Color(0.85f, 0.9f, 0.8f), 0.25f));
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
