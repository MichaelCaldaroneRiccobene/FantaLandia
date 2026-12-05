using System.Collections.Generic;
using FantaLandia.EditorTools;
using FantaLandia.Horror.EditorTools;
using FantaLandia.Horror.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Il menu principale: un banco di scuola visto dal posto dell'alunno, con la luce del mattino da una finestra a
    /// sinistra. Sul banco un quaderno a quadretti aperto (le pagine sono il menu: MainMenu), nella scanalatura una
    /// matita gialla, una penna blu e una rossa un po' storte; accanto una gomma, una matita verde corta, un
    /// temperamatite e un santino. Davanti, sfocati, i banchi della fila dopo.
    /// Menu: FantaLandia Messa > Crea menu principale (il banco).
    /// </summary>
    public static class MenuSceneBuilder
    {
        const string Folder = "Assets/_Project/Messa";
        const string ScenePath = Folder + "/Scenes/Menu.unity";
        const string Gen = Folder + "/Generated/Menu";
        const float Top = 0.76f;   // il piano del banco

        static Material wood, woodEdge, metal, paperMat, cover;

        [MenuItem("FantaLandia Messa/Crea menu principale (il banco)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            EditorAssetUtil.EnsureFolder(Gen);
            Materials();

            var world = new GameObject("Aula (il banco)").transform;
            Light();
            PostProcessing(world);
            Floor(world);
            Desk(world, Vector3.zero, true);
            Desk(world, new Vector3(0.05f, 0f, 1.05f), false);    // la fila davanti
            Desk(world, new Vector3(-1.45f, 0f, 0.05f), false);   // il banco accanto
            Desk(world, new Vector3(-1.4f, 0f, 1.1f), false);
            Props(world);
            var pages = Notebook(world);

            var camGo = new GameObject("Camera (seduti al banco)");
            var cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(0f, 1.13f, -0.31f);
            cam.transform.LookAt(new Vector3(0f, Top, 0.035f));
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.1f, 0.08f);
            HorrorVisuals.SetupCamera(cam);
            pages[0].GetComponentInParent<Canvas>().worldCamera = cam;

            var menu = new GameObject("Menu principale").AddComponent<MainMenu>();
            menu.gameTitle = "FAMILY TIME";
            menu.logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Horror/UI/Logo641.png");   // il logo prima del menu
            menu.cam = cam;
            menu.leftPage = pages[0];
            menu.rightPage = pages[1];
            menu.handFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Horror/Resources/Fonts/PatrickHand-Regular.ttf");
            menu.titleFont = AssetDatabase.LoadAssetAtPath<Font>(Folder + "/Resources/Fonts/PressStart2P-Regular.ttf");
            new GameObject("Impostazioni").AddComponent<SettingsApplier>();

            System.IO.Directory.CreateDirectory(Folder + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            // il gioco parte dal menu: prima scena della build, poi i capitoli
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[FantaLandia Messa] Menu principale creato: " + ScenePath);
        }

        // ------------------------------------------------------------------ materiali, luce

        static void Materials()
        {
            wood = HouseKit.MT("Menu Piano del banco", "#8d6440", ProceduralTextures.Kind.WoodGrain, 0.45f, 0.35f, 0.18f);
            woodEdge = HouseKit.MT("Menu Bordo del banco", "#6e4b2d", ProceduralTextures.Kind.WoodGrain, 0.3f, 0.3f, 0.1f);
            metal = EditorAssetUtil.Mat("Menu Ferro verniciato", new Color(0.33f, 0.4f, 0.35f), 0.45f);
            cover = EditorAssetUtil.Mat("Menu Copertina del quaderno", new Color(0.13f, 0.18f, 0.32f), 0.25f);
            paperMat = EditorAssetUtil.Mat("Menu Carta a quadretti", Color.white, 0.05f);
            paperMat.SetTexture("_BaseMap", GridPaper());
            EditorUtility.SetDirty(paperMat);
        }

        static void Light()
        {
            var sun = new GameObject("Luce della finestra").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9f, 0.76f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(38f, 62f, 0f);   // da sinistra e un po' davanti
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.56f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.37f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.19f, 0.16f);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
        }

        static void PostProcessing(Transform parent)
        {
            string path = Gen + "/Menu (post).asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            foreach (var c in profile.components.ToArray()) { profile.Remove(c.GetType()); Object.DestroyImmediate(c, true); }
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.25f);
            bloom.threshold.Override(1f);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.contrast.Override(8f);
            color.saturation.Override(-6f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.32f);
            vig.smoothness.Override(0.5f);
            // i banchi davanti e il pavimento sfocati: a fuoco solo il quaderno
            var dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(0.75f);
            dof.gaussianEnd.Override(2f);
            dof.gaussianMaxRadius.Override(1.3f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            var go = new GameObject("Post-processing (aula)");
            go.transform.SetParent(parent, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ aula e banchi

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material m, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Floor(Transform world)
        {
            Box("Pavimento (graniglia)", world, new Vector3(0f, -0.05f, 1f), new Vector3(8f, 0.1f, 8f),
                HouseKit.MT("Menu Pavimento", "#9a958c", ProceduralTextures.Kind.Slabs, 0.8f, 0.3f, 0.2f));
        }

        /// <summary>Un banco di scuola: piano di legno con la scanalatura per le penne in fondo, telaio di ferro verde, il ripiano sotto.</summary>
        static void Desk(Transform world, Vector3 at, bool main)
        {
            var d = new GameObject(main ? "Banco" : "Banco (altro)").transform;
            d.SetParent(world, false);
            d.localPosition = at;
            const float W = 1.2f, D = 0.6f, T = 0.03f;
            float yc = Top - T * 0.5f;
            // il piano: davanti, la scanalatura (più bassa), dietro
            Box("Piano", d, new Vector3(0f, yc, (-0.3f + 0.225f) * 0.5f), new Vector3(W, T, 0.525f), wood);
            Box("Scanalatura", d, new Vector3(0f, yc - 0.004f, 0.24f), new Vector3(W, T - 0.008f, 0.03f), woodEdge);
            Box("Piano (dietro)", d, new Vector3(0f, yc, 0.2775f), new Vector3(W, T, 0.045f), wood);
            Box("Bordo davanti", d, new Vector3(0f, Top - T - 0.006f, -0.296f), new Vector3(W, 0.012f, 0.012f), woodEdge);
            // telaio e gambe
            foreach (float x in new[] { -0.57f, 0.57f })
                foreach (float z in new[] { -0.26f, 0.26f })
                    Box("Gamba", d, new Vector3(x, (Top - T) * 0.5f, z), new Vector3(0.028f, Top - T, 0.028f), metal);
            foreach (float x in new[] { -0.57f, 0.57f })
                Box("Traversa", d, new Vector3(x, 0.12f, 0f), new Vector3(0.022f, 0.022f, 0.52f), metal);
            Box("Telaio", d, new Vector3(0f, Top - T - 0.02f, 0.26f), new Vector3(1.14f, 0.03f, 0.02f), metal);
            Box("Ripiano sotto", d, new Vector3(0f, Top - 0.16f, 0.02f), new Vector3(1.12f, 0.01f, 0.42f), metal);
            Box("Sponda del ripiano", d, new Vector3(0f, Top - 0.12f, 0.23f), new Vector3(1.12f, 0.08f, 0.01f), metal);
        }

        // ------------------------------------------------------------------ mesh semplici (prismi, coni)

        /// <summary>Un prisma a 'sides' lati lungo +X (da 0 a len), raggio r; facce piatte.</summary>
        static Mesh Prism(string name, int sides, float len, float r0, float r1)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int s = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3); }
            Vector3 P(float x, float r, int k) { float a = k * Mathf.PI * 2f / sides + Mathf.PI / sides; return new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            for (int k = 0; k < sides; k++)
                Quad(P(0f, r0, k), P(0f, r0, k + 1), P(len, r1, k + 1), P(len, r1, k));
            for (int k = 1; k < sides - 1; k++)
            {
                int s = v.Count; v.Add(P(0f, r0, 0)); v.Add(P(0f, r0, k + 1)); v.Add(P(0f, r0, k)); t.Add(s); t.Add(s + 1); t.Add(s + 2);
                if (r1 > 1e-5f) { s = v.Count; v.Add(P(len, r1, 0)); v.Add(P(len, r1, k)); v.Add(P(len, r1, k + 1)); t.Add(s); t.Add(s + 1); t.Add(s + 2); }
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            // le facce devono guardare fuori: se il primo triangolo guarda dentro, si girano tutti
            Vector3 n0 = Vector3.Cross(v[1] - v[0], v[2] - v[0]), mid0 = (v[0] + v[1] + v[2]) / 3f;
            if (Vector3.Dot(n0, new Vector3(0f, mid0.y, mid0.z)) < 0f)
            {
                for (int i = 0; i < t.Count; i += 3) { int tmp = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = tmp; }
                m.SetTriangles(t, 0);
            }
            m.RecalculateNormals();
            m.RecalculateBounds();
            return MessaTerrain.SaveMesh(m, "Menu " + name);
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Material M(string name, string hex, float smooth = 0.3f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return EditorAssetUtil.Mat("Menu " + name, c, smooth);
        }

        /// <summary>Una matita esagonale (lungo +X, la punta a +X): fusto colorato, legno temperato, mina, ghiera e gommino.</summary>
        static Transform Pencil(Transform parent, string name, float len, Material body, bool eraser)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false);
            const float r = 0.0037f;
            Part(p, "Fusto", Prism("fusto matita " + len, 6, len, r, r), body, Vector3.zero);
            Part(p, "Legno temperato", Prism("punta matita", 12, 0.017f, r, 0.0011f), M("Legno temperato", "#e3c095", 0.1f), new Vector3(len, 0f, 0f));
            Part(p, "Mina", Prism("mina", 12, 0.004f, 0.0011f, 0.0001f), M("Grafite", "#2f3033", 0.6f), new Vector3(len + 0.017f, 0f, 0f));
            if (eraser)
            {
                Part(p, "Ghiera", Prism("ghiera", 16, 0.009f, r + 0.0003f, r + 0.0003f), M("Ghiera", "#bfc2c6", 0.8f), new Vector3(-0.009f, 0f, 0f));
                Part(p, "Gommino", Prism("gommino", 16, 0.007f, r - 0.0002f, r - 0.0002f), M("Gommino", "#e07a8a", 0.15f), new Vector3(-0.016f, 0f, 0f));
            }
            return p;
        }

        /// <summary>Una penna a sfera (lungo +X, la punta a +X): fusto trasparente esagonale, il tubetto dell'inchiostro, il tappo infilato dietro.</summary>
        static Transform Pen(Transform parent, string name, string inkHex)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false);
            const float r = 0.0042f, len = 0.128f;
            Part(p, "Fusto", Prism("fusto penna", 6, len, r, r), EditorAssetUtil.Glass("Menu Plastica della penna", new Color(0.85f, 0.9f, 0.95f), 0.45f), Vector3.zero);
            Part(p, "Inchiostro", Prism("inchiostro", 8, len - 0.01f, 0.0012f, 0.0012f), M("Inchiostro " + inkHex, inkHex, 0.3f), new Vector3(0.005f, 0f, 0f));
            Part(p, "Cono", Prism("cono penna", 12, 0.014f, r, 0.0013f), EditorAssetUtil.Glass("Menu Plastica della penna", new Color(0.85f, 0.9f, 0.95f), 0.45f), new Vector3(len, 0f, 0f));
            Part(p, "Punta", Prism("punta penna", 12, 0.004f, 0.0013f, 0.0004f), M("Ottone della punta", "#b8b2a2", 0.8f), new Vector3(len + 0.014f, 0f, 0f));
            Material capMat = M("Tappo " + inkHex, inkHex, 0.35f);
            Part(p, "Tappo", Prism("tappo", 16, 0.03f, r + 0.0006f, r + 0.0006f), capMat, new Vector3(-0.022f, 0f, 0f));
            var clip = Box("Clip", p, new Vector3(-0.006f, r + 0.0012f, 0f), new Vector3(0.03f, 0.0012f, 0.0026f), capMat);
            clip.transform.localRotation = Quaternion.Euler(0f, 0f, 2f);
            return p;
        }

        static void Props(Transform world)
        {
            var g = new GameObject("Sul banco").transform;
            g.SetParent(world, false);
            float grooveY = Top - 0.008f;   // fondo della scanalatura
            // nella scanalatura: matita gialla, penna blu, penna rossa (un po' storte)
            var pencil = Pencil(g, "Matita gialla HB", 0.155f, M("Matita gialla", "#f2c94c", 0.35f), true);
            pencil.localPosition = new Vector3(-0.52f, grooveY + 0.0037f, 0.243f);
            pencil.localRotation = Quaternion.Euler(30f, -2.2f, 0f);
            var blue = Pen(g, "Penna blu", "#1f4fb8");
            blue.localPosition = new Vector3(-0.17f, grooveY + 0.0042f, 0.238f);
            blue.localRotation = Quaternion.Euler(0f, 1.6f, 0f);
            var red = Pen(g, "Penna rossa", "#c8302c");
            red.localPosition = new Vector3(0.2f, grooveY + 0.0042f, 0.244f);
            red.localRotation = Quaternion.Euler(0f, -3.4f, 0f);
            // sul banco: matita verde corta, gomma, temperamatite, santino
            var green = Pencil(g, "Matita verde corta", 0.06f, M("Matita verde", "#2e7a4a", 0.35f), false);
            green.localPosition = new Vector3(0.36f, Top + 0.0037f, 0.06f);
            green.localRotation = Quaternion.Euler(0f, 64f, 0f);
            var er = new GameObject("Gomma").transform;
            er.SetParent(g, false);
            er.localPosition = new Vector3(0.33f, Top + 0.006f, 0.17f);
            er.localRotation = Quaternion.Euler(0f, -14f, 0f);
            Box("Gomma (bianca)", er, new Vector3(-0.012f, 0f, 0f), new Vector3(0.026f, 0.012f, 0.02f), M("Gomma bianca", "#f4f1ea", 0.1f));
            Box("Gomma (blu)", er, new Vector3(0.013f, 0f, 0f), new Vector3(0.024f, 0.012f, 0.02f), M("Gomma blu", "#2f63c4", 0.1f));
            var sh = new GameObject("Temperamatite").transform;
            sh.SetParent(g, false);
            sh.localPosition = new Vector3(0.38f, Top + 0.006f, -0.06f);
            sh.localRotation = Quaternion.Euler(0f, 20f, 0f);
            Box("Corpo", sh, Vector3.zero, new Vector3(0.025f, 0.012f, 0.017f), M("Temperamatite", "#b8bcc2", 0.7f));
            Part(sh, "Foro", Prism("foro", 16, 0.002f, 0.004f, 0.004f), M("Foro", "#22252a", 0.2f), new Vector3(0.0125f, 0f, 0f));
            Box("Truciolo", sh, new Vector3(0.024f, -0.004f, 0.006f), new Vector3(0.012f, 0.0015f, 0.008f), M("Legno temperato", "#e3c095", 0.1f)).transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            var card = Box("Santino", g, new Vector3(-0.42f, Top + 0.0006f, -0.12f), new Vector3(0.062f, 0.0008f, 0.094f), SantinoMat());
            card.transform.localRotation = Quaternion.Euler(0f, 9f, 0f);
            // una piccola croce incisa nel legno
            var cross = new GameObject("Croce incisa").transform;
            cross.SetParent(g, false);
            cross.localPosition = new Vector3(0.43f, Top + 0.0002f, 0.16f);
            cross.localRotation = Quaternion.Euler(0f, 4f, 0f);
            Material carve = M("Incisione", "#3b2614", 0.05f);
            Box("Croce (verticale)", cross, Vector3.zero, new Vector3(0.002f, 0.0006f, 0.018f), carve);
            Box("Croce (orizzontale)", cross, new Vector3(0f, 0f, 0.004f), new Vector3(0.011f, 0.0006f, 0.002f), carve);
        }

        // ------------------------------------------------------------------ il quaderno

        /// <summary>
        /// Il quaderno aperto: copertina blu, due pagine (scatole bianche con la carta a quadretti) un po' inclinate verso
        /// la costola, e su ogni pagina una tela nel mondo (900 x 1273 unità) dove MainMenu scrive. Ritorna le due tele.
        /// </summary>
        static RectTransform[] Notebook(Transform world)
        {
            var nb = new GameObject("Quaderno a quadretti").transform;
            nb.SetParent(world, false);
            nb.localPosition = new Vector3(0f, Top, 0.02f);
            nb.localRotation = Quaternion.Euler(0f, -2f, 0f);
            const float PW = 0.205f, PD = 0.29f;
            Box("Copertina", nb, new Vector3(0f, 0.002f, 0f), new Vector3(2f * PW + 0.022f, 0.004f, PD + 0.014f), cover);
            Box("Costola", nb, new Vector3(0f, 0.003f, 0f), new Vector3(0.006f, 0.006f, PD + 0.014f), M("Costola", "#0e1424", 0.2f));
            // le due pagine (piatte) e sopra una sola tela per tutte e due, con dentro la pagina sinistra e la destra
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Box(s == 0 ? "Pagina sinistra" : "Pagina destra", nb, new Vector3(side * (PW * 0.5f + 0.002f), 0.0065f, 0f), new Vector3(PW, 0.006f, PD), paperMat);
            }
            var cgo = new GameObject("Scritte del quaderno", typeof(RectTransform));
            cgo.transform.SetParent(nb, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = cgo.GetComponent<RectTransform>();
            const float Units = 900f / PW;                       // unità della tela per metro
            crt.sizeDelta = new Vector2((2f * PW + 0.004f) * Units, 1273f);
            crt.localPosition = new Vector3(0f, 0.0106f, 0f);   // 1 mm sopra la carta
            crt.localRotation = Quaternion.Euler(90f, 0f, 0f);
            crt.localScale = Vector3.one / Units;
            var canvases = new RectTransform[2];
            for (int s = 0; s < 2; s++)
            {
                var rt = new GameObject(s == 0 ? "Pagina sinistra (scritte)" : "Pagina destra (scritte)", typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(crt, false);
                rt.anchorMin = rt.anchorMax = new Vector2(s == 0 ? 0f : 1f, 0.5f);
                rt.pivot = new Vector2(s == 0 ? 0f : 1f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(900f, 1273f);
                canvases[s] = rt;
            }
            return canvases;
        }

        // ------------------------------------------------------------------ texture

        /// <summary>Carta a quadretti da 5 mm (A4, 4 pixel per mm), il margine rosso, un po' di grana della carta.</summary>
        static Texture2D GridPaper()
        {
            string path = Gen + "/Carta a quadretti v2.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            const int W = 840, H = 1188;
            tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[W * H];
            var rng = new System.Random(3);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = (float)rng.NextDouble() * 0.025f;
                    Color c = new Color(0.965f - n, 0.948f - n, 0.905f - n);
                    if (x % 20 == 0 || y % 20 == 0) c = Color.Lerp(c, new Color(0.62f, 0.76f, 0.88f), 0.7f);
                    if (x >= W - 101 && x <= W - 99) c = new Color(0.82f, 0.3f, 0.28f);   // (sulla pagina appare a sinistra)
                    px[y * W + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        /// <summary>Il santino: cielo dorato, l'aureola, una figura col manto azzurro, il bordo bianco.</summary>
        static Material SantinoMat()
        {
            string path = Gen + "/Santino.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                const int W = 128, H = 192;
                tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        Color c = Color.Lerp(new Color(0.91f, 0.82f, 0.6f), new Color(0.97f, 0.9f, 0.7f), y / (float)H);
                        float hx = x - 64f, hy = y - 132f;
                        if (hx * hx + hy * hy < 26f * 26f) c = Color.Lerp(c, new Color(0.93f, 0.76f, 0.3f), 0.7f);                  // aureola
                        if (hx * hx + (y - 128f) * (y - 128f) < 13f * 13f) c = new Color(0.9f, 0.76f, 0.62f);                        // volto
                        float half = Mathf.Lerp(30f, 14f, (y - 20f) / 92f);
                        if (y > 20 && y < 114 && Mathf.Abs(hx) < half) c = new Color(0.36f, 0.47f, 0.69f);                          // manto
                        if (x < 8 || x > W - 9 || y < 8 || y > H - 9) c = new Color(0.98f, 0.96f, 0.9f);                             // bordo
                        tex.SetPixel(x, y, c);
                    }
                tex.Apply(true);
                AssetDatabase.CreateAsset(tex, path);
            }
            var m = EditorAssetUtil.Mat("Menu Santino", Color.white, 0.25f);
            m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
