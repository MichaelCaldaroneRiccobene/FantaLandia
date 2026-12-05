using System.Linq;
using System.Collections.Generic;
using FantaLandia.EditorTools;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.EditorTools;
using FantaLandia.Horror.Interaction;
using FantaLandia.Horror.Player;
using FantaLandia.Horror.Story;
using FantaLandia.Horror.UI;
using FantaLandia.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using static FantaLandia.Horror.EditorTools.HouseKit;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Capitolo 3 – La stazione di servizio, di notte sotto la pioggia battente: blocchi di cemento fuori, piastrelle e
    /// pannelli dentro, frighi pieni di bottiglie, scaffali pieni di confezioni, la cassa col registratore e le sigarette,
    /// la radio, la pensilina rossa e bianca con le pompe, il cartello dei prezzi, i lampioni. Porte che si aprono,
    /// NavMesh, personaggi al loro posto, segnaposti della storia.
    ///
    /// Nord (+Z) è l'alto dello schizzo. Il minimarket va da x 0 a 16 e da z 0 (facciata con vetrine ed entrata) a 10,
    /// con gli angoli a est smussati. Dentro: il magazzino (lo scabuzzino) nell'angolo nord-ovest con la porta sul
    /// retro, i frighi lungo il muro ovest, due file di scaffali in mezzo, il bancone della cassa a L sul lato est con
    /// il retrocassa e la radio, la porta laterale verso il posteggio dei dipendenti. Fuori: la pensilina con le pompe
    /// davanti all'entrata (lì è ferma la macchina della mamma, guidata dal papà), la strada a sud da est a ovest,
    /// il posteggio con tre macchine a est (muso a nord), i campi tutto intorno.
    ///
    /// Menu: FantaLandia Messa > Crea capitolo 3 (la stazione di servizio).
    /// </summary>
    public static class StationSceneBuilder
    {
        const string Folder = "Assets/_Project/Messa";
        const string ScenePath = Folder + "/Scenes/Messa_Capitolo3.unity";

        const float X0 = 0f, X1 = 16f, Z0 = 0f, Z1 = 10f;
        const float ET = 0.25f, IT = 0.12f, F0 = 0.15f, H = 3.3f;
        // gli smussi a est: sud-est da (14.5, 0) a (16, 2); nord-est da (16, 8.2) a (15, 10)
        const float SeX = 14.5f, SeZ = 2f, NeZ = 8.2f, NeX = 15f;
        const float StoreZ = 7.25f, StoreX = 7.5f;           // il magazzino
        const float CounterX = 13.6f, CounterZ0 = 3.9f, CounterZ1 = 8.9f;

        static Material wallOut, wallIn, floorMat, ceiling, furniture, furnitureDark, cooler, glassMat, doorMat, roofMat,
                        asphalt, asphaltDark, lineMat, grassMat, concrete, pumpMat, canopyMat, signMat, lampMat;

        [MenuItem("FantaLandia Messa/Crea capitolo 3 (la stazione di servizio)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            Materials();

            var world = new GameObject("Mondo").transform;
            Night(world);
            Ground(Group("Strada, piazzale e campi", world));
            var shop = Group("Minimarket", world);
            Structure(Group("Struttura", shop), out var doors);
            Interior(Group("Arredamento (volumi)", shop));
            Lights(Group("Luci del negozio", shop));
            Forecourt(Group("Pensilina e pompe", world));
            Cars(Group("Macchine", world));
            Grime(Group("Sporco", world));
            BuildNavMesh();

            // --- personaggi (al loro posto all'inizio: la coda alla cassa)
            Dictionary<string, GameObject> cast = MessaCast.BuildAll();
            var people = Group("Personaggi", world);
            var dad = Npc(people, cast["giustino"], "Giustino", "giustino", new Vector3(11.6f, F0, 3.8f), 75f);
            var customer = Npc(people, cast["cliente"], "Uomo in fila", "cliente", new Vector3(12.6f, F0, 4.9f), 80f);
            var girl = Npc(people, cast["cassiera"], "Cassiera", "cassiera", new Vector3(14.6f, F0, 5.6f), -90f);
            var clerk = Npc(people, cast["commesso"], "Commesso", "commesso", new Vector3(14.6f, F0, 7.4f), -100f);
            ChurchSceneBuilder.Player(cast["figliolo"], new Vector3(11.0f, F0 + 0.06f, 3.25f), 70f);
            Markers(Group("Segnaposti della storia", world));
            Creature creature = BuildCreature(people);
            Transform gun = BuildRevolver(world);

            var fpc = Object.FindFirstObjectByType<FirstPersonController>();
            if (fpc != null)
            {
                fpc.gameObject.AddComponent<FootFx>();
                var pause = fpc.gameObject.AddComponent<NotebookMenu>();
                pause.handFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Horror/UI/Fonts/Kalam-Regular.ttf");
                pause.openOnStart = false;
                pause.squaredPaper = true;
                pause.pauseMenu = true;
                pause.diaryTitle = "I miei appunti";
                pause.diarySubtitle = "La stazione di servizio · Capitolo 3";
            }
            var fx = new GameObject("Effetti a particelle").AddComponent<MessaFx>();
            fx.transform.SetParent(world, false);
            fx.softMaterial = ChurchSceneBuilder.ParticleMat("Messa Particella morbida", ChurchSceneBuilder.SoftDot());
            fx.bitMaterial = ChurchSceneBuilder.ParticleMat("Messa Particella quadrata", Texture2D.whiteTexture);
            fx.churchInside = new Bounds(new Vector3(0f, -500f, 0f), Vector3.one);

            // la pioggia battente (non piove nel negozio né sotto la pensilina)
            var rainGo = new GameObject("Pioggia");
            rainGo.transform.SetParent(world, false);
            var rainFx = rainGo.AddComponent<RainFx>();
            rainFx.dropMaterial = ChurchSceneBuilder.ParticleMat("Cap2 Goccia di pioggia", Texture2D.whiteTexture);
            rainFx.splashMaterial = fx.softMaterial;
            rainFx.heavy = true;
            rainFx.noRain = new Collider[]
            {
                NoRainBox(world, "Sotto il tetto (niente pioggia)", new Vector3(X0 - 0.3f, 0f, Z0 - 0.3f), new Vector3(X1 + 0.3f, 7f, Z1 + 0.3f)),
                NoRainBox(world, "Sotto la pensilina (niente pioggia)", new Vector3(2.4f, 0f, -8.8f), new Vector3(14.2f, 5f, -3.4f)),
            };

            var dir = new GameObject("Regia capitolo 3").AddComponent<StationDirector>();
            dir.shop = new Vector4(X0, Z0, X1, Z1);
            dir.giustino = dad; dir.cliente = customer; dir.cassiera = girl; dir.commesso = clerk;
            dir.frontLeft = doors[0]; dir.frontRight = doors[1]; dir.backDoor = doors[2]; dir.storeDoor = doors[3]; dir.sideDoor = doors[4];
            dir.creatureTemplate = creature;
            dir.revolver = gun;
            dir.rain = rainFx;
            dir.bloodMaterial = MessaGrime.Blood();
            dir.groceries = groceryItems.ToArray();
            // i suoni registrati della paura (gli stessi del capitolo 2): lo sparo, il battito, il respiro affannato
            var snd = new GameObject("Suoni registrati (paura)").AddComponent<HomeSounds>();
            snd.transform.SetParent(world, false);
            AudioClip Gn(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ChurchSceneBuilder.Recorded}/{n}.ogg");
            snd.gunshot = ChurchSceneBuilder.Rec("revolver") ?? ChurchSceneBuilder.Rec("revolver sparo");
            snd.heartbeat = ChurchSceneBuilder.Rec("battito") ?? Gn("battito");
            snd.breathing = ChurchSceneBuilder.Rec("respiro") ?? Gn("respiro");
            Sounds(world);
            dir.bag = bagSpot;
            dir.scanner = scannerSpot;
            dir.introFrom = new Vector3(8.2f, 6.5f, -42f);          // davanti, dall'altra parte della strada
            dir.introTo = new Vector3(8.2f, 4.6f, -30f);
            dir.introLook = new Vector3(8.2f, 2.2f, 0f);
            var pts = Group("Punti della regia", world);
            Transform P(string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(pts, false); t.position = at; return t; }
            dir.radio = P("La radio", new Vector3(15.5f, F0 + 1.12f, 7.5f));
            dir.kidStart = P("Il figliolo in fila", new Vector3(11.0f, F0, 3.25f));
            dir.dadRadio = P("Il papà si avvicina alla radio", new Vector3(12.75f, F0, 6.3f));
            dir.storeOutside = P("Davanti alla porta del magazzino", new Vector3(3.9f, F0, 6.5f));
            dir.storeInside = P("Dietro il muretto del magazzino (da fuori non si vede)", new Vector3(6.85f, F0, 7.75f));
            dir.storeEnd = P("In fondo al magazzino: lì il papà spara (da fuori non si vede)", new Vector3(5.7f, F0, 8.3f));
            dir.storeDoorway = P("Appena dentro la porta del magazzino", new Vector3(3.9f, F0, 7.75f));
            dir.storeBlocker = PlayerWall(world, "Muro invisibile: il magazzino (solo per il figliolo)", new Vector3(3.3f, F0, 6.95f), new Vector3(4.5f, F0 + 2.3f, 7.4f));
            dir.backDoorInside = P("La porta sul retro (dentro)", new Vector3(1.4f, F0, 9.3f));
            dir.shieldPoint = P("Il papà davanti al figliolo", new Vector3(9.8f, F0, 3.4f));
            dir.clerkFall = P("Il commesso cade (sulla schiena, fuori dalla porta)", new Vector3(3.9f, F0, 6.2f));
            dir.entranceInside = P("L'entrata (dentro)", new Vector3(11.6f, F0, 1.0f));
            dir.entranceOutside = P("L'entrata (fuori)", new Vector3(11.6f, 0f, -1.4f));
            dir.carPassenger = P("Portiera del passeggero", new Vector3(8.2f, 0f, -5.3f));
            dir.carCorner = P("Dietro la macchina (per arrivare alla portiera)", new Vector3(10.7f, 0f, -5.4f));
            dir.carDriver = P("Portiera del guidatore", new Vector3(7.3f, 0f, -2.75f));
            dir.glassCashier = P("La cassiera nascosta dietro il bancone", new Vector3(14.75f, F0, 5.0f));
            dir.glassCustomer = P("L'uomo nascosto dietro il bancone", new Vector3(14.8f, F0, 6.8f));
            new GameObject("Impostazioni").AddComponent<SettingsApplier>();
            ChurchSceneBuilder.Footsteps();
            ChurchSceneBuilder.PostProcessing(world);

            System.IO.Directory.CreateDirectory(Folder + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            int at = list.FindIndex(x => x.path.EndsWith("/Messa_Capitolo2.unity"));
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[FantaLandia Messa] Capitolo 3 creato: " + ScenePath);
        }

        // ------------------------------------------------------------------ materiali

        static Material Flat(string name, string hex, float smooth = 0.1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return EditorAssetUtil.Mat("Cap3 " + name, c, smooth);
        }

        static Material Tex(string name, string hex, ProceduralTextures.Kind kind, float tile, float smooth = 0.1f, float bigNoise = 0.12f) =>
            HouseKit.MT("Cap3 " + name, hex, kind, tile, smooth, bigNoise);

        static Material white, red, metal, laminate, packaging, textInk;

        static void Materials()
        {
            wallOut = Tex("Blocchi esterni", "#cdc6b6", ProceduralTextures.Kind.CinderBlock, 1.2f, 0.08f, 0.15f);
            wallIn = Tex("Intonaco del negozio", "#e9e5da", ProceduralTextures.Kind.Plaster, 1.5f, 0.05f, 0.06f);
            floorMat = Tex("Piastrelle", "#cfc8b8", ProceduralTextures.Kind.Slabs, 4.8f, 0.3f, 0.18f);
            floorMat.SetTexture("_DetailMap", MessaGrime.FloorTiles("Piastrelle del minimarket", 31));   // 8 x 8 piastrelle da 60 cm, tutte diverse
            floorMat.SetFloat("_TileSize", 4.8f);
            EditorUtility.SetDirty(floorMat);
            ceiling = Tex("Pannelli del soffitto", "#efece4", ProceduralTextures.Kind.Slabs, 0.6f, 0.05f, 0.03f);
            furniture = Flat("Scaffali (metallo chiaro)", "#e2e0da", 0.35f);
            furnitureDark = Flat("Metallo scuro", "#3a3d42", 0.4f);
            cooler = EditorAssetUtil.Emissive("Cap3 Luce dei frighi", new Color(0.85f, 0.95f, 1f), 1.4f);
            glassMat = MessaGrime.DirtyGlass("Vetro sporco del minimarket");
            doorMat = Flat("Telai", "#3a3d42", 0.4f);
            roofMat = Tex("Tetto", "#7a7670", ProceduralTextures.Kind.Concrete, 2f, 0.1f, 0.15f);
            asphalt = Tex("Asfalto bagnato", "#3a3a3e", ProceduralTextures.Kind.Asphalt, 3f, 0.55f, 0.12f);
            asphaltDark = Tex("Asfalto della strada", "#1f1f22", ProceduralTextures.Kind.Asphalt, 3f, 0.22f, 0.12f);   // scura e poco lucida: di notte la strada non brilla
            lineMat = Flat("Strisce", "#d8c060", 0.5f);
            grassMat = Tex("Campi di notte", "#3e4c2e", ProceduralTextures.Kind.Grass, 4f, 0.1f, 0.2f);
            concrete = Tex("Cemento", "#a29d92", ProceduralTextures.Kind.Concrete, 1.5f, 0.3f, 0.15f);
            pumpMat = Flat("Rosso della compagnia", "#b3262a", 0.4f);
            red = pumpMat;
            canopyMat = Flat("Pensilina", "#ece9e2", 0.3f);
            white = Flat("Bianco smaltato", "#eeece6", 0.45f);
            metal = Flat("Acciaio", "#9a9ca2", 0.6f);
            laminate = Tex("Laminato del bancone", "#b89e74", ProceduralTextures.Kind.WoodGrain, 0.8f, 0.35f, 0.05f);
            packaging = Flat("Cartone", "#b08a5a");
            textInk = Flat("Inchiostro", "#1a1a1e");
            signMat = EditorAssetUtil.Emissive("Cap3 Insegna", new Color(0.95f, 0.18f, 0.15f), 1.6f);
            lampMat = EditorAssetUtil.Emissive("Cap3 Neon", new Color(0.9f, 0.97f, 1f), 2.5f);
            AssetDatabase.SaveAssets();
        }

        static readonly Dictionary<string, Material> colorCache = new Dictionary<string, Material>();
        /// <summary>Un colore "da confezione" (cache per non creare mille materiali).</summary>
        static Material Col(string hex, float smooth = 0.25f)
        {
            if (colorCache.TryGetValue(hex, out var m) && m != null) return m;
            return colorCache[hex] = Flat("Colore " + hex, hex, smooth);
        }

        /// <summary>Un pezzo senza collider (le cose piccole: prodotti, scritte, decorazioni).</summary>
        static GameObject B(string name, Transform parent, Vector3 min, Vector3 max, Material m)
        {
            var go = Box(name, parent, min, max, m);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Un collider invisibile (per i mobili fatti di tanti pezzi: si cammina attorno, la NavMesh li vede).</summary>
        static void Solid(Transform parent, string name, Vector3 min, Vector3 max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            go.AddComponent<BoxCollider>().size = max - min;
        }


        // ------------------------------------------------------------------ la notte

        /// <summary>Notte di pioggia: niente sole, una luna fioca, luce ambiente blu scuro, foschia fitta (la pioggia).</summary>
        static void Night(Transform world)
        {
            string path = Folder + "/Generated/Cielo di notte (pioggia).mat";
            EditorAssetUtil.EnsureFolder(Folder + "/Generated");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Skybox/Procedural");
            if (sky == null) { sky = new Material(sh); AssetDatabase.CreateAsset(sky, path); }
            sky.SetFloat("_SunDisk", 0f);
            sky.SetFloat("_AtmosphereThickness", 0.6f);
            sky.SetColor("_SkyTint", new Color(0.25f, 0.28f, 0.34f));
            sky.SetColor("_GroundColor", new Color(0.05f, 0.05f, 0.06f));
            sky.SetFloat("_Exposure", 0.06f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            var moon = new GameObject("Luna (dietro le nuvole)").AddComponent<Light>();
            moon.transform.SetParent(world, false);
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.62f, 0.8f);
            moon.intensity = 0.08f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(55f, 140f, 0f);
            RenderSettings.sun = moon;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.07f, 0.08f, 0.11f);
            RenderSettings.ambientEquatorColor = new Color(0.05f, 0.05f, 0.07f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.08f, 0.1f);
            RenderSettings.fogDensity = 0.018f;
            DynamicGI.UpdateEnvironment();
        }

        // ------------------------------------------------------------------ terreno

        static void Ground(Transform g)
        {
            Floor("Campi", g, new Vector3(-400f, -0.3f, -400f), new Vector3(400f, 0f, 400f), grassMat, Surface.Grass);
            Floor("Strada", g, new Vector3(-400f, 0f, -19f), new Vector3(400f, 0.03f, -11f), asphaltDark, Surface.Concrete);
            for (float x = -398f; x < 400f; x += 6f)
                Box("Striscia", g, new Vector3(x, 0.03f, -15.08f), new Vector3(x + 3f, 0.035f, -14.92f), lineMat);
            Floor("Piazzale", g, new Vector3(-6f, 0f, -11f), new Vector3(26f, 0.025f, 12f), asphalt, Surface.Concrete);
            // le strisce del posteggio dei dipendenti (stalli col muso a nord)
            foreach (float x in new[] { 17.2f, 19.9f, 22.6f, 25.3f })
                Box("Striscia del posteggio", g, new Vector3(x, 0.025f, 3f), new Vector3(x + 0.1f, 0.03f, 8.8f), lineMat);
        }

        // ------------------------------------------------------------------ il negozio

        static Opening Dr(float c, float w, float h = 2.2f) => new Opening(c - w * 0.5f, c + w * 0.5f, F0, F0 + h, OpeningKind.Door);
        static Opening Wn(float a, float b, float sill, float top) => new Opening(a, b, F0 + sill, F0 + top, OpeningKind.Window);

        static void Structure(Transform s, out List<HorrorDoor> doors)
        {
            doors = new List<HorrorDoor>();
            Floor("Pavimento", s, new Vector3(X0, -0.3f, Z0), new Vector3(X1, F0, Z1), floorMat, Surface.Concrete);
            // muri esterni (le vetrine e l'entrata a sud, la porta sul retro a nord, la porta laterale a est)
            Wall(s, "Facciata (vetrine)", true, Z0 + ET * 0.5f, X0, SeX, 0f, H, ET, wallOut,
                 new[] { Wn(0.4f, 9.6f, 0.45f, 2.4f), Dr(11.6f, 1.6f, 2.3f) }, glassMat);
            Wall(s, "Retro", true, Z1 - ET * 0.5f, X0, NeX, 0f, H, ET, wallOut, new[] { Dr(1.4f, 1.0f) });
            Wall(s, "Lato ovest (frighi)", false, X0 + ET * 0.5f, Z0 + ET, Z1 - ET, 0f, H, ET, wallOut, null);
            Wall(s, "Lato est", false, X1 - ET * 0.5f, SeZ, NeZ, 0f, H, ET, wallOut, new[] { Dr(2.9f, 1.0f) });
            Slanted(s, "Smusso sud-est", new Vector3(SeX, 0f, Z0), new Vector3(X1, 0f, SeZ), H, ET, wallOut);
            Slanted(s, "Smusso nord-est", new Vector3(X1, 0f, NeZ), new Vector3(NeX, 0f, Z1), H, ET, wallOut);
            // il magazzino
            Wall(s, "Muro del magazzino", true, StoreZ, X0 + ET, StoreX, F0, H - F0, IT, wallIn, new[] { new Opening(3.4f, 4.4f, 0f, 2.15f, OpeningKind.Door) });
            Wall(s, "Muro del magazzino (est)", false, StoreX - IT * 0.5f, StoreZ, Z1 - ET, F0, H - F0, IT, wallIn, null);
            // il muretto dentro il magazzino, a est della porta: dietro (nell'angolo verso il muro sud) chi entra sparisce;
            // da nessun punto del negozio, nemmeno di sbieco dalla porta, si vede cosa c'è dietro. Si passa in fondo.
            Wall(s, "Muretto del magazzino", false, 5.0f, StoreZ + IT * 0.5f, 8.7f, F0, H - F0, IT, wallIn, null);
            // soffitto, tetto piatto col parapetto, insegna sopra le vetrine
            Box("Soffitto", s, new Vector3(X0, H - 0.05f, Z0), new Vector3(X1, H, Z1), ceiling);
            Box("Tetto", s, new Vector3(X0 - 0.2f, H, Z0 - 0.2f), new Vector3(X1 + 0.2f, H + 0.25f, Z1 + 0.2f), roofMat);
            // l'insegna sopra le vetrine: pannello rosso illuminato con la scritta, e la fascia rossa sotto il tetto
            Box("Insegna", s, new Vector3(1.0f, H - 0.15f, Z0 - 0.32f), new Vector3(9.4f, H + 0.55f, Z0 - 0.17f), signMat);
            B("Fascia rossa", s, new Vector3(X0 - 0.21f, H - 0.35f, Z0 - 0.21f), new Vector3(SeX, H - 0.15f, Z0 - 0.15f), red);
            // le porte
            doors.Add(Leaf(s, "Porta d'entrata (vetro, sinistra)", new Vector3(10.8f, F0, Z0 + ET * 0.5f), 0f, 0.8f, 2.28f, glassMat));
            doors.Add(Leaf(s, "Porta d'entrata (vetro, destra)", new Vector3(12.4f, F0, Z0 + ET * 0.5f), 180f, 0.8f, 2.28f, glassMat));
            doors.Add(Leaf(s, "Porta sul retro (magazzino)", new Vector3(0.9f, F0, Z1 - ET * 0.5f), 0f, 1.0f, 2.18f, doorMat));
            doors.Add(Leaf(s, "Porta del magazzino", new Vector3(3.4f, F0, StoreZ), 0f, 1.0f, 2.13f, doorMat));
            doors.Add(Leaf(s, "Porta laterale (posteggio)", new Vector3(X1 - ET * 0.5f, F0, 2.4f), -90f, 1.0f, 2.18f, doorMat));
            Floor("Gradino dell'entrata", s, new Vector3(10.5f, 0f, Z0 - 0.8f), new Vector3(12.7f, F0 - 0.01f, Z0 + 0.01f), concrete, Surface.Concrete);
        }

        /// <summary>Un muro dritto tra due punti a terra (per gli smussi), senza aperture.</summary>
        static void Slanted(Transform parent, string name, Vector3 a, Vector3 b, float height, float thick, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            Vector3 d = b - a;
            go.transform.position = (a + b) * 0.5f + Vector3.up * height * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            go.transform.localScale = new Vector3(thick, height, d.magnitude + thick);
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        /// <summary>Un'anta che si apre (HorrorDoor): cardine in 'hinge', l'anta lungo la X locale (girata di 'yaw').</summary>
        static HorrorDoor Leaf(Transform parent, string name, Vector3 hingePos, float yaw, float width, float height, Material m)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = hingePos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var hinge = new GameObject("Cardine").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(0f, 0.015f, 0f);
            Box("Anta", hinge, new Vector3(0f, 0f, -0.03f), new Vector3(width, height, 0.03f), m);
            Box("Telaio", hinge, new Vector3(0f, 0f, -0.035f), new Vector3(0.06f, height, 0.035f), doorMat);
            Box("Maniglia", hinge, new Vector3(width - 0.14f, 1.0f, -0.08f), new Vector3(width - 0.08f, 1.04f, 0.08f), concrete);
            var door = root.AddComponent<HorrorDoor>();
            door.hinge = hinge;
            door.hingeSign = 1f;
            door.openAngle = 90f;
            HorrorTestSceneBuilder.SetLayer(root, HorrorTestSceneBuilder.DoorLayer);
            return door;
        }

        // ------------------------------------------------------------------ dentro

        static GameObject Vol(Transform g, string name, float x0, float z0, float x1, float z1, float y0, float y1, Material m = null) =>
            Box(name, g, new Vector3(x0, F0 + y0, z0), new Vector3(x1, F0 + y1, z1), m != null ? m : furniture);

        static readonly string[] Packs = { "#c23b32", "#e0b020", "#2f6fb0", "#3a8a3e", "#e8e2d2", "#d06a2a", "#7a3a8a", "#1e2a4a", "#f0d040", "#b8303a", "#4aa0c0", "#8a5a2a" };
        static readonly string[] Drinks = { "#5a2a1a", "#e07a20", "#2f8a3a", "#4a90d0", "#c02a2a", "#e8d84a", "#d8e8f0" };

        static void Interior(Transform f)
        {
            var rng = new System.Random(303);
            float xi0 = X0 + ET;
            Fridges(Group("Frighi", f), xi0, rng);
            var sh = Group("Scaffali", f);
            Gondola(sh, 1.6f, rng, "PATATINE · DOLCI");
            Gondola(sh, 4.4f, rng, "CASA · AUTO · CAFFÈ");
            ChipsRack(sh, new Vector3(10.7f, F0, 6.0f), rng);
            Counter(Group("Cassa", f), rng);
            Storeroom(Group("Magazzino", f), xi0, rng);
            Decor(Group("Cartelli e manifesti", f));
        }

        /// <summary>I frighi lungo il muro ovest: sei ante di vetro, dentro i ripiani con le bottiglie e la luce; sopra l'insegna.</summary>
        static void Fridges(Transform g, float xi0, System.Random rng)
        {
            for (int i = 0; i < 6; i++)
            {
                float z = 0.6f + i * 1.05f;
                B("Fianco", g, new Vector3(xi0, F0, z), new Vector3(xi0 + 0.78f, F0 + 2.1f, z + 0.05f), furnitureDark);
                B("Fianco", g, new Vector3(xi0, F0, z + 0.95f), new Vector3(xi0 + 0.78f, F0 + 2.1f, z + 1.0f), furnitureDark);
                B("Zoccolo", g, new Vector3(xi0, F0, z), new Vector3(xi0 + 0.78f, F0 + 0.18f, z + 1.0f), furnitureDark);
                B("Cappello", g, new Vector3(xi0, F0 + 1.95f, z), new Vector3(xi0 + 0.78f, F0 + 2.1f, z + 1.0f), furnitureDark);
                B("Fondo illuminato", g, new Vector3(xi0, F0 + 0.18f, z + 0.05f), new Vector3(xi0 + 0.04f, F0 + 1.95f, z + 0.95f), cooler);
                for (int lv = 0; lv < 5; lv++)
                {
                    float y = F0 + 0.22f + lv * 0.35f;
                    B("Ripiano", g, new Vector3(xi0 + 0.04f, y - 0.015f, z + 0.05f), new Vector3(xi0 + 0.72f, y, z + 0.95f), metal);
                    string col = Drinks[rng.Next(Drinks.Length)];
                    for (int b = 0; b < 6; b++)
                    {
                        if (rng.NextDouble() < 0.12) continue;                      // qualche buco: è venerdì sera
                        float bz = z + 0.12f + b * 0.14f, h = lv == 4 ? 0.22f : 0.26f;
                        if (rng.NextDouble() < 0.3) col = Drinks[rng.Next(Drinks.Length)];
                        B("Bottiglia", g, new Vector3(xi0 + 0.45f, y, bz - 0.04f), new Vector3(xi0 + 0.53f, y + h, bz + 0.04f), Col(col, 0.6f));
                        B("Tappo", g, new Vector3(xi0 + 0.47f, y + h, bz - 0.015f), new Vector3(xi0 + 0.51f, y + h + 0.03f, bz + 0.015f), Col("#e8e8e8", 0.5f));
                    }
                }
                B("Anta di vetro", g, new Vector3(xi0 + 0.78f, F0 + 0.2f, z + 0.04f), new Vector3(xi0 + 0.8f, F0 + 1.93f, z + 0.96f), glassMat);
                B("Maniglia", g, new Vector3(xi0 + 0.8f, F0 + 0.75f, z + 0.85f), new Vector3(xi0 + 0.83f, F0 + 1.45f, z + 0.88f), metal);
            }
            Solid(g, "Frighi (ingombro)", new Vector3(xi0, F0, 0.6f), new Vector3(xi0 + 0.83f, F0 + 2.1f, 6.9f));
            // l'insegna sopra i frighi
            B("Insegna dei frighi", g, new Vector3(xi0, F0 + 2.15f, 0.6f), new Vector3(xi0 + 0.06f, F0 + 2.55f, 6.9f), Col("#1e4a8a", 0.3f));
        }

        /// <summary>Uno scaffale a isola: base, pannello centrale, quattro ripiani per lato pieni di confezioni colorate; il cartello appeso.</summary>
        static void Gondola(Transform parent, float zc, System.Random rng, string label)
        {
            var g = Group("Scaffale " + label, parent);
            const float x0 = 4.3f, x1 = 9.3f, hh = 1.5f;
            B("Base", g, new Vector3(x0, F0, zc - 0.45f), new Vector3(x1, F0 + 0.12f, zc + 0.45f), furnitureDark);
            B("Pannello centrale", g, new Vector3(x0, F0 + 0.12f, zc - 0.025f), new Vector3(x1, F0 + hh, zc + 0.025f), furniture);
            B("Testata", g, new Vector3(x0 - 0.03f, F0, zc - 0.45f), new Vector3(x0, F0 + hh, zc + 0.45f), furniture);
            B("Testata", g, new Vector3(x1, F0, zc - 0.45f), new Vector3(x1 + 0.03f, F0 + hh, zc + 0.45f), furniture);
            foreach (float side in new[] { -1f, 1f })
                for (int lv = 0; lv < 4; lv++)
                {
                    float y = F0 + 0.12f + lv * 0.34f;
                    float zin = zc + side * 0.03f, zout = zc + side * 0.44f;
                    B("Ripiano", g, new Vector3(x0, y, Mathf.Min(zin, zout)), new Vector3(x1, y + 0.02f, Mathf.Max(zin, zout)), furniture);
                    B("Cartellino dei prezzi", g, new Vector3(x0, y - 0.03f, Mathf.Min(zout, zout + side * 0.01f)), new Vector3(x1, y + 0.02f, Mathf.Max(zout, zout + side * 0.01f)), white);
                    float x = x0 + 0.05f;
                    while (x < x1 - 0.12f)
                    {
                        float w = 0.08f + (float)rng.NextDouble() * 0.14f, h = 0.1f + (float)rng.NextDouble() * (lv == 3 ? 0.18f : 0.24f), d = 0.15f + (float)rng.NextDouble() * 0.2f;
                        if (rng.NextDouble() < 0.1) { x += w + 0.05f; continue; }       // un buco
                        int n = 1 + rng.Next(3);                                        // la stessa confezione, uno accanto all'altro
                        var m = Col(Packs[rng.Next(Packs.Length)]);
                        for (int k = 0; k < n && x < x1 - 0.12f; k++, x += w + 0.01f)
                        {
                            float a = zc + side * 0.05f, b2 = zc + side * (0.05f + d);
                            B("Confezione", g, new Vector3(x, y + 0.02f, Mathf.Min(a, b2)), new Vector3(x + w, y + 0.02f + h, Mathf.Max(a, b2)), m);
                        }
                        x += 0.02f;
                    }
                }
            Solid(g, "Scaffale (ingombro)", new Vector3(x0 - 0.03f, F0, zc - 0.45f), new Vector3(x1 + 0.03f, F0 + hh, zc + 0.45f));
            // il cartello del corridoio, appeso al soffitto
            B("Filo", g, new Vector3(6.79f, F0 + 2.3f, zc - 0.005f), new Vector3(6.81f, H, zc + 0.005f), furnitureDark);
            B("Cartello del corridoio", g, new Vector3(6.1f, F0 + 2.0f, zc - 0.02f), new Vector3(7.5f, F0 + 2.3f, zc + 0.02f), red);
        }

        /// <summary>L'espositore delle patatine vicino alla cassa: un traliccio di fil di ferro con i sacchetti appesi.</summary>
        static void ChipsRack(Transform parent, Vector3 at, System.Random rng)
        {
            var g = Group("Espositore delle patatine", parent);
            g.position = at;
            B("Base", g, new Vector3(-0.5f, 0f, -0.6f), new Vector3(0.5f, 0.06f, 0.6f), furnitureDark);
            foreach (float x in new[] { -0.45f, 0.42f }) B("Montante", g, new Vector3(x, 0.06f, -0.03f), new Vector3(x + 0.03f, 1.4f, 0.03f), metal);
            B("Testa", g, new Vector3(-0.5f, 1.35f, -0.04f), new Vector3(0.5f, 1.55f, 0.04f), red);
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float x = -0.38f + c * 0.22f, y = 0.15f + r * 0.3f;
                        var m = Col(Packs[rng.Next(Packs.Length)]);
                        float a = side * 0.05f, b2 = side * 0.16f;
                        B("Sacchetto", g, new Vector3(x, y, Mathf.Min(a, b2)), new Vector3(x + 0.18f, y + 0.26f, Mathf.Max(a, b2)), m);
                    }
            Solid(g, "Espositore (ingombro)", at + new Vector3(-0.5f, 0f, -0.6f), at + new Vector3(0.5f, 1.55f, 0.6f));
        }

        /// <summary>
        /// La cassa: bancone a L laminato col fronte a righe rosse, il registratore (tastiera, display verde, cassetto),
        /// lo scanner, le gomme e i biglietti; dietro il retrocassa con le sigarette, e la radio su una mensola.
        /// </summary>
        /// <summary>
        /// I suoni registrati del capitolo 3: i file in Messa/Audio coi nomi del LEGGIMI (sezione "CAPITOLO 3") vengono
        /// agganciati a StationSounds. Dove manca il file resta il segnaposto generato.
        /// </summary>
        static void Sounds(Transform world)
        {
            AudioClip Rec(string n) => ChurchSceneBuilder.Rec(n);
            AudioClip[] Recs(string n) => ChurchSceneBuilder.Recs(n);
            var s = new GameObject("Suoni registrati (stazione)").AddComponent<StationSounds>();
            s.transform.SetParent(world, false);
            s.rain = Rec("pioggia forte");
            s.neonBuzz = Rec("ronzio neon") ?? AssetDatabase.LoadAssetAtPath<AudioClip>(ChurchSceneBuilder.Recorded + "/ronzio.ogg");
            s.radioRock = Rec("rock alla radio") ?? Rec("musica radio");
            s.newsSting = Rec("edizione straordinaria");
            s.radioVoice = Rec("voce della radio");
            s.radioStatic = Rec("radio disturbata");
            s.beeps = Recs("bip della cassa");
            s.backDoorBangs = Recs("porta che sbatte");
            s.creak = Rec("scricchiolio");
            s.screeches = Recs("strillo");
            s.bite = Rec("morso") ?? Rec("morso mostro");
            s.bodyFall = Rec("caduta") ?? Rec("caduta corpo");
            s.femaleScreams = Recs("urlo donna");
            if (s.femaleScreams.Length == 0) s.femaleScreams = Recs("urla donna");
            s.maleScreams = Recs("urlo uomo");
            if (s.maleScreams.Length == 0) s.maleScreams = Recs("urla uomo");
            s.chapterIntro = Rec("apertura stazione") ?? Rec("apertura capitolo");
            int found = new Object[] { s.rain, s.neonBuzz, s.radioRock, s.newsSting, s.radioVoice, s.radioStatic, s.creak, s.bite, s.bodyFall, s.chapterIntro }
                .Count(o => o != null) + s.beeps.Length + s.backDoorBangs.Length + s.screeches.Length + s.femaleScreams.Length + s.maleScreams.Length;
            Debug.Log($"[Capitolo 3] Suoni registrati trovati in {ChurchSceneBuilder.MessaAudio}: {found} (gli altri sono segnaposto generati)");
        }

        static readonly List<Transform> groceryItems = new List<Transform>();
        static Transform bagSpot, scannerSpot;

        /// <summary>
        /// La spesa dell'uomo in fila, sul bancone prima dello scanner (dalla parte del cliente): latte, cereali, due
        /// scatolette, una bibita, le patatine, le sigarette, un rotolo di nastro. A ogni bip la ragazza ne passa uno nel
        /// sacchetto di carta dopo il registratore.
        /// </summary>
        static void Groceries(Transform g, float ry)
        {
            groceryItems.Clear();
            Transform Item(string name, float z, float x, float yaw)
            {
                var t = new GameObject("Spesa: " + name).transform;
                t.SetParent(g, false);
                t.position = new Vector3(x, ry, z);
                t.rotation = Quaternion.Euler(0f, yaw, 0f);
                groceryItems.Add(t);
                return t;
            }
            // un pezzo dell'oggetto, in coordinate locali (base al centro)
            void Part(Transform t, string name, Vector3 min, Vector3 max, Material m)
            {
                var go = B(name, t, t.TransformPoint(min), t.TransformPoint(max), m);
                go.transform.rotation = t.rotation;
                go.transform.localPosition = (min + max) * 0.5f;
                go.transform.localScale = max - min;
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var latte = Item("latte", 4.25f, 13.5f, 10f);
            Part(latte, "Cartone", new Vector3(-0.045f, 0f, -0.045f), new Vector3(0.045f, 0.2f, 0.045f), Col("#e8e2d2"));
            Part(latte, "Fascia blu", new Vector3(-0.046f, 0.06f, -0.046f), new Vector3(0.046f, 0.12f, 0.046f), Col("#2f6fb0"));
            Part(latte, "Tetto", new Vector3(-0.03f, 0.2f, -0.045f), new Vector3(0.03f, 0.24f, 0.045f), Col("#e8e2d2"));
            var cereali = Item("cereali", 4.55f, 13.72f, -8f);
            Part(cereali, "Scatola", new Vector3(-0.1f, 0f, -0.03f), new Vector3(0.1f, 0.28f, 0.03f), Col("#e0b020"));
            Part(cereali, "Ciotola disegnata", new Vector3(-0.05f, 0.06f, -0.032f), new Vector3(0.05f, 0.14f, 0.032f), Col("#c23b32"));
            for (int i = 0; i < 2; i++)
            {
                var can = Item("scatoletta di fagioli", 4.85f + i * 0.1f, 13.45f, 0f);
                Part(can, "Latta", new Vector3(-0.037f, 0f, -0.037f), new Vector3(0.037f, 0.11f, 0.037f), Col("#b8b8b8", 0.6f));
                Part(can, "Etichetta", new Vector3(-0.038f, 0.015f, -0.038f), new Vector3(0.038f, 0.095f, 0.038f), Col("#d06a2a"));
            }
            var bibita = Item("bibita", 5.05f, 13.7f, 0f);
            Part(bibita, "Bottiglia", new Vector3(-0.04f, 0f, -0.04f), new Vector3(0.04f, 0.24f, 0.04f), Col("#3a1a12", 0.6f));
            Part(bibita, "Collo", new Vector3(-0.018f, 0.24f, -0.018f), new Vector3(0.018f, 0.31f, 0.018f), Col("#3a1a12", 0.6f));
            Part(bibita, "Etichetta", new Vector3(-0.041f, 0.08f, -0.041f), new Vector3(0.041f, 0.15f, 0.041f), Col("#b8303a"));
            var patatine = Item("patatine", 5.3f, 13.55f, 25f);
            Part(patatine, "Busta", new Vector3(-0.09f, 0f, -0.035f), new Vector3(0.09f, 0.24f, 0.035f), Col("#3a8a3e"));
            Part(patatine, "Piega", new Vector3(-0.09f, 0.24f, -0.01f), new Vector3(0.09f, 0.26f, 0.01f), Col("#3a8a3e"));
            var sigarette = Item("sigarette", 4.4f, 13.82f, 35f);
            Part(sigarette, "Pacchetto", new Vector3(-0.028f, 0f, -0.012f), new Vector3(0.028f, 0.085f, 0.012f), Col("#e8e2d2"));
            Part(sigarette, "Fascia rossa", new Vector3(-0.029f, 0.05f, -0.013f), new Vector3(0.029f, 0.085f, 0.013f), Col("#c23b32"));
            var nastro = Item("nastro adesivo", 5.4f, 13.82f, 0f);
            Part(nastro, "Rotolo", new Vector3(-0.05f, 0f, -0.05f), new Vector3(0.05f, 0.045f, 0.05f), Col("#8a7a5a", 0.5f));
            // il sacchetto di carta, aperto, dopo il registratore
            var bag = new GameObject("Sacchetto di carta").transform;
            bag.SetParent(g, false);
            bag.position = new Vector3(13.6f, ry, 7.2f);
            var paper = Col("#a8865a", 0.1f);
            B("Fondo", bag, new Vector3(13.45f, ry, 7.05f), new Vector3(13.75f, ry + 0.01f, 7.35f), paper);
            B("Lato", bag, new Vector3(13.45f, ry, 7.05f), new Vector3(13.46f, ry + 0.34f, 7.35f), paper);
            B("Lato", bag, new Vector3(13.74f, ry, 7.05f), new Vector3(13.75f, ry + 0.34f, 7.35f), paper);
            B("Lato", bag, new Vector3(13.45f, ry, 7.05f), new Vector3(13.75f, ry + 0.34f, 7.06f), paper);
            B("Lato", bag, new Vector3(13.45f, ry, 7.34f), new Vector3(13.75f, ry + 0.34f, 7.35f), paper);
            bagSpot = bag;
            scannerSpot = new GameObject("Sopra lo scanner").transform;
            scannerSpot.SetParent(g, false);
            scannerSpot.position = new Vector3(CounterX - 0.1f, ry + 0.02f, 5.78f);
        }

        static void Counter(Transform g, System.Random rng)
        {
            float cx0 = CounterX - 0.3f, cx1 = CounterX + 0.3f;
            // il bancone
            B("Bancone (lungo)", g, new Vector3(cx0, F0, CounterZ0), new Vector3(cx1, F0 + 0.95f, CounterZ1), laminate);
            B("Bancone (piede)", g, new Vector3(cx0, F0, CounterZ0), new Vector3(15.2f, F0 + 0.95f, CounterZ0 + 0.6f), laminate);
            B("Piano (lungo)", g, new Vector3(cx0 - 0.04f, F0 + 0.95f, CounterZ0 - 0.02f), new Vector3(cx1 + 0.02f, F0 + 1.0f, CounterZ1 + 0.02f), Col("#d8d4cc", 0.5f));
            B("Piano (piede)", g, new Vector3(cx0 - 0.04f, F0 + 0.95f, CounterZ0 - 0.04f), new Vector3(15.24f, F0 + 1.0f, CounterZ0 + 0.62f), Col("#d8d4cc", 0.5f));
            B("Fascia rossa", g, new Vector3(cx0 - 0.01f, F0 + 0.6f, CounterZ0), new Vector3(cx0, F0 + 0.7f, CounterZ1), red);
            B("Fascia rossa", g, new Vector3(cx0, F0 + 0.6f, CounterZ0 - 0.01f), new Vector3(15.2f, F0 + 0.7f, CounterZ0), red);
            B("Zoccolo", g, new Vector3(cx0 + 0.04f, F0, CounterZ0 + 0.04f), new Vector3(cx1, F0 + 0.08f, CounterZ1), furnitureDark);
            Solid(g, "Bancone (ingombro)", new Vector3(cx0 - 0.04f, F0, CounterZ0 - 0.04f), new Vector3(cx1 + 0.02f, F0 + 1.0f, CounterZ1 + 0.02f));
            Solid(g, "Bancone, piede (ingombro)", new Vector3(cx0 - 0.04f, F0, CounterZ0 - 0.04f), new Vector3(15.24f, F0 + 1.0f, CounterZ0 + 0.62f));
            // il registratore di cassa
            float ry = F0 + 1.0f;
            B("Registratore (base)", g, new Vector3(CounterX - 0.2f, ry, 6.2f), new Vector3(CounterX + 0.22f, ry + 0.12f, 6.8f), Col("#2a2c30", 0.4f));
            var keys = B("Registratore (tastiera)", g, new Vector3(CounterX - 0.18f, ry + 0.12f, 6.25f), new Vector3(CounterX + 0.05f, ry + 0.17f, 6.75f), Col("#c8c4ba", 0.3f));
            keys.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
            B("Registratore (display)", g, new Vector3(CounterX + 0.08f, ry + 0.12f, 6.35f), new Vector3(CounterX + 0.12f, ry + 0.3f, 6.65f), Col("#2a2c30", 0.4f));
            B("Display verde", g, new Vector3(CounterX + 0.07f, ry + 0.2f, 6.4f), new Vector3(CounterX + 0.08f, ry + 0.27f, 6.6f), EditorAssetUtil.Emissive("Cap3 Display verde", new Color(0.3f, 1f, 0.4f), 1.5f));
            B("Scanner", g, new Vector3(CounterX - 0.25f, ry, 5.6f), new Vector3(CounterX + 0.05f, ry + 0.02f, 5.95f), Col("#1a2a30", 0.9f));
            B("Luce dello scanner", g, new Vector3(CounterX - 0.2f, ry + 0.02f, 5.7f), new Vector3(CounterX, ry + 0.025f, 5.85f), EditorAssetUtil.Emissive("Cap3 Rosso scanner", new Color(1f, 0.1f, 0.1f), 1.2f));
            Groceries(Group("Spesa del cliente", g), ry);
            // le gomme da masticare e le caramelle sul piede del bancone
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 6; c++)
                    B("Caramelle", g, new Vector3(14.0f + c * 0.18f, ry + r * 0.08f, CounterZ0 + 0.05f + r * 0.1f), new Vector3(14.15f + c * 0.18f, ry + 0.06f + r * 0.08f, CounterZ0 + 0.13f + r * 0.1f), Col(Packs[rng.Next(Packs.Length)]));
            B("Cartello dei biglietti", g, new Vector3(CounterX - 0.05f, ry, 7.6f), new Vector3(CounterX + 0.05f, ry + 0.35f, 8.1f), Col("#f0d040"));
            // il retrocassa: armadietto basso, sopra le sigarette; la mensola con la radio
            B("Armadietto", g, new Vector3(15.2f, F0, 4.6f), new Vector3(15.75f, F0 + 1.0f, 8.0f), laminate);
            B("Piano dell'armadietto", g, new Vector3(15.15f, F0 + 1.0f, 4.58f), new Vector3(15.75f, F0 + 1.04f, 8.02f), Col("#d8d4cc", 0.5f));
            B("Espositore delle sigarette", g, new Vector3(15.55f, F0 + 1.3f, 4.6f), new Vector3(15.75f, F0 + 2.2f, 6.8f), furnitureDark);
            for (int r = 0; r < 6; r++)
                for (int c = 0; c < 14; c++)
                    B("Pacchetto", g, new Vector3(15.5f, F0 + 1.35f + r * 0.14f, 4.66f + c * 0.15f), new Vector3(15.55f, F0 + 1.45f + r * 0.14f, 4.75f + c * 0.15f), Col(c % 3 == 0 ? "#e8e2d2" : Packs[(r * 3 + c) % Packs.Length]));
            B("Insegna dei tabacchi", g, new Vector3(15.5f, F0 + 2.25f, 4.6f), new Vector3(15.56f, F0 + 2.55f, 6.8f), Col("#1e2a4a", 0.3f));
            Solid(g, "Retrocassa (ingombro)", new Vector3(15.15f, F0, 4.58f), new Vector3(15.75f, F0 + 2.2f, 8.02f));
            var radio = HouseKit.Place(VoxelFurniture.Get("Radio"), g, new Vector3(15.5f, F0 + 1.04f, 7.5f), 90f);   // il davanti verso il negozio
            radio.name = "Radio (rock, poi la notizia)";
            HouseKit.Place(VoxelFurniture.Get("Orologio"), g, new Vector3(15.74f, F0 + 2.6f, 7.4f), -90f);
        }

        /// <summary>Il magazzino: scaffalatura col muro ovest piena di scatoloni, una pila accanto al muretto; il centro libero.</summary>
        static void Storeroom(Transform g, float xi0, System.Random rng)
        {
            B("Scaffalatura", g, new Vector3(xi0, F0, StoreZ + 0.3f), new Vector3(xi0 + 0.5f, F0 + 2.4f, Z1 - ET), furnitureDark);
            for (int lv = 0; lv < 4; lv++)
                for (float z = StoreZ + 0.35f; z < Z1 - ET - 0.3f; z += 0.42f)
                    if (rng.NextDouble() < 0.8)
                        B("Scatolone", g, new Vector3(xi0 + 0.04f, F0 + 0.05f + lv * 0.6f, z), new Vector3(xi0 + 0.46f, F0 + 0.4f + lv * 0.6f + (float)rng.NextDouble() * 0.1f, z + 0.38f), packaging);
            Solid(g, "Scaffalatura (ingombro)", new Vector3(xi0, F0, StoreZ + 0.3f), new Vector3(xi0 + 0.5f, F0 + 2.4f, Z1 - ET));
            for (int k = 0; k < 3; k++)
                Box("Scatolone", g, new Vector3(4.52f, F0 + k * 0.42f, 7.45f + (k % 2) * 0.05f), new Vector3(4.93f, F0 + 0.4f + k * 0.42f, 7.95f), packaging);
            B("Secchio", g, new Vector3(2.2f, F0, 9.2f), new Vector3(2.5f, F0 + 0.3f, 9.5f), Col("#e0b020", 0.4f));
            B("Mocio", g, new Vector3(2.33f, F0 + 0.3f, 9.33f), new Vector3(2.37f, F0 + 1.4f, 9.37f), Col("#8a6a4a"));
        }

        /// <summary>I manifesti alle pareti, il cartello APERTO, lo zerbino.</summary>
        static void Decor(Transform g)
        {
            void Poster(string text, Vector3 at, float yaw, float w, float h, string bg, Color ink)
            {
                var p = Group("Manifesto: " + text.Replace("\n", " "), g);
                p.position = at;
                p.rotation = Quaternion.Euler(0f, yaw, 0f);
                B("Foglio", p, at + p.rotation * new Vector3(-w * 0.5f, -h * 0.5f, -0.005f), at + p.rotation * new Vector3(w * 0.5f, h * 0.5f, 0f), Col(bg, 0.2f))
                    .transform.rotation = Quaternion.identity;
            }
            // sul muro nord del negozio, tra il magazzino e la cassa (si leggono guardando verso nord)
            Poster("BIRRA\nFREDDA", new Vector3(10.2f, F0 + 1.7f, Z1 - ET - 0.01f), 0f, 0.7f, 0.9f, "#e0b020", new Color(0.6f, 0.1f, 0.1f));
            Poster("CAFFÈ\n0,75", new Vector3(11.4f, F0 + 1.7f, Z1 - ET - 0.01f), 0f, 0.6f, 0.8f, "#5a3a22", Color.white);
            Poster("NON SI FA\nCREDITO", new Vector3(12.2f, F0 + 1.9f, Z1 - ET - 0.01f), 0f, 0.6f, 0.4f, "#e8e2d2", new Color(0.1f, 0.1f, 0.1f));
            // il cartello APERTO (rosso, acceso) dietro la vetrina accanto alla porta
            B("Zerbino", g, new Vector3(10.8f, F0, Z0 + ET), new Vector3(12.4f, F0 + 0.012f, Z0 + ET + 0.9f), Col("#3a2e22"));
        }

        static void Lights(Transform g)
        {
            // i neon del soffitto: luce fredda; due fanno i capricci (si spengono e si riaccendono a scatti)
            var spots = new[] { new Vector3(3f, 0f, 3f), new Vector3(6.8f, 0f, 3f), new Vector3(10.5f, 0f, 3f), new Vector3(6.8f, 0f, 6f), new Vector3(13.8f, 0f, 6.5f), new Vector3(3.8f, 0f, 8.6f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var p = spots[i];
                B("Plafoniera", g, new Vector3(p.x - 0.65f, H - 0.1f, p.z - 0.16f), new Vector3(p.x + 0.65f, H - 0.04f, p.z + 0.16f), white);
                var t1 = B("Tubo al neon", g, new Vector3(p.x - 0.6f, H - 0.13f, p.z - 0.1f), new Vector3(p.x + 0.6f, H - 0.1f, p.z - 0.04f), lampMat);
                var t2 = B("Tubo al neon", g, new Vector3(p.x - 0.6f, H - 0.13f, p.z + 0.04f), new Vector3(p.x + 0.6f, H - 0.1f, p.z + 0.1f), lampMat);
                var light = PointLight(g, "Luce al neon", new Vector3(p.x, H - 0.4f, p.z), 7f, 1.3f, new Color(0.88f, 0.96f, 1f), p.x > 13f);
                if (i == 3 || i == 5)
                {
                    var f = light.gameObject.AddComponent<NeonFlicker>();
                    f.tubes = new[] { t1.GetComponent<Renderer>(), t2.GetComponent<Renderer>() };
                    f.pause = i == 3 ? new Vector2(3f, 9f) : new Vector2(1.5f, 5f);
                }
            }
        }

        // ------------------------------------------------------------------ fuori: pensilina, pompe, insegna

        static void Forecourt(Transform g)
        {
            // la pensilina: tetto bianco, fascia rossa tutt'attorno con la scritta, pilastri rivestiti, faretti sotto
            Box("Tetto della pensilina", g, new Vector3(2.4f, 4.6f, -8.8f), new Vector3(14.2f, 5.0f, -3.4f), canopyMat);
            B("Fascia (sud)", g, new Vector3(2.35f, 4.55f, -8.85f), new Vector3(14.25f, 5.05f, -8.78f), red);
            B("Fascia (nord)", g, new Vector3(2.35f, 4.55f, -3.42f), new Vector3(14.25f, 5.05f, -3.35f), red);
            B("Fascia (ovest)", g, new Vector3(2.35f, 4.55f, -8.85f), new Vector3(2.42f, 5.05f, -3.35f), red);
            B("Fascia (est)", g, new Vector3(14.18f, 4.55f, -8.85f), new Vector3(14.25f, 5.05f, -3.35f), red);
            B("Riga bianca", g, new Vector3(2.34f, 4.68f, -8.86f), new Vector3(14.26f, 4.72f, -8.85f), white);
            foreach (float x in new[] { 3.2f, 13.4f })
                foreach (float z in new[] { -7.9f, -4.3f })
                {
                    Box("Pilastro", g, new Vector3(x - 0.18f, 0f, z - 0.18f), new Vector3(x + 0.18f, 4.6f, z + 0.18f), white);
                    B("Fascia del pilastro", g, new Vector3(x - 0.19f, 0.3f, z - 0.19f), new Vector3(x + 0.19f, 0.6f, z + 0.19f), red);
                }
            for (float x = 3.6f; x < 14f; x += 2.6f)
                for (float z = -8.1f; z < -3.8f; z += 2.2f)
                    B("Faretto", g, new Vector3(x - 0.25f, 4.56f, z - 0.25f), new Vector3(x + 0.25f, 4.6f, z + 0.25f), lampMat);
            foreach (var p in new[] { new Vector3(4.5f, 0f, -5f), new Vector3(10.9f, 0f, -5f), new Vector3(7.7f, 0f, -7.6f) })
            {
                var l = PointLight(g, "Luce della pensilina", new Vector3(p.x, 4.3f, p.z), 12f, 2.2f, new Color(1f, 0.96f, 0.88f), p.z < -6f);
                if (p.x > 10f) l.gameObject.AddComponent<NeonFlicker>().pause = new Vector2(4f, 10f);
            }
            Floor("Cemento sotto la pensilina", g, new Vector3(2.4f, 0.025f, -8.8f), new Vector3(14.2f, 0.03f, -3.4f), concrete, Surface.Concrete);
            // l'isola con le due pompe
            Floor("Isola delle pompe", g, new Vector3(4.4f, 0f, -7.3f), new Vector3(10.6f, 0.18f, -6.3f), concrete, Surface.Concrete);
            B("Bordo giallo", g, new Vector3(4.38f, 0.14f, -7.32f), new Vector3(10.62f, 0.19f, -6.28f), Col("#e0c020", 0.3f));
            foreach (float x in new[] { 5.6f, 9.4f })
            {
                var p = Group("Pompa", g);
                Box("Corpo", p, new Vector3(x - 0.42f, 0.18f, -7.12f), new Vector3(x + 0.42f, 1.75f, -6.48f), white);
                B("Testa rossa", p, new Vector3(x - 0.44f, 1.75f, -7.14f), new Vector3(x + 0.44f, 2.05f, -6.46f), red);
                B("Display", p, new Vector3(x - 0.3f, 1.25f, -7.13f), new Vector3(x + 0.3f, 1.6f, -7.12f), Col("#141618", 0.6f));
                B("Pistola", p, new Vector3(x + 0.42f, 0.95f, -6.95f), new Vector3(x + 0.5f, 1.25f, -6.82f), furnitureDark);
                B("Tubo", p, new Vector3(x + 0.43f, 0.45f, -6.9f), new Vector3(x + 0.47f, 1.0f, -6.86f), furnitureDark);
                B("Tubo", p, new Vector3(x + 0.43f, 0.45f, -6.9f), new Vector3(x + 0.6f, 0.49f, -6.86f), furnitureDark);
            }
            foreach (float x in new[] { 4.55f, 10.45f })
                Box("Paracolpi", g, new Vector3(x - 0.08f, 0.18f, -6.88f), new Vector3(x + 0.08f, 1.1f, -6.72f), Col("#e0c020", 0.3f));
            Box("Cestino", g, new Vector3(7.3f, 0.18f, -7.05f), new Vector3(7.7f, 0.85f, -6.55f), Col("#2a5a3a", 0.3f));
            B("Distributore di carta", g, new Vector3(7.85f, 0.9f, -7.0f), new Vector3(8.15f, 1.3f, -6.75f), white);
            // il cartello alto coi prezzi, verso la strada
            Box("Palo del cartello", g, new Vector3(-3.15f, 0f, -9.65f), new Vector3(-2.85f, 6f, -9.35f), white);
            Box("Cartello dei prezzi", g, new Vector3(-4.2f, 6f, -9.6f), new Vector3(-1.8f, 8.2f, -9.4f), signMat);
            B("Pannello dei prezzi", g, new Vector3(-4.0f, 6.15f, -9.62f), new Vector3(-2.0f, 7.4f, -9.6f), Col("#141618", 0.5f));
            PointLight(g, "Luce del cartello", new Vector3(-3f, 7f, -8.6f), 8f, 1.2f, new Color(1f, 0.6f, 0.3f), false);
            // i lampioni del piazzale
            foreach (var p in new[] { new Vector3(-4.5f, 0f, 4f), new Vector3(24.5f, 0f, 10.5f), new Vector3(20f, 0f, -9.5f) })
            {
                Box("Lampione", g, new Vector3(p.x - 0.1f, 0f, p.z - 0.1f), new Vector3(p.x + 0.1f, 5.5f, p.z + 0.1f), metal);
                B("Braccio", g, new Vector3(p.x - 0.05f, 5.4f, p.z - 0.6f), new Vector3(p.x + 0.05f, 5.48f, p.z + 0.05f), metal);
                B("Lampada", g, new Vector3(p.x - 0.25f, 5.3f, p.z - 0.85f), new Vector3(p.x + 0.25f, 5.42f, p.z - 0.45f), lampMat);
                var lamp = PointLight(g, "Luce del lampione", new Vector3(p.x, 5.1f, p.z - 0.65f), 12f, 1.4f, new Color(1f, 0.82f, 0.55f), false);
                if (p.x > 23f) lamp.gameObject.AddComponent<NeonFlicker>().pause = new Vector2(2f, 6f);
            }
            // davanti al negozio: il frigo del ghiaccio, il distributore dei giornali, i paracolpi davanti alle vetrine
            Box("Frigo del ghiaccio", g, new Vector3(0.4f, 0f, -0.95f), new Vector3(1.9f, 1.1f, -0.2f), white);
            B("Fascia blu", g, new Vector3(0.39f, 0.65f, -0.96f), new Vector3(1.91f, 0.95f, -0.95f), Col("#2f6fb0", 0.3f));
            Box("Distributore dei giornali", g, new Vector3(2.4f, 0f, -0.75f), new Vector3(2.9f, 1.05f, -0.25f), Col("#c23b32", 0.35f));
            B("Vetrinetta dei giornali", g, new Vector3(2.45f, 0.6f, -0.76f), new Vector3(2.85f, 0.95f, -0.75f), Col("#d8d2c2"));
            for (float x = 3.6f; x < 10f; x += 1.6f)
                Box("Paracolpi", g, new Vector3(x - 0.08f, 0f, -1.38f), new Vector3(x + 0.08f, 0.9f, -1.22f), Col("#e0c020", 0.3f));
            // il telefono a gettoni accanto alla porta laterale, e il cassonetto dietro
            Box("Telefono pubblico", g, new Vector3(X1 + 0.02f, 1.0f, 4.0f), new Vector3(X1 + 0.32f, 1.7f, 4.5f), Col("#8a9096", 0.5f));
            B("Cornetta", g, new Vector3(X1 + 0.32f, 1.35f, 4.1f), new Vector3(X1 + 0.38f, 1.55f, 4.18f), furnitureDark);
            Box("Cassonetto", g, new Vector3(3.5f, 0f, Z1 + 0.6f), new Vector3(5.3f, 1.3f, Z1 + 1.7f), Col("#2a5a3a", 0.3f));
        }

        /// <summary>
        /// Lo sporco, dentro e fuori: il fango portato dentro dalle scarpe (una scia dall'entrata alla cassa), lo sporco
        /// lungo i frighi e sotto gli scaffali, gli aloni d'acqua sul soffitto, le colature sui muri; fuori le colature
        /// sotto il tetto, le macchie d'olio sotto le pompe e nel posteggio, le pozzanghere, cartacce e bicchieri.
        /// </summary>
        static void Grime(Transform g)
        {
            var rng = new System.Random(77);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Material mud = MessaGrime.Grime("fango", new Color(0.22f, 0.17f, 0.11f, 0.75f), 1, false);
            Material dust = MessaGrime.Grime("polvere", new Color(0.12f, 0.11f, 0.1f, 0.55f), 2, false);
            Material water = MessaGrime.Grime("alone d'acqua", new Color(0.45f, 0.38f, 0.25f, 0.5f), 3, false);
            Material streak = MessaGrime.Grime("colature", new Color(0.1f, 0.09f, 0.08f, 0.7f), 4, true);
            Material oil = MessaGrime.Grime("olio", new Color(0.03f, 0.03f, 0.035f, 0.85f), 5, false);
            Material puddle = MessaGrime.Grime("pozzanghera", new Color(0.04f, 0.045f, 0.05f, 0.8f), 6, false);
            puddle.SetFloat("_Smoothness", 0.92f);
            EditorUtility.SetDirty(puddle);
            var inside = Group("Dentro", g);
            // la scia di fango dall'entrata verso la cassa e gli scaffali
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                Vector3 p = Vector3.Lerp(new Vector3(11.6f, F0, 0.6f), new Vector3(11.4f, F0, 4.2f), t) + new Vector3(R(-0.5f, 0.5f), 0f, R(-0.2f, 0.2f));
                MessaGrime.Decal(inside, "Fango", p, Vector3.up, new Vector2(R(0.6f, 1.1f), R(0.6f, 1.1f)), R(0f, 360f), mud);
            }
            for (int i = 0; i < 5; i++)
                MessaGrime.Decal(inside, "Fango", new Vector3(R(9.5f, 12.8f), F0, R(2.5f, 5.5f)), Vector3.up, new Vector2(R(0.7f, 1.3f), R(0.7f, 1.3f)), R(0f, 360f), mud);
            // lo sporco lungo i frighi e sotto gli scaffali
            for (float z = 0.8f; z < 6.8f; z += R(0.7f, 1.2f))
                MessaGrime.Decal(inside, "Polvere", new Vector3(1.25f, F0, z), Vector3.up, new Vector2(0.7f, R(0.8f, 1.4f)), R(0f, 360f), dust);
            foreach (float zc in new[] { 1.6f, 4.4f })
                for (float x = 4.4f; x < 9.3f; x += R(0.8f, 1.3f))
                    foreach (float side in new[] { -0.6f, 0.6f })
                        MessaGrime.Decal(inside, "Polvere", new Vector3(x, F0, zc + side), Vector3.up, new Vector2(R(0.6f, 1f), 0.45f), R(-15f, 15f), dust);
            MessaGrime.Decal(inside, "Polvere (angolo)", new Vector3(15.2f, F0, 2.3f), Vector3.up, new Vector2(1.2f, 1.2f), 30f, dust);
            // gli aloni d'acqua sul soffitto e le colature in basso sui muri
            foreach (var p in new[] { new Vector3(5.5f, H - 0.055f, 5.8f), new Vector3(9.4f, H - 0.055f, 7.6f), new Vector3(2.2f, H - 0.055f, 2.0f), new Vector3(12.5f, H - 0.055f, 1.4f) })
                MessaGrime.Decal(inside, "Alone d'acqua", p, Vector3.down, new Vector2(R(0.9f, 1.6f), R(0.9f, 1.6f)), R(0f, 360f), water);
            for (float x = 7.8f; x < 13f; x += R(0.9f, 1.6f))
                MessaGrime.Decal(inside, "Colature", new Vector3(x, F0 + 0.45f, Z1 - ET), Vector3.back, new Vector2(R(0.5f, 1f), 0.8f), 180f, streak);
            for (float z = 2.2f; z < 7.6f; z += R(1.2f, 2f))
                MessaGrime.Decal(inside, "Colature", new Vector3(X0 + ET, F0 + 2.4f, z), Vector3.right, new Vector2(R(0.4f, 0.8f), 0.9f), 180f, streak);
            // fuori: colature dal tetto sulla facciata e sul lato est
            var outside = Group("Fuori", g);
            for (float x = 0.6f; x < 14f; x += R(0.8f, 1.6f))
                MessaGrime.Decal(outside, "Colature", new Vector3(x, R(1.4f, 2.4f), Z0), Vector3.back, new Vector2(R(0.5f, 1.2f), R(1.5f, 2.6f)), 180f, streak);
            for (float z = 2.3f; z < 8f; z += R(0.9f, 1.6f))
                MessaGrime.Decal(outside, "Colature", new Vector3(X1, R(1.4f, 2.4f), z), Vector3.right, new Vector2(R(0.5f, 1.2f), R(1.5f, 2.6f)), 180f, streak);
            // l'olio sotto le pompe e nel posteggio, le pozzanghere, il fango sui bordi
            foreach (var p in new[] { new Vector3(5.6f, 0.034f, -5.6f), new Vector3(9.4f, 0.034f, -5.7f), new Vector3(7.4f, 0.034f, -4.4f), new Vector3(6.2f, 0.034f, -8.2f),
                                      new Vector3(18.55f, 0.03f, 4.6f), new Vector3(21.25f, 0.03f, 5.2f), new Vector3(23.95f, 0.03f, 4.4f), new Vector3(1.2f, 0.03f, -6f) })
                MessaGrime.Decal(outside, "Macchia d'olio", p, Vector3.up, new Vector2(R(0.8f, 1.6f), R(0.8f, 1.6f)), R(0f, 360f), oil);
            foreach (var p in new[] { new Vector3(-2.5f, 0.03f, -4f), new Vector3(12.8f, 0.03f, -2.2f), new Vector3(16.5f, 0.03f, -6.5f), new Vector3(3.5f, 0.03f, -10f),
                                      new Vector3(20f, 0.03f, 1.5f), new Vector3(-4f, 0.03f, 8f), new Vector3(9.8f, 0.03f, -9.8f) })
                MessaGrime.Decal(outside, "Pozzanghera", p, Vector3.up, new Vector2(R(1.5f, 3.2f), R(1.2f, 2.5f)), R(0f, 360f), puddle);
            for (int i = 0; i < 10; i++)
                MessaGrime.Decal(outside, "Fango", new Vector3(R(-5.5f, 25f), 0.03f, R(-10.8f, -9.6f)), Vector3.up, new Vector2(R(1f, 2f), R(0.6f, 1.2f)), R(0f, 360f), mud);
            // cartacce e bicchieri
            Material paper = Col("#d8d2c2", 0.1f), cup = Col("#b8303a", 0.3f);
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = new Vector3(R(-4f, 20f), 0.03f, R(-10f, -0.8f));
                if (p.x > 4.3f && p.x < 10.7f && p.z > -7.4f && p.z < -6.2f) continue;    // non sull'isola delle pompe
                var t = B(i % 3 == 0 ? "Bicchiere" : "Cartaccia", outside, p, p + (i % 3 == 0 ? new Vector3(0.08f, 0.11f, 0.08f) : new Vector3(R(0.1f, 0.2f), 0.02f, R(0.08f, 0.16f))), i % 3 == 0 ? cup : paper);
                t.transform.rotation = Quaternion.Euler(i % 3 == 0 ? 90f : R(-10f, 10f), R(0f, 360f), 0f);
            }
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = new Vector3(R(9.5f, 12.8f), F0, R(1f, 3.6f));
                B("Cartaccia", inside, p, p + new Vector3(R(0.08f, 0.16f), 0.015f, R(0.06f, 0.12f)), paper).transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
            }
        }

        static void Cars(Transform g)
        {
            // la macchina della mamma (bianca, guidata dal papà) alle pompe: muso a est
            var mom = HouseKit.Place(CarBuilder.MomCar(), g, new Vector3(7.7f, 0.025f, -4.0f), 0f);
            mom.name = "Macchina della mamma (guida il papà)";
            // il posteggio dei dipendenti: tre macchine col muso a nord
            var cars = CarBuilder.ParkingCars();
            float[] xs = { 18.55f, 21.25f, 23.95f };
            string[] names = { "Macchina della cassiera", "Macchina del commesso", "Macchina dell'uomo in fila" };
            for (int i = 0; i < 3; i++)
            {
                var c = HouseKit.Place(cars[(i * 5 + 2) % cars.Count], g, new Vector3(xs[i], 0.025f, 5.9f), -90f);
                c.name = names[i];
            }
        }

        /// <summary>Un muro invisibile che ferma solo il figliolo (layer "Ignore Raycast": la NavMesh e il mirino non lo vedono).</summary>
        static GameObject PlayerWall(Transform parent, string name, Vector3 min, Vector3 max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            go.AddComponent<BoxCollider>().size = max - min;
            go.layer = 2;
            return go;
        }

        static Collider NoRainBox(Transform parent, string name, Vector3 min, Vector3 max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            go.layer = 2;
            var b = go.AddComponent<BoxCollider>();
            b.isTrigger = true;
            b.size = max - min;
            return b;
        }

        /// <summary>
        /// Il modello delle creature (spento: la regia ne fa le copie). Mezzo metro: corpo grigio a goccia, otto zampe
        /// sottili a due segmenti, la bocca tonda davanti con i denti in cerchio, quattro occhi lattiginosi.
        /// </summary>
        internal static Creature BuildCreature(Transform parent)
        {
            Material skin = Flat("Pelle delle creature", "#7d8084", 0.35f), skinDark = Flat("Pelle scura delle creature", "#55585c", 0.3f),
                     tooth = Flat("Denti", "#e8e2cc", 0.5f), gum = Flat("Gola", "#5a1418", 0.6f), eye = Flat("Occhi lattiginosi", "#d8e4e8", 0.9f);
            var root = new GameObject("Creatura (modello)");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0f, -50f, 0f);
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.2f; agent.height = 0.4f; agent.speed = 7f; agent.acceleration = 30f; agent.angularSpeed = 900f;
            agent.autoTraverseOffMeshLink = true;
            agent.enabled = false;
            var c = root.AddComponent<Creature>();
            Transform Pivot(string n, Transform p, Vector3 local, Vector3 euler = default)
            { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = local; t.localRotation = Quaternion.Euler(euler); return t; }
            void Bx(Transform p, string n, Vector3 center, Vector3 size, Material m, Vector3 euler = default)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = n;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(p, false);
                go.transform.localPosition = center;
                go.transform.localRotation = Quaternion.Euler(euler);
                go.transform.localScale = size;
                go.GetComponent<Renderer>().sharedMaterial = m;
            }
            var body = Pivot("Corpo", root.transform, Vector3.zero);
            c.body = body;
            Bx(body, "Addome", new Vector3(0f, 0.2f, -0.1f), new Vector3(0.28f, 0.2f, 0.32f), skin);
            Bx(body, "Dorso", new Vector3(0f, 0.3f, -0.12f), new Vector3(0.2f, 0.06f, 0.26f), skinDark);
            Bx(body, "Torace", new Vector3(0f, 0.19f, 0.1f), new Vector3(0.22f, 0.17f, 0.16f), skin);
            // la bocca tonda: un anello di denti attorno alla gola rossa
            var mouth = Pivot("Bocca", body, new Vector3(0f, 0.19f, 0.19f));
            c.mouth = mouth;
            Bx(mouth, "Gola", Vector3.zero, new Vector3(0.11f, 0.11f, 0.02f), gum);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                Bx(mouth, "Dente", new Vector3(Mathf.Cos(a) * 0.065f, Mathf.Sin(a) * 0.065f, 0.012f), new Vector3(0.018f, 0.03f, 0.03f), tooth, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            foreach (var (x, y) in new[] { (-0.07f, 0.27f), (0.07f, 0.27f), (-0.035f, 0.3f), (0.035f, 0.3f) })
                Bx(body, "Occhio", new Vector3(x, y, 0.17f), new Vector3(0.03f, 0.03f, 0.02f), eye);
            // otto zampe: anca sul fianco, segmento che sale in fuori, ginocchio, segmento che scende a terra
            var legs = new List<Transform>();
            var knees = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                float z = 0.12f - i * 0.09f;
                foreach (float side in new[] { -1f, 1f })
                {
                    var hip = Pivot("Zampa", body, new Vector3(side * 0.1f, 0.2f, z), new Vector3(0f, side * (25f - i * 17f), 0f));
                    Bx(hip, "Femore", new Vector3(side * 0.11f, 0.07f, 0f), new Vector3(0.24f, 0.022f, 0.022f), skinDark, new Vector3(0f, 0f, side * 32f));
                    var knee = Pivot("Ginocchio", hip, new Vector3(side * 0.21f, 0.13f, 0f));
                    Bx(knee, "Tibia", new Vector3(side * 0.06f, -0.15f, 0f), new Vector3(0.018f, 0.32f, 0.018f), skin, new Vector3(0f, 0f, side * 22f));
                    legs.Add(hip);
                    knees.Add(knee);
                }
            }
            c.legs = legs.ToArray();
            c.knees = knees.ToArray();
            HorrorTestSceneBuilder.SetLayer(root, HorrorTestSceneBuilder.CharacterLayer);
            root.SetActive(false);
            return c;
        }

        /// <summary>Il revolver del papà (dietro nei pantaloni: si vede solo quando lo tira fuori). Canna verso +Z.</summary>
        internal static Transform BuildRevolver(Transform parent)
        {
            var gun = Group("Revolver del papà", parent);
            Material steel = Flat("Acciaio brunito", "#2a2c30", 0.6f), grip = Flat("Calcio di legno", "#5a3a22", 0.3f);
            void G(string n, Vector3 a, Vector3 b, Material m)
            {
                var go = Box(n, gun, a, b, m);
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            G("Calcio", new Vector3(-0.016f, -0.1f, -0.04f), new Vector3(0.016f, 0f, 0f), grip);
            G("Telaio", new Vector3(-0.015f, -0.01f, -0.03f), new Vector3(0.015f, 0.035f, 0.07f), steel);
            G("Tamburo", new Vector3(-0.022f, 0f, 0.015f), new Vector3(0.022f, 0.04f, 0.06f), steel);
            G("Canna", new Vector3(-0.008f, 0.018f, 0.07f), new Vector3(0.008f, 0.034f, 0.2f), steel);
            G("Grilletto", new Vector3(-0.004f, -0.04f, 0.005f), new Vector3(0.004f, -0.01f, 0.012f), steel);
            return gun;
        }

        // ------------------------------------------------------------------ personaggi, NavMesh, segnaposti

        static FantaLandia.Characters.CharacterMotor Npc(Transform parent, GameObject prefab, string name, string id, Vector3 pos, float yaw)
        {
            var m = HorrorTestSceneBuilder.BuildNpc(parent, prefab, name, id, pos, yaw);
            m.GetComponent<NpcActor>().keepPersonalSpace = false;
            var rig = m.GetComponentInChildren<FantaLandia.Characters.Body.BodyRig>();
            if (rig != null) rig.gameObject.AddComponent<Gestures>();
            return m;
        }

        static void BuildNavMesh()
        {
            var go = new GameObject("NavMesh (negozio e piazzale)");
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(8f, 2f, -4f);
            surface.size = new Vector3(70f, 10f, 46f);   // il piazzale, il negozio, il posteggio e la strada lì davanti
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << 2) | (1 << HorrorTestSceneBuilder.DoorLayer) | (1 << HorrorTestSceneBuilder.CharacterLayer));
            go.AddComponent<RuntimeNavMeshBaker>();
        }

        static void Markers(Transform g)
        {
            void M(string name, Vector3 p)
            {
                var t = new GameObject(name).transform;
                t.SetParent(g, false);
                t.position = p;
            }
            M("Inizio: il figliolo in fila col papà", new Vector3(11.0f, F0, 3.25f));
            M("Il papà in fila", new Vector3(11.6f, F0, 3.8f));
            M("L'uomo in fila", new Vector3(12.6f, F0, 4.9f));
            M("La cassiera", new Vector3(14.6f, F0, 5.6f));
            M("Il commesso (alla cassa)", new Vector3(14.6f, F0, 7.4f));
            M("La radio", new Vector3(15.5f, F0 + 1.1f, 7.5f));
            M("Porta del magazzino (dal negozio)", new Vector3(3.9f, F0, 6.6f));
            M("Dentro il magazzino", new Vector3(3.9f, F0, 8.3f));
            M("La porta sul retro (da dove entrano le creature)", new Vector3(1.4f, F0, 9.3f));
            M("Fuori dalla porta sul retro", new Vector3(1.4f, 0f, 11.2f));
            M("Il papà si mette tra il figliolo e il retro", new Vector3(9.8f, F0, 5.5f));
            M("Il commesso cade (davanti al magazzino)", new Vector3(5.2f, F0, 6.4f));
            M("La porta d'entrata (dentro)", new Vector3(11.6f, F0, 0.9f));
            M("La porta d'entrata (fuori)", new Vector3(11.6f, 0f, -1.2f));
            M("Portiera del passeggero (la macchina della mamma)", new Vector3(8.2f, 0f, -5.2f));
            M("Portiera del guidatore", new Vector3(7.4f, 0f, -2.8f));
            M("Scappa: sulla strada verso ovest", new Vector3(-30f, 0f, -15f));
            M("Scappa: sulla strada verso est", new Vector3(40f, 0f, -15f));
            M("Scappa: lo scricchiolio (oltre il piazzale)", new Vector3(7f, 0f, -16f));
        }
    }
}
