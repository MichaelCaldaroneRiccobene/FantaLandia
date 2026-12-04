using System.IO;
using FantaLandia.Characters;
using FantaLandia.EditorTools;
using FantaLandia.Horror.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// La copertina: prende la scena del capitolo 2 (la casa), toglie la regia, il giocatore e i personaggi, e mette in
    /// posa la foto di famiglia davanti alla casa (Marilù, Giustino, il figliolo e Leone), con la tempesta che arriva
    /// dietro la casa. Salva la scena come Messa_Copertina e va in Play: CoverShot scatta la foto e la salva in
    /// Copertina/copertina.png (nella cartella del progetto).
    /// Per ritoccare l'inquadratura: sposta "Camera della copertina" o i personaggi nella scena, salva, e usa
    /// "Rifai la foto della copertina".
    /// </summary>
    public static class CoverSceneBuilder
    {
        const string Chapter2 = "Assets/_Project/Messa/Scenes/Messa_Capitolo2.unity";
        const string CoverScene = "Assets/_Project/Messa/Scenes/Messa_Copertina.unity";

        // la famiglia, in mezzo al cortile davanti alla casa (la casa va da x 0 a 13, la facciata è a z 0)
        const float CenterX = 6.5f, KidZ = -6.3f, Ground = 0.035f;

        [MenuItem("FantaLandia Messa/Crea copertina")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(Chapter2)) HomeSceneBuilder.Build();
            EditorSceneManager.OpenScene(Chapter2, OpenSceneMode.Single);

            // via tutto quello che non serve alla foto
            foreach (var d in Object.FindObjectsByType<HomeDirector>(FindObjectsSortMode.None)) Object.DestroyImmediate(d.gameObject);
            foreach (var p in Object.FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None)) Object.DestroyImmediate(p.gameObject);
            foreach (var m in Object.FindObjectsByType<CharacterMotor>(FindObjectsSortMode.None)) Object.DestroyImmediate(m.gameObject);
            foreach (var b in Object.FindObjectsByType<Ball>(FindObjectsSortMode.None)) Object.DestroyImmediate(b.gameObject);

            var root = new GameObject("Copertina").transform;

            // la famiglia: il figliolo davanti, la mamma (a sinistra) e il papà (a destra) un passo dietro di lui
            var people = new GameObject("La famiglia").transform;
            people.SetParent(root, false);
            var kid = HomeSceneBuilder.Npc(people, BlockyCharacterBuilder.Build(MessaCast.Figliolo()), "Il figliolo", "figliolo", new Vector3(CenterX, Ground, KidZ), 180f);
            var mom = HomeSceneBuilder.Npc(people, BlockyCharacterBuilder.Build(MessaCast.Marilu()), "Marilù", "marilu", new Vector3(CenterX - 0.52f, Ground, KidZ + 0.5f), 172f);
            var dad = HomeSceneBuilder.Npc(people, BlockyCharacterBuilder.Build(MessaCast.Giustino()), "Giustino", "giustino", new Vector3(CenterX + 0.56f, Ground, KidZ + 0.5f), 188f);

            // Leone ai piedi del figliolo, un po' di lato, verso la camera
            var dog = Object.FindFirstObjectByType<Dog>();
            if (dog != null)
            {
                dog.transform.position = new Vector3(CenterX - 0.5f, Ground, KidZ - 0.45f);
                dog.transform.rotation = Quaternion.Euler(0f, 158f, 0f);
            }

            Storm(root);

            // la camera: dall'altra parte del cortile, all'altezza di chi fa la foto, un po' all'insù
            var camGo = new GameObject("Camera della copertina");
            camGo.transform.SetParent(root, false);
            camGo.transform.position = new Vector3(CenterX, 1.3f, -13f);
            camGo.transform.rotation = Quaternion.Euler(-9f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1500f;
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";

            var shot = root.gameObject.AddComponent<CoverShot>();
            shot.cam = cam;
            shot.kid = kid; shot.mom = mom; shot.dad = dad;
            shot.dog = dog != null ? dog.transform : null;

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), CoverScene);
            Debug.Log("[Copertina] Scena creata: " + CoverScene + ". Vado in Play per scattare la foto e l'icona...");
            SessionState.SetBool(IconPending, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("FantaLandia Messa/Rifai la foto della copertina")]
        public static void Shoot()
        {
            if (!File.Exists(CoverScene)) { Build(); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != CoverScene) EditorSceneManager.OpenScene(CoverScene, OpenSceneMode.Single);
            SessionState.SetBool(IconPending, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("FantaLandia Messa/Usa l'icona nel gioco")]
        public static void UseIcon()
        {
            AssetDatabase.ImportAsset(CoverShot.IconAsset, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(CoverShot.IconAsset) as TextureImporter;
            if (imp == null) { Debug.LogWarning("[Copertina] Non trovo l'icona: fai prima \"Crea copertina\" o \"Rifai la foto della copertina\"."); return; }
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = true;
            imp.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CoverShot.IconAsset);
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
            Debug.Log("[Copertina] Icona del gioco impostata (Project Settings > Player > Default Icon): " + CoverShot.IconAsset);
        }

        const string IconPending = "FantaLandia.Copertina.IconaDaImpostare";

        /// <summary>Quando la foto è fatta e si esce dal Play, l'icona nuova va da sola nelle impostazioni del gioco.</summary>
        [InitializeOnLoadMethod]
        static void WatchPlayMode()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(IconPending, false)) return;
                SessionState.SetBool(IconPending, false);
                if (File.Exists(CoverShot.IconAsset)) UseIcon();
            };
        }

        /// <summary>
        /// La tempesta che arriva da dietro la casa: un banco di nuvoloni scuri basso sui campi, che spunta ai lati della
        /// casa e appena sopra il tetto; sopra, il cielo resta sereno (lì va il titolo). Sotto, qualche velo di pioggia.
        /// </summary>
        static void Storm(Transform parent)
        {
            var g = new GameObject("La tempesta dietro la casa").transform;
            g.SetParent(parent, false);
            var shades = new[] { Unlit("Copertina nuvola 1", new Color(0.21f, 0.23f, 0.27f)), Unlit("Copertina nuvola 2", new Color(0.27f, 0.29f, 0.33f)), Unlit("Copertina nuvola 3", new Color(0.34f, 0.36f, 0.4f)) };
            var rng = new System.Random(5);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 60; i++)
            {
                float k = (float)rng.NextDouble();
                var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                c.name = "Nuvolone";
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.transform.SetParent(g, false);
                c.transform.position = new Vector3(R(-55f, 70f), Mathf.Lerp(12f, 36f, k * k), R(60f, 100f));
                c.transform.localScale = new Vector3(R(22f, 46f), R(9f, 18f), R(16f, 28f));
                var r = c.GetComponent<MeshRenderer>();
                r.sharedMaterial = shades[k < 0.35f ? 0 : k < 0.7f ? 1 : 2];     // più scure in basso
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            // i veli di pioggia sotto le nuvole
            var rain = Unlit("Copertina velo di pioggia", new Color(0.25f, 0.27f, 0.31f, 0.28f), true);
            for (int i = 0; i < 9; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Velo di pioggia";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(g, false);
                q.transform.position = new Vector3(R(-45f, 60f), 7f, R(65f, 85f));
                q.transform.rotation = Quaternion.Euler(0f, 0f, R(-6f, 6f));
                q.transform.localScale = new Vector3(R(10f, 22f), 16f, 1f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = rain;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static Material Unlit(string name, Color color, bool transparent = false)
        {
            const string folder = "Assets/_Project/Messa/Generated";
            EditorAssetUtil.EnsureFolder(folder);
            string path = $"{folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.SetColor("_BaseColor", color);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
