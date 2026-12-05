using System.Collections.Generic;
using System.Linq;
using FantaLandia.Characters;
using FantaLandia.Characters.Body;
using BodyPart = FantaLandia.Characters.Body.BodyPart;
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
    /// Capitolo 4 – La strada. Una strada dritta in mezzo ai campi, di notte, nella nebbia e sotto la pioggia battente:
    /// la macchina della mamma ferma senza benzina coi fari accesi, il papà al volante e il figliolo seduto accanto.
    /// Più in là, spenti finché non arrivano, i due camion militari, l'elicottero col faro, cinque militari (elmetto,
    /// maschera antigas, giubbotto; tre col fucile e la torcia, due col lanciafiamme e le bombole sulla schiena).
    /// Il muso della macchina guarda +X e la macchina sta all'origine: le coordinate della macchina sono quelle del mondo.
    /// Menu: FantaLandia Messa > Crea capitolo 4 (la strada).
    /// </summary>
    public static class RoadSceneBuilder
    {
        const string Folder = "Assets/_Project/Messa";
        const string ScenePath = Folder + "/Scenes/Messa_Capitolo4.unity";
        const float RoadZ0 = -1.75f, RoadZ1 = 5.35f, RoadMid = 1.8f;      // la macchina sta nella corsia di destra (z = 0)
        const float SeatH = 0.53f;
        const float CarScale = 1.5f;

        static Material asphalt, grass, lineMat, gravel, wood, olive, oliveDark, canvas, rubber, steel, blackMetal, lens, mask, vest, tank, glassDark;
        static Material beamMat, flameMat, smokeMat;

        [MenuItem("FantaLandia Messa/Crea capitolo 4 (la strada)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            Materials();

            var world = new GameObject("Mondo").transform;
            Night(world);
            Ground(Group("Strada e campi", world));
            Roadside(Group("Bordo strada (pali, staccionate, alberi)", world));

            // --- la macchina, ferma
            var carGo = Place(CarBuilder.MomCar(), world, Vector3.zero, 0f);
            carGo.name = "Macchina della mamma (ferma, senza benzina)";
            var carCol = carGo.GetComponent<BoxCollider>();
            if (carCol != null) carCol.enabled = false;                        // si sta dentro: niente scatola intorno
            var carIn = Group("Dentro la macchina (punti, luci, superfici)", carGo.transform);
            var lights = Headlights(carIn);
            InteriorLights(carIn);
            BloodSurfaces(carIn);
            var obstacle = new GameObject("Ingombro della macchina (per chi cammina fuori)").AddComponent<NavMeshObstacle>();
            obstacle.transform.SetParent(carIn, false);
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 0.7f, 0f);
            obstacle.size = new Vector3(4.6f, 1.4f, 1.9f);
            obstacle.carving = true;
            obstacle.enabled = false;                                           // lo accende la regia (quando il papà è seduto)

            // --- personaggi
            Dictionary<string, GameObject> cast = MessaCast.BuildAll();
            var people = Group("Personaggi", world);
            var dad = HomeSceneBuilder.Npc(people, cast["giustino"], "Giustino", "giustino", new Vector3(-0.05f, 0f, 0.36f), 90f);
            ChurchSceneBuilder.Player(cast["figliolo"], new Vector3(-0.05f, 0f, -0.36f), 90f);
            var fpc = Object.FindFirstObjectByType<FirstPersonController>();
            if (fpc != null)
            {
                var cc = fpc.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;                             // è già seduto in macchina
                var pause = fpc.gameObject.AddComponent<NotebookMenu>();
                pause.handFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Horror/UI/Fonts/Kalam-Regular.ttf");
                pause.openOnStart = false;
                pause.squaredPaper = true;
                pause.pauseMenu = true;
                pause.diaryTitle = "I miei appunti";
                pause.diarySubtitle = "La strada · Capitolo 4";
            }
            var kidSeat = new GameObject("Sedile del passeggero (il figliolo)").AddComponent<Seat>();
            kidSeat.transform.SetParent(carIn, false);
            kidSeat.transform.SetPositionAndRotation(new Vector3(-0.05f, 0f, -0.36f), Quaternion.Euler(0f, 90f, 0f));
            kidSeat.height = SeatH;
            kidSeat.group = "macchina";
            kidSeat.label = "";
            var dadSeat = new GameObject("Sedile del guidatore (il papà)").transform;
            dadSeat.SetParent(carIn, false);
            dadSeat.SetPositionAndRotation(new Vector3(-0.05f, 0f, 0.36f), Quaternion.Euler(0f, 90f, 0f));

            Creature creature = StationSceneBuilder.BuildCreature(people);
            Transform gun = StationSceneBuilder.BuildRevolver(world);

            // --- i militari
            var army = Group("I militari", world);
            var truckFront = Truck(army, "Camion militare (arriva davanti)", new Vector3(95f, 0f, 3.6f), 180f);
            var truckBack = Truck(army, "Camion militare (arriva da dietro)", new Vector3(-95f, 0f, 0f), 0f);
            Transform P(string name, Vector3 at, float yaw = 0f) { var t = new GameObject(name).transform; t.SetParent(army, false); t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); return t; }
            var frontStop = P("Il camion davanti si ferma qui", new Vector3(15f, 0f, 3.6f), 180f);
            var backStop = P("Il camion dietro si ferma qui", new Vector3(-15f, 0f, 0f));
            var soldiers = new SoldierGear[5];
            Vector3[] spawn = { new Vector3(16.5f, 0f, 5.4f), new Vector3(-16.6f, 0f, -1.7f), new Vector3(16.6f, 0f, 1.8f), new Vector3(17.6f, 0f, 5.4f), new Vector3(-16.6f, 0f, 1.7f) };
            float[] spawnYaw = { -100f, 80f, -80f, -100f, 100f };
            string[] names = { "Militare (la portiera del papà)", "Militare (la torcia al finestrino)", "Militare (davanti alla macchina)", "Militare col lanciafiamme (davanti)", "Militare col lanciafiamme (dietro)" };
            for (int i = 0; i < 5; i++)
            {
                var prefab = BlockyCharacterBuilder.Build(MessaCast.Soldato(i));
                var m = HomeSceneBuilder.Npc(army, prefab, names[i], "militare", spawn[i], spawnYaw[i]);
                soldiers[i] = Gear(m, i >= 3);
            }
            Transform[] posts =
            {
                P("Militare 1: dove si mette (combattimento)", new Vector3(9f, 0f, 2.6f), -100f),
                P("Militare 2: dove si mette (combattimento)", new Vector3(-8.5f, 0f, -2.6f), 80f),
                P("Militare 3: dove si mette (combattimento)", new Vector3(10f, 0f, -2.6f), -80f),
                P("Lanciafiamme davanti: dove si mette", new Vector3(7.5f, 0f, 0.7f), -90f),
                P("Lanciafiamme dietro: dove si mette", new Vector3(-7f, 0f, 1.6f), 90f),
            };
            Transform[] carPosts =
            {
                P("Militare 1: alla portiera del papà", new Vector3(-0.9f, 0f, 1.95f), 165f),
                P("Militare 2: al finestrino del figliolo", new Vector3(-0.2f, 0f, -2.05f), 0f),
                P("Militare 3: davanti al cofano", new Vector3(5.3f, 0f, 0.3f), -90f),
                P("Lanciafiamme davanti: in attesa", new Vector3(6f, 0f, 2.8f), -120f),
                P("Lanciafiamme dietro: in attesa", new Vector3(-5.2f, 0f, 1.6f), 90f),
            };
            var heliLight = Helicopter(army);
            var heli0 = P("L'elicottero passa da qui...", new Vector3(-45f, 34f, 28f));
            var heli1 = P("...a qui", new Vector3(45f, 34f, -12f));

            // --- effetti
            var fx = new GameObject("Effetti a particelle").AddComponent<MessaFx>();
            fx.transform.SetParent(world, false);
            fx.softMaterial = ChurchSceneBuilder.ParticleMat("Messa Particella morbida", ChurchSceneBuilder.SoftDot());
            fx.bitMaterial = ChurchSceneBuilder.ParticleMat("Messa Particella quadrata", Texture2D.whiteTexture);
            fx.churchInside = new Bounds(new Vector3(0f, -500f, 0f), Vector3.one);
            var rainGo = new GameObject("Pioggia");
            rainGo.transform.SetParent(world, false);
            var rainFx = rainGo.AddComponent<RainFx>();
            rainFx.dropMaterial = ChurchSceneBuilder.ParticleMat("Cap2 Goccia di pioggia", Texture2D.whiteTexture);
            rainFx.splashMaterial = fx.softMaterial;
            rainFx.heavy = true;
            rainFx.noRain = new Collider[] { NoRainBox(world, "Dentro la macchina (niente pioggia)", new Vector3(-2.3f, 0.2f, -0.95f) * CarScale, new Vector3(2.3f, 1.45f, 0.95f) * CarScale) };

            BuildNavMesh();
            Sounds(world);

            // --- la regia
            var dir = new GameObject("Regia capitolo 4").AddComponent<RoadDirector>();
            dir.giustino = dad;
            dir.soldiers = soldiers;
            dir.soldierPosts = posts;
            dir.soldierCarPosts = carPosts;
            dir.car = carGo.GetComponent<CarRig>();
            dir.kidSeat = kidSeat;
            dir.dadSeat = dadSeat;
            dir.headlights = lights;
            Transform C(string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(carIn, false); t.position = at; return t; }
            dir.ignition = C("La chiave (a destra del piantone)", new Vector3(0.42f, 0.7f, 0.17f));
            dir.wheelLeft = C("Volante: mano sinistra", new Vector3(0.323f, 0.875f, 0.53f));
            dir.wheelRight = C("Volante: mano destra", new Vector3(0.323f, 0.875f, 0.19f));
            dir.wheelTop = C("Volante: in cima", new Vector3(0.37f, 0.995f, 0.36f));
            dir.hoodPoint = C("Sul cofano", new Vector3(1.45f, 0.93f, 0f));
            dir.roofPoint = C("Sul tetto", new Vector3(-0.3f, 1.34f, 0f));
            dir.kidWindowOut = C("Fuori dal finestrino del figliolo", new Vector3(-0.15f, 1.0f, -0.95f));
            dir.dadLap = C("In grembo al papà", new Vector3(0.1f, 0.6f, 0.34f));
            dir.floorPoint = C("Il tappetino del papà", new Vector3(0.25f, 0.38f, 0.45f));
            dir.revolver = gun;
            dir.creatureTemplate = creature;
            dir.bloodMaterial = MessaGrime.Blood();
            dir.flameMaterial = flameMat;
            dir.smokeMaterial = smokeMat;
            dir.beamMaterial = beamMat;
            dir.rain = rainFx;
            dir.truckFront = truckFront;
            dir.truckBack = truckBack;
            dir.truckFrontStop = frontStop;
            dir.truckBackStop = backStop;
            dir.helicopterLight = heliLight;
            dir.helicopterPath0 = heli0;
            dir.helicopterPath1 = heli1;
            dir.carObstacle = obstacle;

            // solo in questa scena la macchina è una volta e mezza più grande (il papà e il figliolo ci stanno seduti
            // davvero): tutto quello che sta dentro (sedili, punti, luci, superfici) si ingrandisce con lei. I sedili
            // poi salgono di 25 cm, all'altezza del cuscino.
            carGo.transform.localScale = Vector3.one * CarScale;
            foreach (var seat in new[] { kidSeat.transform, dadSeat })
                seat.position += Vector3.up * 0.25f;
            dad.transform.position = dadSeat.position;
            var kp = kidSeat.transform.position; kp.x = 0.1f;                  // il figliolo un po' più avanti sul sedile
            kidSeat.transform.position = kp;
            if (fpc != null) fpc.transform.position = kidSeat.transform.position;

            new GameObject("Impostazioni").AddComponent<SettingsApplier>();
            ChurchSceneBuilder.Footsteps();
            ChurchSceneBuilder.PostProcessing(world);

            System.IO.Directory.CreateDirectory(Folder + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            int at = list.FindIndex(x => x.path.EndsWith("/Messa_Capitolo3.unity"));
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[FantaLandia Messa] Capitolo 4 creato: " + ScenePath);
        }

        // ------------------------------------------------------------------ materiali

        static Material Flat(string name, string hex, float smooth = 0.1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return EditorAssetUtil.Mat("Cap4 " + name, c, smooth);
        }

        static void Materials()
        {
            asphalt = MT("Cap4 Asfalto bagnato", "#2c2c30", ProceduralTextures.Kind.Asphalt, 3f, 0.65f, 0.12f);
            grass = MT("Cap4 Campi di notte", "#36402a", ProceduralTextures.Kind.Grass, 4f, 0.15f, 0.25f);
            gravel = MT("Cap4 Banchina", "#5a5650", ProceduralTextures.Kind.Gravel, 1.5f, 0.3f, 0.2f);
            wood = MT("Cap4 Legno dei pali", "#3e3328", ProceduralTextures.Kind.WoodGrain, 1f, 0.1f, 0.2f);
            lineMat = Flat("Strisce", "#c8b45a", 0.5f);
            olive = Flat("Verde militare", "#4b5236", 0.2f);
            oliveDark = Flat("Verde militare scuro", "#363b27", 0.25f);
            canvas = Flat("Telone del camion", "#55593c", 0.05f);
            rubber = Flat("Gomma", "#151515", 0.2f);
            steel = Flat("Acciaio", "#5a5d60", 0.55f);
            blackMetal = Flat("Metallo nero", "#1c1d1f", 0.45f);
            lens = Flat("Lenti della maschera", "#1d2a30", 0.95f);
            mask = Flat("Maschera antigas", "#222421", 0.35f);
            vest = Flat("Giubbotto", "#3f4430", 0.15f);
            tank = Flat("Bombole", "#5d5a48", 0.4f);
            glassDark = Flat("Vetro scuro", "#14181c", 0.9f);
            flameMat = Additive("Cap4 Fiamma (additiva)", ChurchSceneBuilder.SoftDot(), Color.white);
            beamMat = Additive("Cap4 Fascio di luce", Texture2D.whiteTexture, new Color(1f, 0.95f, 0.82f, 0.09f));
            smokeMat = ChurchSceneBuilder.ParticleMat("Cap4 Fumo", ChurchSceneBuilder.SoftDot());
            AssetDatabase.SaveAssets();
        }

        /// <summary>Un materiale additivo (le fiamme, i fasci di luce nella nebbia): illumina, non copre.</summary>
        static Material Additive(string name, Texture tex, Color color)
        {
            var m = ChurchSceneBuilder.ParticleMat(name, tex);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject B(string name, Transform parent, Vector3 min, Vector3 max, Material m)
        {
            var go = Box(name, parent, min, max, m);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // ------------------------------------------------------------------ la notte

        /// <summary>Notte fonda, nebbia fitta (si vede a una ventina di metri), pioggia: il buio è dappertutto.</summary>
        static void Night(Transform world)
        {
            string path = Folder + "/Generated/Cielo di notte (nebbia).mat";
            EditorAssetUtil.EnsureFolder(Folder + "/Generated");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Skybox/Procedural");
            if (sky == null) { sky = new Material(sh); AssetDatabase.CreateAsset(sky, path); }
            sky.SetFloat("_SunDisk", 0f);
            sky.SetFloat("_AtmosphereThickness", 0.5f);
            sky.SetColor("_SkyTint", new Color(0.2f, 0.22f, 0.26f));
            sky.SetColor("_GroundColor", new Color(0.04f, 0.04f, 0.05f));
            sky.SetFloat("_Exposure", 0.04f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            var moon = new GameObject("Luna (dietro la nebbia)").AddComponent<Light>();
            moon.transform.SetParent(world, false);
            moon.type = LightType.Directional;
            moon.color = new Color(0.5f, 0.58f, 0.75f);
            moon.intensity = 0.05f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(50f, 160f, 0f);
            RenderSettings.sun = moon;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.055f, 0.06f, 0.08f);
            RenderSettings.ambientEquatorColor = new Color(0.04f, 0.04f, 0.05f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.02f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.1f, 0.105f, 0.115f);
            RenderSettings.fogDensity = 0.11f;                                  // nebbia fitta: dopo una decina di metri non si vede più niente
            DynamicGI.UpdateEnvironment();
        }

        // ------------------------------------------------------------------ la strada

        static void Ground(Transform g)
        {
            Floor("Campi", g, new Vector3(-400f, -0.25f, -400f), new Vector3(400f, -0.02f, 400f), grass, Surface.Grass);
            Floor("Strada", g, new Vector3(-400f, -0.02f, RoadZ0), new Vector3(400f, 0f, RoadZ1), asphalt, Surface.Concrete);
            Floor("Banchina (destra)", g, new Vector3(-400f, -0.03f, RoadZ0 - 1.4f), new Vector3(400f, -0.01f, RoadZ0), gravel, Surface.Gravel);
            Floor("Banchina (sinistra)", g, new Vector3(-400f, -0.03f, RoadZ1), new Vector3(400f, -0.01f, RoadZ1 + 1.4f), gravel, Surface.Gravel);
            for (float x = -200f; x < 200f; x += 7f)
                B("Striscia", g, new Vector3(x, 0f, RoadMid - 0.06f), new Vector3(x + 3.5f, 0.004f, RoadMid + 0.06f), lineMat);
            B("Linea del bordo (destra)", g, new Vector3(-200f, 0f, RoadZ0 + 0.1f), new Vector3(200f, 0.004f, RoadZ0 + 0.2f), lineMat);
            B("Linea del bordo (sinistra)", g, new Vector3(-200f, 0f, RoadZ1 - 0.2f), new Vector3(200f, 0.004f, RoadZ1 - 0.1f), lineMat);
        }

        /// <summary>I pali del telefono storti, le staccionate col filo spinato, qualche albero secco, i fossi.</summary>
        static void Roadside(Transform g)
        {
            var rng = new System.Random(44);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (float x = -140f; x < 140f; x += 36f)
            {
                var pole = Group("Palo del telefono", g);
                pole.position = new Vector3(x + R(-2f, 2f), 0f, RoadZ0 - 3.2f);
                pole.rotation = Quaternion.Euler(R(-4f, 4f), R(0f, 360f), R(-4f, 4f));
                B("Palo", pole, new Vector3(-0.13f, -0.3f, -0.13f), new Vector3(0.13f, 8f, 0.13f), wood);
                B("Traversa", pole, new Vector3(-0.9f, 7.2f, -0.06f), new Vector3(0.9f, 7.35f, 0.06f), wood);
            }
            foreach (float zs in new[] { RoadZ0 - 2.4f, RoadZ1 + 2.4f })
                for (float x = -90f; x < 90f; x += 3f)
                {
                    if (rng.NextDouble() < 0.08) continue;                        // qualche palo manca
                    var p = B("Paletto", g, new Vector3(x - 0.05f, -0.2f, zs - 0.05f), new Vector3(x + 0.05f, 1.15f + R(-0.1f, 0.1f), zs + 0.05f), wood);
                    p.transform.rotation = Quaternion.Euler(R(-6f, 6f), 0f, R(-6f, 6f));
                    foreach (float y in new[] { 0.55f, 0.95f })
                        B("Filo", g, new Vector3(x, y, zs - 0.005f), new Vector3(x + 3f, y + 0.01f, zs + 0.005f), steel);
                }
            for (int i = 0; i < 26; i++)
            {
                float x = R(-70f, 70f), z = rng.NextDouble() < 0.5 ? R(-40f, -9f) : R(12f, 45f);
                var t = Group("Albero secco", g);
                t.position = new Vector3(x, 0f, z);
                float h = R(4f, 8f);
                B("Tronco", t, new Vector3(-0.18f, -0.2f, -0.18f), new Vector3(0.18f, h, 0.18f), wood);
                for (int k = 0; k < 4; k++)
                {
                    var br = B("Ramo", t, Vector3.zero, Vector3.one, wood);
                    br.transform.position = t.position + Vector3.up * R(h * 0.5f, h * 0.95f);
                    br.transform.rotation = Quaternion.Euler(R(-60f, 60f), R(0f, 360f), R(30f, 70f));
                    br.transform.localScale = new Vector3(0.08f, R(1.2f, 2.6f), 0.08f);
                }
            }
        }

        // ------------------------------------------------------------------ la macchina

        /// <summary>I fari accesi (la batteria li tiene ancora): due coni di luce nella nebbia davanti alla macchina.</summary>
        static Light[] Headlights(Transform parent)
        {
            var list = new List<Light>();
            foreach (float z in new[] { -0.58f, 0.58f })
            {
                var l = new GameObject("Faro").AddComponent<Light>();
                l.transform.SetParent(parent, false);
                // davanti alla lente (dentro la carrozzeria la macchina stessa le farebbe ombra e un faro resterebbe spento)
                l.transform.SetPositionAndRotation(new Vector3(2.42f, 0.66f, z), Quaternion.Euler(4f, 90f, 0f));
                l.type = LightType.Spot;
                l.spotAngle = 52f;
                l.innerSpotAngle = 30f;
                l.range = 38f;
                l.intensity = 7f;
                l.color = new Color(1f, 0.93f, 0.78f);
                l.shadows = LightShadows.None;
                LightBeam.Make(l.transform, 16f, 4.2f, beamMat, 0.09f);
                list.Add(l);
            }
            return list.ToArray();
        }

        static void InteriorLights(Transform parent)
        {
            var dash = PointLight(parent, "Luce dei quadranti", new Vector3(0.36f, 0.86f, 0.3f), 1.4f, 0.35f, new Color(0.6f, 0.9f, 0.7f), false);
            dash.transform.SetParent(parent, true);
            // la plafoniera sul cielo dell'auto, accesa: una lucina calda (la luce viene da lì, non dal nulla)
            var lampMat = EditorAssetUtil.Emissive("Cap4 Plafoniera accesa", new Color(1f, 0.78f, 0.5f), 1.6f);
            B("Plafoniera (cornice)", parent, new Vector3(-0.29f, 1.262f, -0.09f), new Vector3(-0.11f, 1.282f, 0.09f), blackMetal);
            B("Plafoniera (vetrino)", parent, new Vector3(-0.27f, 1.255f, -0.07f), new Vector3(-0.13f, 1.263f, 0.07f), lampMat);
            var fill = PointLight(parent, "Luce della plafoniera", new Vector3(-0.2f, 1.2f, 0f), 2.4f, 0.22f, new Color(1f, 0.74f, 0.45f), false);
            fill.transform.SetParent(parent, true);
        }

        /// <summary>Superfici invisibili dentro la macchina, solo perché il sangue ci si attacchi (cielo, parabrezza, finestrino, cruscotto).</summary>
        static void BloodSurfaces(Transform parent)
        {
            var g = Group("Superfici per il sangue (invisibili)", parent);
            void S(string n, Vector3 c, Vector3 size, Vector3 euler)
            {
                var go = new GameObject(n);
                go.transform.SetParent(g, false);
                go.transform.SetPositionAndRotation(c, Quaternion.Euler(euler));
                go.AddComponent<BoxCollider>().size = size;
                go.layer = HorrorTestSceneBuilder.DoorLayer;      // fuori dalla NavMesh (sennò il papà finiva seduto sul tetto)
            }
            S("Cielo", new Vector3(-0.25f, 1.29f, 0f), new Vector3(1.9f, 0.02f, 1.4f), Vector3.zero);
            S("Parabrezza", new Vector3(0.53f, 1.075f, 0f), new Vector3(0.69f, 0.02f, 1.4f), new Vector3(0f, 0f, -34.4f));
            S("Finestrino del passeggero", new Vector3(-0.15f, 1.08f, -0.78f), new Vector3(1.4f, 0.38f, 0.02f), Vector3.zero);
            S("Cruscotto", new Vector3(0.55f, 0.87f, 0f), new Vector3(0.4f, 0.02f, 1.4f), Vector3.zero);
            S("Schienale del passeggero", new Vector3(-0.36f, 0.85f, -0.36f), new Vector3(0.1f, 0.6f, 0.5f), new Vector3(0f, 0f, 14f));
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

        // ------------------------------------------------------------------ i militari

        /// <summary>
        /// Un camion militare (muso +X): cabina, cofano, cassone col telone, sei ruote, paraurti, i fari (con i coni di luce)
        /// e il faro sulla cabina. Spento finché non arriva (lo accende la regia).
        /// </summary>
        static Transform Truck(Transform parent, string name, Vector3 at, float yaw)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var t = new GameObject("Modello").transform;
            t.SetParent(root, false);
            void L(string n, Vector3 a, Vector3 b, Material m) => B(n, t, a, b, m);
            L("Telaio", new Vector3(-3.7f, 0.55f, -1.05f), new Vector3(3.7f, 0.9f, 1.05f), blackMetal);
            L("Cabina", new Vector3(1.9f, 0.9f, -1.2f), new Vector3(3.3f, 2.55f, 1.2f), olive);
            L("Tetto della cabina", new Vector3(1.85f, 2.55f, -1.22f), new Vector3(3.35f, 2.62f, 1.22f), oliveDark);
            L("Parabrezza", new Vector3(3.3f, 1.75f, -1.05f), new Vector3(3.33f, 2.4f, 1.05f), glassDark);
            L("Finestrino", new Vector3(2.4f, 1.75f, -1.21f), new Vector3(3.1f, 2.3f, 1.21f), glassDark);
            L("Cofano", new Vector3(3.3f, 0.9f, -1.0f), new Vector3(4.25f, 1.75f, 1.0f), olive);
            L("Griglia", new Vector3(4.25f, 1.0f, -0.75f), new Vector3(4.3f, 1.65f, 0.75f), blackMetal);
            L("Paraurti", new Vector3(4.25f, 0.55f, -1.2f), new Vector3(4.45f, 0.85f, 1.2f), blackMetal);
            L("Cassone", new Vector3(-3.7f, 0.9f, -1.2f), new Vector3(1.85f, 1.45f, 1.2f), olive);
            L("Telone", new Vector3(-3.75f, 1.45f, -1.22f), new Vector3(1.75f, 3.05f, 1.22f), canvas);
            for (float x = -3.2f; x < 1.8f; x += 1.1f) L("Centina", new Vector3(x, 1.45f, -1.24f), new Vector3(x + 0.06f, 3.07f, 1.24f), oliveDark);
            L("Stella bianca (porta sinistra)", new Vector3(2.4f, 1.15f, 1.205f), new Vector3(2.9f, 1.6f, 1.215f), Flat("Bianco militare", "#d8d8cc"));
            L("Stella bianca (porta destra)", new Vector3(2.4f, 1.15f, -1.215f), new Vector3(2.9f, 1.6f, -1.205f), Flat("Bianco militare", "#d8d8cc"));
            foreach (float x in new[] { 3.0f, -1.4f, -2.7f })
                foreach (float z in new[] { -1.05f, 1.05f })
                {
                    var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    w.name = "Ruota";
                    Object.DestroyImmediate(w.GetComponent<Collider>());
                    w.transform.SetParent(t, false);
                    w.transform.localPosition = new Vector3(x, 0.55f, z);
                    w.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    w.transform.localScale = new Vector3(1.1f, 0.18f, 1.1f);
                    w.GetComponent<Renderer>().sharedMaterial = rubber;
                }
            var lampMat = EditorAssetUtil.Emissive("Cap4 Fari del camion", new Color(1f, 0.95f, 0.85f), 3f);
            foreach (float z in new[] { -0.85f, 0.85f })
            {
                L("Faro", new Vector3(4.3f, 1.2f, z - 0.15f), new Vector3(4.34f, 1.42f, z + 0.15f), lampMat);
                var l = new GameObject("Luce del faro").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.localPosition = new Vector3(4.4f, 1.3f, z);
                l.transform.localRotation = Quaternion.Euler(5f, 90f, 0f);
                l.type = LightType.Spot;
                l.spotAngle = 55f;
                l.range = 45f;
                l.intensity = 9f;
                l.color = new Color(1f, 0.95f, 0.85f);
                l.shadows = LightShadows.None;
                LightBeam.Make(l.transform, 20f, 5f, beamMat, 0.12f);
            }
            // il faro sulla cabina, puntato davanti e in basso
            L("Faro sulla cabina", new Vector3(2.9f, 2.62f, -0.2f), new Vector3(3.2f, 2.85f, 0.2f), blackMetal);
            var s = new GameObject("Faro sulla cabina (luce)").AddComponent<Light>();
            s.transform.SetParent(t, false);
            s.transform.localPosition = new Vector3(3.25f, 2.75f, 0f);
            s.transform.localRotation = Quaternion.Euler(9f, 90f, 0f);
            s.type = LightType.Spot;
            s.spotAngle = 22f;
            s.range = 60f;
            s.intensity = 16f;
            s.color = new Color(0.9f, 0.95f, 1f);
            s.shadows = LightShadows.Soft;
            LightBeam.Make(s.transform, 26f, 3.5f, beamMat, 0.15f);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            root.gameObject.SetActive(false);
            return root;
        }

        /// <summary>Il faro dell'elicottero (l'elicottero non si vede: è sopra la nebbia): un cono lungo verso terra.</summary>
        static Light Helicopter(Transform parent)
        {
            var l = new GameObject("Faro dell'elicottero").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.SetPositionAndRotation(new Vector3(-45f, 34f, 28f), Quaternion.Euler(70f, 120f, 0f));
            l.type = LightType.Spot;
            l.spotAngle = 16f;
            l.range = 90f;
            l.intensity = 40f;
            l.color = new Color(0.92f, 0.96f, 1f);
            l.shadows = LightShadows.None;
            LightBeam.Make(l.transform, 48f, 7f, beamMat, 0.5f);
            return l;
        }

        /// <summary>
        /// Veste un militare: elmetto, maschera antigas (con le due lenti e il filtro), giubbotto con le tasche; poi
        /// l'arma (fucile con la torcia, o lancia del lanciafiamme con le bombole sulla schiena e il tubo).
        /// </summary>
        static SoldierGear Gear(CharacterMotor m, bool flamer)
        {
            var rig = m.GetComponentInChildren<BodyRig>();
            var anim = m.GetComponentInChildren<ProceduralBodyAnimator>();
            if (anim != null) anim.idleStyle = 0;
            Vector3 fwd = m.transform.forward, right = m.transform.right, up = Vector3.up;
            Transform head = rig.Joint(BodyPart.Head), chest = rig.Joint(BodyPart.Chest);
            Bounds hb = PartBounds(rig, BodyPart.Head);
            Bounds cb = PartBounds(rig, BodyPart.Chest);
            // ingombri della testa e del busto, negli assi del personaggio
            float hw = Mathf.Abs(Vector3.Dot(hb.size, right)), hh = hb.size.y, hd = Mathf.Abs(Vector3.Dot(hb.size, fwd));
            float cw = Mathf.Abs(Vector3.Dot(cb.size, right)), ch = cb.size.y, cd = Mathf.Abs(Vector3.Dot(cb.size, fwd));
            GameObject Piece(Transform parent, string n, PrimitiveType type, Vector3 worldCenter, Vector3 size, Quaternion rot, Material mat)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = n;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(parent, true);
                go.transform.SetPositionAndRotation(worldCenter, rot);
                go.transform.localScale = Vector3.one;
                var lossy = parent.lossyScale;
                go.transform.localScale = new Vector3(size.x / lossy.x, size.y / lossy.y, size.z / lossy.z);
                go.GetComponent<Renderer>().sharedMaterial = mat;
                return go;
            }
            Quaternion face = Quaternion.LookRotation(fwd, up);
            Vector3 hc = hb.center;
            // l'elmetto: la calotta, il bordo, il sottogola
            Piece(head, "Elmetto", PrimitiveType.Sphere, hc + up * hh * 0.18f, new Vector3(hw * 1.28f, hh * 0.78f, hd * 1.3f), face, olive);
            Piece(head, "Bordo dell'elmetto", PrimitiveType.Cylinder, hc + up * hh * 0.12f, new Vector3(hw * 1.38f, 0.012f, hd * 1.42f), face, oliveDark);
            Piece(head, "Telino dell'elmetto", PrimitiveType.Cube, hc + up * hh * 0.42f, new Vector3(hw * 0.9f, 0.02f, hd * 0.9f), face, oliveDark);
            // la maschera antigas: il facciale scuro, le due lenti tonde, il filtro sotto il mento, le cinghie
            Vector3 front = hc + fwd * hd * 0.5f;
            Piece(head, "Maschera antigas", PrimitiveType.Cube, front + fwd * 0.012f - up * hh * 0.08f, new Vector3(hw * 0.96f, hh * 0.72f, 0.05f), face, mask);
            foreach (float s in new[] { -1f, 1f })
            {
                Piece(head, "Lente", PrimitiveType.Cylinder, front + fwd * 0.04f + right * s * hw * 0.22f + up * hh * 0.08f, new Vector3(hw * 0.3f, 0.012f, hw * 0.3f), Quaternion.LookRotation(up, -fwd), lens);
                Piece(head, "Ghiera della lente", PrimitiveType.Cylinder, front + fwd * 0.036f + right * s * hw * 0.22f + up * hh * 0.08f, new Vector3(hw * 0.36f, 0.01f, hw * 0.36f), Quaternion.LookRotation(up, -fwd), blackMetal);
            }
            Piece(head, "Filtro", PrimitiveType.Cylinder, front + fwd * 0.07f - up * hh * 0.3f, new Vector3(hw * 0.32f, 0.045f, hw * 0.32f), Quaternion.LookRotation(up, -fwd) * Quaternion.Euler(-20f, 0f, 0f), tank);
            Piece(head, "Valvola", PrimitiveType.Cube, front + fwd * 0.05f - up * hh * 0.16f, new Vector3(hw * 0.22f, hh * 0.1f, 0.03f), face, blackMetal);
            Piece(head, "Cinghie", PrimitiveType.Cube, hc - up * hh * 0.02f, new Vector3(hw * 1.04f, 0.03f, hd * 1.04f), face, blackMetal);
            // il giubbotto con le tasche e il cinturone
            Vector3 cc = cb.center;
            Piece(chest, "Giubbotto", PrimitiveType.Cube, cc + up * ch * 0.05f, new Vector3(cw * 1.08f, ch * 0.85f, cd * 1.18f), face, vest);
            for (int i = 0; i < 3; i++)
                Piece(chest, "Tasca", PrimitiveType.Cube, cc + fwd * cd * 0.62f + right * (i - 1) * cw * 0.28f - up * ch * 0.12f, new Vector3(cw * 0.22f, ch * 0.26f, 0.06f), face, oliveDark);
            Piece(chest, "Radio sulla spalla", PrimitiveType.Cube, cc + fwd * cd * 0.5f - right * cw * 0.32f + up * ch * 0.28f, new Vector3(0.06f, 0.11f, 0.04f), face, blackMetal);

            var gear = m.gameObject.AddComponent<SoldierGear>();
            gear.flamer = flamer;
            gear.beamMaterial = beamMat;
            var weapon = new GameObject(flamer ? "Lancia del lanciafiamme" : "Fucile").transform;
            weapon.SetParent(m.transform, false);
            weapon.localPosition = new Vector3(0.15f, 1.1f, 0.3f);
            weapon.localRotation = Quaternion.identity;
            void W(string n, Vector3 a, Vector3 b, Material mat) => B(n, weapon, a, b, mat);
            Transform Pt(string n, Vector3 local) { var t = new GameObject(n).transform; t.SetParent(weapon, false); t.localPosition = local; return t; }
            if (!flamer)
            {
                W("Calcio", new Vector3(-0.025f, -0.06f, -0.42f), new Vector3(0.025f, 0.03f, -0.12f), blackMetal);
                W("Castello", new Vector3(-0.025f, -0.02f, -0.12f), new Vector3(0.025f, 0.05f, 0.18f), blackMetal);
                W("Maniglia", new Vector3(-0.01f, 0.05f, -0.06f), new Vector3(0.01f, 0.09f, 0.12f), blackMetal);
                W("Caricatore", new Vector3(-0.015f, -0.2f, 0.02f), new Vector3(0.015f, -0.02f, 0.09f), blackMetal);
                W("Impugnatura", new Vector3(-0.014f, -0.12f, -0.07f), new Vector3(0.014f, -0.02f, -0.03f), blackMetal);
                W("Astina", new Vector3(-0.032f, -0.035f, 0.18f), new Vector3(0.032f, 0.035f, 0.46f), oliveDark);
                W("Canna", new Vector3(-0.009f, -0.009f, 0.46f), new Vector3(0.009f, 0.009f, 0.72f), steel);
                W("Mirino", new Vector3(-0.006f, 0.0f, 0.42f), new Vector3(0.006f, 0.07f, 0.45f), blackMetal);
                W("Torcia", new Vector3(-0.022f, -0.075f, 0.3f), new Vector3(0.022f, -0.035f, 0.44f), blackMetal);
                gear.rearGrip = Pt("Impugnatura (mano destra)", new Vector3(0f, -0.07f, -0.05f));
                gear.foreGrip = Pt("Astina (mano sinistra)", new Vector3(0f, -0.045f, 0.3f));
                gear.muzzle = Pt("Bocca della canna", new Vector3(0f, 0f, 0.73f));
                var torch = new GameObject("Torcia (luce)").AddComponent<Light>();
                torch.transform.SetParent(weapon, false);
                torch.transform.localPosition = new Vector3(0f, -0.055f, 0.45f);
                torch.type = LightType.Spot;
                torch.spotAngle = 26f;
                torch.innerSpotAngle = 10f;
                torch.range = 22f;
                torch.intensity = 6f;
                torch.color = new Color(0.95f, 0.97f, 1f);
                torch.shadows = LightShadows.Soft;
                gear.flashlight = torch;
            }
            else
            {
                W("Lancia", new Vector3(-0.025f, -0.025f, -0.3f), new Vector3(0.025f, 0.025f, 0.55f), steel);
                W("Impugnatura", new Vector3(-0.016f, -0.12f, -0.12f), new Vector3(0.016f, -0.02f, -0.06f), blackMetal);
                W("Impugnatura davanti", new Vector3(-0.016f, -0.12f, 0.2f), new Vector3(0.016f, -0.02f, 0.26f), blackMetal);
                W("Valvola", new Vector3(-0.04f, -0.04f, -0.02f), new Vector3(0.04f, 0.04f, 0.06f), oliveDark);
                W("Ugello", new Vector3(-0.035f, -0.035f, 0.55f), new Vector3(0.035f, 0.035f, 0.62f), blackMetal);
                gear.rearGrip = Pt("Impugnatura (mano destra)", new Vector3(0f, -0.08f, -0.09f));
                gear.foreGrip = Pt("Impugnatura davanti (mano sinistra)", new Vector3(0f, -0.08f, 0.23f));
                gear.muzzle = Pt("Ugello (da qui esce il fuoco)", new Vector3(0f, 0f, 0.63f));
                var pilot = new GameObject("Fiammella pilota").AddComponent<Light>();
                pilot.transform.SetParent(weapon, false);
                pilot.transform.localPosition = new Vector3(0f, 0f, 0.66f);
                pilot.type = LightType.Point;
                pilot.range = 1.2f;
                pilot.intensity = 1.2f;
                pilot.color = new Color(0.5f, 0.65f, 1f);
                // le bombole sulla schiena, col telaio, e l'uscita del tubo
                Vector3 back = cc - fwd * (cd * 0.5f + 0.13f);
                foreach (float s in new[] { -1f, 1f })
                {
                    Piece(chest, "Bombola", PrimitiveType.Capsule, back + right * s * 0.11f - up * 0.05f, new Vector3(0.18f, 0.32f, 0.18f), Quaternion.identity, tank);
                }
                Piece(chest, "Telaio delle bombole", PrimitiveType.Cube, back + fwd * 0.08f, new Vector3(0.34f, 0.55f, 0.03f), Quaternion.LookRotation(fwd, up), blackMetal);
                var outlet = new GameObject("Uscita del tubo").transform;
                outlet.SetParent(chest, true);
                outlet.position = back - up * 0.33f;
                gear.tankOutlet = outlet;
                var hose = m.gameObject.AddComponent<LineRenderer>();
                hose.widthMultiplier = 0.035f;
                hose.numCapVertices = 2;
                hose.sharedMaterial = rubber;
                hose.positionCount = 2;
                hose.useWorldSpace = true;
                gear.hose = hose;
            }
            gear.weapon = weapon;
            HorrorTestSceneBuilder.SetLayer(m.gameObject, HorrorTestSceneBuilder.CharacterLayer);
            m.gameObject.SetActive(false);
            return gear;
        }

        /// <summary>Le misure di una parte del corpo: i pezzi che stanno sotto quel giunto (e non sotto il giunto dopo).</summary>
        static Bounds PartBounds(BodyRig rig, BodyPart part)
        {
            var joints = new Dictionary<Transform, BodyPart>();
            foreach (BodyPart p in System.Enum.GetValues(typeof(BodyPart)))
            {
                var j = rig.Joint(p);
                if (j != null) joints[j] = p;
            }
            Bounds b = default;
            bool any = false;
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
            {
                Transform t = r.transform;
                while (t != null && !joints.ContainsKey(t)) t = t.parent;
                if (t == null || joints[t] != part) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any)
            {
                var j = rig.Joint(part);
                b = new Bounds(j != null ? j.position : rig.transform.position, Vector3.one * 0.25f);
            }
            return b;
        }

        // ------------------------------------------------------------------ NavMesh e suoni

        static void BuildNavMesh()
        {
            var go = new GameObject("NavMesh (la strada attorno alla macchina)");
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(0f, 2f, 1.8f);
            surface.size = new Vector3(90f, 10f, 44f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << 2) | (1 << HorrorTestSceneBuilder.DoorLayer) | (1 << HorrorTestSceneBuilder.CharacterLayer));
            go.AddComponent<RuntimeNavMeshBaker>();
        }

        /// <summary>
        /// I suoni registrati del capitolo 4 (nomi nel LEGGIMI, sezione "CAPITOLO 4"); più quelli già usati: la pioggia
        /// forte e lo scricchiolio del capitolo 3, lo sparo, il battito, il respiro e il fischio del capitolo 2.
        /// </summary>
        static void Sounds(Transform world)
        {
            AudioClip Rec(string n) => ChurchSceneBuilder.Rec(n);
            AudioClip[] Recs(string n) => ChurchSceneBuilder.Recs(n);
            AudioClip Gn(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ChurchSceneBuilder.Recorded}/{n}.ogg");
            var fear = new GameObject("Suoni registrati (paura)").AddComponent<HomeSounds>();
            fear.transform.SetParent(world, false);
            fear.heartbeat = Rec("battito") ?? Gn("battito");
            fear.breathing = Rec("respiro") ?? Gn("respiro");
            fear.ringing = Rec("fischio") ?? Rec("ronzio dopo sparo");
            fear.tension = Rec("tensione");
            fear.handBrake = Rec("freno a mano");
            var station = new GameObject("Suoni registrati (pioggia e creature)").AddComponent<StationSounds>();
            station.transform.SetParent(world, false);
            station.rain = Rec("pioggia forte");
            station.creak = Rec("scricchiolio");
            station.screeches = Recs("strillo");
            var s = new GameObject("Suoni registrati (la strada)").AddComponent<RoadSounds>();
            s.transform.SetParent(world, false);
            s.engineDies = Rec("motore che si spegne");
            s.fuelChime = Rec("spia della benzina");
            s.crank = Rec("motorino");
            s.rainOnRoof = Rec("pioggia sul tetto");
            s.claws = Recs("unghie");
            s.hoodThump = Rec("colpo sul cofano");
            s.cock = Rec("cane del revolver");
            s.dryFire = Rec("clic a vuoto");
            s.rifle = Rec("fucile") ?? Rec("fucile sparo");
            s.flamethrower = Rec("lanciafiamme");
            s.fire = Rec("fuoco");
            s.truck = Rec("camion") ?? Rec("motore camion");
            s.helicopter = Rec("elicottero") ?? Gn("elicottero");                     // se non c'è, quello di Guys Night
            s.radio = Recs("radio militare");
            s.carDoor = Rec("portiera aperta") ?? Rec("aprire portiera macchina") ?? Rec("portiera");
            s.tension = Rec("tensione strada") ?? Rec("tensione");
            s.rescue = Rec("salvezza");
            s.dread = Rec("dopo lo sparo");
            s.chapterIntro = Rec("apertura strada") ?? Rec("apertura capitolo");
            int found = new Object[] { s.engineDies, s.fuelChime, s.crank, s.rainOnRoof, s.hoodThump, s.cock, s.dryFire, s.rifle, s.flamethrower, s.fire, s.truck, s.helicopter, s.carDoor, s.rescue, s.dread }
                .Count(o => o != null) + s.claws.Length + s.radio.Length;
            Debug.Log($"[Capitolo 4] Suoni registrati trovati in {ChurchSceneBuilder.MessaAudio}: {found} (gli altri sono segnaposto generati)");
        }
    }
}
