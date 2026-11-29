using System.Collections.Generic;
using FantaLandia.Characters.Body;
using FantaLandia.EditorTools;
using FantaLandia.Horror.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FantaLandia.Fisica.EditorTools
{
    /// <summary>
    /// Blockout del laboratorio di fisica: un grande pavimento a scacchi (quadretti da 1 m) con cinque zone attorno
    /// al punto di partenza. Tutto grigio e a blocchi: serve a provare spazi, misure e movimento prima delle
    /// simulazioni vere.
    ///   ACQUA  (nord-ovest)  vasca profonda 3 m con rampa e pontile
    ///   FUOCO  (nord-est)    falò, legna, capanno di legno, prato secco
    ///   NEVE   (sud-ovest)   neve alta 35 cm, collinetta, abeti, pupazzo
    ///   FANGO  (sud-est)     fossa di fango (si affonda 40 cm), passerella di assi
    ///   FISICA (nord)        rampa con palle, piramide di casse, domino, altalena a bilico, pendolo, pesi diversi
    /// Menu: FantaLandia Fisica > Crea laboratorio (blockout).
    /// </summary>
    public static class LabSceneBuilder
    {
        const string Folder = "Assets/_Project/Fisica";
        const string ScenePath = Folder + "/Scenes/Laboratorio.unity";
        const float Tile = 10f, Half = 70f, GroundDepth = 4f;

        // le buche nel pavimento (in metri): la vasca e la fossa di fango
        static readonly Rect Pool = new Rect(-50f, 10f, 20f, 20f);
        static readonly Rect MudPit = new Rect(30f, -40f, 20f, 20f);
        const float PoolFloor = -3f, WaterLevel = -0.35f, MudFloor = -0.45f, MudLevel = -0.05f, SnowLevel = 0.35f;

        static Material grid, concrete, water, poolTile, snow, mud, wood, darkWood, stone, scorched, grass, fireGlow, crate, metal, rubber, cardboard, signMat, orange, blue;

        [MenuItem("FantaLandia Fisica/Crea laboratorio (blockout)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) Object.DestroyImmediate(c.gameObject);
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.name = "Sole";
                sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                sun.intensity = 1.25f;
                sun.shadows = LightShadows.Soft;
            }
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;

            Materials();
            var root = new GameObject("Laboratorio").transform;
            Ground(Group("Pavimento", root));
            Hub(Group("Partenza", root));
            Water(Group("Zona ACQUA", root));
            Fire(Group("Zona FUOCO", root));
            Snow(Group("Zona NEVE", root));
            Mud(Group("Zona FANGO", root));
            PhysicsZone(Group("Zona FISICA", root));
            var player = Player(new Vector3(0f, 0.05f, -4f), 0f);
            var hud = new GameObject("Scritte (HUD)").AddComponent<LabHud>();
            hud.player = player;

            System.IO.Directory.CreateDirectory(Folder + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); // su questo ramo la build parte dal laboratorio
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[FantaLandia Fisica] Laboratorio creato: " + ScenePath);
        }

        // ------------------------------------------------------------------ materiali

        static void Materials()
        {
            grid = GridMaterial("Fisica Griglia", new Color(0.62f, 0.63f, 0.65f), new Color(0.52f, 0.53f, 0.55f), Tile);
            concrete = EditorAssetUtil.Mat("Fisica Cemento", new Color(0.45f, 0.46f, 0.48f), 0.1f);
            water = EditorAssetUtil.Glass("Fisica Acqua", new Color(0.18f, 0.45f, 0.62f), 0.55f);
            poolTile = GridMaterial("Fisica Piastrelle vasca", new Color(0.55f, 0.72f, 0.8f), new Color(0.47f, 0.63f, 0.72f), 1f);
            snow = EditorAssetUtil.Mat("Fisica Neve", new Color(0.93f, 0.95f, 0.98f), 0.25f);
            mud = EditorAssetUtil.Mat("Fisica Fango", new Color(0.26f, 0.18f, 0.11f), 0.55f);
            wood = EditorAssetUtil.Mat("Fisica Legno", new Color(0.55f, 0.38f, 0.22f), 0.15f);
            darkWood = EditorAssetUtil.Mat("Fisica Legno scuro", new Color(0.33f, 0.22f, 0.13f), 0.1f);
            stone = EditorAssetUtil.Mat("Fisica Pietra", new Color(0.4f, 0.4f, 0.42f), 0.05f);
            scorched = EditorAssetUtil.Mat("Fisica Terra bruciata", new Color(0.24f, 0.21f, 0.19f), 0.05f);
            grass = EditorAssetUtil.Mat("Fisica Erba secca", new Color(0.55f, 0.55f, 0.27f), 0.05f);
            fireGlow = EditorAssetUtil.Emissive("Fisica Fiamma (segnaposto)", new Color(1f, 0.45f, 0.1f), 3f);
            crate = EditorAssetUtil.Mat("Fisica Cassa", new Color(0.78f, 0.55f, 0.28f), 0.1f);
            metal = EditorAssetUtil.Mat("Fisica Metallo pesante", new Color(0.3f, 0.32f, 0.36f), 0.6f);
            rubber = EditorAssetUtil.Mat("Fisica Palla", new Color(0.85f, 0.2f, 0.2f), 0.4f);
            cardboard = EditorAssetUtil.Mat("Fisica Cartone", new Color(0.8f, 0.7f, 0.5f), 0.05f);
            signMat = EditorAssetUtil.Mat("Fisica Cartello", new Color(0.12f, 0.13f, 0.15f), 0.2f);
            orange = EditorAssetUtil.Mat("Fisica Arancione prototipo", new Color(0.95f, 0.5f, 0.12f), 0.2f);
            blue = EditorAssetUtil.Mat("Fisica Blu prototipo", new Color(0.2f, 0.45f, 0.85f), 0.2f);
        }

        /// <summary>Materiale a scacchi: 'tiles' quadretti da 1 m su una faccia lunga 'tiles' metri.</summary>
        static Material GridMaterial(string name, Color a, Color b, float tiles)
        {
            string texPath = $"{Folder}/Generated/{name}.asset";
            EditorAssetUtil.EnsureFolder(Folder + "/Generated");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                const int S = 64;
                tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
                var px = new Color[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        bool odd = (x < S / 2) ^ (y < S / 2);
                        Color c = odd ? a : b;
                        if (x == 0 || y == 0) c *= 0.85f; // la riga sottile tra un metro e l'altro
                        c.a = 1f;
                        px[y * S + x] = c;
                    }
                tex.SetPixels(px);
                tex.Apply(true);
                AssetDatabase.CreateAsset(tex, texPath);
            }
            Material m = EditorAssetUtil.Mat(name, Color.white, 0.1f);
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", new Vector2(tiles * 0.5f, tiles * 0.5f)); }
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(tiles * 0.5f, tiles * 0.5f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ pavimento

        /// <summary>Piastre da 10 m (spesse 4 m), tranne dove ci sono la vasca e la fossa di fango.</summary>
        static void Ground(Transform g)
        {
            for (float x = -Half; x < Half; x += Tile)
                for (float z = -Half; z < Half; z += Tile)
                {
                    var c = new Vector2(x + Tile * 0.5f, z + Tile * 0.5f);
                    if (Pool.Contains(c) || MudPit.Contains(c)) continue;
                    Box("Piastra", g, new Vector3(c.x, -GroundDepth * 0.5f, c.y), new Vector3(Tile, GroundDepth, Tile), grid);
                }
            // un bordo basso tutto attorno: non si cade fuori dal mondo
            foreach (var (pos, size) in new[] {
                (new Vector3(0f, 0.5f, Half + 0.5f), new Vector3(Half * 2f + 2f, 1f, 1f)), (new Vector3(0f, 0.5f, -Half - 0.5f), new Vector3(Half * 2f + 2f, 1f, 1f)),
                (new Vector3(Half + 0.5f, 0.5f, 0f), new Vector3(1f, 1f, Half * 2f)), (new Vector3(-Half - 0.5f, 0.5f, 0f), new Vector3(1f, 1f, Half * 2f)) })
                Box("Bordo", g, pos, size, concrete);
        }

        static void Hub(Transform g)
        {
            Box("Pedana di partenza", g, new Vector3(0f, 0.05f, -4f), new Vector3(4f, 0.1f, 4f), blue);
            Sign(g, "ACQUA", new Vector3(-26f, 0f, 8f), -45f);
            Sign(g, "FUOCO", new Vector3(26f, 0f, 8f), 45f);
            Sign(g, "NEVE", new Vector3(-26f, 0f, -18f), -135f);
            Sign(g, "FANGO", new Vector3(26f, 0f, -18f), 135f);
            Sign(g, "FISICA", new Vector3(0f, 0f, 16f), 0f);
        }

        // ------------------------------------------------------------------ zone

        static void Water(Transform g)
        {
            float x0 = Pool.xMin, x1 = Pool.xMax, z0 = Pool.yMin, z1 = Pool.yMax;
            // fondo profondo e rampa che sale verso il bordo est (pendenza ~20°)
            Box("Fondo vasca", g, new Vector3((x0 - 38f) * 0.5f, PoolFloor - 0.5f, (z0 + z1) * 0.5f), new Vector3(-38f - x0, 1f, z1 - z0), poolTile); // da x -50 a -38, poi la rampa fino al bordo (x -30)
            float rampLen = Mathf.Sqrt(8f * 8f + 3f * 3f);
            var ramp = Box("Rampa nella vasca", g, new Vector3(-34f, PoolFloor * 0.5f - 0.25f, (z0 + z1) * 0.5f), new Vector3(rampLen, 0.5f, z1 - z0), poolTile);
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(3f, 8f) * Mathf.Rad2Deg);
            // la superficie dell'acqua (solo da vedere: ci si entra)
            var surface = Box("Superficie dell'acqua", g, new Vector3((x0 + x1) * 0.5f, WaterLevel - 0.02f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.04f, z1 - z0), water);
            Object.DestroyImmediate(surface.GetComponent<Collider>());
            surface.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // pontile sul lato nord, con i pali nell'acqua
            Box("Pontile", g, new Vector3(-45f, -0.1f, 25f), new Vector3(2f, 0.2f, 10f), wood);
            for (float z = 21f; z <= 29f; z += 4f)
                foreach (float x in new[] { -45.9f, -44.1f })
                    Box("Palo", g, new Vector3(x, (PoolFloor - 0.2f) * 0.5f, z), new Vector3(0.2f, -PoolFloor, 0.2f), darkWood);
            // cose da far galleggiare (per ora affondano: il galleggiamento arriva con la simulazione)
            Prop(g, "Cassa di legno (galleggerà)", PrimitiveType.Cube, new Vector3(-46f, PoolFloor + 0.4f, 15f), Vector3.one * 0.8f, crate, 25f);
            Prop(g, "Cassa di legno (galleggerà)", PrimitiveType.Cube, new Vector3(-41f, PoolFloor + 0.4f, 18f), Vector3.one * 0.8f, crate, 25f);
            Prop(g, "Palla (galleggerà)", PrimitiveType.Sphere, new Vector3(-36f, -1f, 14f), Vector3.one * 0.6f, rubber, 2f);
            Prop(g, "Blocco di metallo (affonda)", PrimitiveType.Cube, new Vector3(-48f, PoolFloor + 0.3f, 27f), Vector3.one * 0.6f, metal, 300f);
            Zone(g, LabMatter.Acqua, "ACQUA", "Vasca profonda 3 m con una rampa per entrare. Qui arriveranno galleggiamento, onde, schizzi e nuoto.",
                 new Vector3((x0 + x1) * 0.5f, (PoolFloor + 0.4f) * 0.5f - 0.2f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, -PoolFloor + 0.4f, z1 - z0), 0.5f, WaterLevel);
            Label(g, "ACQUA", new Vector3(-40f, 4f, 31f));
        }

        static void Fire(Transform g)
        {
            Box("Terra bruciata", g, new Vector3(40f, 0.01f, 20f), new Vector3(20f, 0.02f, 20f), scorched);
            // falò: cerchio di pietre, legna incrociata, fiamma segnaposto e luce
            Vector3 fire = new Vector3(40f, 0f, 18f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                var s = Box("Pietra", g, fire + new Vector3(Mathf.Cos(a) * 1.1f, 0.15f, Mathf.Sin(a) * 1.1f), new Vector3(0.45f, 0.3f, 0.35f), stone);
                s.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            for (int i = 0; i < 4; i++)
            {
                var log = Box("Legno del falò", g, fire + new Vector3(0f, 0.12f + i * 0.08f, 0f), new Vector3(1.3f, 0.14f, 0.14f), darkWood);
                log.transform.rotation = Quaternion.Euler(0f, i * 45f, 0f);
            }
            var flame = Box("Fiamma (segnaposto)", g, fire + new Vector3(0f, 0.65f, 0f), new Vector3(0.5f, 0.9f, 0.5f), fireGlow);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            var l = new GameObject("Luce del fuoco").AddComponent<Light>();
            l.transform.SetParent(g, false);
            l.transform.position = fire + Vector3.up * 1.2f;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.2f);
            l.intensity = 3f;
            l.range = 9f;
            l.shadows = LightShadows.Soft;
            // legna da ardere (si può spingere), prato secco, capanno di assi, barile
            for (int i = 0; i < 6; i++)
            {
                var log = Prop(g, "Ciocco (brucerà)", PrimitiveType.Cylinder, new Vector3(33f + (i % 3) * 0.32f, 0.16f + (i / 3) * 0.3f, 13f), new Vector3(0.3f, 0.6f, 0.3f), darkWood, 8f);
                log.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Box("Prato secco (brucerà)", g, new Vector3(34.5f, 0.03f, 25.5f), new Vector3(7f, 0.06f, 7f), grass);
            Hut(g, new Vector3(45f, 0f, 26f));
            Prop(g, "Barile (brucerà)", PrimitiveType.Cylinder, new Vector3(37f, 0.5f, 28f), new Vector3(0.6f, 0.5f, 0.6f), darkWood, 30f);
            Zone(g, LabMatter.Fuoco, "FUOCO", "Falò, legna, erba secca e un capanno di legno. Qui arriveranno fiamme che si propagano, fumo, calore e acqua che le spegne.",
                 new Vector3(40f, 1.5f, 20f), new Vector3(20f, 3f, 20f), 1f, 0f);
            Label(g, "FUOCO", new Vector3(40f, 4f, 31f));
        }

        static void Hut(Transform g, Vector3 at)
        {
            var hut = Group("Capanno di legno (brucerà)", g);
            hut.position = at;
            Box("Parete dietro", hut, at + new Vector3(0f, 1.1f, 1.5f), new Vector3(3f, 2.2f, 0.12f), wood);
            Box("Parete sinistra", hut, at + new Vector3(-1.5f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 3f), wood);
            Box("Parete destra", hut, at + new Vector3(1.5f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 3f), wood);
            Box("Parete davanti sx", hut, at + new Vector3(-1f, 1.1f, -1.5f), new Vector3(1f, 2.2f, 0.12f), wood);
            Box("Parete davanti dx", hut, at + new Vector3(1f, 1.1f, -1.5f), new Vector3(1f, 2.2f, 0.12f), wood);
            Box("Architrave", hut, at + new Vector3(0f, 2f, -1.5f), new Vector3(1f, 0.4f, 0.12f), wood);
            var roof = Box("Tetto", hut, at + new Vector3(0f, 2.4f, 0f), new Vector3(3.4f, 0.12f, 3.6f), darkWood);
            roof.transform.rotation = Quaternion.Euler(-8f, 0f, 0f);
        }

        static void Snow(Transform g)
        {
            // neve alta 35 cm: ci si affonda (il pavimento sotto è il terreno), per le impronte che verranno
            var layer = Box("Manto di neve", g, new Vector3(-40f, SnowLevel * 0.5f, -30f), new Vector3(20f, SnowLevel, 20f), snow);
            Object.DestroyImmediate(layer.GetComponent<Collider>());
            // collinetta (si sale e si scende scivolando, più avanti)
            var hill = Box("Collinetta di neve", g, new Vector3(-46f, 0.6f, -36f), new Vector3(8f, 3f, 6f), snow);
            hill.transform.rotation = Quaternion.Euler(0f, 0f, 18f);
            hill.transform.position = new Vector3(-46f, -0.6f, -36f);
            foreach (var p in new[] { new Vector3(-48f, 0f, -24f), new Vector3(-33f, 0f, -38f), new Vector3(-35f, 0f, -23f), new Vector3(-44f, 0f, -27f) })
                Pine(g, p);
            // pupazzo di neve (tre palle)
            Vector3 sm = new Vector3(-37f, 0f, -31f);
            Sphere(g, "Pupazzo (base)", sm + Vector3.up * 0.45f, 0.9f, snow);
            Sphere(g, "Pupazzo (pancia)", sm + Vector3.up * 1.15f, 0.65f, snow);
            Sphere(g, "Pupazzo (testa)", sm + Vector3.up * 1.65f, 0.42f, snow);
            Prop(g, "Palla di neve", PrimitiveType.Sphere, new Vector3(-39f, 0.2f, -27f), Vector3.one * 0.3f, snow, 1f);
            Zone(g, LabMatter.Neve, "NEVE", "Neve alta 35 cm, una collinetta, abeti e un pupazzo. Qui arriveranno impronte, solchi, neve che si accumula e palle di neve.",
                 new Vector3(-40f, 1.5f, -30f), new Vector3(20f, 3f, 20f), 0.65f, SnowLevel);
            Label(g, "NEVE", new Vector3(-40f, 4f, -19f));
        }

        static void Pine(Transform g, Vector3 at)
        {
            var t = Group("Abete", g);
            Box("Tronco", t, at + Vector3.up * 0.75f, new Vector3(0.3f, 1.5f, 0.3f), darkWood);
            Material green = EditorAssetUtil.Mat("Fisica Abete", new Color(0.16f, 0.32f, 0.2f), 0.05f);
            for (int i = 0; i < 4; i++)
            {
                float s = 2.4f - i * 0.5f;
                var layer = Box("Rami", t, at + Vector3.up * (1.4f + i * 0.75f), new Vector3(s, 0.7f, s), green);
                layer.transform.rotation = Quaternion.Euler(0f, 45f * i, 0f);
                var cap = Box("Neve sui rami", t, at + Vector3.up * (1.78f + i * 0.75f), new Vector3(s * 0.8f, 0.08f, s * 0.8f), snow);
                cap.transform.rotation = layer.transform.rotation;
                Object.DestroyImmediate(cap.GetComponent<Collider>());
            }
        }

        static void Mud(Transform g)
        {
            float x0 = MudPit.xMin, x1 = MudPit.xMax, z0 = MudPit.yMin, z1 = MudPit.yMax;
            Vector3 c = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            // il fondo duro su cui si cammina e il fango sopra (senza collisione): si affonda di 40 cm
            Box("Fondo della fossa", g, new Vector3(c.x, MudFloor - 0.5f, c.z), new Vector3(x1 - x0, 1f, z1 - z0), scorched);
            var top = Box("Fango", g, new Vector3(c.x, (MudFloor + MudLevel) * 0.5f, c.z), new Vector3(x1 - x0, MudLevel - MudFloor, z1 - z0), mud);
            Object.DestroyImmediate(top.GetComponent<Collider>());
            // passerella di assi che attraversa la fossa
            for (float x = x0 + 0.2f; x < x1; x += 0.45f)
            {
                var plank = Box("Asse", g, new Vector3(x, 0f, c.z), new Vector3(0.4f, 0.08f, 1.2f), wood);
                plank.transform.rotation = Quaternion.Euler(0f, Random.Range(-4f, 4f), 0f);
            }
            Prop(g, "Cassa nel fango", PrimitiveType.Cube, new Vector3(36f, MudFloor + 0.4f, -24f), Vector3.one * 0.8f, crate, 25f);
            Prop(g, "Pneumatico (segnaposto)", PrimitiveType.Cylinder, new Vector3(44f, MudFloor + 0.15f, -36f), new Vector3(0.9f, 0.15f, 0.9f), signMat, 15f);
            Zone(g, LabMatter.Fango, "FANGO", "Fossa di fango: si affonda di 40 cm e si va piano. Qui arriveranno risucchio, schizzi, impronte e oggetti che sprofondano.",
                 new Vector3(c.x, 1f, c.z), new Vector3(x1 - x0, 3f, z1 - z0), 0.45f, MudLevel);
            Label(g, "FANGO", new Vector3(40f, 4f, -19f));
        }

        static void PhysicsZone(Transform g)
        {
            // rampa con le palle in cima
            var ramp = Box("Rampa", g, new Vector3(-10f, 1f, 30f), new Vector3(4f, 0.3f, 10.4f), orange);
            ramp.transform.rotation = Quaternion.Euler(-11.5f, 0f, 0f);
            Box("Piattaforma in cima", g, new Vector3(-10f, 1f, 37f), new Vector3(4f, 2f, 4f), orange);
            for (int i = 0; i < 4; i++)
                Prop(g, "Palla", PrimitiveType.Sphere, new Vector3(-11.4f + i * 0.9f, 2.4f, 37f), Vector3.one * (0.4f + i * 0.12f), rubber, 1f + i * 2f);
            // piramide di casse
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 4 - row; i++)
                    Prop(g, "Cassa", PrimitiveType.Cube, new Vector3(3f + i * 0.82f + row * 0.41f, 0.4f + row * 0.8f, 26f), Vector3.one * 0.8f, crate, 20f);
            // domino
            for (int i = 0; i < 16; i++)
                Prop(g, "Tessera del domino", PrimitiveType.Cube, new Vector3(-2f + i * 0.55f, 0.6f, 42f), new Vector3(0.12f, 1.2f, 0.6f), blue, 3f);
            // altalena a bilico (asse incernierata al centro)
            Vector3 pivot = new Vector3(-10f, 0.7f, 47f);
            Box("Fulcro", g, pivot - Vector3.up * 0.35f, new Vector3(0.5f, 0.7f, 0.8f), concrete);
            var plank = Prop(g, "Asse del bilico", PrimitiveType.Cube, pivot + Vector3.up * 0.1f, new Vector3(5f, 0.15f, 0.7f), wood, 40f);
            var hinge = plank.AddComponent<HingeJoint>();
            hinge.anchor = new Vector3(0f, -0.5f, 0f);
            hinge.axis = Vector3.forward;
            hinge.useLimits = true;
            hinge.limits = new JointLimits { min = -18f, max = 18f };
            Prop(g, "Cassa sul bilico", PrimitiveType.Cube, pivot + new Vector3(2f, 0.6f, 0f), Vector3.one * 0.6f, crate, 15f);
            // pendolo: telaio e palla pesante appesa
            Vector3 top = new Vector3(8f, 4f, 50f);
            Box("Palo sinistro", g, new Vector3(6f, 2f, 50f), new Vector3(0.25f, 4f, 0.25f), concrete);
            Box("Palo destro", g, new Vector3(10f, 2f, 50f), new Vector3(0.25f, 4f, 0.25f), concrete);
            Box("Traversa", g, top, new Vector3(4.25f, 0.25f, 0.25f), concrete);
            var bob = Prop(g, "Palla del pendolo", PrimitiveType.Sphere, top + Vector3.down * 2.6f + Vector3.back * 1.5f, Vector3.one * 0.7f, metal, 60f);
            var pend = bob.AddComponent<HingeJoint>();
            pend.autoConfigureConnectedAnchor = false;
            pend.anchor = bob.transform.InverseTransformPoint(top);
            pend.connectedAnchor = top;
            pend.axis = Vector3.right;
            // pesante contro leggero, scalini
            Prop(g, "Cubo di metallo (400 kg)", PrimitiveType.Cube, new Vector3(-4f, 0.6f, 34f), Vector3.one * 1.2f, metal, 400f);
            Prop(g, "Scatola di cartone (2 kg)", PrimitiveType.Cube, new Vector3(-2f, 0.35f, 34f), Vector3.one * 0.7f, cardboard, 2f);
            for (int i = 0; i < 6; i++)
                Box("Scalino", g, new Vector3(12f, 0.15f + i * 0.15f, 28f + i * 0.35f), new Vector3(3f, 0.3f + i * 0.3f, 0.35f), concrete)
                    .transform.position = new Vector3(12f, (0.3f + i * 0.3f) * 0.5f, 28f + i * 0.35f);
            Zone(g, LabMatter.Fisica, "FISICA", "Rampa con palle, piramide di casse, domino, bilico, pendolo e pesi diversi: spingili camminandoci contro.",
                 new Vector3(0f, 2.5f, 38f), new Vector3(30f, 5f, 30f), 1f, 0f);
            Label(g, "FISICA", new Vector3(0f, 5f, 54f));
        }

        // ------------------------------------------------------------------ personaggio

        static LabPlayer Player(Vector3 position, float yaw)
        {
            var root = new GameObject("Muark (giocatore)");
            root.layer = 2;
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.farClipPlane = 600f;
            camGo.AddComponent<AudioListener>();
            HorrorVisuals.SetupCamera(cam);

            GameObject prefab = HorrorCast.BuildAll()["muark"];
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "Corpo";
            model.transform.SetParent(root.transform, false);

            var p = root.AddComponent<LabPlayer>();
            p.cam = cam;
            p.body = model.GetComponent<BodyRig>();
            return p;
        }

        // ------------------------------------------------------------------ pezzi

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.isStatic = true;
            return go;
        }

        static GameObject Sphere(Transform parent, string name, Vector3 center, float diameter, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.isStatic = true;
            return go;
        }

        /// <summary>Un oggetto con fisica (corpo rigido) che si può spingere e far cadere.</summary>
        static GameObject Prop(Transform parent, string name, PrimitiveType type, Vector3 center, Vector3 size, Material m, float mass)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return go;
        }

        static void Zone(Transform parent, LabMatter kind, string title, string description, Vector3 center, Vector3 size, float speed, float surfaceY)
        {
            var go = new GameObject("Volume zona " + title);
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var z = go.AddComponent<LabZone>();
            z.kind = kind;
            z.title = title;
            z.description = description;
            z.speedFactor = speed;
            z.surfaceY = surfaceY;
        }

        /// <summary>Cartello con freccia all'incrocio, girato verso la sua zona.</summary>
        static void Sign(Transform parent, string text, Vector3 at, float yaw)
        {
            var t = Group("Cartello " + text, parent);
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var post = Box("Palo", t, at + Vector3.up * 1f, new Vector3(0.12f, 2f, 0.12f), signMat);
            var board = Box("Tabella", t, at + Vector3.up * 2.1f, new Vector3(2.2f, 0.6f, 0.08f), signMat);
            board.transform.rotation = t.rotation;
            Text(t, text, at + Vector3.up * 2.1f + t.rotation * new Vector3(0f, 0f, -0.05f), t.rotation, 0.09f, Color.white);
        }

        /// <summary>Scritta grande sospesa sopra una zona (si legge da lontano).</summary>
        static void Label(Transform parent, string text, Vector3 at)
        {
            // girata verso il punto di partenza (al centro): si legge arrivando
            Vector3 toHub = -new Vector3(at.x, 0f, at.z);
            Text(parent, text, at, Quaternion.LookRotation(-toHub.normalized, Vector3.up), 0.4f, new Color(1f, 1f, 1f, 0.9f));
        }

        static TextMesh Text(Transform parent, string text, Vector3 at, Quaternion rot, float size, Color color)
        {
            var go = new GameObject("Scritta " + text);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, rot); // si legge guardando verso +Z della rotazione
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = f;
            go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
            return tm;
        }
    }
}
