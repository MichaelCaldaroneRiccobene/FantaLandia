using System.Collections.Generic;
using System.Linq;
using FantaLandia.Characters;
using FantaLandia.Characters.Body;
using FantaLandia.EditorTools;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.EditorTools;
using FantaLandia.Horror.Interaction;
using FantaLandia.Horror.Player;
using FantaLandia.Horror.Story;
using FantaLandia.Horror.World;
using FantaLandia.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Capitolo 1 – La messa del mattino: BLOCKOUT (tutto a blocchi) con il cielo già bello.
    /// Una strada dritta da orizzonte a orizzonte (asse Z), il posteggio di ghiaia, la chiesa a est della strada con le
    /// montagne dietro (est) e la pianura davanti (ovest), campi tutto intorno, pali della luce storti che ronzano.
    /// Dentro la chiesa: un'aula enorme a semicerchio, le panche a gradoni che scendono verso il pastore (10 file,
    /// 3 corridoi in discesa), legno, roccia e marmo, grandi vetrate verde acqua. Le file in fondo sono quasi vuote,
    /// quelle davanti piene.
    /// Menu: FantaLandia Messa > Crea capitolo 1 (la chiesa).
    /// </summary>
    public static class ChurchSceneBuilder
    {
        const string Folder = "Assets/_Project/Messa";
        const string ScenePath = Folder + "/Scenes/Messa_Capitolo1.unity";

        // la chiesa: centro del semicerchio (dove sta il pastore) e misure dell'aula
        static readonly Vector3 C = new Vector3(80f, 0f, 0f);
        const float RBack = 30f, RWall = 31f, Band = 2.4f, Drop = 0.55f; // 10 file x 0,55 m: il pastore 5,5 m più in basso
        const int Rows = 10;
        const float StageY = -Rows * Drop;               // -3.5: il pavimento del pastore
        const float VestX0 = 36f, VestHalfZ = 8f;       // l'atrio: da x 36 al muro dell'aula (x 49)
        static readonly float[] Aisles = { 180f, 135f, 225f };
        const float AisleHalfW = 0.9f;

        static Material grass, wheat, plowed, greenField, asphalt, lineYellow, gravel, stone, marble, wood, darkWood, roof, glass,
                        pole, wire, organPipe, candle, mountain, snowCap, birdMat;
        static System.Random rng;

        [MenuItem("FantaLandia Messa/Crea capitolo 1 (la chiesa)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            rng = new System.Random(1990);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            Materials();

            var world = new GameObject("Mondo").transform;
            Sky();
            Ground(Group("Campi e strada", world));
            Poles(Group("Pali della luce", world), out List<Transform> buzzing);
            Mountains(Group("Montagne (est)", world));
            var church = Group("Chiesa", world);
            var seats = Church(church, out Transform organPoint, out Transform crowd, out Transform pulpit);
            Office(church);
            Oratory(Group("Oratorio (giardino recintato)", world));
            Curtains(church);
            Cars(Group("Macchine", world), out Transform carDoor, out Transform momCarSide);
            Stones(Group("Sassi del posteggio", world));
            BirdFlock(world, new Vector3(-60f, 0f, 40f), 9, 18f);
            BirdFlock(world, new Vector3(-25f, 0f, -75f), 6, 12f);
            BirdFlock(world, new Vector3(130f, 14f, 60f), 5, 14f); // sopra i campi dietro la chiesa, più in alto del tetto
            BuildNavMesh();

            // --- personaggi
            Dictionary<string, GameObject> cast = MessaCast.BuildAll();
            var people = Group("Personaggi", world);
            var dir = new GameObject("Regia capitolo 1").AddComponent<Chapter1Director>();
            Cast(people, cast, seats, pulpit, dir);
            Player(cast["figliolo"], new Vector3(28.4f, 0.06f, 46f), 180f);

            dir.organPoint = organPoint;
            dir.crowdCenter = crowd;
            dir.carDoor = carDoor;
            dir.momCarSide = momCarSide;
            dir.sidewalk = new[]
            {
                Marker("Marciapiede: dal posteggio", world, new Vector3(30f, 0f, 37f)),
                Marker("Marciapiede: metà", world, new Vector3(30f, 0f, 24f)),
                Marker("Marciapiede: verso il sagrato", world, new Vector3(30f, 0f, 11f)),
                Marker("Sagrato", world, new Vector3(31f, 0f, 3.5f)),
            };
            dir.buzzingPoles = buzzing.ToArray();
            dir.entranceOutside = Marker("Davanti alla porta", world, new Vector3(VestX0 - 2.5f, 0f, 0f));
            // la mamma e i suoi amici in cerchio sul prato (centro, raggio 1,15 m): lei verso il sagrato, gli altri attorno
            Vector3 ring = new Vector3(23.8f, 0f, 9f);
            Vector3 OnRing(float deg) => ring + new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad)) * 1.15f;
            dir.momWaitOutside = Marker("Mamma: aspetta qui dopo la messa", world, OnRing(0f));
            dir.friendSpots = new[]
            {
                Marker("Jeff (nel cerchio)", world, OnRing(90f)),
                Marker("Earl (nel cerchio)", world, OnRing(180f)),
                Marker("Peggy (nel cerchio)", world, OnRing(270f)),
            };
            dir.chatCircleCenter = ring;
            var spots = new List<Transform>();
            foreach (var p in new[] { new Vector3(28f, 0f, -4f), new Vector3(27f, 0f, 4f), new Vector3(33f, 0f, -5f), new Vector3(26f, 0f, 0f),
                                      new Vector3(36f, 0f, 46f), new Vector3(44f, 0f, 50f), new Vector3(52f, 0f, 46f), new Vector3(40f, 0f, 62f),
                                      new Vector3(50f, 0f, 60f), new Vector3(34.6f, 0f, 28f), new Vector3(34.4f, 0f, 20f), new Vector3(42f, 0f, 35f),
                                      new Vector3(55f, 0f, 35f), new Vector3(24f, 0f, -8f), new Vector3(34f, 0f, -12f), new Vector3(58f, 0f, 55f) })
                spots.Add(Marker("Fuori: gruppetto", world, p));
            dir.outsideSpots = spots.ToArray();

            new GameObject("Impostazioni").AddComponent<FantaLandia.Horror.UI.SettingsApplier>();
            Footsteps();
            PostProcessing(world);

            System.IO.Directory.CreateDirectory(Folder + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); // su questo ramo il gioco parte dalla messa
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[FantaLandia Messa] Capitolo 1 creato: " + ScenePath);
        }

        /// <summary>I passi registrati di Guys Night (legno, pietra, erba) e la ghiaia del posteggio.</summary>
        static void Footsteps()
        {
            const string steps = "Assets/_Project/Horror/Audio/Footsteps - Essentials";
            var lib = new GameObject("Suoni registrati (passi)").AddComponent<SoundLibrary>();
            lib.woodWalk = Clips($"{steps}/Footsteps_Wood/Footsteps_Wood_Walk");
            lib.woodRun = Clips($"{steps}/Footsteps_Wood/Footsteps_Wood_Run");
            lib.tileWalk = Clips($"{steps}/Footsteps_Tile/Footsteps_Tile_Walk");
            lib.tileRun = Clips($"{steps}/Footsteps_Tile/Footsteps_Tile_Run");
            lib.grassWalk = Clips($"{steps}/Footsteps_Grass/Footsteps_Grass_Walk");
            lib.grassRun = Clips($"{steps}/Footsteps_Grass/Footsteps_Grass_Run");
            lib.gravelWalk = Clips($"{steps}/Footsteps_Gravel/Footsteps_Gravel_Walk");
            lib.gravelRun = Clips($"{steps}/Footsteps_Gravel/Footsteps_Gravel_Run");
        }

        static AudioClip[] Clips(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) { Debug.LogWarning("[La messa] Cartella di suoni mancante: " + folder); return new AudioClip[0]; }
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(c => c != null).OrderBy(c => c.name).ToArray();
        }

        // ------------------------------------------------------------------ materiali e cielo

        static void Materials()
        {
            grass = EditorAssetUtil.Mat("Messa Prato", new Color(0.42f, 0.55f, 0.25f), 0.05f);
            wheat = EditorAssetUtil.Mat("Messa Grano", new Color(0.82f, 0.7f, 0.38f), 0.05f);
            plowed = EditorAssetUtil.Mat("Messa Campo arato", new Color(0.42f, 0.32f, 0.22f), 0.02f);
            greenField = EditorAssetUtil.Mat("Messa Campo verde", new Color(0.33f, 0.5f, 0.2f), 0.05f);
            asphalt = EditorAssetUtil.Mat("Messa Asfalto", new Color(0.2f, 0.2f, 0.21f), 0.15f);
            lineYellow = EditorAssetUtil.Mat("Messa Linea gialla", new Color(0.9f, 0.75f, 0.2f), 0.2f);
            gravel = EditorAssetUtil.Mat("Messa Ghiaia", new Color(0.6f, 0.57f, 0.52f), 0.05f);
            stone = EditorAssetUtil.Mat("Messa Roccia viva", new Color(0.48f, 0.45f, 0.42f), 0.08f);
            marble = EditorAssetUtil.Mat("Messa Marmo", new Color(0.88f, 0.86f, 0.82f), 0.75f);
            wood = EditorAssetUtil.Mat("Messa Legno panche", new Color(0.45f, 0.29f, 0.16f), 0.35f);
            darkWood = EditorAssetUtil.Mat("Messa Legno scuro", new Color(0.28f, 0.18f, 0.11f), 0.25f);
            roof = EditorAssetUtil.Mat("Messa Tetto", new Color(0.3f, 0.24f, 0.22f), 0.1f);
            glass = EditorAssetUtil.Glass("Messa Vetrata verde acqua", new Color(0.35f, 0.85f, 0.78f), 0.42f);
            pole = EditorAssetUtil.Mat("Messa Palo di legno", new Color(0.36f, 0.28f, 0.2f), 0.05f);
            wire = EditorAssetUtil.Mat("Messa Filo", new Color(0.08f, 0.08f, 0.08f), 0.3f);
            organPipe = EditorAssetUtil.Mat("Messa Canne d'organo", new Color(0.75f, 0.68f, 0.45f), 0.8f);
            candle = EditorAssetUtil.Emissive("Messa Candela", new Color(1f, 0.78f, 0.45f), 2f);
            mountain = EditorAssetUtil.Mat("Messa Montagna", new Color(0.42f, 0.45f, 0.52f), 0.05f);
            snowCap = EditorAssetUtil.Mat("Messa Neve sulle cime", new Color(0.92f, 0.94f, 0.97f), 0.3f);
            birdMat = EditorAssetUtil.Mat("Messa Uccello", new Color(0.12f, 0.11f, 0.12f), 0.1f);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Mattina limpida: cielo procedurale azzurro, sole basso a est-sud-est, foschia leggera in lontananza.</summary>
        static void Sky()
        {
            string path = Folder + "/Generated/Cielo del mattino.mat";
            EditorAssetUtil.EnsureFolder(Folder + "/Generated");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Skybox/Procedural");
            if (sky == null) { sky = new Material(sh); AssetDatabase.CreateAsset(sky, path); }
            else if (sh != null) sky.shader = sh;
            sky.SetFloat("_SunDisk", 2f);
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetColor("_SkyTint", new Color(0.42f, 0.58f, 0.86f));
            sky.SetColor("_GroundColor", new Color(0.52f, 0.5f, 0.45f));
            sky.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(sky);

            var sunGo = new GameObject("Sole del mattino");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.Euler(30f, -72f, 0f); // da est-sud-est verso ovest-nord-ovest

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.9f);
            RenderSettings.fogStartDistance = 180f;
            RenderSettings.fogEndDistance = 2600f;
            DynamicGI.UpdateEnvironment();
        }

        static void PostProcessing(Transform parent)
        {
            string path = Folder + "/Generated/Mattino (post).asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            foreach (var c in profile.components.ToArray()) { profile.Remove(c.GetType()); Object.DestroyImmediate(c, true); }
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.05f);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.25f);
            color.contrast.Override(8f);
            color.saturation.Override(6f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.18f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Post-processing (mattino)");
            go.transform.SetParent(parent, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ campi, strada, posteggio

        static void Ground(Transform g)
        {
            // il terreno: quattro lastre attorno all'aula della chiesa (lì dentro c'è la conca delle panche)
            float L = 1600f;
            SetSurface(Box("Terreno", g, new Vector3(49f - L * 0.5f, -2f, 0f), new Vector3(L, 4f, 2f * L), grass), Horror.Audio.Surface.Grass);
            SetSurface(Box("Terreno (dietro la chiesa)", g, new Vector3(96f + L * 0.5f, -2f, 0f), new Vector3(L, 4f, 2f * L), grass), Horror.Audio.Surface.Grass);
            SetSurface(Box("Terreno (nord)", g, new Vector3(72.5f, -2f, 31f + L * 0.5f), new Vector3(47f, 4f, L), grass), Horror.Audio.Surface.Grass);
            SetSurface(Box("Terreno (sud)", g, new Vector3(72.5f, -2f, -31f - L * 0.5f), new Vector3(47f, 4f, L), grass), Horror.Audio.Surface.Grass);
            // dietro il muro del pastore: prato (l'oratorio) e, a nord, la terra sopra l'ufficio sotterraneo
            SetSurface(Box("Terreno (dietro, oratorio)", g, new Vector3(91.3f, -2f, -7.5f), new Vector3(9.4f, 4f, 47f), grass), Horror.Audio.Surface.Grass);
            SetSurface(Box("Terra sopra l'ufficio", g, new Vector3(91.3f, -1.4f, 23.5f), new Vector3(9.4f, 2.8f, 15.2f), grass), Horror.Audio.Surface.Grass);

            // la strada dritta (nord-sud) e la mezzeria tratteggiata vicino alla chiesa
            SetSurface(Box("Strada", g, new Vector3(0f, 0.02f, 0f), new Vector3(7f, 0.06f, 3200f), asphalt), Horror.Audio.Surface.Concrete);
            for (float z = -300f; z < 300f; z += 9f)
                NoCollider(Box("Mezzeria", g, new Vector3(0f, 0.055f, z), new Vector3(0.14f, 0.01f, 4f), lineYellow));
            // il posteggio di ghiaia a sinistra della chiesa (a nord), con l'accesso dalla strada
            Path(SetSurface(Box("Posteggio (ghiaia)", g, new Vector3(41f, 0.025f, 54f), new Vector3(38f, 0.05f, 32f), gravel), Horror.Audio.Surface.Gravel));
            Path(SetSurface(Box("Accesso al posteggio", g, new Vector3(12.5f, 0.024f, 54f), new Vector3(19f, 0.048f, 8f), gravel), Horror.Audio.Surface.Gravel));
            // il marciapiede largo dal posteggio all'ingresso, e il sagrato davanti alla porta
            Path(SetSurface(Box("Marciapiede", g, new Vector3(30f, 0.04f, 21f), new Vector3(4f, 0.08f, 34f), stone), Horror.Audio.Surface.Concrete));
            Path(SetSurface(Box("Sagrato", g, new Vector3(31f, 0.041f, 0f), new Vector3(10f, 0.08f, 14f), stone), Horror.Audio.Surface.Concrete));

            // i campi: grandi rettangoli di grano, mais verde, terra arata (solo colore, sopra il prato)
            Material[] crops = { wheat, greenField, plowed, wheat, greenField };
            for (int i = 0; i < 160; i++)
            {
                float x = R(-900f, 900f), z = R(-900f, 900f);
                if (x > -15f && x < 130f && z > -50f && z < 80f) continue; // posteggio, chiesa e oratorio
                if (Mathf.Abs(x) < 8f) continue;                         // la strada
                float w = R(50f, 160f), d = R(40f, 140f);
                if (x < 0f && x + w * 0.5f > -6f) w = Mathf.Max(10f, (-6f - x) * 2f);
                if (x > 0f && x - w * 0.5f < 6f) w = Mathf.Max(10f, (x - 6f) * 2f);
                var f = Box("Campo", g, new Vector3(x, 0.005f + i * 0.0001f, z), new Vector3(w, 0.01f, d), crops[i % crops.Length]);
                NoCollider(f);
                f.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Pali della luce di legno lungo la strada, piantati un po' storti, con i fili; quelli vicino al posteggio ronzano.</summary>
        static void Poles(Transform g, out List<Transform> buzzing)
        {
            buzzing = new List<Transform>();
            var tops = new List<Vector3>();
            for (float z = -630f; z <= 630f; z += 45f)
            {
                Vector3 b = new Vector3(5.2f, 0f, z + R(-2f, 2f));
                var t = Group("Palo", g);
                t.position = b;
                t.rotation = Quaternion.Euler(R(-6f, 6f), R(0f, 360f), R(-7f, 7f)); // storto
                Part(t, "Fusto", new Vector3(0f, 4.5f, 0f), new Vector3(0.28f, 9f, 0.28f), pole);
                Part(t, "Traversa", new Vector3(0f, 8.4f, 0f), new Vector3(0.14f, 0.14f, 1.8f), pole);
                Part(t, "Trasformatore", new Vector3(0.3f, 7.3f, 0f), new Vector3(0.45f, 0.7f, 0.45f), wire);
                tops.Add(t.TransformPoint(new Vector3(0f, 8.5f, 0f)));
                if (Mathf.Abs(z) < 60f) buzzing.Add(t);
            }
            for (int i = 1; i < tops.Count; i++)
            {
                Vector3 a = tops[i - 1], c = tops[i];
                var w = Box("Filo", g, (a + c) * 0.5f + Vector3.down * 0.6f, new Vector3(0.03f, 0.03f, Vector3.Distance(a, c)), wire);
                w.transform.rotation = Quaternion.LookRotation(c - a);
                NoCollider(w);
            }
        }

        /// <summary>Le montagne a est, dietro la chiesa: grandi blocchi ruotati (creste) con la neve in cima, nella foschia.</summary>
        static void Mountains(Transform g)
        {
            for (int i = 0; i < 16; i++)
            {
                float z = -1300f + i * 170f + R(-60f, 60f);
                float x = R(1050f, 1500f);
                float s = R(260f, 460f);
                var rot = Quaternion.Euler(45f, R(20f, 70f), 35f);
                var m = Box("Montagna", g, new Vector3(x, -s * 0.25f, z), new Vector3(s, s, s * R(0.8f, 1.3f)), mountain);
                m.transform.rotation = rot;
                NoCollider(m);
                // la neve: lo stesso blocco più piccolo, spostato verso la cima
                var cap = Box("Neve", g, m.transform.position + Vector3.up * s * 0.5f, new Vector3(s, s, s) * 0.32f, snowCap);
                cap.transform.rotation = rot;
                NoCollider(cap);
            }
        }

        // ------------------------------------------------------------------ la chiesa

        class SeatInfo { public Vector3 pos; public Quaternion rot; public int row; public float angle; }

        static List<SeatInfo> Church(Transform g, out Transform organPoint, out Transform crowd, out Transform pulpit)
        {
            // --- atrio con la porta d'ingresso (ovest) e il campanile
            float vx1 = C.x - RWall; // 49: dove inizia l'aula
            SetSurface(Box("Pavimento atrio (pietra)", g, new Vector3((VestX0 + vx1) * 0.5f, 0.02f, 0f), new Vector3(vx1 - VestX0, 0.04f, VestHalfZ * 2f), marble), Horror.Audio.Surface.Concrete);
            WallWithDoor(g, "Facciata", new Vector3(VestX0, 0f, 0f), VestHalfZ * 2f, 10f, 4.2f, stone);
            Box("Muro atrio nord", g, new Vector3((VestX0 + vx1 + 1.6f) * 0.5f, 5f, VestHalfZ), new Vector3(vx1 + 1.6f - VestX0, 10f, 0.6f), stone);
            Box("Muro atrio sud", g, new Vector3((VestX0 + vx1 + 1.6f) * 0.5f, 5f, -VestHalfZ), new Vector3(vx1 + 1.6f - VestX0, 10f, 0.6f), stone);
            Box("Soffitto atrio", g, new Vector3((VestX0 + vx1) * 0.5f, 10.2f, 0f), new Vector3(vx1 - VestX0 + 0.6f, 0.4f, VestHalfZ * 2f + 0.6f), darkWood);
            for (int s = -1; s <= 1; s += 2)
            {
                var r = Box("Tetto atrio", g, new Vector3((VestX0 + vx1) * 0.5f, 12f, s * VestHalfZ * 0.5f), new Vector3(vx1 - VestX0 + 1.2f, 0.4f, VestHalfZ * 1.25f), roof);
                r.transform.rotation = Quaternion.Euler(s * 26f, 0f, 0f);
            }
            Box("Campanile", g, new Vector3(VestX0 + 3f, 15f, 0f), new Vector3(4.5f, 14f, 4.5f), stone);
            var spire = Box("Guglia", g, new Vector3(VestX0 + 3f, 24f, 0f), new Vector3(3.2f, 3.2f, 3.2f), roof);
            spire.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            Box("Gradino della porta", g, new Vector3(VestX0 - 0.6f, 0.08f, 0f), new Vector3(1.2f, 0.16f, 5f), marble);

            // --- l'aula: muro a poligono (raggio 31, da nord a sud passando per ovest) con le vetrate verde acqua
            for (float a = 90f; a < 270f; a += 7.5f)
            {
                float mid = a + 3.75f;
                if (Mathf.Abs(Mathf.DeltaAngle(mid, 180f)) < 5f) { DoorSegment(g, mid); continue; } // il passaggio dall'atrio
                Vector3 p = Polar(RWall, mid);
                float chord = 2f * RWall * Mathf.Sin(3.75f * Mathf.Deg2Rad) + 0.35f;
                Quaternion rot = Quaternion.Euler(0f, Yaw(mid), 0f);
                var low = Box("Muro aula", g, p + Vector3.up * (StageY + (4.2f - StageY) * 0.5f - 0.5f), new Vector3(chord, 4.2f - StageY + 1f, 0.7f), stone);
                low.transform.rotation = rot;
                var high = Box("Muro aula (sopra le vetrate)", g, p + Vector3.up * 15f, new Vector3(chord, 2.4f, 0.7f), stone);
                high.transform.rotation = rot;
                var win = Box("Vetrata", g, p + Vector3.up * 9.1f, new Vector3(chord - 0.5f, 9.4f, 0.12f), glass);
                win.transform.rotation = rot;
                NoCollider(win);
                win.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var mull = Box("Pilastro", g, Polar(RWall - 0.1f, a) + Vector3.up * 9.1f, new Vector3(0.6f, 9.4f, 0.8f), stone);
                mull.transform.rotation = Quaternion.Euler(0f, Yaw(a), 0f);
            }
            // muri del lato del pastore (est) e i due spigoli
            // muro dietro il pastore, con la porta dell'ufficio tutta in fondo a sinistra (guardando il pastore: a nord)
            const float DoorZ0 = 28.2f, DoorZ1 = 29.1f, DoorH = 2.2f;
            float WallX = C.x + 6.3f;
            Box("Muro dietro il pastore", g, new Vector3(WallX, (StageY + 16.2f) * 0.5f, (-RWall - 0.35f + DoorZ0) * 0.5f), new Vector3(0.7f, 16.2f - StageY, DoorZ0 + RWall + 0.35f), marble);
            Box("Muro dietro il pastore (dopo la porta)", g, new Vector3(WallX, (StageY + 16.2f) * 0.5f, (DoorZ1 + RWall + 0.35f) * 0.5f), new Vector3(0.7f, 16.2f - StageY, RWall + 0.35f - DoorZ1), marble);
            Box("Sopra la porta dell'ufficio", g, new Vector3(WallX, (StageY + DoorH + 16.2f) * 0.5f, (DoorZ0 + DoorZ1) * 0.5f), new Vector3(0.7f, 16.2f - StageY - DoorH, DoorZ1 - DoorZ0), marble);
            var officeDoor = new GameObject("Porta dell'ufficio");
            officeDoor.transform.SetParent(g, false);
            officeDoor.transform.SetPositionAndRotation(new Vector3(WallX, StageY, DoorZ1), Quaternion.Euler(0f, 90f, 0f));
            var hinge = new GameObject("Cardine").transform;
            hinge.SetParent(officeDoor.transform, false);
            hinge.localPosition = new Vector3(0f, 0.015f, 0f);
            HouseKit.Place(VoxelFurniture.Get("Porta interna"), hinge, Vector3.zero, 0f);
            var hd = officeDoor.AddComponent<HorrorDoor>();
            hd.hinge = hinge;
            hd.hingeSign = 1f;
            HorrorTestSceneBuilder.SetLayer(officeDoor, HorrorTestSceneBuilder.DoorLayer);
            Box("Muro nord (lato altare)", g, new Vector3(C.x + 3f, (StageY + 16.2f) * 0.5f, RWall), new Vector3(6.6f, 16.2f - StageY, 0.7f), stone);
            Box("Muro sud (lato altare)", g, new Vector3(C.x + 3f, (StageY + 16.2f) * 0.5f, -RWall), new Vector3(6.6f, 16.2f - StageY, 0.7f), stone);
            Box("Soffitto aula", g, new Vector3((C.x - RWall + C.x + 6.6f) * 0.5f, 16.5f, 0f), new Vector3(RWall + 7.6f, 0.6f, 2f * RWall + 1.2f), darkWood);
            for (int s = -1; s <= 1; s += 2)
            {
                var r = Box("Tetto aula", g, new Vector3(C.x - 12f, 20f, s * 16f), new Vector3(RWall + 9f, 0.5f, 35f), roof);
                r.transform.rotation = Quaternion.Euler(s * 14f, 0f, 0f);
            }

            // --- il corridoio in alto (dietro l'ultima fila, dentro il muro) e la terra fuori dal muro fino al prato
            const float RIn = RWall + 0.3f, ROut = 46f;
            for (float a = 90f; a < 270f; a += 6f)
            {
                float mid = a + 3f;
                Quaternion rot = Quaternion.Euler(0f, Yaw(mid), 0f);
                var walk = Box("Corridoio in alto", g, Polar((RBack + RIn) * 0.5f, mid) + Vector3.down * 2f,
                               new Vector3(2f * RIn * Mathf.Sin(3f * Mathf.Deg2Rad) + 0.3f, 4f, RIn - RBack), marble);
                walk.transform.rotation = rot;
                SetSurface(walk, Horror.Audio.Surface.Concrete);
                var earth = Box("Terra attorno all'aula", g, Polar((RIn + ROut) * 0.5f, mid) + Vector3.down * 2.01f,
                                new Vector3(2f * ROut * Mathf.Sin(3f * Mathf.Deg2Rad) + 0.3f, 4f, ROut - RIn), grass);
                earth.transform.rotation = rot;
                SetSurface(earth, Horror.Audio.Surface.Grass);
            }

            // --- il palco del pastore (in fondo alla conca), il pulpito, l'organo, le candele
            SetSurface(Box("Palco (marmo)", g, new Vector3(C.x, StageY - 1.25f, 0f), new Vector3(14f, 2.5f, 2f * RWall), marble), Horror.Audio.Surface.Concrete);
            Box("Pedana del pulpito", g, new Vector3(C.x - 2.2f, StageY + 0.25f, 0f), new Vector3(3.2f, 0.5f, 4f), marble);
            Box("Leggio", g, new Vector3(C.x - 3.3f, StageY + 1f, 0f), new Vector3(0.6f, 1.1f, 0.9f), darkWood);
            pulpit = Marker("Pulpito (il pastore)", g, new Vector3(C.x - 2.6f, StageY + 0.5f, 0f));
            for (int i = -7; i <= 7; i++)
            {
                float h = 6f + (7 - Mathf.Abs(i)) * 0.9f;
                Box("Canna d'organo", g, new Vector3(C.x + 5.5f, StageY + h * 0.5f + 1f, i * 0.75f), new Vector3(0.45f, h, 0.45f), organPipe);
            }
            Box("Base dell'organo", g, new Vector3(C.x + 5.2f, StageY + 0.5f, 0f), new Vector3(1.2f, 1f, 12f), darkWood);
            organPoint = Marker("Organo (musica)", g, new Vector3(C.x + 4.5f, StageY + 4f, 0f));
            crowd = Marker("Fedeli (risate e applausi)", g, new Vector3(C.x - 12f, StageY + 2f, 0f));
            foreach (float z in new[] { -4f, -2.5f, 2.5f, 4f })
            {
                NoCollider(Box("Candela", g, new Vector3(C.x - 1f, StageY + 1.3f, z), new Vector3(0.12f, 0.5f, 0.12f), candle));
                Box("Candeliere", g, new Vector3(C.x - 1f, StageY + 0.5f, z), new Vector3(0.3f, 1f, 0.3f), darkWood);
            }
            var warm = new GameObject("Luce delle candele").AddComponent<Light>();
            warm.transform.SetParent(g, false);
            warm.transform.position = new Vector3(C.x - 2f, StageY + 2.5f, 0f);
            warm.type = LightType.Point; warm.color = new Color(1f, 0.75f, 0.45f); warm.intensity = 2.2f; warm.range = 14f;
            var fill = new GameObject("Luce delle vetrate (riempimento)").AddComponent<Light>();
            fill.transform.SetParent(g, false);
            fill.transform.position = new Vector3(C.x - 16f, 12f, 0f);
            fill.type = LightType.Point; fill.color = new Color(0.55f, 0.9f, 0.85f); fill.intensity = 1.6f; fill.range = 45f; fill.shadows = LightShadows.None;

            // --- le file: gradoni a semicerchio che scendono verso il pastore, con le panche; corridoi in discesa
            var seats = new List<SeatInfo>();
            for (int i = 0; i < Rows; i++)
            {
                float rOut = RBack - i * Band, rIn = rOut - Band, yTop = -(i + 1) * Drop, rMid = (rOut + rIn) * 0.5f;
                float rPew = rOut - 1.0f;
                foreach (var (a0, a1) in Intervals(rMid))
                {
                    int pieces = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 6f));
                    float step = (a1 - a0) / pieces;
                    for (int k = 0; k < pieces; k++)
                    {
                        float s0 = a0 + k * step, s1 = s0 + step, mid = (s0 + s1) * 0.5f;
                        Quaternion rot = Quaternion.Euler(0f, Yaw(mid), 0f);
                        float chordOut = 2f * rOut * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad) + 0.08f;
                        var tier = Box("Gradone " + (i + 1), g, Polar(rMid, mid) + Vector3.up * ((yTop - 9f) * 0.5f), new Vector3(chordOut, yTop + 9f, Band + 0.02f), stone);
                        tier.transform.rotation = rot;
                        var top = Box("Pavimento gradone", g, Polar(rMid, mid) + Vector3.up * (yTop - 0.03f), new Vector3(chordOut, 0.06f, Band), wood);
                        top.transform.rotation = rot;
                        SetSurface(top, Horror.Audio.Surface.Wood);
                        NoCollider(top);
                        float chordPew = 2f * rPew * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad) - 0.04f;
                        var seat = Box("Panca", g, Polar(rPew, mid) + Vector3.up * (yTop + 0.225f), new Vector3(chordPew, 0.45f, 0.45f), wood);
                        seat.transform.rotation = rot;
                        var back = Box("Schienale", g, Polar(rPew + 0.26f, mid) + Vector3.up * (yTop + 0.75f), new Vector3(chordPew, 0.55f, 0.08f), darkWood);
                        back.transform.rotation = rot;
                    }
                    // i posti a sedere lungo la panca, ogni 0,62 m
                    float arc = (a1 - a0) * Mathf.Deg2Rad * rPew;
                    int n = Mathf.FloorToInt((arc - 0.5f) / 0.62f);
                    for (int k = 0; k < n; k++)
                    {
                        float ang = a0 + ((0.25f + 0.31f + k * 0.62f) / rPew) * Mathf.Rad2Deg;
                        Vector3 p = Polar(rPew, ang) + Vector3.up * yTop;
                        seats.Add(new SeatInfo { pos = p, rot = Quaternion.Euler(0f, Yaw(ang), 0f), row = i, angle = ang });
                    }
                }
                // i corridoi: rampa in discesa dentro la fascia (dal bordo esterno a quello interno)
                foreach (float a in Aisles)
                {
                    float y0 = -i * Drop, y1 = yTop;
                    float len = Mathf.Sqrt(Band * Band + Drop * Drop);
                    var ramp = Box("Corridoio in discesa", g, Polar(rMid, a) + Vector3.up * ((y0 + y1) * 0.5f - 0.2f), new Vector3(AisleHalfW * 2f + 0.1f, 0.4f, len + 0.05f), marble);
                    // la rampa scende verso il centro: +Z locale guarda il pastore, la rotazione su X la inclina in giù
                    ramp.transform.rotation = Quaternion.Euler(0f, Yaw(a), 0f) * Quaternion.Euler(Mathf.Atan2(Drop, Band) * Mathf.Rad2Deg, 0f, 0f);
                    SetSurface(ramp, Horror.Audio.Surface.Concrete);
                    Box("Sotto il corridoio", g, Polar(rMid, a) + Vector3.up * ((y1 - 0.45f - 9f) * 0.5f), new Vector3(AisleHalfW * 2f + 0.1f, y1 - 0.45f + 9f, Band), stone)
                        .transform.rotation = Quaternion.Euler(0f, Yaw(a), 0f);
                }
            }
            return seats.Select(s => s).ToList();
        }

        /// <summary>Gli intervalli d'angolo (gradi) di una fascia, tolti i corridoi (larghi 1,8 m a quel raggio).</summary>
        static List<(float, float)> Intervals(float r)
        {
            var cuts = new List<(float, float)>();
            foreach (float a in Aisles)
            {
                float hw = Mathf.Asin(Mathf.Clamp(AisleHalfW / r, 0f, 1f)) * Mathf.Rad2Deg;
                cuts.Add((a - hw, a + hw));
            }
            cuts.Sort((x, y) => x.Item1.CompareTo(y.Item1));
            var res = new List<(float, float)>();
            float start = 90f;
            foreach (var (c0, c1) in cuts)
            {
                if (c0 > start) res.Add((start, c0));
                start = Mathf.Max(start, c1);
            }
            if (start < 270f) res.Add((start, 270f));
            return res;
        }

        /// <summary>Un punto sul semicerchio: angolo 180 = ovest (verso l'ingresso), 90 = nord, 270 = sud.</summary>
        static Vector3 Polar(float r, float angleDeg)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return C + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }

        /// <summary>La rotazione (attorno a Y) di un pezzo a quell'angolo: Z locale verso il centro (il pastore).</summary>
        static float Yaw(float angleDeg)
        {
            Vector3 toCenter = -new Vector3(Mathf.Cos(angleDeg * Mathf.Deg2Rad), 0f, Mathf.Sin(angleDeg * Mathf.Deg2Rad));
            return Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;
        }

        static void DoorSegment(Transform g, float mid)
        {
            Vector3 p = Polar(RWall, mid);
            float chord = 2f * RWall * Mathf.Sin(3.75f * Mathf.Deg2Rad) + 0.35f;
            Quaternion rot = Quaternion.Euler(0f, Yaw(mid), 0f);
            var top = Box("Muro sopra il passaggio", g, p + Vector3.up * 10.5f, new Vector3(chord, 11.4f, 0.7f), stone);
            top.transform.rotation = rot;
            var below = Box("Fondamenta del passaggio", g, p + Vector3.up * ((StageY - 0.5f) * 0.5f), new Vector3(chord, -StageY + 0.5f, 0.7f), stone);
            below.transform.rotation = rot;
        }

        /// <summary>Un muro con un vano porta al centro (largo 'door'), orientato lungo Z.</summary>
        static void WallWithDoor(Transform g, string name, Vector3 center, float length, float height, float door, Material m)
        {
            float side = (length - door) * 0.5f;
            Box(name, g, center + new Vector3(0f, height * 0.5f, -(door + side) * 0.5f), new Vector3(0.6f, height, side), m);
            Box(name, g, center + new Vector3(0f, height * 0.5f, (door + side) * 0.5f), new Vector3(0.6f, height, side), m);
            Box(name + " (sopra la porta)", g, center + new Vector3(0f, (height + 3.4f) * 0.5f, 0f), new Vector3(0.6f, height - 3.4f, door), m);
        }

        // ------------------------------------------------------------------ ufficio, oratorio, tende

        /// <summary>
        /// L'ufficio del pastore: una stanza dietro il muro dell'altare, allo stesso livello del palco (quindi sotto il
        /// prato di fuori). Scrivania, sedia, schedari, scaffale, una lampada.
        /// </summary>
        static void Office(Transform g)
        {
            var o = Group("Ufficio del pastore", g);
            float x0 = C.x + 6.65f, x1 = C.x + 15.6f, z0 = 16f, z1 = 31f, y0 = StageY, y1 = -2.8f;
            Material plaster = EditorAssetUtil.Mat("Messa Intonaco ufficio", new Color(0.78f, 0.74f, 0.64f), 0.1f);
            SetSurface(Box("Pavimento ufficio", o, new Vector3((x0 + x1) * 0.5f, y0 - 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 1f, z1 - z0), darkWood), Horror.Audio.Surface.Wood);
            Box("Muro est ufficio", o, new Vector3(x1 + 0.25f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.5f, y1 - y0, z1 - z0 + 0.5f), plaster);
            Box("Muro sud ufficio", o, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z0 - 0.25f), new Vector3(x1 - x0, y1 - y0, 0.5f), plaster);
            Box("Muro nord ufficio", o, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z1 + 0.25f), new Vector3(x1 - x0, y1 - y0, 0.5f), plaster);
            Box("Soffitto ufficio", o, new Vector3((x0 + x1) * 0.5f, y1 - 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), plaster);
            // arredamento a blocchi
            Box("Scrivania", o, new Vector3(x1 - 2.5f, y0 + 0.38f, 23f), new Vector3(1.6f, 0.76f, 0.8f), darkWood);
            Box("Sedia", o, new Vector3(x1 - 1.4f, y0 + 0.25f, 23f), new Vector3(0.45f, 0.5f, 0.45f), wood);
            Box("Schienale sedia", o, new Vector3(x1 - 1.18f, y0 + 0.75f, 23f), new Vector3(0.06f, 0.6f, 0.45f), wood);
            Box("Schedario", o, new Vector3(x1 - 0.4f, y0 + 0.65f, 18f), new Vector3(0.6f, 1.3f, 0.5f), stone);
            Box("Schedario", o, new Vector3(x1 - 0.4f, y0 + 0.65f, 18.6f), new Vector3(0.6f, 1.3f, 0.5f), stone);
            Box("Scaffale", o, new Vector3(x0 + 3f, y0 + 1f, z1 - 0.3f), new Vector3(2.4f, 2f, 0.4f), darkWood);
            for (int i = 0; i < 4; i++)
                Box("Libri", o, new Vector3(x0 + 3f, y0 + 0.4f + i * 0.45f, z1 - 0.35f), new Vector3(2.2f, 0.3f, 0.3f), roof);
            var lamp = new GameObject("Lampada dell'ufficio").AddComponent<Light>();
            lamp.transform.SetParent(o, false);
            lamp.transform.position = new Vector3(x1 - 2.5f, y1 - 0.4f, 23f);
            lamp.type = LightType.Point; lamp.color = new Color(1f, 0.82f, 0.6f); lamp.intensity = 1.6f; lamp.range = 8f; lamp.shadows = LightShadows.Soft;
        }

        /// <summary>L'oratorio: un giardino recintato dietro la chiesa, con panchine, un albero, un'altalena, la sabbiera.</summary>
        static void Oratory(Transform g)
        {
            float x0 = 98f, x1 = 128f, z0 = -28f, z1 = 10f;
            Material fence = EditorAssetUtil.Mat("Messa Staccionata", new Color(0.88f, 0.86f, 0.8f), 0.2f);
            Material leaves = EditorAssetUtil.Mat("Messa Chioma", new Color(0.25f, 0.42f, 0.18f), 0.05f);
            Material sand = EditorAssetUtil.Mat("Messa Sabbia", new Color(0.86f, 0.78f, 0.58f), 0.05f);
            // staccionata bianca (con un cancello aperto verso la chiesa)
            void Side(Vector3 a, Vector3 b, float gapAt = -1f)
            {
                float len = Vector3.Distance(a, b);
                Vector3 dirV = (b - a).normalized;
                int spans = Mathf.Max(1, Mathf.RoundToInt(len / 2.5f));
                float step = len / spans;                       // campate uguali: l'ultimo paletto cade nell'angolo
                int gate = gapAt >= 0f ? Mathf.Clamp(Mathf.FloorToInt(gapAt / step), 0, spans - 1) : -1;
                for (int k = 0; k <= spans; k++)
                    Box("Paletto", g, a + dirV * (k * step) + Vector3.up * 0.6f, new Vector3(0.12f, 1.2f, 0.12f), fence);
                for (int k = 0; k < spans; k++)
                {
                    if (k == gate) continue; // il cancello: una campata aperta tra due paletti
                    foreach (float h in new[] { 0.5f, 1f })
                    {
                        var rail = Box("Traversa", g, a + dirV * ((k + 0.5f) * step) + Vector3.up * h, new Vector3(0.05f, 0.1f, step - 0.12f), fence);
                        rail.transform.rotation = Quaternion.LookRotation(dirV);
                    }
                }
            }
            Side(new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), 30f);  // cancello a ovest, verso il retro della chiesa
            Side(new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1));
            Side(new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0));
            Side(new Vector3(x1, 0f, z0), new Vector3(x0, 0f, z0));
            // panchine
            foreach (var (p, yaw) in new[] { (new Vector3(103f, 0f, -20f), 90f), (new Vector3(103f, 0f, -12f), 90f), (new Vector3(118f, 0f, 6f), 180f) })
            {
                var t = Group("Panchina", g);
                t.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
                Part(t, "Seduta", new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.08f, 0.45f), wood, true);
                Part(t, "Schienale", new Vector3(0f, 0.8f, -0.2f), new Vector3(1.8f, 0.5f, 0.06f), wood, true);
                Part(t, "Gamba", new Vector3(-0.8f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.4f), darkWood);
                Part(t, "Gamba", new Vector3(0.8f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.4f), darkWood);
            }
            // un albero grande
            Box("Tronco", g, new Vector3(112f, 2.2f, -8f), new Vector3(0.6f, 4.4f, 0.6f), darkWood);
            Box("Chioma", g, new Vector3(112f, 5.6f, -8f), new Vector3(4.6f, 3.4f, 4.6f), leaves);
            Box("Chioma", g, new Vector3(112.6f, 7.3f, -7.4f), new Vector3(3f, 2f, 3f), leaves).transform.rotation = Quaternion.Euler(0f, 30f, 0f);
            // altalena
            Box("Palo altalena", g, new Vector3(120f, 1.3f, -22f), new Vector3(0.12f, 2.6f, 0.12f), stone);
            Box("Palo altalena", g, new Vector3(124f, 1.3f, -22f), new Vector3(0.12f, 2.6f, 0.12f), stone);
            Box("Trave altalena", g, new Vector3(122f, 2.6f, -22f), new Vector3(4.2f, 0.12f, 0.12f), stone);
            foreach (float x in new[] { 121f, 123f })
            {
                NoCollider(Box("Catena", g, new Vector3(x, 1.75f, -22f), new Vector3(0.03f, 1.7f, 0.03f), wire));
                Box("Seggiolino", g, new Vector3(x, 0.85f, -22f), new Vector3(0.5f, 0.06f, 0.3f), wood);
            }
            // sabbiera
            Box("Sabbiera", g, new Vector3(118f, 0.1f, -10f), new Vector3(3f, 0.2f, 3f), wood);
            NoCollider(Box("Sabbia", g, new Vector3(118f, 0.16f, -10f), new Vector3(2.7f, 0.1f, 2.7f), sand));
        }

        /// <summary>
        /// Le porte d'ingresso sono grandi tessuti che chiudono tutto il vano: uno sulla facciata e uno tra l'atrio e
        /// l'aula. Strisce appese in alto che chi passa scosta (CurtainDoor).
        /// </summary>
        static void Curtains(Transform g)
        {
            Material cloth = EditorAssetUtil.Mat("Messa Tenda dell'ingresso", new Color(0.42f, 0.1f, 0.12f), 0.15f);
            Curtain(g, "Tenda della facciata", new Vector3(VestX0 + 0.05f, 3.4f, 0f), 4.2f, 3.4f, cloth);
            Curtain(g, "Tenda tra l'atrio e l'aula", new Vector3(C.x - RWall - 0.35f, 4.8f, 0f), 8.4f, 4.8f, cloth);
        }

        static void Curtain(Transform g, string name, Vector3 top, float width, float height, Material m)
        {
            var root = new GameObject(name);
            root.transform.SetParent(g, false);
            root.transform.SetPositionAndRotation(top, Quaternion.Euler(0f, 90f, 0f)); // la tenda si stende lungo Z del mondo
            int n = Mathf.Max(2, Mathf.RoundToInt(width / 0.1f));   // strisce strettissime (10 cm)
            const int Segments = 24;                                 // giunti per striscia (14-20 cm l'uno): si piega in modo continuo
            float w = width / n, seg = height / Segments;
            var strips = new List<Transform>();
            for (int i = 0; i < n; i++)
            {
                var first = new GameObject("Striscia").transform;
                first.SetParent(root.transform, false);
                first.localPosition = new Vector3(-width * 0.5f + (i + 0.5f) * w, 0f, 0f);
                Transform joint = first;
                for (int k = 0; k < Segments; k++)
                {
                    var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    piece.name = "Tessuto";
                    Object.DestroyImmediate(piece.GetComponent<Collider>());
                    piece.transform.SetParent(joint, false);
                    piece.transform.localPosition = new Vector3(0f, -seg * 0.5f, 0f);
                    piece.transform.localScale = new Vector3(w + 0.008f, seg + 0.012f, 0.03f); // un filo sovrapposti: niente fessure piegando
                    piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // migliaia di pezzi: niente ombre
                    piece.GetComponent<MeshRenderer>().sharedMaterial = m;
                    if (k == Segments - 1) break;
                    var next = new GameObject("Giunto").transform;
                    next.SetParent(joint, false);
                    next.localPosition = new Vector3(0f, -seg, 0f);
                    joint = next;
                }
                strips.Add(first);
            }
            var c = root.AddComponent<CurtainDoor>();
            c.strips = strips.ToArray();
            c.height = height;
        }

        // ------------------------------------------------------------------ macchine, sassi, uccelli

        static void Cars(Transform g, out Transform carDoor, out Transform momCarSide)
        {
            Color[] colors = { new Color(0.55f, 0.12f, 0.12f), new Color(0.75f, 0.72f, 0.65f), new Color(0.2f, 0.3f, 0.5f), new Color(0.3f, 0.38f, 0.25f),
                               new Color(0.6f, 0.5f, 0.3f), new Color(0.15f, 0.15f, 0.17f), new Color(0.5f, 0.55f, 0.6f) };
            // la macchina della mamma: muso verso la chiesa (sud); il figliolo scende dal lato del passeggero (ovest)
            Car(g, "Macchina della mamma", new Vector3(30f, 0f, 46f), 180f, new Color(0.62f, 0.66f, 0.72f));
            carDoor = Marker("Portiera del passeggero", g, new Vector3(28.6f, 0f, 46.3f));
            momCarSide = Marker("Lato guida (la mamma aspetta qui)", g, new Vector3(31.6f, 0f, 46.6f));
            int k = 0;
            foreach (float z in new[] { 46f, 60f })
                for (float x = 25f; x <= 58f; x += 3.3f)
                {
                    if (z == 46f && Mathf.Abs(x - 30f) < 2f) continue; // il posto della mamma
                    if (rng.NextDouble() < 0.3) continue;            // qualche posto libero
                    Car(g, "Macchina", new Vector3(x + R(-0.3f, 0.3f), 0f, z + R(-0.4f, 0.4f)), (z < 50f ? 180f : 0f) + R(-5f, 5f), colors[k++ % colors.Length]);
                }
        }

        static void Car(Transform g, string name, Vector3 at, float yaw, Color c)
        {
            var t = Group(name, g);
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Material paint = EditorAssetUtil.Mat("Messa Auto " + ColorUtility.ToHtmlStringRGB(c), c, 0.6f);
            Material dark = EditorAssetUtil.Mat("Messa Auto vetri", new Color(0.12f, 0.15f, 0.18f), 0.85f);
            Material tyre = EditorAssetUtil.Mat("Messa Gomma", new Color(0.06f, 0.06f, 0.06f), 0.1f);
            Part(t, "Carrozzeria", new Vector3(0f, 0.65f, 0f), new Vector3(1.8f, 0.7f, 4.5f), paint, true);
            Part(t, "Abitacolo", new Vector3(0f, 1.25f, -0.2f), new Vector3(1.6f, 0.55f, 2.4f), dark, true);
            Part(t, "Tetto", new Vector3(0f, 1.55f, -0.2f), new Vector3(1.55f, 0.08f, 2.2f), paint);
            foreach (var w in new[] { new Vector3(-0.85f, 0.33f, 1.4f), new Vector3(0.85f, 0.33f, 1.4f), new Vector3(-0.85f, 0.33f, -1.45f), new Vector3(0.85f, 0.33f, -1.45f) })
                Part(t, "Ruota", w, new Vector3(0.24f, 0.66f, 0.66f), tyre);
        }

        static void Stones(Transform g)
        {
            Material m = EditorAssetUtil.Mat("Messa Sasso", new Color(0.55f, 0.53f, 0.5f), 0.1f);
            for (int i = 0; i < 170; i++)
            {
                Vector3 p;
                if (i < 80) p = new Vector3(R(23f, 59f), 0.2f, R(39f, 69f));                       // il posteggio
                else if (i < 95) p = new Vector3(R(4f, 22f), 0.2f, R(50.5f, 57.5f));                // l'accesso al posteggio
                else if (i < 145)                                                                   // lungo il marciapiede, sui bordi e nell'erba accanto
                {
                    float edge = R(0f, 1f) < 0.5f ? R(26.6f, 28.4f) : R(31.6f, 33.4f);
                    p = new Vector3(R(0f, 1f) < 0.25f ? R(28.5f, 31.5f) : edge, 0.2f, R(3f, 38.5f));
                }
                else p = new Vector3(R(25.5f, 36.5f), 0.2f, R(-7.5f, 7.5f));                         // il sagrato
                float s = R(0.07f, 0.15f);
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Sasso";
                go.transform.SetParent(g, false);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f)));
                go.transform.localScale = new Vector3(s, s * 0.7f, s * 1.2f);
                go.GetComponent<MeshRenderer>().sharedMaterial = m;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.3f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                go.layer = 2; // non fermano la NavMesh né le persone
                go.AddComponent<Pebble>();
            }
        }

        static void BirdFlock(Transform parent, Vector3 center, int count, float radius)
        {
            var go = new GameObject("Stormo di uccelli");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var b = go.AddComponent<Birds>();
            b.count = count;
            b.radius = radius;
            b.material = birdMat;
        }

        static void BuildNavMesh()
        {
            var go = new GameObject("NavMesh (chiesa e posteggio)");
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            // deve contenere anche il posteggio (fino a z 70) e la strada d'accesso: prima finiva a z 40 e là non c'era NavMesh
            surface.center = new Vector3(47f, -2f, 16f);
            surface.size = new Vector3(114f, 16f, 122f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << 2) | (1 << HorrorTestSceneBuilder.DoorLayer) | (1 << HorrorTestSceneBuilder.CharacterLayer));
            go.AddComponent<RuntimeNavMeshBaker>();
        }

        // ------------------------------------------------------------------ personaggi

        static void Cast(Transform people, Dictionary<string, GameObject> cast, List<SeatInfo> seats, Transform pulpit, Chapter1Director dir)
        {
            // il pastore al pulpito, rivolto verso i fedeli (ovest)
            dir.pastor = Npc(people, cast["pastore"], "Pastore", "pastore", pulpit.position, -90f);

            // la mamma accanto alla macchina (lato guida)
            dir.marilu = Npc(people, cast["marilu"], "Marilù", "marilu", new Vector3(31.8f, 0f, 45.6f), 180f);

            // il posto della mamma e quello del figliolo: ultima fila, appena a destra del corridoio centrale
            var back = seats.Where(s => s.row == 0 && s.angle > 180f).OrderBy(s => s.angle).ToList();
            SeatInfo kid = back[0], mom = back[1];
            seats.Remove(kid); seats.Remove(mom);
            var seatRoot = Group("Posti", people);
            dir.momSeat = SeatMarker(seatRoot, "Posto della mamma", mom);
            dir.kidSeat = PlayerSeat(seatRoot, kid);
            dir.pewSeatHeight = 0.45f;

            // i fumatori davanti alla chiesa (e un bambino taciturno vicino a Doris)
            var hank = Npc(people, cast["hank"], "Hank", "hank", new Vector3(VestX0 - 3.2f, 0f, 3.6f), 200f);
            Npc(people, cast["walt"], "Walt", "walt", new Vector3(VestX0 - 4.6f, 0f, 2.5f), 60f);
            Npc(people, cast["doris"], "Doris", "doris", new Vector3(VestX0 - 2.4f, 0f, 2.2f), -20f);
            Npc(people, cast["bambino0"], "Bambino (con Doris)", "bambino", new Vector3(VestX0 - 2.3f, 0f, 1.5f), -40f);
            var chat = hank.GetComponent<NpcActor>();
            chat.ambientLines = new[]
            {
                "hank|Dicono che martedì piove.", "walt|Speriamo. Il mais ne ha bisogno.",
                "doris|Avete visto il nuovo negozio sulla statale?", "walt|Prezzi da città, Doris.",
                "hank|Non sento più quelli di Chicago, chissà cosa gli sarà successo.", "walt|Sarà il telefono. Qui funziona quando gli pare.",
                "doris|Mio nipote ha fatto il primo fuoricampo sabato.", "hank|Bravo ragazzo.",
            };
            chat.ambientDistance = 11f;
            chat.ambientInterval = new Vector2(4f, 7f);
            // una famiglia sul marciapiede: i bambini zitti, attaccati ai genitori
            // (sul prato accanto al marciapiede, non in mezzo: lasciano passare)
            Npc(people, cast["fedele0"], "Padre (famiglia)", "fedele", new Vector3(25.6f, 0f, 30f), 110f);
            Npc(people, cast["fedele1"], "Madre (famiglia)", "fedela", new Vector3(26.7f, 0f, 31f), 200f);
            Npc(people, cast["bambino1"], "Bambina (famiglia)", "bambino", new Vector3(26.5f, 0f, 29.6f), 250f);
            Npc(people, cast["bambino2"], "Bambino (famiglia)", "bambino", new Vector3(25.4f, 0f, 31.1f), 150f);

            // i fedeli: le ultime file quasi vuote, le prime piene; qualche famiglia con un bambino seduto accanto
            float[] fill = { 0.04f, 0.04f, 0.05f, 0.07f, 0.1f, 0.16f, 0.28f, 0.45f, 0.7f, 0.92f };
            var taken = new HashSet<int>();
            var motors = new List<CharacterMotor>();
            var seatMarks = new List<Transform>();
            var parents = new List<int>();
            int n = 0, kids = 0;
            void Add(SeatInfo st, string key, string speaker, int parent)
            {
                var m = Npc(people, cast[key], "Fedele " + (n + 1), speaker, st.pos + st.rot * Vector3.forward * 0.7f, st.rot.eulerAngles.y);
                motors.Add(m);
                seatMarks.Add(SeatMarker(seatRoot, "Posto " + (n + 1), st));
                parents.Add(parent);
                n++;
            }
            for (int si = 0; si < seats.Count; si++)
            {
                var st = seats[si];
                if (taken.Contains(si) || rng.NextDouble() >= fill[st.row]) continue;
                taken.Add(si);
                int variant = n % MessaCast.Congregation.Length;
                Add(st, "fedele" + variant, variant % 2 == 1 ? "fedela" : "fedele", -1);
                int adult = motors.Count - 1;
                // un bambino accanto (stessa panca, posto vicino)
                if (rng.NextDouble() < 0.25 && si + 1 < seats.Count && !taken.Contains(si + 1) && seats[si + 1].row == st.row && Mathf.Abs(seats[si + 1].angle - st.angle) < 4f)
                {
                    taken.Add(si + 1);
                    Add(seats[si + 1], "bambino" + (kids++ % MessaCast.Kids.Length), "bambino", adult);
                }
            }
            var chosen = new List<SeatInfo>();
            foreach (int i in taken) chosen.Add(seats[i]);
            // Jeff, Earl e Peggy: in una fila a metà, vicino al corridoio centrale
            var mid = seats.Where(s => s.row == 5 && !chosen.Contains(s) && s.angle < 180f).OrderByDescending(s => s.angle).Take(3).ToList();
            string[] names = { "jeff", "earl", "peggy" }, shown = { "Jeff", "Earl", "Peggy" };
            for (int i = 0; i < mid.Count; i++)
            {
                var m = Npc(people, cast[names[i]], shown[i], names[i], mid[i].pos + mid[i].rot * Vector3.forward * 0.7f, mid[i].rot.eulerAngles.y);
                motors.Add(m);
                seatMarks.Add(SeatMarker(seatRoot, shown[i] + " (posto)", mid[i]));
                parents.Add(-1);
                if (i == 0) dir.jeff = m; else if (i == 1) dir.earl = m; else dir.peggy = m;
            }
            dir.congregation = motors.ToArray();
            dir.congregationSeats = seatMarks.ToArray();
            dir.congregationParent = parents.ToArray();
        }

        static CharacterMotor Npc(Transform parent, GameObject prefab, string name, string speakerId, Vector3 pos, float yaw)
        {
            var m = HorrorTestSceneBuilder.BuildNpc(parent, prefab, name, speakerId, pos, yaw);
            m.GetComponent<NpcActor>().keepPersonalSpace = false; // in chiesa nessuno dice "spazio vitale!"
            // chi chiacchiera fuori lo guardano solo quelli del suo gruppetto; il pastore lo guarda tutta la chiesa
            var spk = m.GetComponent<FantaLandia.Horror.Dialogue.NpcSpeaker>();
            if (spk != null) spk.audienceRadius = speakerId == "pastore" ? 45f : 3.5f;
            var rig = m.GetComponentInChildren<BodyRig>();
            if (rig != null) rig.gameObject.AddComponent<Gestures>(); // applausi, il "vieni qui" della mamma
            // priorità diverse: tra tanti, chi incrocia qualcuno cede il passo invece di spingere (niente ingorghi)
            var navAgent = m.GetComponent<NavMeshAgent>();
            if (navAgent != null) navAgent.avoidancePriority = 30 + rng.Next(40);
            if (rig != null && rig.height < 1.5f)
            {
                // un bambino: capsula e agente più piccoli
                var ag = m.GetComponent<NavMeshAgent>();
                ag.radius = 0.22f; ag.height = 1.3f;
                var col = m.GetComponent<CapsuleCollider>();
                col.radius = 0.22f; col.height = 1.3f; col.center = new Vector3(0f, 0.65f, 0f);
            }
            return m;
        }

        static Transform SeatMarker(Transform parent, string name, SeatInfo s)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(s.pos, s.rot);
            return t;
        }

        /// <summary>Il posto del figliolo: si siede con E (come i divani di Guys Night).</summary>
        static Seat PlayerSeat(Transform parent, SeatInfo s)
        {
            var go = new GameObject("Posto del figliolo");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(s.pos, s.rot);
            var front = new GameObject("Davanti").transform;
            front.SetParent(go.transform, false);
            front.position = s.pos + s.rot * Vector3.forward * 0.7f;
            front.rotation = s.rot;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.6f, 0.15f);
            col.size = new Vector3(0.55f, 0.5f, 0.8f);
            go.layer = HorrorTestSceneBuilder.DoorLayer;
            var seat = go.AddComponent<Seat>();
            seat.front = front;
            seat.height = 0.45f;
            seat.label = "Siediti accanto alla mamma";
            seat.maxFrontDistance = 0.75f; // solo stando davanti al posto, non da lontano o di lato
            seat.group = "chiesa";
            return seat;
        }

        /// <summary>Il figliolo: un bambino (circa 1,2 m), occhi a 1,08 m.</summary>
        static void Player(GameObject prefab, Vector3 position, float yaw)
        {
            var root = new GameObject("Figliolo (giocatore)");
            root.layer = 2;
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.2f; cc.radius = 0.21f; cc.center = new Vector3(0f, 0.6f, 0f);
            cc.stepOffset = 0.3f; cc.slopeLimit = 50f;

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.08f, 0.1f);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 3500f;
            cam.fieldOfView = 72f;
            cam.clearFlags = CameraClearFlags.Skybox;
            HorrorVisuals.SetupCamera(cam);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<RetroScreen>();
            var hold = new GameObject("Mano (oggetti)").transform;
            hold.SetParent(camGo.transform, false);
            hold.localPosition = new Vector3(0.18f, -0.2f, 0.38f);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "Corpo";
            model.transform.SetParent(root.transform, false);

            var anim = model.GetComponent<ProceduralBodyAnimator>();
            if (anim != null) anim.idleStyle = 0; // il figliolo: braccia lungo i fianchi (le pose sono per gli altri)
            var fpc = root.AddComponent<FirstPersonController>();
            fpc.cam = cam;
            fpc.body = model.GetComponent<BodyRig>();
            fpc.eyeHeight = 1.08f;
            fpc.crouchEyeHeight = 0.74f;
            fpc.standHeight = 1.2f;
            fpc.crouchHeight = 0.82f;
            fpc.seatEyeOffset = 0.57f;
            fpc.walkSpeed = 1.5f;
            fpc.runSpeed = 3.3f;
            fpc.eyeForward = 0.1f;

            var interactor = root.AddComponent<Interactor>();
            interactor.cam = cam;
            interactor.holdPoint = hold;
            interactor.body = fpc.body;
            interactor.reach = 1.9f;
            root.AddComponent<PlayerActions>();
            root.AddComponent<StoneKicker>();
        }

        // ------------------------------------------------------------------ pezzi

        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Marker(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = pos;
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

        /// <summary>Un pezzo in coordinate locali di un gruppo (per pali e macchine, che sono ruotati).</summary>
        static GameObject Part(Transform parent, string name, Vector3 local, Vector3 size, Material m, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static void NoCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }

        /// <summary>
        /// Un pezzo di strada pedonale (marciapiede, sagrato, ghiaia): nella NavMesh costa meno dell'erba, così la gente
        /// ci cammina sopra invece di tagliare per il prato. L'area "percorso" è la 2 (il costo lo mette la regia).
        /// </summary>
        static GameObject Path(GameObject go)
        {
            var mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = Chapter1Director.PathArea;
            return go;
        }

        static GameObject SetSurface(GameObject go, Horror.Audio.Surface s)
        {
            go.AddComponent<FootstepSurface>().surface = s;
            return go;
        }
    }
}
