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
    /// Capitolo 3 – La stazione di servizio. BLOCK OUT: misure vere, volumi a tinta unita (muri grigi, mobili arancioni,
    /// vetri azzurri), porte che si aprono, NavMesh, personaggi al loro posto, segnaposti della storia. Notte, pioggia.
    ///
    /// Nord (+Z) è l'alto dello schizzo. Il minimarket va da x 0 a 16 e da z 0 (facciata con vetrine ed entrata) a 10,
    /// con gli angoli a est smussati. Dentro: il magazzino (lo scabuzzino) nell'angolo nord-ovest con la porta sul
    /// retro, i frighi lungo il muro ovest, due file di scaffali in mezzo, il bancone della cassa a L sul lato est con
    /// il retrocassa e la radio, la porta laterale verso il posteggio dei dipendenti. Fuori: la pensilina con le pompe
    /// davanti all'entrata (lì è ferma la macchina della mamma, guidata dal papà), la strada a sud da est a ovest,
    /// il posteggio con tre macchine a est (muso a nord), i campi tutto intorno.
    ///
    /// Menu: FantaLandia Messa > Crea capitolo 3 (la stazione di servizio, block out).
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

        [MenuItem("FantaLandia Messa/Crea capitolo 3 (la stazione di servizio, block out)")]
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
            dir.bloodMaterial = EditorAssetUtil.Mat("Cap2 Sangue", new Color(0.42f, 0.03f, 0.03f), 0.6f);
            var pts = Group("Punti della regia", world);
            Transform P(string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(pts, false); t.position = at; return t; }
            dir.radio = P("La radio", new Vector3(15.5f, F0 + 1.12f, 7.5f));
            dir.kidStart = P("Il figliolo in fila", new Vector3(11.0f, F0, 3.25f));
            dir.storeOutside = P("Davanti alla porta del magazzino", new Vector3(3.9f, F0, 6.5f));
            dir.storeInside = P("Dietro il muretto del magazzino (da fuori non si vede)", new Vector3(6.3f, F0, 7.9f));
            dir.storeDoorway = P("Appena dentro la porta del magazzino", new Vector3(3.9f, F0, 7.75f));
            dir.storeBlocker = PlayerWall(world, "Muro invisibile: il magazzino (solo per il figliolo)", new Vector3(3.3f, F0, 6.95f), new Vector3(4.5f, F0 + 2.3f, 7.4f));
            dir.backDoorInside = P("La porta sul retro (dentro)", new Vector3(1.4f, F0, 9.3f));
            dir.shieldPoint = P("Il papà davanti al figliolo", new Vector3(9.8f, F0, 3.4f));
            dir.clerkFall = P("Il commesso cade (sulla schiena, fuori dalla porta)", new Vector3(3.9f, F0, 6.2f));
            dir.entranceInside = P("L'entrata (dentro)", new Vector3(11.6f, F0, 1.0f));
            dir.entranceOutside = P("L'entrata (fuori)", new Vector3(11.6f, 0f, -1.4f));
            dir.carPassenger = P("Portiera del passeggero", new Vector3(8.2f, 0f, -5.3f));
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
            Debug.Log("[FantaLandia Messa] Capitolo 3 (block out) creato: " + ScenePath);
        }

        // ------------------------------------------------------------------ materiali

        static Material Flat(string name, string hex, float smooth = 0.1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return EditorAssetUtil.Mat("Cap3 " + name, c, smooth);
        }

        static void Materials()
        {
            wallOut = Flat("Muro esterno", "#b9b4ab");
            wallIn = Flat("Muro interno", "#dcd8cf");
            floorMat = Flat("Pavimento", "#9a968e", 0.3f);
            ceiling = Flat("Soffitto", "#ece9e2");
            furniture = Flat("Mobili", "#e0963c");
            furnitureDark = Flat("Mobili scuri", "#a86424");
            cooler = Flat("Frighi", "#9fd3e6", 0.5f);
            glassMat = EditorAssetUtil.Glass("Cap3 Vetro", new Color(0.36f, 0.88f, 0.9f), 0.3f);
            doorMat = Flat("Porte", "#5c4030");
            roofMat = Flat("Tetto", "#6b6b70");
            asphalt = Flat("Asfalto", "#3a3a3e", 0.35f);
            asphaltDark = Flat("Asfalto strada", "#2e2e32", 0.4f);
            lineMat = Flat("Strisce", "#d8c060");
            grassMat = Flat("Campi", "#4a5a34");
            concrete = Flat("Cemento", "#9a968c");
            pumpMat = Flat("Pompe", "#c23b32", 0.3f);
            canopyMat = Flat("Pensilina", "#e8e4da");
            signMat = EditorAssetUtil.Emissive("Cap3 Insegna", new Color(1f, 0.55f, 0.2f), 2f);
            lampMat = EditorAssetUtil.Emissive("Cap3 Neon", new Color(0.9f, 0.97f, 1f), 2.5f);
            AssetDatabase.SaveAssets();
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
            Box("Insegna", s, new Vector3(1.5f, H - 0.2f, Z0 - 0.35f), new Vector3(9f, H + 0.45f, Z0 - 0.2f), signMat);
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

        // ------------------------------------------------------------------ dentro (volumi)

        static GameObject Vol(Transform g, string name, float x0, float z0, float x1, float z1, float y0, float y1, Material m = null) =>
            Box(name, g, new Vector3(x0, F0 + y0, z0), new Vector3(x1, F0 + y1, z1), m != null ? m : furniture);

        static void Interior(Transform f)
        {
            float xi0 = X0 + ET;
            // i frighi lungo il muro ovest (sei ante di vetro)
            var cool = Group("Frighi", f);
            for (int i = 0; i < 6; i++)
            {
                float z = 0.6f + i * 1.05f;
                Vol(cool, "Frigo", xi0, z, xi0 + 0.75f, z + 1.0f, 0f, 2.05f, furnitureDark);
                Vol(cool, "Anta di vetro", xi0 + 0.75f, z + 0.05f, xi0 + 0.78f, z + 0.95f, 0.1f, 1.95f, cooler);
            }
            // gli scaffali: due file in mezzo, più l'espositore vicino alla cassa
            var sh = Group("Scaffali", f);
            foreach (float z in new[] { 1.6f, 4.4f })
            {
                Vol(sh, "Scaffale", 4.3f, z - 0.45f, 9.3f, z + 0.45f, 0f, 1.5f);
                Vol(sh, "Cartello del corridoio", 6.5f, z - 0.02f, 7.1f, z + 0.02f, 1.5f, 2.1f, furnitureDark);
            }
            Vol(sh, "Espositore", 10.2f, 5.4f, 11.2f, 6.6f, 0f, 1.0f);
            // la cassa: bancone a L, il registratore, il retrocassa con la radio
            var c = Group("Cassa", f);
            Vol(c, "Bancone (lungo)", CounterX - 0.3f, CounterZ0, CounterX + 0.3f, CounterZ1, 0f, 1.0f, furnitureDark);
            Vol(c, "Bancone (piede)", CounterX - 0.3f, CounterZ0, 15.2f, CounterZ0 + 0.6f, 0f, 1.0f, furnitureDark);
            Vol(c, "Registratore di cassa", CounterX - 0.2f, 6.2f, CounterX + 0.2f, 6.8f, 1.0f, 1.3f, concrete);
            Vol(c, "Retrocassa (sigarette)", 15.25f, 4.6f, 15.75f, 8.0f, 0f, 2.0f, furniture);
            Vol(c, "Radio", 15.3f, 7.3f, 15.7f, 7.75f, 1.0f, 1.25f, concrete);
            // il magazzino: libero in mezzo (ci passano il commesso, il papà e le creature); solo la scaffalatura al muro
            var st = Group("Magazzino", f);
            Vol(st, "Scaffalatura", xi0, StoreZ + 0.3f, xi0 + 0.5f, Z1 - ET, 0f, 2.4f, furnitureDark);
        }

        static void Lights(Transform g)
        {
            // i neon del soffitto: luce fredda, un po' verdina; una sfarfalla (la mette la regia)
            foreach (var p in new[] { new Vector3(3f, 0f, 3f), new Vector3(6.8f, 0f, 3f), new Vector3(10.5f, 0f, 3f), new Vector3(6.8f, 0f, 6f), new Vector3(13.8f, 0f, 6.5f), new Vector3(3.8f, 0f, 8.6f) })
            {
                Box("Neon", g, new Vector3(p.x - 0.6f, H - 0.12f, p.z - 0.08f), new Vector3(p.x + 0.6f, H - 0.06f, p.z + 0.08f), lampMat);
                PointLight(g, "Luce al neon", new Vector3(p.x, H - 0.4f, p.z), 7f, 1.3f, new Color(0.88f, 0.96f, 1f), p.x > 13f);
            }
        }

        // ------------------------------------------------------------------ fuori: pensilina, pompe, insegna

        static void Forecourt(Transform g)
        {
            // la pensilina sopra le pompe, coi pilastri e le luci
            Box("Tetto della pensilina", g, new Vector3(2.4f, 4.6f, -8.8f), new Vector3(14.2f, 5.0f, -3.4f), canopyMat);
            Box("Bordo luminoso", g, new Vector3(2.35f, 4.55f, -3.45f), new Vector3(14.25f, 4.7f, -3.35f), signMat);
            foreach (float x in new[] { 3.2f, 13.4f })
                foreach (float z in new[] { -7.9f, -4.3f })
                    Box("Pilastro", g, new Vector3(x - 0.15f, 0f, z - 0.15f), new Vector3(x + 0.15f, 4.6f, z + 0.15f), concrete);
            foreach (var p in new[] { new Vector3(4.5f, 0f, -5f), new Vector3(10.9f, 0f, -5f), new Vector3(7.7f, 0f, -7.6f) })
            {
                Box("Faretto", g, new Vector3(p.x - 0.3f, 4.5f, p.z - 0.3f), new Vector3(p.x + 0.3f, 4.6f, p.z + 0.3f), lampMat);
                PointLight(g, "Luce della pensilina", new Vector3(p.x, 4.3f, p.z), 12f, 2.2f, new Color(1f, 0.96f, 0.88f), p.z < -6f);
            }
            // l'isola delle pompe
            Floor("Isola delle pompe", g, new Vector3(4.4f, 0f, -7.3f), new Vector3(10.6f, 0.18f, -6.3f), concrete, Surface.Concrete);
            foreach (float x in new[] { 5.6f, 9.4f })
            {
                Box("Pompa", g, new Vector3(x - 0.45f, 0.18f, -7.15f), new Vector3(x + 0.45f, 1.9f, -6.45f), pumpMat);
                Box("Pistola", g, new Vector3(x + 0.45f, 0.9f, -6.9f), new Vector3(x + 0.55f, 1.3f, -6.7f), concrete);
            }
            // il cartello coi prezzi, alto, verso la strada
            Box("Palo del cartello", g, new Vector3(-3.15f, 0f, -9.65f), new Vector3(-2.85f, 6f, -9.35f), concrete);
            Box("Cartello dei prezzi", g, new Vector3(-4.2f, 6f, -9.6f), new Vector3(-1.8f, 7.8f, -9.4f), signMat);
            PointLight(g, "Luce del cartello", new Vector3(-3f, 6.8f, -8.6f), 8f, 1.2f, new Color(1f, 0.6f, 0.3f), false);
            // i lampioni del piazzale
            foreach (var p in new[] { new Vector3(-4.5f, 0f, 4f), new Vector3(24.5f, 0f, 10.5f), new Vector3(20f, 0f, -9.5f) })
            {
                Box("Lampione", g, new Vector3(p.x - 0.1f, 0f, p.z - 0.1f), new Vector3(p.x + 0.1f, 5.5f, p.z + 0.1f), concrete);
                Box("Lampada", g, new Vector3(p.x - 0.35f, 5.4f, p.z - 0.2f), new Vector3(p.x + 0.35f, 5.55f, p.z + 0.2f), lampMat);
                PointLight(g, "Luce del lampione", new Vector3(p.x, 5.2f, p.z), 12f, 1.4f, new Color(1f, 0.82f, 0.55f), false);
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
        static Creature BuildCreature(Transform parent)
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
        static Transform BuildRevolver(Transform parent)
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
