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
            floor.transform.localScale = Vector3.one * 8f;
            floor.GetComponent<MeshRenderer>().sharedMaterial = HouseKit.MT("Prova macchina asfalto", "#4a4a4e", ProceduralTextures.Kind.Asphalt, 3f, 0.2f, 0.1f);

            // la macchina della mamma sulla pedana che gira; dietro, in due file, tutte quelle del posteggio
            var mom = Place(MomCar(), new Vector3(0f, 0f, 0f), 30f);
            mom.AddComponent<Turntable>();
            var parking = ParkingCars();
            for (int i = 0; i < parking.Count; i++)
            {
                int row = i / 9, col = i % 9;
                Place(parking[i], new Vector3(-12f + col * 3f, 0f, row == 0 ? 6f : 13f), row == 0 ? 270f : 90f);   // in fila di fianco, i musi verso la corsia in mezzo
            }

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

        /// <summary>La vernice: pulita lucida, media un po' opaca con la polvere in basso, zozza col fango.</summary>
        static Material Paint(Color c, int dirt = 0)
        {
            string[] suffix = { "", " polverosa", " zozza" };
            float[] smooth = { 0.78f, 0.5f, 0.28f };
            var m = EditorAssetUtil.Mat("Auto vernice " + ColorUtility.ToHtmlStringRGB(c) + suffix[dirt], c, smooth[dirt]);
            var tex = dirt == 0 ? null : DirtTexture(dirt);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// La texture dello sporco (bianca dove è pulito, si moltiplica col colore): polvere e schizzi di fango che
        /// salgono dalle ruote e dal fondo, colature verticali; 'level' 1 = media, 2 = zozza (fango anche sopra).
        /// </summary>
        static Texture2D DirtTexture(int level)
        {
            string path = Gen + "/Sporco " + (level == 1 ? "medio" : "zozzo") + ".asset";
            // rifatta una volta per sessione dell'editor (se cambio il disegno, la prossima generazione la aggiorna)
            if (DirtMade.TryGetValue(level, out var made) && made != null) return made;
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null) AssetDatabase.DeleteAsset(path);
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Sporco", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color[N * N];
            Color dust = new Color(0.62f, 0.54f, 0.44f), mud = new Color(0.36f, 0.28f, 0.2f);
            float seed = level * 17.3f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float n1 = Mathf.PerlinNoise(u * 9f + seed, v * 9f + seed);
                    float n2 = Mathf.PerlinNoise(u * 31f + seed * 2f, v * 31f);
                    float streak = Mathf.PerlinNoise(u * 70f + seed, v * 3f);   // colature: fitte in larghezza, lunghe in altezza
                    float spray = Mathf.Clamp01(Mathf.PerlinNoise(u * 55f, v * 55f + seed) * 2.2f - 1.1f);   // schizzi
                    float low = level == 1 ? Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.18f, 0.5f, v)) : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.3f, 0.8f, v));
                    float dustAmt = (level == 1 ? 0.1f : 0.3f) + low * (level == 1 ? 0.5f : 0.75f);
                    dustAmt *= 0.6f + 0.6f * n1;
                    dustAmt += streak * low * 0.25f + n2 * 0.08f;
                    float mudAmt = level == 1 ? low * spray * 0.5f : Mathf.Clamp01(low * (spray + n1 * 0.6f) * 1.1f + (n2 > 0.72f ? 0.4f : 0f));
                    var c = Color.Lerp(Color.white, dust, Mathf.Clamp01(dustAmt));
                    c = Color.Lerp(c, mud, Mathf.Clamp01(mudAmt));
                    c.a = 1f;
                    px[y * N + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            DirtMade[level] = tex;
            return tex;
        }

        static readonly Dictionary<int, Texture2D> DirtMade = new Dictionary<int, Texture2D>();

        /// <summary>Com'è una macchina: colore, sporco, cosa ha sul tetto, cosa le manca.</summary>
        public class CarLook
        {
            public Color paint = Color.white;
            /// <summary>0 pulita, 1 media (polvere in basso), 2 zozza (fango).</summary>
            public int dirt;
            public Roof roof;
            /// <summary>Faro davanti rotto: 0 nessuno, 1 sinistro, -1 destro. Lo stesso per il fanale dietro.</summary>
            public int brokenHeadlight, brokenTaillight;
            /// <summary>Le ruote senza copriruota (bit 0..3: anteriore sinistra, anteriore destra, posteriore sinistra, posteriore destra).</summary>
            public int bareWheels;
        }

        public enum Roof { Niente, Portapacchi, Valigie, Scala, Telone }

        public static readonly (string name, Color color)[] Colors =
        {
            ("gialla", new Color(0.93f, 0.68f, 0.08f)), ("bianca", new Color(0.9f, 0.88f, 0.82f)), ("azzurra", new Color(0.45f, 0.62f, 0.78f)),
            ("bordeaux", new Color(0.42f, 0.08f, 0.1f)), ("verde bottiglia", new Color(0.14f, 0.3f, 0.2f)), ("marrone", new Color(0.45f, 0.32f, 0.2f)),
        };

        /// <summary>La macchina della mamma: bianca, niente sul tetto, niente di rotto, mediamente sporca.</summary>
        public static GameObject MomCar() => Sedan("Berlina della mamma", new CarLook { paint = Colors[1].color, dirt = 1 });

        /// <summary>
        /// Le macchine del posteggio: tutti i colori; quasi tutte pulite, alcune medie, rare zozze; alcune con qualcosa
        /// sul tetto, a qualcuna manca un faro o un fanale, a qualcuna i copriruota. Sempre le stesse (seme fisso).
        /// </summary>
        public static List<GameObject> ParkingCars(int count = 18)
        {
            var rng = new System.Random(1979);
            var res = new List<GameObject>();
            for (int i = 0; i < count; i++)
            {
                var col = Colors[i % Colors.Length];
                var look = new CarLook { paint = col.color };
                double d = rng.NextDouble();
                look.dirt = d < 0.1 ? 2 : d < 0.4 ? 1 : 0;
                if (rng.NextDouble() < 0.4) look.roof = (Roof)(1 + rng.Next(4));
                if (rng.NextDouble() < 0.18) look.brokenHeadlight = rng.Next(2) == 0 ? 1 : -1;
                if (rng.NextDouble() < 0.15) look.brokenTaillight = rng.Next(2) == 0 ? 1 : -1;
                if (rng.NextDouble() < 0.25) look.bareWheels = rng.NextDouble() < 0.5 ? 15 : 1 << rng.Next(4);
                if (look.dirt == 2 && look.bareWheels == 0 && rng.NextDouble() < 0.6) look.bareWheels = 15;   // le zozze spesso anche spoglie
                res.Add(Sedan($"Berlina {i + 1:00} {col.name}", look));
            }
            return res;
        }

        /// <summary>
        /// Il vetro: trasparente, poco tinto, visibile dai due lati, e coi riflessi che seguono la trasparenza (con
        /// "preserve specular" di URP i riflessi del cielo restano pieni e il vetro di sbieco sembra bianco e opaco).
        /// </summary>
        static Material CarGlass(bool dirty = false)
        {
            var m = dirty ? EditorAssetUtil.Glass("Auto vetro sporco", new Color(0.5f, 0.44f, 0.36f), 0.34f)
                          : EditorAssetUtil.Glass("Auto vetro trasparente", new Color(0.42f, 0.52f, 0.55f), 0.16f);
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

            /// <summary>Sposta tutti i vertici (per mettere il perno di una parte mobile nell'origine).</summary>
            public void Move(Vector3 by) { for (int i = 0; i < v.Count; i++) v[i] += by; shift += by; }
            Vector3 shift;

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
                // UV dalla vista di lato, nelle coordinate della macchina (anche per i pezzi spostati sul perno): u lungo
                // la macchina, v in altezza. Servono alla texture dello sporco, che sta più in basso.
                var uv = new List<Vector2>(v.Count);
                foreach (var p in v) { var q = p - shift; uv.Add(new Vector2((q.x + 2.3f) / 4.6f + q.z * 0.13f, q.y / 1.45f)); }
                m.SetUVs(0, uv);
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
        static void Extrude(MB mb, List<Vector2> prof, float width, float bevel, float hardAngle = 38f, float zOffset = 0f, System.Func<Vector2, Vector2, bool> openTop = null, bool caps = true)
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
                if (openTop != null && openTop(prof[i], prof[j])) continue;   // (aperto sopra l'abitacolo: niente fascia né smusso)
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
            if (!caps) return;
            var tris = Triangulate(inner);
            foreach (int side in new[] { -1, 1 })
            {
                var sideN = new Vector3(0f, 0f, side);
                int baseIdx = mb.v.Count;
                foreach (var q in inner) mb.Vert(new Vector3(q.x, q.y, side * zc + zOffset), sideN);
                for (int k = 0; k < tris.Count; k += 3) mb.Tri(baseIdx + tris[k], baseIdx + tris[k + 1], baseIdx + tris[k + 2], sideN);
            }
        }

        /// <summary>Il pezzo di poligono dalla parte dove n·p >= d (taglio con una retta).</summary>
        static List<Vector2> Clip(List<Vector2> poly, Vector2 n, float d)
        {
            var res = new List<Vector2>();
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                float da = Vector2.Dot(n, a) - d, db = Vector2.Dot(n, b) - d;
                if (da >= 0f) res.Add(a);
                if ((da >= 0f) != (db >= 0f)) res.Add(a + (b - a) * (da / (da - db)));
            }
            return res;
        }

        /// <summary>Il poligono tra x0 e x1 (x0 &lt; x1).</summary>
        static List<Vector2> ClipX(List<Vector2> poly, float x0, float x1) => Clip(Clip(poly, Vector2.right, x0), Vector2.left, -x1);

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

        /// <summary>Dov'è il volante e come è girato (l'asse del piantone guarda chi guida).</summary>
        static readonly Vector3 WheelCenter = new Vector3(0.3f, 0.82f, 0.36f);
        static Quaternion WheelRotation() => Quaternion.LookRotation(new Vector3(-0.92f, 0.38f, 0f).normalized);

        /// <summary>
        /// Gli interni fissi: moquette, gobbe dei passaruota, cruscotto con la palpebra degli strumenti (due quadranti con
        /// le lancette), la radio, il cassetto, il piantone, i pedali, la leva del cambio, i sedili davanti (seduta,
        /// schienale, poggiatesta) e il divano dietro, la cappelliera, il cielo e lo specchietto.
        /// Il volante va a parte ('wheelDash', 'wheelChrome', costruito attorno al suo centro) perché gira; i pannelli
        /// delle portiere stanno sulle portiere. Guida a sinistra (lato +Z).
        /// </summary>
        static void Interior(MB seat, MB trim, MB dash, MB carpet, MB head, MB gauge, MB chrome, MB wheelDash, MB wheelChrome, float W, float Wc)
        {
            float zin = W * 0.5f - 0.08f;   // dove stanno i pannelli delle portiere
            var id = Quaternion.identity;
            // pavimento e tunnel
            OBox(carpet, new Vector3(-0.3f, 0.33f, 0f), new Vector3(2.1f, 0.06f, 2f * zin), id, 0.01f);
            OBox(carpet, new Vector3(-0.2f, 0.4f, 0f), new Vector3(1.7f, 0.1f, 0.22f), id, 0.03f);
            // le gobbe dei passaruota dietro, ai lati del divano (da fuori fanno da fondo scuro del passaruota)
            foreach (int side in new[] { -1, 1 }) OBox(carpet, new Vector3(-1.25f, 0.44f, side * 0.515f), new Vector3(0.78f, 0.36f, 0.17f), id, 0.03f);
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
            // il volante a tre razze (attorno al suo centro: l'asse è Z), il piantone, i pedali, la leva del cambio
            var ring = new List<Vector2>();
            for (int k = 0; k <= 16; k++) { float a = k / 16f * Mathf.PI * 2f; ring.Add(new Vector2(0.19f + Mathf.Cos(a) * 0.018f, Mathf.Sin(a) * 0.018f)); }
            Lathe(wheelDash, Vector3.zero, ring, 32);
            Lathe(wheelChrome, Vector3.zero, new List<Vector2> { new Vector2(0.05f, -0.02f), new Vector2(0.05f, 0.01f), new Vector2(0f, 0.025f) }, 16);  // il clacson
            foreach (float ang in new[] { 0f, 120f, 240f })
            {
                Vector3 dir = Quaternion.Euler(0f, 0f, ang + 90f) * Vector3.right;
                Beam(wheelDash, dir * 0.04f, dir * 0.18f, 0.03f, 0.012f);
            }
            Beam(dash, WheelCenter + WheelRotation() * Vector3.forward * 0.03f, new Vector3(0.5f, 0.72f, 0.36f), 0.05f, 0.05f);
            foreach (float z in new[] { 0.24f, 0.36f, 0.48f }) OBox(dash, new Vector3(0.58f, 0.42f, z), new Vector3(0.02f, 0.07f, 0.06f), Quaternion.Euler(0f, 0f, 25f), 0.006f);
            Beam(dash, new Vector3(0.18f, 0.44f, 0f), new Vector3(0.13f, 0.64f, 0f), 0.012f, 0.012f);
            LatheAt(dash, new Vector3(0.125f, 0.66f, 0f), Quaternion.LookRotation(Vector3.up), new List<Vector2> { new Vector2(0f, -0.022f), new Vector2(0.02f, -0.012f), new Vector2(0.022f, 0.008f), new Vector2(0f, 0.022f) }, 12);
            OBox(dash, new Vector3(0.18f, 0.45f, 0f), new Vector3(0.12f, 0.03f, 0.1f), id, 0.01f);               // cuffia della leva
            // sedili davanti: seduta, schienale inclinato, poggiatesta sulle aste
            foreach (float z in new[] { 0.36f, -0.36f })
            {
                OBox(seat, new Vector3(-0.05f, 0.47f, z), new Vector3(0.5f, 0.12f, 0.52f), Quaternion.Euler(0f, 0f, 3f), 0.04f);
                var back = Quaternion.Euler(0f, 0f, 14f);
                OBox(seat, new Vector3(-0.33f, 0.78f, z), new Vector3(0.12f, 0.58f, 0.52f), back, 0.04f);
                OBox(seat, new Vector3(-0.42f, 1.12f, z), new Vector3(0.1f, 0.16f, 0.28f), back, 0.04f);
                Beam(chrome, new Vector3(-0.41f, 1.03f, z - 0.08f), new Vector3(-0.42f, 1.07f, z - 0.08f), 0.01f, 0.01f);
                Beam(chrome, new Vector3(-0.41f, 1.03f, z + 0.08f), new Vector3(-0.42f, 1.07f, z + 0.08f), 0.01f, 0.01f);
            }
            // il divano dietro (tra le gobbe dei passaruota; lo schienale sta sotto il lunotto) e la cappelliera dietro lo schienale
            OBox(seat, new Vector3(-0.92f, 0.47f, 0f), new Vector3(0.5f, 0.14f, 0.84f), Quaternion.Euler(0f, 0f, 4f), 0.05f);
            OBox(seat, new Vector3(-1.12f, 0.72f, 0f), new Vector3(0.13f, 0.44f, 2f * zin - 0.08f), Quaternion.Euler(0f, 0f, 18f), 0.05f);
            OBox(trim, new Vector3(-1.3f, 0.875f, 0f), new Vector3(0.12f, 0.02f, Wc - 0.12f), id, 0.006f);
            // il cielo e lo specchietto (appeso al tetto con la sua asta)
            OBox(head, new Vector3(-0.42f, 1.282f, 0f), new Vector3(1.0f, 0.02f, Wc - 0.08f), id, 0.008f);
            Beam(dash, new Vector3(0.04f, 1.274f, 0f), new Vector3(0.032f, 1.235f, 0f), 0.018f, 0.018f);   // l'asta dello specchietto, attaccata al cielo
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

        /// <summary>I pezzi di una portiera, per materiale (costruiti nelle coordinate della macchina, poi spostati sul cardine).</summary>
        class DoorMB
        {
            public readonly MB paint = new MB(), glass = new MB(), chrome = new MB(), trim = new MB(), dark = new MB();
            public MB[] All => new[] { paint, glass, chrome, trim, dark };
        }

        public static GameObject Sedan(string name, Color paintColor) => Sedan(name, new CarLook { paint = paintColor });

        public static GameObject Sedan(string name, CarLook look)
        {
            const float W = 1.66f, Wc = 1.52f, ArchR = 0.37f, WheelY = 0.3f, Bevel = 0.06f;
            float rearX = -1.25f, frontX = 1.22f;
            float zc = W * 0.5f, zin = W * 0.5f - 0.08f;
            // le portiere: davanti da 0.72 a -0.4, dietro da -0.4 a -1.36 (lì comincia il montante C)
            const float DoorFront = 0.72f, DoorMid = -0.4f, DoorRear = -1.36f, DoorTop = 0.86f, Gap = 0.004f;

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
            for (int i = body.Count - 1; i > 0; i--) if ((body[i] - body[i - 1]).sqrMagnitude < 1e-6f) body.RemoveAt(i);
            var bodyMB = new MB();
            // aperta sopra l'abitacolo; i fianchi li faccio a mano, senza le portiere
            Extrude(bodyMB, body, W, Bevel, 38f, 0f, (a, b) => a.y > 0.855f && b.y > 0.855f && a.x <= 0.73f && b.x >= -1.37f && a.x >= -1.37f && b.x <= 0.73f, false);
            var inner = Inset(body, Bevel);
            foreach (int side in new[] { -1, 1 })
            {
                Flat(bodyMB, ClipX(inner, DoorFront, 3f), side * zc, side);    // il parafango davanti
                Flat(bodyMB, ClipX(inner, -3f, DoorRear), side * zc, side);    // la fiancata dietro
            }
            // i fianchi delle portiere: lo stesso profilo tagliato, alzato fino alla cintura, con la fessura attorno
            List<Vector2> DoorShape(float x0, float x1)
            {
                var poly = ClipX(inner, x0, x1);
                for (int i = 0; i < poly.Count; i++) if (poly[i].y > 0.78f) poly[i] = new Vector2(poly[i].x, DoorTop);
                if (Area(poly) < 0f) poly.Reverse();
                return Inset(poly, Gap);
            }
            var doorShapes = new[] { DoorShape(DoorMid, DoorFront), DoorShape(DoorRear, DoorMid) };

            // --- l'abitacolo è un telaio: tetto sottile, montanti, cornici di parabrezza e lunotto
            Extrude(bodyMB, new List<Vector2> { new Vector2(0.1f, 1.295f), new Vector2(0.06f, 1.335f), new Vector2(-0.93f, 1.355f), new Vector2(-0.97f, 1.31f) }, Wc, 0.03f, 25f);
            foreach (int side in new[] { -1, 1 })
            {
                float zp = side * (Wc * 0.5f - 0.03f);
                Beam(bodyMB, new Vector3(0.74f, 0.86f, zp), new Vector3(0.07f, 1.31f, zp), 0.07f, 0.06f);    // montante A
                Beam(bodyMB, new Vector3(-0.41f, 0.86f, zp), new Vector3(-0.41f, 1.32f, zp), 0.08f, 0.06f);  // montante B
                Beam(bodyMB, new Vector3(-1.37f, 0.86f, zp), new Vector3(-0.95f, 1.32f, zp), 0.09f, 0.06f);  // montante C
            }
            Beam(bodyMB, new Vector3(0.74f, 0.865f, -Wc * 0.5f + 0.02f), new Vector3(0.74f, 0.865f, Wc * 0.5f - 0.02f), 0.05f, 0.04f);  // sotto il parabrezza
            Beam(bodyMB, new Vector3(0.08f, 1.305f, -Wc * 0.5f + 0.02f), new Vector3(0.08f, 1.305f, Wc * 0.5f - 0.02f), 0.05f, 0.04f);  // sopra il parabrezza
            Beam(bodyMB, new Vector3(-0.95f, 1.315f, -Wc * 0.5f + 0.02f), new Vector3(-0.95f, 1.315f, Wc * 0.5f - 0.02f), 0.05f, 0.04f); // sopra il lunotto

            // --- vetri fissi: parabrezza e lunotto (i finestrini sono sulle portiere)
            var glassMB = new MB();
            void GlassQuad(Vector2 a, Vector2 b, float halfW)
            {
                Vector2 e = (b - a).normalized;
                Vector3 nrm = new Vector3(e.y, -e.x, 0f);
                if (nrm.y < 0f) nrm = -nrm;
                Vector3 off = nrm * 0.006f;
                int i0 = glassMB.Vert(new Vector3(a.x, a.y, -halfW) + off, nrm), i1 = glassMB.Vert(new Vector3(b.x, b.y, -halfW) + off, nrm);
                int i2 = glassMB.Vert(new Vector3(b.x, b.y, halfW) + off, nrm), i3 = glassMB.Vert(new Vector3(a.x, a.y, halfW) + off, nrm);
                glassMB.Quad(i0, i1, i2, i3, nrm);
            }
            GlassQuad(new Vector2(0.68f, 0.9f), new Vector2(0.1f, 1.3f), 0.63f);     // parabrezza
            GlassQuad(new Vector2(-0.96f, 1.31f), new Vector2(-1.33f, 0.91f), 0.61f); // lunotto

            // --- cromature fisse: paraurti, cornici dei fari, listelli della mascherina, modanatura sui parafanghi
            var chromeMB = new MB();
            RoundBox(chromeMB, new Vector3(2.22f, 0.42f, 0f), new Vector3(0.12f, 0.15f, 1.74f), 0.04f);
            RoundBox(chromeMB, new Vector3(-2.2f, 0.42f, 0f), new Vector3(0.12f, 0.15f, 1.74f), 0.04f);
            foreach (int side in new[] { -1, 1 })
            {
                RoundBox(chromeMB, new Vector3(2.15f, 0.42f, side * 0.84f), new Vector3(0.2f, 0.14f, 0.1f), 0.04f);        // angoli del paraurti
                RoundBox(chromeMB, new Vector3(-2.13f, 0.42f, side * 0.84f), new Vector3(0.2f, 0.14f, 0.1f), 0.04f);
                // la cornice del faro: quattro listelli attorno alla lente (non una scatola piena: la lente ci finiva dentro)
                float fz = side * 0.6f;
                RoundBox(chromeMB, new Vector3(2.195f, 0.676f, fz), new Vector3(0.035f, 0.022f, 0.34f), 0.008f);
                RoundBox(chromeMB, new Vector3(2.195f, 0.524f, fz), new Vector3(0.035f, 0.022f, 0.34f), 0.008f);
                RoundBox(chromeMB, new Vector3(2.195f, 0.6f, fz + 0.159f), new Vector3(0.035f, 0.13f, 0.022f), 0.008f);
                RoundBox(chromeMB, new Vector3(2.195f, 0.6f, fz - 0.159f), new Vector3(0.035f, 0.13f, 0.022f), 0.008f);
                // la modanatura: interrotta dove passano i passaruota e dove ci sono le portiere (lì sta sulle portiere)
                RoundBox(chromeMB, new Vector3(0.865f, 0.62f, side * (zc + 0.008f)), new Vector3(0.27f, 0.028f, 0.03f), 0.01f);
                RoundBox(chromeMB, new Vector3(1.69f, 0.62f, side * (zc + 0.008f)), new Vector3(0.46f, 0.028f, 0.03f), 0.01f);
                RoundBox(chromeMB, new Vector3(-1.75f, 0.62f, side * (zc + 0.008f)), new Vector3(0.5f, 0.028f, 0.03f), 0.01f);
            }
            for (int k = 0; k < 4; k++) RoundBox(chromeMB, new Vector3(2.19f, 0.53f + k * 0.04f, 0f), new Vector3(0.02f, 0.012f, 0.78f), 0.005f);
            for (int k = -1; k <= 1; k += 2) RoundBox(chromeMB, new Vector3(2.19f, 0.6f, k * 0.395f), new Vector3(0.02f, 0.17f, 0.015f), 0.005f);

            // --- parti scure: mascherina, fondo del passaruota davanti (stretto: le ruote sterzano)
            var darkMB = new MB();
            RoundBox(darkMB, new Vector3(2.178f, 0.6f, 0f), new Vector3(0.02f, 0.16f, 0.8f), 0.01f);
            RoundBox(darkMB, new Vector3(frontX, 0.47f, 0f), new Vector3(0.78f, 0.42f, 0.84f), 0.02f);

            // --- luci: fari (la lente sta davanti al fondo della cornice), frecce nel paraurti, fanali dietro, targhe
            var lightMB = new MB(); var amberMB = new MB(); var redMB = new MB(); var plateMB = new MB();
            foreach (int side in new[] { -1, 1 })
            {
                // il faro (o, se è rotto, il buco scuro dentro la cornice)
                if (look.brokenHeadlight == side) RoundBox(darkMB, new Vector3(2.182f, 0.6f, side * 0.6f), new Vector3(0.012f, 0.13f, 0.296f), 0.004f);
                else RoundBox(lightMB, new Vector3(2.19f, 0.6f, side * 0.6f), new Vector3(0.024f, 0.13f, 0.296f), 0.01f);
                RoundBox(amberMB, new Vector3(2.284f, 0.42f, side * 0.62f), new Vector3(0.012f, 0.045f, 0.14f), 0.005f);
                if (look.brokenTaillight == side) RoundBox(darkMB, new Vector3(-2.155f, 0.64f, side * 0.58f), new Vector3(0.012f, 0.13f, 0.34f), 0.004f);
                else RoundBox(redMB, new Vector3(-2.165f, 0.64f, side * 0.58f), new Vector3(0.03f, 0.13f, 0.34f), 0.012f);
                RoundBox(amberMB, new Vector3(-2.17f, 0.64f, side * 0.8f), new Vector3(0.03f, 0.13f, 0.08f), 0.01f);
            }
            RoundBox(plateMB, new Vector3(2.29f, 0.42f, 0f), new Vector3(0.012f, 0.1f, 0.42f), 0.004f);
            RoundBox(plateMB, new Vector3(-2.165f, 0.56f, 0f), new Vector3(0.012f, 0.1f, 0.42f), 0.004f);

            // --- gli interni fissi e il volante
            var seatMB = new MB(); var trimMB = new MB(); var dashMB = new MB(); var carpetMB = new MB(); var headMB = new MB(); var gaugeMB = new MB();
            var wheelDashMB = new MB(); var wheelChromeMB = new MB();
            Interior(seatMB, trimMB, dashMB, carpetMB, headMB, gaugeMB, chromeMB, wheelDashMB, wheelChromeMB, W, Wc);

            // --- sul tetto: portapacchi, e sopra valigie, una scala o un fagotto sotto il telone
            var rackMB = new MB(); var aluMB = new MB(); var cargoMB = new MB(); var tarpMB = new MB();
            if (look.roof != Roof.Niente)
            {
                var id = Quaternion.identity;
                float RoofY(float x) => Mathf.Lerp(1.335f, 1.355f, (0.06f - x) / 0.99f);
                foreach (float x in new[] { -0.78f, -0.08f })
                {
                    float yr = RoofY(x);
                    foreach (int sd in new[] { -1, 1 }) OBox(rackMB, new Vector3(x, yr + 0.03f, sd * 0.64f), new Vector3(0.06f, 0.06f, 0.05f), id, 0.01f);
                    Beam(rackMB, new Vector3(x, yr + 0.07f, -0.7f), new Vector3(x, yr + 0.07f, 0.7f), 0.025f, 0.035f);
                }
                float top = 1.445f;
                switch (look.roof)
                {
                    case Roof.Valigie:
                        OBox(cargoMB, new Vector3(-0.55f, top + 0.085f, 0.22f), new Vector3(0.6f, 0.17f, 0.42f), id, 0.03f);
                        OBox(cargoMB, new Vector3(-0.25f, top + 0.075f, -0.26f), new Vector3(0.5f, 0.15f, 0.38f), Quaternion.Euler(0f, 7f, 0f), 0.03f);
                        OBox(rackMB, new Vector3(-0.55f, top + 0.173f, 0.22f), new Vector3(0.04f, 0.008f, 0.43f), id, 0.003f);   // cinghie
                        OBox(rackMB, new Vector3(-0.25f, top + 0.153f, -0.26f), new Vector3(0.04f, 0.008f, 0.39f), Quaternion.Euler(0f, 7f, 0f), 0.003f);
                        OBox(aluMB, new Vector3(-0.85f, top + 0.085f, 0.22f), new Vector3(0.012f, 0.03f, 0.12f), id, 0.004f);    // maniglia
                        break;
                    case Roof.Scala:
                        foreach (int sd in new[] { -1, 1 }) Beam(aluMB, new Vector3(-1.25f, top + 0.012f, sd * 0.2f), new Vector3(0.45f, top + 0.012f, sd * 0.2f), 0.05f, 0.025f);
                        for (float x = -1.15f; x <= 0.4f; x += 0.28f) Beam(aluMB, new Vector3(x, top + 0.012f, -0.2f), new Vector3(x, top + 0.012f, 0.2f), 0.025f, 0.025f);
                        foreach (float x in new[] { -0.78f, -0.08f }) OBox(rackMB, new Vector3(x, top + 0.045f, 0f), new Vector3(0.03f, 0.008f, 0.46f), id, 0.003f);   // le corde
                        break;
                    case Roof.Telone:
                        OBox(tarpMB, new Vector3(-0.43f, top + 0.11f, 0f), new Vector3(0.82f, 0.22f, 1.0f), id, 0.08f);
                        OBox(tarpMB, new Vector3(-0.58f, top + 0.25f, 0.1f), new Vector3(0.45f, 0.12f, 0.6f), Quaternion.Euler(0f, 10f, 0f), 0.05f);
                        foreach (float x in new[] { -0.2f, -0.66f }) OBox(rackMB, new Vector3(x, top + 0.224f, 0f), new Vector3(0.025f, 0.01f, 1.02f), id, 0.004f);
                        break;
                }
            }

            // --- le quattro portiere: fianco, davanzale, finestrino, maniglia, modanatura, pannello interno; davanti anche lo specchietto
            // ordine: anteriore sinistra, anteriore destra, posteriore sinistra, posteriore destra (sinistra = +Z)
            var doors = new DoorMB[4];
            var hinges = new Vector3[4];
            for (int d = 0; d < 4; d++)
            {
                bool front = d < 2;
                int side = d % 2 == 0 ? 1 : -1;
                var m = doors[d] = new DoorMB();
                float x0 = front ? DoorMid : DoorRear, x1 = front ? DoorFront : DoorMid;
                float cx = (x0 + x1) * 0.5f, len = x1 - x0;
                Extrude(m.paint, new List<Vector2>(doorShapes[front ? 0 : 1]), 0.06f, 0.012f, 38f, side * (zc - 0.03f));
                OBox(m.paint, new Vector3(cx, 0.875f, side * (zc - 0.07f)), new Vector3(len - 0.02f, 0.03f, 0.14f), Quaternion.identity, 0.012f); // davanzale
                // il finestrino
                float z = side * (Wc * 0.5f + 0.004f);
                Flat(m.glass, front
                    ? new List<Vector2> { new Vector2(0.6f, 0.92f), new Vector2(0.07f, 1.28f), new Vector2(-0.36f, 1.29f), new Vector2(-0.36f, 0.92f) }
                    : new List<Vector2> { new Vector2(-0.46f, 0.92f), new Vector2(-0.46f, 1.29f), new Vector2(-0.9f, 1.3f), new Vector2(-1.26f, 0.93f) }, z, side);
                // fuori: maniglia e modanatura (dietro si ferma prima del passaruota)
                RoundBox(m.chrome, new Vector3(front ? 0.05f : -0.82f, 0.76f, side * (zc + 0.01f)), new Vector3(0.17f, 0.03f, 0.035f), 0.01f);
                float sx0 = front ? DoorMid + 0.012f : -0.95f, sx1 = front ? DoorFront - 0.012f : DoorMid - 0.012f;
                RoundBox(m.chrome, new Vector3((sx0 + sx1) * 0.5f, 0.62f, side * (zc + 0.008f)), new Vector3(sx1 - sx0, 0.028f, 0.03f), 0.01f);
                // dentro: il pannello (dietro gira attorno al passaruota), il bracciolo, la maniglia, la tasca
                float zt = side * (zin + 0.005f);
                if (front) OBox(m.trim, new Vector3(cx, 0.6f, zt), new Vector3(len - 0.04f, 0.5f, 0.03f), Quaternion.identity, 0.008f);
                else
                {
                    OBox(m.trim, new Vector3(cx, 0.765f, zt), new Vector3(len - 0.04f, 0.17f, 0.03f), Quaternion.identity, 0.008f);
                    OBox(m.trim, new Vector3(-0.62f, 0.52f, zt), new Vector3(0.4f, 0.34f, 0.03f), Quaternion.identity, 0.008f);
                }
                float ax = front ? 0.12f : -0.8f, px = front ? 0.12f : -0.64f;
                OBox(m.trim, new Vector3(ax, 0.66f, side * (zin - 0.03f)), new Vector3(0.42f, 0.05f, 0.07f), Quaternion.identity, 0.015f);   // bracciolo
                OBox(m.chrome, new Vector3(ax + 0.18f, 0.76f, side * (zin - 0.012f)), new Vector3(0.08f, 0.02f, 0.015f), Quaternion.identity, 0.005f); // maniglia
                for (int k = 0; k < 4; k++) OBox(m.dark, new Vector3(px, 0.47f + k * 0.03f, side * (zin - 0.012f)), new Vector3(0.34f, 0.006f, 0.008f), Quaternion.identity, 0.002f); // tasca
                if (front)
                {
                    // lo specchietto: braccio e guscio color carrozzeria, vetro scuro opaco che guarda indietro
                    Beam(m.paint, new Vector3(0.62f, 0.88f, side * (zc - 0.03f)), new Vector3(0.58f, 0.93f, side * (zc + 0.1f)), 0.03f, 0.03f);
                    var yaw = Quaternion.Euler(0f, side * -8f, 0f);
                    OBox(m.paint, new Vector3(0.575f, 0.95f, side * (zc + 0.15f)), new Vector3(0.08f, 0.1f, 0.16f), yaw, 0.035f);
                    OBox(m.dark, new Vector3(0.533f, 0.95f, side * (zc + 0.153f)), new Vector3(0.008f, 0.076f, 0.13f), yaw, 0.003f);
                }
                hinges[d] = new Vector3(x1 - Gap, 0.6f, side * zc);
                foreach (var mb in m.All) mb.Move(-hinges[d]);
            }

            // --- le ruote: gomma e cerchio attorno al loro centro (l'asse è Z), il lato sinistro specchiato
            var tyreProf = new List<Vector2>();
            tyreProf.Add(new Vector2(0.19f, -0.1f)); tyreProf.Add(new Vector2(0.26f, -0.105f));
            Arc(tyreProf, new Vector2(0.26f, -0.065f), 0.04f, -90f, 0f, 4);
            Arc(tyreProf, new Vector2(0.26f, 0.065f), 0.04f, 0f, 90f, 4);
            tyreProf.Add(new Vector2(0.19f, 0.1f));
            var rimProf = new List<Vector2> { new Vector2(0.195f, 0.06f), new Vector2(0.195f, 0.1f), new Vector2(0.18f, 0.095f), new Vector2(0.15f, 0.09f),
                                              new Vector2(0.13f, 0.098f), new Vector2(0.1f, 0.108f), new Vector2(0.06f, 0.115f), new Vector2(0f, 0.117f) };
            List<Vector2> Mirror(List<Vector2> pr) { var r = new List<Vector2>(); foreach (var q in pr) r.Add(new Vector2(q.x, -q.y)); r.Reverse(); return r; }
            var tyres = new MB[2]; var rims = new MB[2];   // [0] lato destro (-Z), [1] lato sinistro (+Z)
            for (int s = 0; s < 2; s++)
            {
                tyres[s] = new MB(); rims[s] = new MB();
                Lathe(tyres[s], Vector3.zero, s == 0 ? Mirror(tyreProf) : tyreProf, 28);
                Lathe(rims[s], Vector3.zero, s == 0 ? Mirror(rimProf) : rimProf, 28);
                // una piccola tacca sul copriruota, così si vede che gira
                OBox(rims[s], new Vector3(0.085f, 0f, (s == 0 ? -1f : 1f) * 0.112f), new Vector3(0.05f, 0.016f, 0.012f), Quaternion.identity, 0.004f);
            }
            // il cerchio in ferro senza copriruota: piatto, col mozzo e i quattro bulloni
            var bareProf = new List<Vector2> { new Vector2(0.195f, 0.06f), new Vector2(0.195f, 0.09f), new Vector2(0.18f, 0.085f), new Vector2(0.16f, 0.07f),
                                               new Vector2(0.07f, 0.07f), new Vector2(0.06f, 0.085f), new Vector2(0.035f, 0.09f), new Vector2(0f, 0.09f) };
            var bare = new MB[2];
            for (int s = 0; s < 2; s++)
            {
                bare[s] = new MB();
                float sg = s == 0 ? -1f : 1f;
                Lathe(bare[s], Vector3.zero, s == 0 ? Mirror(bareProf) : bareProf, 28);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI * 0.5f + 0.4f;
                    OBox(bare[s], new Vector3(Mathf.Cos(a) * 0.048f, Mathf.Sin(a) * 0.048f, sg * 0.095f), new Vector3(0.018f, 0.018f, 0.016f), Quaternion.identity, 0.005f);
                }
            }

            // --- l'oggetto: una parte per materiale, le parti mobili sotto i loro perni, il collider, il prefab
            var paint = Paint(look.paint, look.dirt);
            var glassM = CarGlass(look.dirt == 2);
            var chromeM = Mat("cromo", new Color(0.86f, 0.87f, 0.88f), 0.88f, 1f);
            var darkM = Mat("plastica scura", new Color(0.05f, 0.05f, 0.055f), 0.25f);
            var trimM = Mat("pannelli interni", new Color(0.62f, 0.52f, 0.4f), 0.3f);
            var dashM = Mat("cruscotto", new Color(0.1f, 0.09f, 0.085f), 0.35f);
            var tyreM = Mat("gomma", new Color(0.07f, 0.07f, 0.07f), 0.18f);
            var rimM = look.dirt == 2 ? Mat("cerchio sporco", new Color(0.5f, 0.47f, 0.42f), 0.4f, 0.6f) : Mat("cerchio", new Color(0.75f, 0.76f, 0.78f), 0.8f, 0.9f);
            var steelM = Mat("cerchio in ferro", look.dirt == 2 ? new Color(0.17f, 0.15f, 0.13f) : new Color(0.22f, 0.22f, 0.23f), 0.35f, 0.5f);
            var root = new GameObject(name);
            void Part(Transform parent, string pn, MB mb, Material mat)
            {
                if (mb.v.Count == 0) return;
                var go = new GameObject(pn);
                go.transform.SetParent(parent, false);
                // il nome della mesh porta tutto il percorso (le quattro ruote hanno tutte un "gira": senza, si sovrascrivevano)
                string path = pn;
                for (var t = parent; t != null && t != root.transform; t = t.parent) path = t.name + " " + path;
                go.AddComponent<MeshFilter>().sharedMesh = mb.Build(name + " " + path);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Transform Pivot(Transform parent, string pn, Vector3 pos, Quaternion rot)
            {
                var t = new GameObject(pn).transform;
                t.SetParent(parent, false);
                t.localPosition = pos; t.localRotation = rot;
                return t;
            }
            var R = root.transform;
            Part(R, "carrozzeria", bodyMB, paint);
            Part(R, "vetri", glassMB, glassM);
            Part(R, "interni (sedili)", seatMB, Mat("sedili", new Color(0.42f, 0.27f, 0.17f), 0.45f));
            Part(R, "interni (pannelli)", trimMB, trimM);
            Part(R, "interni (cruscotto)", dashMB, dashM);
            Part(R, "interni (moquette)", carpetMB, Mat("moquette", new Color(0.16f, 0.12f, 0.1f), 0.05f));
            Part(R, "interni (cielo)", headMB, Mat("cielo dell'auto", new Color(0.78f, 0.75f, 0.68f), 0.1f));
            Part(R, "strumenti", gaugeMB, EditorAssetUtil.Emissive("Auto quadranti", new Color(0.85f, 0.9f, 0.8f), 0.25f));
            Part(R, "cromature", chromeMB, chromeM);
            Part(R, "parti scure", darkMB, darkM);
            Part(R, "fari", lightMB, EditorAssetUtil.Emissive("Auto faro", new Color(0.95f, 0.95f, 0.88f), 0.4f));
            Part(R, "frecce", amberMB, Mat("freccia", new Color(0.95f, 0.55f, 0.12f), 0.8f));
            Part(R, "fanali", redMB, Mat("fanale", new Color(0.72f, 0.06f, 0.06f), 0.85f));
            Part(R, "targhe", plateMB, Mat("targa", new Color(0.92f, 0.92f, 0.88f), 0.3f));
            Part(R, "portapacchi", rackMB, darkM);
            Part(R, "portapacchi (alluminio)", aluMB, Mat("alluminio", new Color(0.7f, 0.72f, 0.74f), 0.55f, 0.6f));
            Part(R, "valigie", cargoMB, Mat("valigia", new Color(0.4f, 0.25f, 0.14f), 0.3f));
            Part(R, "telone", tarpMB, Mat("telone", new Color(0.32f, 0.37f, 0.28f), 0.1f));

            var rig = root.AddComponent<CarRig>();
            // il volante
            var wheelT = Pivot(R, "Volante", WheelCenter, WheelRotation());
            Part(wheelT, "corona", wheelDashMB, dashM);
            Part(wheelT, "clacson", wheelChromeMB, chromeM);
            rig.volante = wheelT;
            rig.volanteRiposo = wheelT.localRotation;
            // le portiere
            string[] doorNames = { "Portiera anteriore sinistra", "Portiera anteriore destra", "Portiera posteriore sinistra", "Portiera posteriore destra" };
            rig.portiere = new Transform[4];
            rig.latoPortiere = new float[4];
            for (int d = 0; d < 4; d++)
            {
                var t = Pivot(R, doorNames[d], hinges[d], Quaternion.identity);
                Part(t, "fianco", doors[d].paint, paint);
                Part(t, "finestrino", doors[d].glass, glassM);
                Part(t, "cromature", doors[d].chrome, chromeM);
                Part(t, "pannello", doors[d].trim, trimM);
                Part(t, "parti scure", doors[d].dark, darkM);
                rig.portiere[d] = t;
                rig.latoPortiere[d] = d % 2 == 0 ? 1f : -1f;
            }
            // le ruote: il perno (sterza, solo davanti) e dentro la ruota che gira
            string[] wheelNames = { "Ruota anteriore sinistra", "Ruota anteriore destra", "Ruota posteriore sinistra", "Ruota posteriore destra" };
            rig.ruote = new Transform[4];
            rig.sterzanti = new Transform[2];
            for (int k = 0; k < 4; k++)
            {
                bool front = k < 2;
                int s = k % 2 == 0 ? 1 : 0;
                var pivot = Pivot(R, wheelNames[k], new Vector3(front ? frontX : rearX, WheelY, (s == 1 ? 1f : -1f) * 0.72f), Quaternion.identity);
                var spin = Pivot(pivot, "gira", Vector3.zero, Quaternion.identity);
                Part(spin, "gomma", tyres[s], tyreM);
                bool isBare = (look.bareWheels >> k & 1) != 0;
                Part(spin, "cerchio", isBare ? bare[s] : rims[s], isBare ? steelM : rimM);
                rig.ruote[k] = spin;
                if (front) rig.sterzanti[k] = pivot;
            }
            rig.raggioRuota = 0.3f;

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(4.45f, 1.3f, 1.76f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Gen + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
