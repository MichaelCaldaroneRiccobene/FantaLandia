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
using FantaLandia.Horror.UI;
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
    /// Capitolo 1 – La messa del mattino: blocchi con le texture "nel mondo" (pietra a conci, marmo, legno, ghiaia,
    /// prato) e gli oggetti voxel di MessaProps (macchine, pali, pulpito, altare, campana, oratorio...), cielo limpido.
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
                        pole, wire, organPipe, candle, mountain, snowCap, birdMat, curb, lead, goldM, lunette;
        static System.Random rng;

        [MenuItem("FantaLandia Messa/Crea capitolo 1 (la chiesa)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            rng = new System.Random(1990);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            Materials();
            MessaProps.BuildAll(); // gli oggetti voxel (macchine, pali, arredi): rifatti ogni volta, così le modifiche si vedono

            var world = new GameObject("Mondo").transform;
            Sky();
            Ground(Group("Campi e strada", world));
            Poles(Group("Pali della luce", world), out List<Transform> buzzing);
            Mountains(Group("Montagne (catena a U)", world));
            var church = Group("Chiesa", world);
            var seats = Church(church, out Transform organPoint, out Transform crowd, out Transform pulpit);
            Office(church);
            Oratory(Group("Oratorio (giardino recintato)", world));
            Curtains(church);
            Cars(Group("Macchine", world), out Transform carDoor, out Transform momCarSide);
            Stones(Group("Sassi del posteggio", world));
            Trees(Group("Alberi e cespugli", world));
            HouseKit.Place(MessaProps.Get("Messa Cartello chiesa"), world, new Vector3(10.5f, 0f, 18f), -90f);  // sulla strada, oltre il fosso
            HouseKit.Place(MessaProps.Get("Messa Bacheca"), world, new Vector3(33.6f, 0f, 9.5f), -90f);         // accanto al marciapiede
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
            Effects(world);

            dir.organPoint = organPoint;
            dir.bellPoint = Marker("La campana (da qui suonano le campane)", world, new Vector3(VestX0 + 3f, 21.65f, 0f));
            Sounds();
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
            // dopo il menu principale (se c'è), altrimenti per prima
            list.Insert(list.FindIndex(x => x.path.EndsWith("/Menu.unity")) + 1, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[FantaLandia Messa] Capitolo 1 creato: " + ScenePath);
        }

        /// <summary>
        /// Abbellimenti: le nuvole volumetriche, le particelle (sbuffi, frammenti, polline, moscerini, fumo delle sigarette,
        /// polvere nella luce dentro la chiesa), farfalle e api, i frammenti d'erba sotto i piedi del figliolo.
        /// </summary>
        static void Effects(Transform world)
        {
            MessaSky.Clouds(world);

            var fx = new GameObject("Effetti a particelle").AddComponent<MessaFx>();
            fx.transform.SetParent(world, false);
            fx.softMaterial = ParticleMat("Messa Particella morbida", SoftDot());
            fx.bitMaterial = ParticleMat("Messa Particella quadrata", Texture2D.whiteTexture);
            fx.cigaretteMaterial = EditorAssetUtil.Mat("Messa Sigaretta", new Color(0.95f, 0.94f, 0.9f), 0.2f);
            fx.emberMaterial = EditorAssetUtil.Emissive("Messa Brace", new Color(1f, 0.4f, 0.1f), 2.5f);
            var smokers = new List<Transform>();
            foreach (string n in new[] { "Hank", "Walt", "Doris" }) { var s = GameObject.Find(n); if (s != null) smokers.Add(s.transform); }
            fx.smokers = smokers.ToArray();
            fx.gnatSpots = new[]
            {
                new Vector3(41f, 1.2f, 9.7f), new Vector3(44f, 1.3f, -9.7f), new Vector3(24f, 1.8f, -24f), new Vector3(40f, 1.9f, -38f),
                new Vector3(17.5f, 1.7f, 70f), new Vector3(63.5f, 1.8f, 44f), new Vector3(112f, 2.2f, -8f), new Vector3(108f, 1.6f, 17f),
            };

            var bugs = new GameObject("Farfalle e api").AddComponent<Insects>();
            bugs.transform.SetParent(world, false);
            Material Wing(string name, string hex)
            {
                ColorUtility.TryParseHtmlString(hex, out Color c);
                var m = EditorAssetUtil.Mat(name, c, 0.2f);
                if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // ali visibili dai due lati
                m.doubleSidedGI = true;
                EditorUtility.SetDirty(m);
                return m;
            }
            bugs.butterflyMaterials = new[]
            {
                Wing("Messa Farfalla cavolaia", "#f2f0e6"), Wing("Messa Farfalla gialla", "#f0d040"), Wing("Messa Farfalla arancione", "#e07a28"),
                Wing("Messa Farfalla azzurra", "#6a9ae0"), Wing("Messa Farfalla bianca 2", "#e8e6dc"),
            };
            bugs.beeWingMaterial = Wing("Messa Ala d'ape", "#d8dde0");
            bugs.beeBodyMaterial = EditorAssetUtil.Mat("Messa Corpo d'insetto", new Color(0.55f, 0.42f, 0.15f), 0.3f);

            // la polvere che si vede nella luce dentro l'aula
            HorrorVisuals.Dust(world, "aula della chiesa", new Bounds(new Vector3(62f, 3f, 0f), new Vector3(34f, 14f, 54f)), 1400);

            // i frammenti d'erba (e la polvere sulla ghiaia) sotto i piedi del figliolo
            var fpc = Object.FindFirstObjectByType<FirstPersonController>();
            if (fpc != null)
            {
                fpc.gameObject.AddComponent<FootFx>();
                // il menu di pausa: il taccuino di Guys Night, ma a quadretti (Esc, Tab o Start)
                var pause = fpc.gameObject.AddComponent<NotebookMenu>();
                pause.handFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Horror/UI/Fonts/Kalam-Regular.ttf");
                pause.openOnStart = false;
                pause.squaredPaper = true;
                pause.pauseMenu = true;
                pause.diaryTitle = "I miei appunti";
                pause.diarySubtitle = "Sabato mattina · Capitolo 1";
            }
        }

        /// <summary>Un puntino morbido (bianco, trasparente ai bordi) per la polvere e il polline.</summary>
        internal static Texture2D SoftDot()
        {
            string path = Folder + "/Generated/Puntino morbido.asset";
            EditorAssetUtil.EnsureFolder(Folder + "/Generated");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            const int n = 32;
            tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        /// <summary>Materiale per le particelle (URP Particles/Unlit, trasparente, col colore delle particelle).</summary>
        internal static Material ParticleMat(string name, Texture tex)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            EditorAssetUtil.EnsureFolder(EditorAssetUtil.MaterialFolder);
            string path = $"{EditorAssetUtil.MaterialFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else if (sh != null) m.shader = sh;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>I passi registrati di Guys Night (legno, pietra, erba) e la ghiaia del posteggio.</summary>
        internal static void Footsteps()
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
            // il cigolio delle porte (registrato per Family Time): basso
            var creak = Rec("cigolio porta");
            if (creak != null) { lib.doorCreak = creak; lib.doorCreakVolume = 0.4f; }
        }

        internal const string MessaAudio = "Assets/_Project/Messa/Audio", Recorded = "Assets/_Project/Horror/Audio/Gioco";

        /// <summary>
        /// I suoni registrati del capitolo (Assets/_Project/Messa/Audio, nomi nel LEGGIMI): agganciati a ChurchSounds.
        /// Dove manca il file resta il segnaposto generato. Il ronzio dei pali e le panche usano già i file di Guys Night.
        /// </summary>
        static void Sounds()
        {
            var s = new GameObject("Suoni registrati (chiesa)").AddComponent<ChurchSounds>();
            s.bellToll = Rec("campana rintocco");
            s.bellPeal = Rec("campane a festa") ?? Rec("campane");
            s.wind = Rec("vento");
            s.insects = Rec("insetti");
            s.poleBuzz = Rec("ronzio") ?? AssetDatabase.LoadAssetAtPath<AudioClip>(Recorded + "/ronzio.ogg");
            s.birds = Recs("uccello");
            if (s.birds.Length == 0) s.birds = Recs("corvi");
            s.pebbles = Recs("sasso");
            if (s.pebbles.Length == 0) s.pebbles = Recs("hit rock");
            s.carDoor = Rec("portiera") ?? Rec("chiudere portiera macchina");
            s.carDoorOpen = Rec("portiera aperta") ?? Rec("aprire portiera macchina");
            s.keys = Rec("chiavi");
            s.organ = Rec("organo");
            s.murmur = Rec("brusio");
            s.laughter = Rec("risata") ?? Rec("risata folla");
            s.applause = Rec("applauso") ?? Rec("applauso folla");
            s.coughs = Recs("tosse");
            s.sneeze = Rec("starnuto");
            s.pewCreaks = Recs("panca");
            if (s.pewCreaks.Length == 0)
                s.pewCreaks = new[] { "legno_scricchiola_1", "legno_scricchiola_2" }
                    .Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Recorded}/{n}.ogg")).Where(c => c != null).ToArray();
            s.curtains = Recs("tenda");
            s.chapterIntro = Rec("apertura capitolo");
            int found = new Object[] { s.bellToll, s.bellPeal, s.wind, s.insects, s.carDoor, s.carDoorOpen, s.keys, s.organ, s.murmur, s.laughter, s.applause, s.sneeze, s.chapterIntro }
                .Count(o => o != null) + s.birds.Length + s.pebbles.Length + s.coughs.Length + s.curtains.Length;
            Debug.Log($"[La messa] Suoni registrati trovati in {MessaAudio}: {found} (gli altri sono segnaposto generati)");
        }

        /// <summary>Tutti i file della cartella dei suoni che si chiamano 'name' o 'name 1', 'name 2'... (qualsiasi formato; "(loop)" nel nome va bene).</summary>
        internal static AudioClip[] Recs(string name)
        {
            if (!AssetDatabase.IsValidFolder(MessaAudio)) return new AudioClip[0];
            var rx = new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(name) + @"( \(loop\))?( ?\d+)?( \(loop\))?$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return AssetDatabase.FindAssets("t:AudioClip", new[] { MessaAudio })
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .Where(path => rx.IsMatch(System.IO.Path.GetFileNameWithoutExtension(path)))
                .OrderBy(path => path)
                .Select(path => AssetDatabase.LoadAssetAtPath<AudioClip>(path))
                .Where(c => c != null).ToArray();
        }

        internal static AudioClip Rec(string name) { var all = Recs(name); return all.Length > 0 ? all[0] : null; }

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
            // con le texture "nel mondo" (si ripetono in metri, non si stirano sui blocchi), come le case di Guys Night
            grass = SmoothMT("Messa Prato", "#6b8c40", ProceduralTextures.Kind.Grass, 3f, 0.05f, 0.2f);
            wheat = SmoothMT("Messa Grano", "#d1b361", ProceduralTextures.Kind.Grass, 6f, 0.05f, 0.15f);
            plowed = SmoothMT("Messa Campo arato", "#6b5238", ProceduralTextures.Kind.Boards, 5f, 0.02f, 0.15f);
            greenField = SmoothMT("Messa Campo verde", "#548033", ProceduralTextures.Kind.Grass, 5f, 0.05f, 0.15f);
            asphalt = SmoothMT("Messa Asfalto", "#333336", ProceduralTextures.Kind.Asphalt, 3f, 0.15f, 0.1f);
            lineYellow = EditorAssetUtil.Mat("Messa Linea gialla", new Color(0.9f, 0.75f, 0.2f), 0.2f);
            gravel = SmoothMT("Messa Ghiaia", "#998f85", ProceduralTextures.Kind.Gravel, 1.2f, 0.05f, 0.15f);
            stone = HouseKit.MT("Messa Roccia viva", "#7a736b", ProceduralTextures.Kind.StoneBlocks, 2.4f, 0.08f, 0.12f);
            marble = HouseKit.MT("Messa Marmo", "#e0dbd1", ProceduralTextures.Kind.Marble, 2f, 0.7f, 0.05f);
            wood = HouseKit.MT("Messa Legno panche", "#734a29", ProceduralTextures.Kind.WoodGrain, 1f, 0.35f, 0.05f);
            darkWood = HouseKit.MT("Messa Legno scuro", "#472e1c", ProceduralTextures.Kind.Boards, 1.5f, 0.25f, 0.05f);
            roof = HouseKit.MT("Messa Tetto", "#4d3d38", ProceduralTextures.Kind.Shingles, 1.5f, 0.1f, 0.12f);
            curb = SmoothMT("Messa Marciapiede", "#a8a49a", ProceduralTextures.Kind.Slabs, 2.4f, 0.1f, 0.25f);
            lead = EditorAssetUtil.Mat("Messa Piombo delle vetrate", new Color(0.12f, 0.12f, 0.13f), 0.4f);
            goldM = EditorAssetUtil.Mat("Messa Oro", new Color(0.8f, 0.65f, 0.25f), 0.75f);
            lunette = EditorAssetUtil.Mat("Messa Lunetta", new Color(0.2f, 0.32f, 0.55f), 0.2f);
            glass = EditorAssetUtil.Glass("Messa Vetrata verde acqua", new Color(0.35f, 0.85f, 0.78f), 0.42f);
            pole = EditorAssetUtil.Mat("Messa Palo di legno", new Color(0.36f, 0.28f, 0.2f), 0.05f);
            wire = EditorAssetUtil.Mat("Messa Filo", new Color(0.08f, 0.08f, 0.08f), 0.3f);
            organPipe = EditorAssetUtil.Mat("Messa Canne d'organo", new Color(0.75f, 0.68f, 0.45f), 0.8f);
            candle = EditorAssetUtil.Emissive("Messa Candela", new Color(1f, 0.78f, 0.45f), 2f);
            mountain = HouseKit.MT("Messa Montagna", "#6b6e78", ProceduralTextures.Kind.StoneBlocks, 40f, 0.05f, 0.3f);
            snowCap = EditorAssetUtil.Mat("Messa Neve sulle cime", new Color(0.92f, 0.94f, 0.97f), 0.3f);
            birdMat = EditorAssetUtil.Mat("Messa Uccello", new Color(0.12f, 0.11f, 0.12f), 0.1f);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Mattina limpida: cielo procedurale azzurro, sole basso a est-sud-est, foschia leggera in lontananza.</summary>
        internal static void Sky()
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
            // foschia esponenziale: vicino alla chiesa quasi niente (1-2% a 200 m), le montagne a 2 km velate (60%),
            // quelle in fondo e la fine della strada spariscono (oltre il 90% a 3,5 km)
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.88f);
            RenderSettings.fogDensity = 0.00045f;
            DynamicGI.UpdateEnvironment();
        }

        internal static void PostProcessing(Transform parent)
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
            // il terreno: piatto attorno alla chiesa (lastre, con il buco dell'aula: lì c'è la conca delle panche),
            // colline dolci e il fosso lungo la strada tutto intorno (una mesh), di nuovo piatto oltre i 2,6 km
            void Slab(string name, float x0, float x1, float z0, float z1) =>
                SetSurface(Box(name, g, new Vector3((x0 + x1) * 0.5f, -2f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 4f, z1 - z0), grass), Horror.Audio.Surface.Grass);
            const float FX0 = GroundHeight.FlatX0, FX1 = GroundHeight.FlatX1, FZ0 = GroundHeight.FlatZ0, FZ1 = GroundHeight.FlatZ1;
            Slab("Terreno (davanti alla chiesa)", FX0, 49f, FZ0, FZ1);
            Slab("Terreno (nord)", 49f, FX1, 31f, FZ1);
            Slab("Terreno (sud)", 49f, FX1, FZ0, -31f);
            Slab("Terreno (dietro la chiesa)", 96f, FX1, -31f, 31f);
            MessaTerrain.GroundMesh(g, grass);
            const float E = GroundHeight.Extent, L = 7000f; // fin sotto le montagne
            Slab("Terreno lontano (ovest)", -L, -E, -L, L);
            Slab("Terreno lontano (est)", E, L, -L, L);
            Slab("Terreno lontano (nord)", -E, E, E, L);
            Slab("Terreno lontano (sud)", -E, E, -L, -E);
            // dietro il muro del pastore: prato (l'oratorio) e, a nord, la terra sopra l'ufficio sotterraneo
            SetSurface(Box("Terreno (dietro, oratorio)", g, new Vector3(91.3f, -2f, -7.5f), new Vector3(9.4f, 4f, 47f), grass), Horror.Audio.Surface.Grass);
            SetSurface(Box("Terra sopra l'ufficio", g, new Vector3(91.3f, -1.4f, 23.5f), new Vector3(9.4f, 2.8f, 15.2f), grass), Horror.Audio.Surface.Grass);

            // la strada dritta (nord-sud) e la mezzeria tratteggiata vicino alla chiesa
            SetSurface(Box("Strada", g, new Vector3(0f, 0.02f, 0f), new Vector3(7f, 0.06f, 3200f), asphalt), Horror.Audio.Surface.Concrete);
            for (float z = -300f; z < 300f; z += 9f)
                NoCollider(Box("Mezzeria", g, new Vector3(0f, 0.055f, z), new Vector3(0.14f, 0.01f, 4f), lineYellow));
            // il posteggio di ghiaia a sinistra della chiesa (a nord), con l'accesso dalla strada
            Path(SetSurface(Box("Posteggio (ghiaia)", g, new Vector3(49f, 0.025f, 61f), new Vector3(54f, 0.05f, 46f), gravel), Horror.Audio.Surface.Gravel));
            Path(SetSurface(Box("Accesso al posteggio", g, new Vector3(12.5f, 0.024f, 54f), new Vector3(19f, 0.048f, 8f), gravel), Horror.Audio.Surface.Gravel));
            // il marciapiede largo dal posteggio all'ingresso, e il sagrato davanti alla porta
            Path(SetSurface(Box("Marciapiede", g, new Vector3(30f, 0.04f, 21f), new Vector3(4f, 0.08f, 34f), curb), Horror.Audio.Surface.Concrete));
            foreach (float x in new[] { 27.9f, 32.1f })
                SetSurface(Box("Cordolo del marciapiede", g, new Vector3(x, 0.07f, 21f), new Vector3(0.22f, 0.14f, 34f), marble), Horror.Audio.Surface.Concrete);
            Path(SetSurface(Box("Sagrato", g, new Vector3(31f, 0.05f, 0f), new Vector3(10f, 0.1f, 14f),
                SmoothMT("Messa Sagrato", "#8a8379", ProceduralTextures.Kind.StoneBlocks, 3f, 0.08f, 0.12f)), Horror.Audio.Surface.Concrete));

            // i campi: grandi rettangoli di grano, mais verde, terra arata (solo colore, sopra il prato)
            // una griglia di appezzamenti da 110 m, ognuno diviso in 1-3 strisce con un bordo d'erba: non si
            // sovrappongono mai (prima i campi uno sull'altro sfarfallavano)
            Material[] crops = { wheat, greenField, plowed, wheat, greenField };
            const float Cell = 110f, Edge = 3f;
            var wheatRects = new List<Vector4>();
            var meadowRects = new List<Vector4>();
            var allFields = new List<Vector4>();
            var fv = new List<Vector3>(); var fn = new List<Vector3>(); var ft = new List<int>();
            Vector3 home = new Vector3(50f, 0f, 20f);
            for (int gx = -8; gx < 8; gx++)
                for (int gz = -8; gz < 8; gz++)
                {
                    float cx0 = gx * Cell, cz0 = gz * Cell, cx1 = cx0 + Cell, cz1 = cz0 + Cell;
                    if (cx1 > -25f && cx0 < 150f && cz1 > -70f && cz0 < 110f) continue;  // chiesa, posteggio, oratorio, alberi
                    if (cx0 < 8f && cx1 > -8f) { if (cx0 < 0f) cx1 = -8f; else cx0 = 8f; } // lontano dalla strada
                    // le staccionate di legno tra i campi vicini (sul bordo d'erba a nord e a ovest dell'appezzamento)
                    if (Vector3.Distance(new Vector3((cx0 + cx1) * 0.5f, 0f, (cz0 + cz1) * 0.5f), home) < 520f)
                    {
                        if (rng.NextDouble() < 0.55) MessaTerrain.Fence(fv, fn, ft, new Vector3(cx0 + 1.5f, 0f, cz1 - 1.5f), new Vector3(cx1 - 1.5f, 0f, cz1 - 1.5f), rng);
                        if (rng.NextDouble() < 0.4) MessaTerrain.Fence(fv, fn, ft, new Vector3(cx0 + 1.5f, 0f, cz0 + 1.5f), new Vector3(cx0 + 1.5f, 0f, cz1 - 1.5f), rng);
                    }
                    if (rng.NextDouble() < 0.15) continue;                              // ogni tanto resta prato
                    int strips = 1 + rng.Next(3);
                    bool alongX = rng.NextDouble() < 0.5;
                    for (int k = 0; k < strips; k++)
                    {
                        float a0 = alongX ? cx0 : cz0, a1 = alongX ? cx1 : cz1;
                        float s0 = Mathf.Lerp(a0, a1, k / (float)strips) + Edge, s1 = Mathf.Lerp(a0, a1, (k + 1) / (float)strips) - Edge;
                        float o0 = (alongX ? cz0 : cx0) + Edge, o1 = (alongX ? cz1 : cx1) - Edge;
                        if (s1 - s0 < 4f || o1 - o0 < 4f) continue;
                        Vector3 center = alongX ? new Vector3((s0 + s1) * 0.5f, 0.02f, (o0 + o1) * 0.5f) : new Vector3((o0 + o1) * 0.5f, 0.02f, (s0 + s1) * 0.5f);
                        Vector3 size = alongX ? new Vector3(s1 - s0, 0.04f, o1 - o0) : new Vector3(o1 - o0, 0.04f, s1 - s0);
                        Material crop = crops[rng.Next(crops.Length)];
                        var f = new GameObject("Campo");
                        f.transform.SetParent(g, false);
                        f.AddComponent<MeshFilter>().sharedMesh = MessaTerrain.Drape(center.x - size.x * 0.5f, center.z - size.z * 0.5f, center.x + size.x * 0.5f, center.z + size.z * 0.5f, 10f, 0.04f);
                        var fr = f.AddComponent<MeshRenderer>();
                        fr.sharedMaterial = crop;
                        fr.shadowCastingMode = ShadowCastingMode.Off;
                        var rect = new Vector4(center.x - size.x * 0.5f, center.z - size.z * 0.5f, center.x + size.x * 0.5f, center.z + size.z * 0.5f);
                        allFields.Add(rect);
                        // le spighe e l'erba alta, solo sui campi vicini (lontano basta il colore)
                        if (Vector3.Distance(center, home) < 280f)
                        {
                            if (crop == wheat) wheatRects.Add(rect);
                            else if (crop == greenField) meadowRects.Add(rect);
                        }
                    }
                }

            MessaTerrain.MeshObject(g, "Staccionate tra i campi", fv, fn, ft, EditorAssetUtil.Mat("Messa Staccionata dei campi", new Color(0.45f, 0.37f, 0.28f), 0.08f));

            // il grano: ciuffi alti e dorati con la spiga più chiara; l'erba alta nei campi verdi; l'erba sul prato attorno alla chiesa
            Material windCrop = EditorAssetUtil.WindMat("Grano al vento", Color.white, 0.08f, 0f, 1.2f, true);
            Material windGrass = EditorAssetUtil.WindMat("Erba al vento", Color.white, 0.06f, 0f, 1f, true);
            var wheatField = new GameObject("Grano (spighe)").AddComponent<CropField>();
            wheatField.transform.SetParent(g, false);
            wheatField.material = windCrop;
            wheatField.rects = wheatRects.ToArray();
            wheatField.density = 1.3f;
            wheatField.tuftWidth = 0.4f;
            wheatField.heightRange = new Vector2(0.75f, 1.05f);
            wheatField.seed = 11;
            var meadow = new GameObject("Erba alta dei campi verdi").AddComponent<CropField>();
            meadow.transform.SetParent(g, false);
            meadow.material = windCrop;
            meadow.rects = meadowRects.ToArray();
            meadow.density = 0.8f;
            meadow.tuftWidth = 0.34f;
            meadow.heightRange = new Vector2(0.35f, 0.6f);
            meadow.bottomColor = new Color32(52, 78, 34, 255);
            meadow.topColors = new[] { new Color32(96, 140, 58, 255), new Color32(110, 152, 64, 255), new Color32(84, 126, 50, 255) };
            meadow.seed = 23;
            // l'erba su tutto il prato, a livelli di dettaglio attorno alla camera (fitta vicino, rada più in là)
            var lawn = new GameObject("Erba del prato (a blocchi attorno alla camera)").AddComponent<GrassStreamer>();
            lawn.transform.SetParent(g, false);
            lawn.material = windGrass;
            lawn.excluded = allFields.ToArray();
        }

        /// <summary>Pali della luce di legno lungo la strada, piantati un po' storti, con i fili; quelli vicino al posteggio ronzano.</summary>
        static void Poles(Transform g, out List<Transform> buzzing)
        {
            buzzing = new List<Transform>();
            var tops = new List<Vector3[]>();
            GameObject prefab = MessaProps.Get("Messa Palo della luce");
            for (float z = -630f; z <= 630f; z += 45f)
            {
                Vector3 b = new Vector3(5.2f, 0f, z + R(-2f, 2f));
                var t = HouseKit.Place(prefab, g, b, 0f).transform;
                t.name = "Palo";
                t.rotation = Quaternion.Euler(R(-6f, 6f), 90f + R(-8f, 8f), R(-7f, 7f)); // storto; la traversa di traverso alla strada
                var anchors = new Vector3[MessaProps.PoleWireAnchors.Length];
                for (int k = 0; k < anchors.Length; k++) anchors[k] = t.TransformPoint(MessaProps.PoleWireAnchors[k]);
                tops.Add(anchors);
                if (Mathf.Abs(z) < 60f) buzzing.Add(t);
            }
            for (int i = 1; i < tops.Count; i++)
                for (int k = 0; k < tops[i].Length; k++)
                {
                    Vector3 a = tops[i - 1][k], c = tops[i][k];
                    var w = Box("Filo", g, (a + c) * 0.5f + Vector3.down * 0.6f, new Vector3(0.03f, 0.03f, Vector3.Distance(a, c)), wire);
                    w.transform.rotation = Quaternion.LookRotation(c - a);
                    NoCollider(w);
                    w.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
        }

        /// <summary>Le montagne: una catena a U attorno alla valle (aperta a ovest), con i boschi, la roccia e la neve; la strada passa dai passi.</summary>
        static void Mountains(Transform g)
        {
            Material forest = EditorAssetUtil.Mat("Messa Bosco di montagna", new Color(0.24f, 0.33f, 0.2f), 0.05f);
            MessaTerrain.Mountains(g, forest, mountain, snowCap);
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
                var r = Box("Tetto atrio", g, new Vector3((VestX0 - 0.6f + vx1 - 0.5f) * 0.5f, 12f, s * VestHalfZ * 0.5f), new Vector3(vx1 - VestX0 + 0.1f, 0.4f, VestHalfZ * 1.25f), roof);
                r.transform.rotation = Quaternion.Euler(s * 26f, 0f, 0f);
            }
            Box("Gradino della porta", g, new Vector3(VestX0 - 0.6f, 0.08f, 0f), new Vector3(1.2f, 0.16f, 5f), marble);
            foreach (int s in new[] { -1, 1 })
                SetSurface(Box("Pavimento atrio (angolo)", g, new Vector3(49.65f, 0.02f, s * 5.3f), new Vector3(1.5f, 0.04f, 5.4f), marble), Horror.Audio.Surface.Concrete);
            Facade(g);
            BellTower(g, new Vector3(VestX0 + 3f, 0f, 0f));
            // le acquasantiere nell'atrio, contro i muri
            foreach (int s in new[] { -1, 1 })
                HouseKit.Place(MessaProps.Get("Messa Acquasantiera"), g, new Vector3(46f, 0.04f, s * 7.3f), 0f);

            // --- l'aula: muro a poligono (raggio 31, da nord a sud passando per ovest) con le vetrate verde acqua
            for (float a = 90f; a < 270f; a += 7.5f)
            {
                float mid = a + 3.75f;
                if (Mathf.Abs(Mathf.DeltaAngle(mid, 180f)) < 5f) { DoorSegment(g, mid); continue; } // il passaggio dall'atrio
                Vector3 p = Polar(RWall, mid);
                float chord = 2f * RWall * Mathf.Sin(3.75f * Mathf.Deg2Rad) + 0.35f;
                Quaternion rot = Quaternion.Euler(0f, Yaw(mid), 0f);
                if (Mathf.Abs(Mathf.DeltaAngle(mid, 180f)) < 12f)
                {
                    // accanto al passaggio: dietro c'è l'atrio, quindi muro pieno (le vetrate si vedevano dall'atrio)
                    Box("Muro aula (accanto all'atrio)", g, p + Vector3.up * ((StageY - 0.5f + 16.2f) * 0.5f), new Vector3(chord, 16.2f - StageY + 0.5f, 0.7f), stone)
                        .transform.rotation = rot;
                    var pil = Box("Pilastro", g, Polar(RWall - 0.1f, a) + Vector3.up * 9.1f, new Vector3(0.6f, 9.4f, 0.8f), stone);
                    pil.transform.rotation = Quaternion.Euler(0f, Yaw(a), 0f);
                    continue;
                }
                var low = Box("Muro aula", g, p + Vector3.up * (StageY + (4.2f - StageY) * 0.5f - 0.5f), new Vector3(chord, 4.2f - StageY + 1f, 0.7f), stone);
                low.transform.rotation = rot;
                var high = Box("Muro aula (sopra le vetrate)", g, p + Vector3.up * 15f, new Vector3(chord, 2.4f, 0.7f), stone);
                high.transform.rotation = rot;
                var win = Box("Vetrata", g, p + Vector3.up * 9.1f, new Vector3(chord - 0.5f, 9.4f, 0.12f), glass);
                win.transform.rotation = rot;
                NoCollider(win);
                win.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                // il piombo delle vetrate: tre traverse e un montante
                foreach (float hy in new[] { 6.6f, 9.1f, 11.6f })
                {
                    var bar = Box("Piombo della vetrata", g, p + Vector3.up * hy, new Vector3(chord - 0.5f, 0.08f, 0.18f), lead);
                    bar.transform.rotation = rot;
                    NoCollider(bar);
                }
                var vbar = Box("Piombo della vetrata", g, p + Vector3.up * 9.1f, new Vector3(0.08f, 9.4f, 0.18f), lead);
                vbar.transform.rotation = rot;
                NoCollider(vbar);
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
            // il soffitto di legno scuro e, sopra, il tetto a gradoni (un semicerchio per gradone, che si stringe salendo)
            Disc(g, "Soffitto aula", RWall + 0.6f, 16.2f, 0.6f, 6.95f, darkWood);
            for (int j = 0; j < 12; j++)
            {
                float rr = RWall + 1.2f - j * 2.7f;
                if (rr < 1f) break;
                Disc(g, "Tetto aula", rr, 16.8f + j * 0.75f, 0.75f, Mathf.Max(0.3f, 7.8f - j * 0.68f), roof);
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
                var earth = Box("Terra attorno all'aula", g, Polar((RIn + ROut) * 0.5f, mid) + Vector3.down * 2f,
                                new Vector3(2f * ROut * Mathf.Sin(3f * Mathf.Deg2Rad) + 0.3f, 4f, ROut - RIn), grass);
                earth.transform.rotation = rot;
                SetSurface(earth, Horror.Audio.Surface.Grass);
            }

            // --- il palco del pastore (in fondo alla conca), il pulpito, l'organo, le candele
            SetSurface(Box("Palco (marmo)", g, new Vector3(C.x, StageY - 1.25f, 0f), new Vector3(14f, 2.5f, 2f * RWall), marble), Horror.Audio.Surface.Concrete);
            Box("Pedana del pulpito", g, new Vector3(C.x - 2.2f, StageY + 0.25f, 0f), new Vector3(3.2f, 0.5f, 4f), marble);
            HouseKit.Place(MessaProps.Get("Messa Pulpito"), g, new Vector3(C.x - 3.3f, StageY + 0.5f, 0f), -90f);
            HouseKit.Place(MessaProps.Get("Messa Altare"), g, new Vector3(C.x + 1.8f, StageY, 0f), -90f);
            HouseKit.Place(MessaProps.Get("Messa Croce grande"), g, new Vector3(C.x + 5.8f, StageY + 13.7f, 0f), -90f);
            HouseKit.Place(MessaProps.Get("Messa Console organo"), g, new Vector3(C.x + 3.4f, StageY, -7.5f), -90f);
            foreach (float a in new[] { 145f, 180f, 215f })
            {
                Vector3 lp = Polar(16f, a) + Vector3.up * 10.5f;
                HouseKit.Place(MessaProps.Get("Messa Lampadario"), g, lp, 0f);
                NoCollider(Box("Catena del lampadario", g, lp + Vector3.up * 2.85f, new Vector3(0.04f, 5.7f, 0.04f), wire));
                var cl = new GameObject("Luce del lampadario").AddComponent<Light>();
                cl.transform.SetParent(g, false);
                cl.transform.position = lp + Vector3.down * 0.5f;
                cl.type = LightType.Point; cl.color = new Color(1f, 0.8f, 0.55f); cl.intensity = 1.2f; cl.range = 12f; cl.shadows = LightShadows.None;
                cl.gameObject.AddComponent<LightFlicker>().amount = 0.07f;
            }
            pulpit = Marker("Pulpito (il pastore)", g, new Vector3(C.x - 2.6f, StageY + 0.5f, 0f));
            for (int i = -7; i <= 7; i++)
            {
                float h = 6f + (7 - Mathf.Abs(i)) * 0.9f;
                Box("Canna d'organo", g, new Vector3(C.x + 5.5f, StageY + h * 0.5f + 1f, i * 0.75f), new Vector3(0.45f, h, 0.45f), organPipe);
                NoCollider(Box("Bocca della canna", g, new Vector3(C.x + 5.27f, StageY + 1.9f, i * 0.75f), new Vector3(0.04f, 0.3f, 0.26f), wire));
            }
            Box("Base dell'organo", g, new Vector3(C.x + 5.2f, StageY + 0.5f, 0f), new Vector3(1.2f, 1f, 12f), darkWood);
            organPoint = Marker("Organo (musica)", g, new Vector3(C.x + 4.5f, StageY + 4f, 0f));
            crowd = Marker("Fedeli (risate e applausi)", g, new Vector3(C.x - 12f, StageY + 2f, 0f));
            foreach (float z in new[] { -4f, -2.5f, 2.5f, 4f })
                HouseKit.Place(MessaProps.Get("Messa Candelabro"), g, new Vector3(C.x - 1f, StageY, z), 0f);
            var warm = new GameObject("Luce delle candele").AddComponent<Light>();
            warm.transform.SetParent(g, false);
            warm.transform.position = new Vector3(C.x - 2f, StageY + 2.5f, 0f);
            warm.type = LightType.Point; warm.color = new Color(1f, 0.75f, 0.45f); warm.intensity = 2.2f; warm.range = 14f;
            warm.gameObject.AddComponent<LightFlicker>();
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
                        SetSurface(tier, Horror.Audio.Surface.Wood);
                        var top = Box("Pavimento gradone", g, Polar(rMid, mid) + Vector3.up * (yTop - 0.01f), new Vector3(chordOut, 0.06f, Band), wood);
                        top.transform.rotation = rot;
                        SetSurface(top, Horror.Audio.Surface.Wood);
                        NoCollider(top);
                        float chordPew = 2f * rPew * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad) - 0.04f;
                        var seat = Box("Panca", g, Polar(rPew, mid) + Vector3.up * (yTop + 0.225f), new Vector3(chordPew, 0.45f, 0.45f), wood);
                        seat.transform.rotation = rot;
                        var back = Box("Schienale", g, Polar(rPew + 0.26f, mid) + Vector3.up * (yTop + 0.75f), new Vector3(chordPew, 0.55f, 0.08f), darkWood);
                        back.transform.rotation = rot;
                        var rail = Box("Corrimano dello schienale", g, Polar(rPew + 0.26f, mid) + Vector3.up * (yTop + 1.05f), new Vector3(chordPew, 0.07f, 0.14f), darkWood);
                        rail.transform.rotation = rot;
                        NoCollider(rail);
                    }
                    // i fianchi della panca, ai due capi (verso i corridoi)
                    foreach (float ea in new[] { a0 + 0.06f / rPew * Mathf.Rad2Deg, a1 - 0.06f / rPew * Mathf.Rad2Deg })
                    {
                        var end = Box("Fianco della panca", g, Polar(rPew + 0.05f, ea) + Vector3.up * (yTop + 0.5f), new Vector3(0.07f, 1f, 0.62f), darkWood);
                        end.transform.rotation = Quaternion.Euler(0f, Yaw(ea), 0f);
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
                    var ramp = Box("Corridoio in discesa", g, Polar(rMid, a) + Vector3.up * ((y0 + y1) * 0.5f - 0.17f), new Vector3(AisleHalfW * 2f + 0.1f, 0.4f, len + 0.05f), marble);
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

        /// <summary>
        /// La facciata: zoccolo e cornice di marmo, il timpano a gradoni sotto il tetto dell'atrio, il portale (stipiti e
        /// arco a gradoni di marmo, la lunetta azzurra con la croce d'oro), il rosone.
        /// </summary>
        static void Facade(Transform g)
        {
            float fx = VestX0 - 0.42f; // davanti al muro della facciata (che sporge fino a x 35,7)
            foreach (int s in new[] { -1, 1 })
                Box("Zoccolo della facciata", g, new Vector3(VestX0 - 0.25f, 0.3f, s * 5.25f), new Vector3(0.8f, 0.6f, 6.3f), marble);
            Box("Cornice della facciata", g, new Vector3(VestX0 - 0.15f, 10.1f, 0f), new Vector3(0.9f, 0.35f, VestHalfZ * 2f + 0.9f), marble);
            // il tetto dell'atrio scende di 0,488 m per metro dal colmo (14,1): ogni gradone del timpano resta sotto
            for (int k = 0; k < 12; k++)
            {
                float y0 = 10.3f + k * 0.35f, hw = (14.1f - (y0 + 0.35f)) / 0.488f;
                if (hw < 0.2f) break;
                Box("Timpano", g, new Vector3(VestX0, y0 + 0.175f, 0f), new Vector3(0.6f, 0.36f, hw * 2f), stone);
            }
            foreach (int s in new[] { -1, 1 })
                Box("Stipite del portale", g, new Vector3(fx, 1.8f, s * 2.4f), new Vector3(0.3f, 3.6f, 0.5f), marble);
            float[] outerW = { 5.4f, 5f, 4.4f, 3.6f, 2.4f }, innerW = { 4.2f, 3.6f, 2.8f, 1.6f, 0f };
            for (int k = 0; k < outerW.Length; k++)
            {
                float y = 3.6f + k * 0.4f, side = (outerW[k] - innerW[k]) * 0.5f;
                foreach (int s in new[] { -1, 1 })
                    Box("Arco del portale", g, new Vector3(fx, y, s * (innerW[k] * 0.5f + side * 0.5f)), new Vector3(0.3f, 0.4f, side), marble);
                if (innerW[k] > 0f) NoCollider(Box("Lunetta", g, new Vector3(VestX0 - 0.31f, y, 0f), new Vector3(0.02f, 0.4f, innerW[k]), lunette));
            }
            NoCollider(Box("Croce della lunetta", g, new Vector3(VestX0 - 0.33f, 4.35f, 0f), new Vector3(0.03f, 0.75f, 0.12f), goldM));
            NoCollider(Box("Croce della lunetta", g, new Vector3(VestX0 - 0.33f, 4.5f, 0f), new Vector3(0.03f, 0.12f, 0.45f), goldM));
            HouseKit.Place(MessaProps.Get("Messa Rosone"), g, new Vector3(VestX0 - 0.36f, 7.3f, 0f), -90f);
        }

        /// <summary>
        /// Il campanile sull'atrio: fusto di pietra con l'orologio verso la strada, la cella campanaria aperta (quattro
        /// pilastri) con la campana appesa alla trave, la guglia a gradoni e la croce d'oro in cima.
        /// </summary>
        static void BellTower(Transform g, Vector3 tw)
        {
            Box("Campanile", g, tw + Vector3.up * 13.5f, new Vector3(4.5f, 11f, 4.5f), stone);          // da 8 a 19 m
            Box("Cornice del campanile", g, tw + Vector3.up * 19.15f, new Vector3(5f, 0.3f, 5f), marble);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Box("Pilastro della cella", g, tw + new Vector3(sx * 1.8f, 21.3f, sz * 1.8f), new Vector3(0.9f, 4f, 0.9f), stone);
            Box("Cornice della cella", g, tw + Vector3.up * 23.45f, new Vector3(5f, 0.3f, 5f), marble);
            Box("Trave della campana", g, tw + Vector3.up * 22.9f, new Vector3(0.25f, 0.25f, 4.2f), darkWood);
            HouseKit.Place(MessaProps.Get("Messa Campana"), g, tw + Vector3.up * 21.65f, 90f);
            for (int k = 0; k < 7; k++)
                Box("Guglia", g, tw + Vector3.up * (23.85f + k * 0.5f), new Vector3(4.6f - k * 0.62f, 0.5f, 4.6f - k * 0.62f), roof);
            Box("Croce del campanile", g, tw + Vector3.up * 27.85f, new Vector3(0.14f, 1.6f, 0.14f), goldM);
            Box("Croce del campanile", g, tw + Vector3.up * 28.15f, new Vector3(0.14f, 0.14f, 0.9f), goldM);
            // l'orologio (verso la strada, a ovest): quadrante, lancette alle dieci, il centro
            Vector3 clock = tw + new Vector3(-2.28f, 16.6f, 0f);
            NoCollider(Box("Quadrante", g, clock, new Vector3(0.06f, 1.7f, 1.7f), marble));
            NoCollider(Box("Cornice del quadrante", g, clock + Vector3.right * 0.01f, new Vector3(0.05f, 1.9f, 1.9f), darkWood));
            NoCollider(Box("Lancetta dei minuti", g, clock + new Vector3(-0.05f, 0.3f, 0f), new Vector3(0.03f, 0.6f, 0.07f), wire));
            var hour = Box("Lancetta delle ore", g, clock + new Vector3(-0.06f, 0.2f * 0.5f, 0.2f * 0.866f), new Vector3(0.03f, 0.4f, 0.09f), wire);
            hour.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            NoCollider(hour);
        }

        /// <summary>
        /// Una lastra a semicerchio (verso ovest, raggio r, spicchi di 7,5°) più un rettangolo verso est largo 'east':
        /// il soffitto e i gradoni del tetto dell'aula. Senza collisioni.
        /// </summary>
        static void Disc(Transform g, string name, float r, float y0, float h, float east, Material m)
        {
            float chord = 2f * r * Mathf.Sin(3.75f * Mathf.Deg2Rad) + 0.1f;
            for (float a = 90f; a < 270f; a += 7.5f)
            {
                float mid = a + 3.75f;
                var b = Box(name, g, Polar(r * 0.5f, mid) + Vector3.up * (y0 + h * 0.5f), new Vector3(chord, h, r), m);
                b.transform.rotation = Quaternion.Euler(0f, Yaw(mid), 0f);
                NoCollider(b);
            }
            NoCollider(Box(name, g, new Vector3(C.x + east * 0.5f, y0 + h * 0.5f, 0f), new Vector3(east, h, 2f * r), m));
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
            Material plaster = HouseKit.MT("Messa Intonaco ufficio", "#c7bda3", ProceduralTextures.Kind.Plaster, 1.5f, 0.1f, 0.08f);
            SetSurface(Box("Pavimento ufficio", o, new Vector3((x0 + x1) * 0.5f, y0 - 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 1f, z1 - z0), darkWood), Horror.Audio.Surface.Wood);
            Box("Muro est ufficio", o, new Vector3(x1 + 0.25f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.5f, y1 - y0, z1 - z0 + 0.5f), plaster);
            Box("Muro sud ufficio", o, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z0 - 0.25f), new Vector3(x1 - x0, y1 - y0, 0.5f), plaster);
            Box("Muro nord ufficio", o, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z1 + 0.25f), new Vector3(x1 - x0, y1 - y0, 0.5f), plaster);
            Box("Soffitto ufficio", o, new Vector3((x0 + x1) * 0.5f, y1 - 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), plaster);
            // arredamento (i mobili voxel di Guys Night): scrivania col telefono, sedia, librerie, scaffale, pianta, orologio, quadro, crocifisso
            HouseKit.Place(VoxelFurniture.Get("Scrivania"), o, new Vector3(x1 - 2.5f, y0, 23f), 90f);
            HouseKit.Place(VoxelFurniture.Get("Telefono"), o, new Vector3(x1 - 2.65f, y0 + 0.8f, 23.5f), 90f);
            HouseKit.Place(VoxelFurniture.Get("Sedia"), o, new Vector3(x1 - 1.4f, y0, 23f), -90f);
            HouseKit.Place(VoxelFurniture.Get("Libreria"), o, new Vector3(x0 + 3f, y0, z1 - 0.16f), 180f);
            HouseKit.Place(VoxelFurniture.Get("Libreria"), o, new Vector3(x0 + 4.1f, y0, z1 - 0.16f), 180f);
            HouseKit.Place(VoxelFurniture.Get("Scaffale"), o, new Vector3(x1 - 0.22f, y0, 18.4f), -90f);
            HouseKit.Place(VoxelFurniture.Get("Pianta"), o, new Vector3(x0 + 0.6f, y0, z0 + 0.6f), 0f);
            HouseKit.Place(VoxelFurniture.Get("Orologio"), o, new Vector3(x1 - 0.01f, y0 + 2.1f, 23f), -90f);
            HouseKit.Place(VoxelFurniture.Get("Quadro B"), o, new Vector3((x0 + x1) * 0.5f, y0 + 1.5f, z0 + 0.01f), 0f);
            Box("Crocifisso", o, new Vector3(x1 - 0.04f, y0 + 1.85f, 25.6f), new Vector3(0.05f, 0.5f, 0.07f), darkWood);
            Box("Crocifisso", o, new Vector3(x1 - 0.04f, y0 + 1.95f, 25.6f), new Vector3(0.05f, 0.07f, 0.3f), darkWood);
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
            Material sand = EditorAssetUtil.Mat("Messa Sabbia", new Color(0.86f, 0.78f, 0.58f), 0.05f);
            // staccionata bianca a punta (con un cancello aperto verso la chiesa)
            GameObject picket = MessaProps.Get("Messa Staccionata");
            void Side(Vector3 a, Vector3 b, float gapAt = -1f)
            {
                float len = Vector3.Distance(a, b);
                Vector3 dirV = (b - a).normalized;
                int spans = Mathf.Max(1, Mathf.RoundToInt(len / 2.5f));
                float step = len / spans;                       // campate uguali: l'ultimo paletto cade nell'angolo
                int gate = gapAt >= 0f ? Mathf.Clamp(Mathf.FloorToInt(gapAt / step), 0, spans - 1) : -1;
                for (int k = 0; k <= spans; k++)
                    Box("Paletto", g, a + dirV * (k * step) + Vector3.up * 0.65f, new Vector3(0.14f, 1.3f, 0.14f), fence);
                float yaw = Mathf.Atan2(-dirV.z, dirV.x) * Mathf.Rad2Deg; // l'asse X del pezzo di staccionata lungo il lato
                for (int k = 0; k < spans; k++)
                {
                    if (k == gate) continue; // il cancello: una campata aperta tra due paletti
                    var seg = HouseKit.Place(picket, g, a + dirV * (k * step), yaw);
                    seg.transform.localScale = new Vector3(step / 2.5f, 1f, 1f);
                }
            }
            Side(new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), 30f);  // cancello a ovest, verso il retro della chiesa
            Side(new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1));
            Side(new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0));
            Side(new Vector3(x1, 0f, z0), new Vector3(x0, 0f, z0));
            // panchine
            foreach (var (p, yaw) in new[] { (new Vector3(103f, 0f, -20f), 90f), (new Vector3(103f, 0f, -12f), 90f), (new Vector3(118f, 0f, 6f), 180f) })
                HouseKit.Place(MessaProps.Get("Messa Panchina"), g, p, yaw);
            HouseKit.Place(VoxelFurniture.Get("Bidone"), g, new Vector3(103.2f, 0f, -16f), 90f);
            // un albero grande e uno più piccolo
            HouseKit.Place(VoxelFurniture.Get("Albero"), g, new Vector3(112f, 0f, -8f), 30f).transform.localScale = Vector3.one * 1.6f;
            HouseKit.Place(VoxelFurniture.Get("Albero"), g, new Vector3(125f, 0f, 4f), 75f).transform.localScale = Vector3.one * 1.2f;
            // altalena e scivolo
            HouseKit.Place(MessaProps.Get("Messa Altalena"), g, new Vector3(122f, 0f, -22f), 0f);
            HouseKit.Place(MessaProps.Get("Messa Scivolo"), g, new Vector3(106f, 0f, 3f), 180f);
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
            // velluto rosso: sei toni (le pieghe), oro per la frangia, la fascia, la croce ricamata e il bastone
            var shades = new Material[6];
            for (int i = 0; i < shades.Length; i++)
            {
                float k = 0.8f + 0.2f * Mathf.Cos(i / (float)shades.Length * Mathf.PI * 2f);
                shades[i] = EditorAssetUtil.Mat("Messa Tenda velluto " + i, new Color(0.6f * k, 0.12f * k, 0.15f * k), 0.35f);
            }
            Material valance = EditorAssetUtil.Mat("Messa Tenda mantovana", new Color(0.45f, 0.08f, 0.11f), 0.3f);
            Curtain(g, "Tenda della facciata", new Vector3(VestX0 + 0.05f, 3.4f, 0f), 4.2f, 3.4f, shades, valance);
            Curtain(g, "Tenda tra l'atrio e l'aula", new Vector3(C.x - RWall - 0.35f, 4.8f, 0f), 8.4f, 4.8f, shades, valance);
        }

        /// <summary>
        /// Una tenda a strisce da 10 cm, ognuna una catena di giunti (CurtainDoor). Le pieghe: ogni striscia è un po'
        /// avanti o indietro e di un tono diverso (un'onda ogni 60 cm); in basso la frangia d'oro, in alto una fascia
        /// d'oro, al centro una croce ricamata; sopra, la mantovana con il bordo d'oro e il bastone.
        /// </summary>
        static void Curtain(Transform g, string name, Vector3 top, float width, float height, Material[] shades, Material valance)
        {
            var root = new GameObject(name);
            root.transform.SetParent(g, false);
            root.transform.SetPositionAndRotation(top, Quaternion.Euler(0f, 90f, 0f)); // la tenda si stende lungo Z del mondo
            int n = Mathf.Max(2, Mathf.RoundToInt(width / 0.1f));   // strisce strettissime (10 cm)
            const int Segments = 48;                                 // giunti per striscia (7-10 cm l'uno): si piega in modo continuo
            float w = width / n, seg = height / Segments;
            float mid = (n - 1) * 0.5f;
            int crossTop = Mathf.RoundToInt(Segments * 0.22f), crossBottom = Mathf.RoundToInt(Segments * 0.62f), crossArm = Mathf.RoundToInt(Segments * 0.34f);
            var strips = new List<Transform>();
            for (int i = 0; i < n; i++)
            {
                var first = new GameObject("Striscia").transform;
                first.SetParent(root.transform, false);
                first.localPosition = new Vector3(-width * 0.5f + (i + 0.5f) * w, 0f, 0f);
                float pleat = Mathf.Sin(i / (float)shades.Length * Mathf.PI * 2f) * 0.035f;
                Material cloth = shades[i % shades.Length];
                Transform joint = first;
                for (int k = 0; k < Segments; k++)
                {
                    bool fringe = k == Segments - 1;
                    bool band = k >= 1 && k <= Segments / 24;
                    bool cross = (Mathf.Abs(i - mid) < 1.1f && k >= crossTop && k <= crossBottom)
                                 || (Mathf.Abs(i - mid) < 4.6f && k >= crossArm && k < crossArm + Segments / 12);
                    var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    piece.name = "Tessuto";
                    Object.DestroyImmediate(piece.GetComponent<Collider>());
                    piece.transform.SetParent(joint, false);
                    piece.transform.localPosition = new Vector3(0f, -seg * 0.5f, pleat);
                    // la frangia: più stretta e un filo più lunga
                    piece.transform.localScale = fringe ? new Vector3(w * 0.8f, seg + 0.05f, 0.025f) : new Vector3(w + 0.008f, seg + 0.012f, 0.03f);
                    if (fringe) piece.transform.localPosition += Vector3.down * 0.025f;
                    var mr = piece.GetComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // migliaia di pezzi: niente ombre
                    mr.sharedMaterial = fringe || band || cross ? goldM : cloth;
                    if (k == Segments - 1) break;
                    var next = new GameObject("Giunto").transform;
                    next.SetParent(joint, false);
                    next.localPosition = new Vector3(0f, -seg, 0f);
                    joint = next;
                }
                strips.Add(first);
            }
            // la mantovana (copre gli attacchi delle strisce), il suo bordo d'oro, il bastone con i pomelli
            Part(root.transform, "Mantovana", new Vector3(0f, -0.1f, 0f), new Vector3(width + 0.3f, 0.32f, 0.16f), valance);
            Part(root.transform, "Bordo della mantovana", new Vector3(0f, -0.27f, 0f), new Vector3(width + 0.32f, 0.04f, 0.18f), goldM);
            Part(root.transform, "Bastone", new Vector3(0f, 0.1f, 0.09f), new Vector3(width + 0.5f, 0.06f, 0.06f), goldM);
            foreach (int s in new[] { -1, 1 })
                Part(root.transform, "Pomello", new Vector3(s * (width * 0.5f + 0.27f), 0.1f, 0.09f), new Vector3(0.1f, 0.1f, 0.1f), goldM);
            var c = root.AddComponent<CurtainDoor>();
            c.strips = strips.ToArray();
            c.height = height;
        }

        // ------------------------------------------------------------------ macchine, sassi, uccelli

        static void Cars(Transform g, out Transform carDoor, out Transform momCarSide)
        {
            // le berline anni '70-'80 (CarBuilder): sei colori, quasi tutte pulite, qualcuna polverosa, rare zozze;
            // alcune con la roba sul tetto, a qualcuna manca un faro o i copriruota
            var models = CarBuilder.ParkingCars();
            // la macchina della mamma: bianca, mediamente sporca, niente sul tetto; muso verso la chiesa (sud),
            // il figliolo scende dal lato del passeggero (ovest)
            Car(g, CarBuilder.MomCar(), "Macchina della mamma", new Vector3(30f, 0f, 46f), 180f);
            carDoor = Marker("Portiera del passeggero", g, new Vector3(28.6f, 0f, 46.3f));
            momCarSide = Marker("Lato guida (la mamma aspetta qui)", g, new Vector3(31.6f, 0f, 46.6f));
            int k = 0;
            // quattro file (muso a sud, a nord, a sud, a nord): due corsie larghe 7 m
            foreach (var (z, south) in new[] { (46f, true), (58f, false), (64f, true), (76f, false) })
                for (float x = 25f; x <= 73.5f; x += 3.3f)
                {
                    // il fermaruote davanti a ogni posto (cemento con la striscia gialla)
                    float stopZ = south ? z - 2.75f : z + 2.75f;
                    Box("Fermaruote", g, new Vector3(x, 0.11f, stopZ), new Vector3(1.5f, 0.12f, 0.2f), curb);
                    NoCollider(Box("Striscia del fermaruote", g, new Vector3(x, 0.172f, stopZ), new Vector3(1.2f, 0.005f, 0.2f), lineYellow));
                    if (z == 46f && Mathf.Abs(x - 30f) < 2f) continue; // il posto della mamma
                    if (rng.NextDouble() < 0.15) continue;           // qualche posto libero
                    Car(g, models[(k++ * 7 + rng.Next(3)) % models.Count], "Macchina", new Vector3(x + R(-0.3f, 0.3f), 0f, z + R(-0.4f, 0.4f)), (south ? 180f : 0f) + R(-5f, 5f));
                }
        }

        /// <summary>Una macchina: i modelli hanno il muso verso +X, 'yaw' è dove guarda il muso (0 = nord, +Z).</summary>
        static void Car(Transform g, GameObject prefab, string name, Vector3 at, float yaw)
        {
            var go = HouseKit.Place(prefab, g, at, yaw - 90f);
            go.name = name;
        }

        /// <summary>
        /// Gli alberi (quelli voxel di Guys Night, più grandi): file attorno al posteggio, sul prato a sud della chiesa,
        /// attorno all'oratorio, filari lungo la strada, una cintura attorno a tutto il terreno della chiesa e tanti
        /// boschetti sparsi nella pianura. Lontani da dove si cammina. Quelli lontani non hanno collisioni (non servono).
        /// Cespugli lungo i muri dell'atrio e attorno all'aula.
        /// </summary>
        static void Trees(Transform g)
        {
            GameObject tree = VoxelFurniture.Get("Albero"), bush = VoxelFurniture.Get("Cespuglio");
            // dove non devono stare: strada, posteggio e accesso, marciapiede e sagrato, chiesa, oratorio
            bool Blocked(Vector3 p, float m) =>
                Mathf.Abs(p.x) < 9f + m
                || (p.x > 20f - m && p.x < 78f + m && p.z > 36f - m && p.z < 86f + m)
                || (p.x > 0f - m && p.x < 23f + m && p.z > 48f - m && p.z < 60f + m)
                || (p.x > 14f - m && p.x < 37f + m && p.z > -16f - m && p.z < 42f + m)
                || (new Vector2(p.x - C.x, p.z - C.z).magnitude < 36f + m && p.x > 30f - m)
                || (p.x > 34f - m && p.x < 100f + m && p.z > -33f - m && p.z < 33f + m)
                || (p.x > 96f - m && p.x < 130f + m && p.z > -30f - m && p.z < 12f + m);
            var spots = new List<Vector3>();
            void Try(Vector3 p, float m) { if (!Blocked(p, m)) spots.Add(p); }

            for (float x = 22f; x <= 78f; x += 5.5f) { Try(new Vector3(x + R(-1f, 1f), 0f, 88.5f + R(-0.8f, 0.8f)), 0f); Try(new Vector3(x + R(-1f, 1f), 0f, 95f + R(-1f, 1f)), 0f); }
            for (float z = 40f; z <= 86f; z += 5.5f) Try(new Vector3(80.5f + R(-0.8f, 0.8f), 0f, z), 0f);       // a est del posteggio
            for (float z = 62f; z <= 86f; z += 6f) Try(new Vector3(17.5f + R(-0.6f, 0.6f), 0f, z), 0f);        // a ovest, dopo l'accesso
            for (float z = -420f; z <= 420f; z += 16f)                                                            // filari lungo la strada
                foreach (int side in new[] { -1, 1 })
                    if (R(0f, 1f) < 0.8f) Try(new Vector3(side * R(11f, 13f), 0f, z + R(-3f, 3f)), 0f);
            for (float a = 0f; a < 360f; a += 4.5f)                                                               // la cintura attorno al terreno della chiesa
            {
                float rr = R(105f, 135f) + Mathf.Sin(a * 3f * Mathf.Deg2Rad) * 12f;
                Try(new Vector3(55f + Mathf.Cos(a * Mathf.Deg2Rad) * rr, 0f, 20f + Mathf.Sin(a * Mathf.Deg2Rad) * rr), 0f);
            }
            for (int c = 0; c < 60; c++)                                                                          // boschetti nella pianura
            {
                Vector3 center = new Vector3(R(-750f, 950f), 0f, R(-800f, 800f));
                int n = 5 + rng.Next(12);
                for (int k = 0; k < n; k++)
                {
                    float ang = R(0f, 2f * Mathf.PI), rad = R(0f, 24f);
                    Try(center + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad), 1f);
                }
            }
            spots.AddRange(new[]
            {
                new Vector3(40f, 0f, -38f), new Vector3(47f, 0f, -40f), new Vector3(56f, 0f, -41f), new Vector3(38f, 0f, -46f),
                new Vector3(66f, 0f, -44f), new Vector3(75f, 0f, -47f), new Vector3(30f, 0f, -30f), new Vector3(24f, 0f, -24f),
                new Vector3(133f, 0f, -20f), new Vector3(135f, 0f, -4f), new Vector3(132f, 0f, 12f), new Vector3(124f, 0f, 17f),
                new Vector3(108f, 0f, 17f), new Vector3(102f, 0f, -36f), new Vector3(118f, 0f, -34f), new Vector3(88f, 0f, 40f),
                new Vector3(96f, 0f, 47f), new Vector3(86f, 0f, 58f),
            });
            Vector3 home = new Vector3(50f, 0f, 20f);
            foreach (var p in spots)
            {
                var t = HouseKit.Place(tree, g, new Vector3(p.x, GroundHeight.At(p.x, p.z) - 0.05f, p.z), R(0f, 360f));
                t.transform.localScale = Vector3.one * R(1.1f, 1.8f);
                if (Vector3.Distance(p, home) > 140f)
                    foreach (var col in t.GetComponentsInChildren<Collider>()) col.enabled = false;
            }
            for (float x = 38f; x <= 47f; x += 3f)
                foreach (int s in new[] { -1, 1 })
                    HouseKit.Place(bush, g, new Vector3(x + R(-0.4f, 0.4f), 0f, s * 9.1f), R(0f, 360f));
            for (float a = 100f; a < 262f; a += 14f)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 20f) continue; // l'atrio
                HouseKit.Place(bush, g, Polar(32.6f, a + R(-3f, 3f)), R(0f, 360f));
            }
        }

        static void Stones(Transform g)
        {
            var meshes = new Mesh[MessaTerrain.RockVariants];
            for (int k = 0; k < meshes.Length; k++) meshes[k] = MessaTerrain.Rock(k);
            Material[] mats =
            {
                HouseKit.MT("Messa Sasso grigio", "#8a857c", ProceduralTextures.Kind.Concrete, 0.25f, 0.15f, 0.25f),
                HouseKit.MT("Messa Sasso chiaro", "#a8a296", ProceduralTextures.Kind.Concrete, 0.25f, 0.2f, 0.25f),
                HouseKit.MT("Messa Sasso bruno", "#7a6a58", ProceduralTextures.Kind.Concrete, 0.25f, 0.12f, 0.25f),
            };
            for (int i = 0; i < 230; i++)
            {
                Vector3 p;
                if (i < 80 || i >= 170) p = new Vector3(R(23f, 75f), 0.2f, R(39f, 83f));                       // il posteggio
                else if (i < 95) p = new Vector3(R(4f, 22f), 0.2f, R(50.5f, 57.5f));                // l'accesso al posteggio
                else if (i < 145)                                                                   // lungo il marciapiede, sui bordi e nell'erba accanto
                {
                    float edge = R(0f, 1f) < 0.5f ? R(26.6f, 28.4f) : R(31.6f, 33.4f);
                    p = new Vector3(R(0f, 1f) < 0.25f ? R(28.5f, 31.5f) : edge, 0.2f, R(3f, 38.5f));
                }
                else p = new Vector3(R(25.5f, 36.5f), 0.2f, R(-7.5f, 7.5f));                         // il sagrato
                float s = R(0.09f, 0.2f);
                var go = new GameObject("Sasso");
                go.transform.SetParent(g, false);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)));
                go.transform.localScale = Vector3.one * s;
                Mesh rockMesh = meshes[rng.Next(meshes.Length)];
                go.AddComponent<MeshFilter>().sharedMesh = rockMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mats[rng.Next(mats.Length)];
                var col = go.AddComponent<MeshCollider>();
                col.sharedMesh = rockMesh;
                col.convex = true;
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
            surface.center = new Vector3(47f, -2f, 24f);
            surface.size = new Vector3(114f, 16f, 136f);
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
        internal static void Player(GameObject prefab, Vector3 position, float yaw)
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
            cam.farClipPlane = 7500f;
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

        /// <summary>
        /// Come HouseKit.MT, ma con la texture a 512 pixel e filtrata (trilineare, anisotropa): sul terreno, visto da vicino
        /// e di sbieco, i pixel grossi si notano e "ballano" quando ci si muove.
        /// </summary>
        static Material SmoothMT(string name, string hex, ProceduralTextures.Kind kind, float tile, float smooth, float bigNoise)
        {
            Material m = HouseKit.MT(name, hex, kind, tile, smooth, bigNoise);
            Texture2D tex = ProceduralTextures.GetHiRes(kind, 512);
            m.SetTexture("_DetailMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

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
