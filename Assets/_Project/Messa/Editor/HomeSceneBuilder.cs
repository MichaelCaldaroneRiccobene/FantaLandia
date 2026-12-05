using System.Collections.Generic;
using System.Linq;
using FantaLandia.Characters;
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
using static FantaLandia.Horror.EditorTools.HouseKit;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Capitolo 2 – la casa in mezzo al grano, dagli schizzi. Muri intonacati, parquet, tetto di coppi, i mobili voxel di
    /// Guys Night, porte vere che si aprono, cancello e cancelletto a stecche, alberi, NavMesh, segnaposti della storia.
    ///
    /// Nord (+Z) è l'alto degli schizzi. La casa va da x 0 a 13 e da z 0 (facciata col portone) a 8 (porta sul retro),
    /// due piani. Il cortile recintato va da x -20 a 33 e da z -24 a 22; il cancello è davanti al portone (24 m), da lì una
    /// strada sterrata dritta verso sud in mezzo al grano. Erbetta su tutto il prato, cuccia del cane a ovest vicino al recinto, la macchina davanti a sinistra.
    ///
    /// Piano terra (da ovest a est): bagno (con finestra) e scabuzzino dietro; le scale chiuse dal cancelletto; il
    /// corridoio dall'ingresso alla porta secondaria; il muro divisore, il salotto (divano verso la TV, due finestre a
    /// est) e la cucina con l'isola nell'angolo davanti. Il primo piano c'è ma è vuoto: per ora non ci si sale.
    ///
    /// Menu: FantaLandia Messa > Crea capitolo 2 (la casa).
    /// </summary>
    public static class HomeSceneBuilder
    {
        const string Folder = "Assets/_Project/Messa";
        const string ScenePath = Folder + "/Scenes/Messa_Capitolo2.unity";

        // misure della casa
        const float X0 = 0f, X1 = 13f, Z0 = 0f, Z1 = 8f;
        const float ET = 0.25f, IT = 0.12f;          // muri esterni e interni
        const float F0 = 0.15f;                      // pavimento del piano terra (un gradino sopra il cortile)
        const float StepRise = 0.18f, StepRun = 0.24f;
        const int Steps = 16;
        const float F1 = F0 + Steps * StepRise;      // 3.03: pavimento del primo piano
        const float SlabT = 0.2f;                     // spessore del solaio
        const float F2 = F1 + 2.6f;                  // 5.63: sotto il tetto
        const float BathX = 2.95f;                   // il muro tra bagno/scabuzzino e scale
        const float StairX0 = BathX + IT * 0.5f, StairX1 = 4.3f, StairZ0 = 1.75f;
        const float StairZ1 = StairZ0 + Steps * StepRun; // 5.59
        const float ClosetZ = 5.8f;                  // il muro tra bagno e scabuzzino
        const float DividerX = 7.5f, DividerZ = 3.75f;

        // cortile
        const float YardX0 = -20f, YardX1 = 33f, YardZ0 = -24f, YardZ1 = 22f;
        const float GateX0 = 2.9f, GateX1 = 7.0f;          // il cancello (4.1 m), in asse col portone
        const float DriveX0 = GateX0 - 1f, DriveX1 = GateX1 + 1f; // il vialetto di ghiaia dal cancello (6.1 m)
        // lo spiazzo di ghiaia davanti a casa (circa tre macchine di lunghezza) e la cuccia (vicino al recinto ovest)
        const float ParkX0 = -6.5f, ParkX1 = 7.5f, ParkZ0 = -9.5f, ParkZ1 = -2.2f;
        static readonly Vector3 KennelPos = new Vector3(YardX0 + 1.6f, 0.02f, 3.9f);

        static Material wallOut, wallIn, floorWood, floorTile, ceiling, wood, woodDark, appliance, trim, glassMat, roofMat,
                        grassMat, gravelMat, dirtMat, fieldMat, fenceMat, kennelMat, concrete, dark;
        static readonly List<HorrorDoor> doors = new List<HorrorDoor>();
        static HorrorDoor gateL, gateR, frontDoor, backDoor, stairGate;
        static CrtTv tv;
        static Seat sofaSeat;
        static Transform revolver;
        static Drawer drawer;
        static GameObject jeffCar;

        [MenuItem("FantaLandia Messa/Crea capitolo 2 (la casa)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            doors.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            Materials();

            var world = new GameObject("Mondo").transform;
            ChurchSceneBuilder.Sky();
            // le 11 del mattino d'estate: il sole alto a sud-sud-est (davanti alla casa), luce piena
            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.name = "Sole delle 11";
                RenderSettings.sun.transform.rotation = Quaternion.Euler(58f, -20f, 0f);
                RenderSettings.sun.intensity = 1.55f;
                RenderSettings.sun.color = new Color(1f, 0.97f, 0.92f);
            }
            Mountains(Group("Montagne (a U, davanti alla casa)", world));
            Ground(Group("Grano, cortile e strada", world));
            Fence(Group("Recinto e cancello", world));
            var house = Group("Casa", world);
            Structure(Group("Struttura", house));
            Furniture(Group("Mobili", house));
            Lights(Group("Luci", house));
            Yard(Group("Cortile", world), out Vector3 carSide);
            BuildNavMesh();

            // --- personaggi
            Dictionary<string, GameObject> cast = MessaCast.BuildAll();
            var people = Group("Personaggi", world);
            var mom = Npc(people, cast["marilu"], "Marilù", "marilu", new Vector3((GateX0 + GateX1) * 0.5f, 0.035f, YardZ0 + 1.2f), 180f); // già al cancello
            var dad = Npc(people, cast["giustino"], "Giustino", "giustino", new Vector3(4.95f, 0.035f, -1.6f), 180f);
            var jeff = Npc(people, cast["jeff"], "Jeff", "jeff", new Vector3(6.8f, 0.035f, -28f), 0f);
            Vector3 kidStart = new Vector3(1.4f, 0.06f, -5.2f);                 // il lato del passeggero
            ChurchSceneBuilder.Player(cast["figliolo"], kidStart, 180f);
            Dog dog = BuildDog(people, new Vector3(6.2f, 0.035f, -2.6f));
            Ball ball = BuildBall(world, new Vector3(2.9f, 0.2f, -6.3f));   // per terra, sulla ghiaia vicino al figliolo
            Transform points = Group("Punti della regia", world);

            MessaSky.Clouds(world);
            // le particelle (polvere, fili d'erba, scintille): le stesse del capitolo 1
            var fx = new GameObject("Effetti a particelle").AddComponent<MessaFx>();
            fx.transform.SetParent(world, false);
            fx.softMaterial = ChurchSceneBuilder.ParticleMat("Messa Particella morbida", ChurchSceneBuilder.SoftDot());
            fx.bitMaterial = ChurchSceneBuilder.ParticleMat("Messa Particella quadrata", Texture2D.whiteTexture);
            fx.churchInside = new Bounds(new Vector3(0f, -500f, 0f), Vector3.one);   // qui non c'è la chiesa
            HorrorVisuals.Dust(world, "casa", new Bounds(new Vector3(6.5f, F0 + 1.4f, 4f), new Vector3(12.4f, 2.7f, 7.4f)), 260);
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
                pause.diarySubtitle = "A casa · Capitolo 2";
            }

            Sounds();
            var dir = new GameObject("Regia capitolo 2").AddComponent<HomeDirector>();
            dir.marilu = mom; dir.giustino = dad; dir.jeff = jeff; dir.leone = dog; dir.ball = ball;
            dir.gateLeft = gateL; dir.gateRight = gateR; dir.frontDoor = frontDoor; dir.backDoor = backDoor; dir.stairGate = stairGate;
            dir.tv = tv; dir.sofa = sofaSeat; dir.revolver = revolver; dir.jeffCar = jeffCar; dir.gunDrawer = drawer;
            dir.stairBlocker = PlayerWall(world, "Muro invisibile: le scale (solo per il figliolo)", new Vector3(StairX0, F0, StairZ0 - 0.35f), new Vector3(StairX1, F0 + 2.6f, StairZ0 + 0.3f), true);
            dir.exitBlockers = new[]
            {
                PlayerWall(world, "Muro invisibile: il portone (solo per il figliolo)", new Vector3(4.4f, F0, Z0 - 0.3f), new Vector3(5.5f, F0 + 2.4f, Z0 + 0.12f), false),
                PlayerWall(world, "Muro invisibile: la porta sul retro (solo per il figliolo)", new Vector3(4.55f, F0, Z1 - 0.12f), new Vector3(5.65f, F0 + 2.4f, Z1 + 0.3f), false),
            };
            dir.bloodMaterial = MessaGrime.Blood();
            dir.rainMaterial = ChurchSceneBuilder.ParticleMat("Cap2 Goccia di pioggia", Texture2D.whiteTexture);
            dir.splashMaterial = fx.softMaterial;
            dir.heartbeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Horror/Audio/Gioco/battito.ogg");
            dir.house = new Vector4(X0, Z0, X1, Z1);
            var knock = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Horror/Audio/Gioco/bussare_forte.ogg");
            dir.knockClips = knock != null ? new[] { knock } : new AudioClip[0];
            Transform P(string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(points, false); t.position = at; return t; }
            dir.kidStart = P("Il figliolo scende (passeggero)", kidStart);
            dir.momGate = P("La mamma chiude il cancello", new Vector3((GateX0 + GateX1) * 0.5f, 0f, YardZ0 + 1.2f));
            dir.porch = P("Davanti al portone", new Vector3(4.95f, 0f, -1.6f));
            dir.doorOutside = P("Fuori dal portone (bussa Jeff)", new Vector3(4.95f, 0f, -0.95f));
            dir.hallInside = P("Appena dentro il portone", new Vector3(4.95f, F0, 1.3f));
            dir.jeffInside = P("Jeff sulla porta", new Vector3(4.95f, F0, 0.75f));
            dir.dadTalk = P("Giustino in cucina (parla con Jeff)", new Vector3(8.7f, F0, 1.75f));
            dir.dadAim = P("Giustino punta il revolver", new Vector3(7.0f, F0, 1.7f));
            dir.dadOpen = P("Giustino apre il portone (a sinistra della porta)", new Vector3(5.85f, F0, 0.7f));
            dir.momDoor = P("La mamma davanti alla porta", new Vector3(6.05f, F0, 1.35f));
            dir.upstairsHidden = P("Di sopra, dietro le scale (compaiono qui)", new Vector3(1.6f, F1, 7.1f));
            dir.stairsBottom = P("Davanti al cancelletto delle scale", new Vector3((StairX0 + StairX1) * 0.5f, F0, StairZ0 - 0.7f));
            dir.upstairs = P("In cima alle scale", new Vector3((StairX0 + StairX1) * 0.5f, F1, StairZ1 + 0.6f));
            dir.bedroom = P("La camera dei genitori (di sopra)", new Vector3(11f, F1, 6f));
            dir.drawer = P("Davanti al mobile del revolver", new Vector3(8f, F0, 2.85f));
            dir.jeffStart = P("Jeff scende dalla macchina", new Vector3(6.8f, 0f, -28f));
            dir.upstairsWindow = P("La finestra di sopra (borbottii)", new Vector3(10.6f, F1 + 1.4f, 0.3f));
            P("Cuccia di Leone", KennelPos + new Vector3(0.9f, -0.02f, 0f));
            new GameObject("Impostazioni").AddComponent<SettingsApplier>();
            ChurchSceneBuilder.Footsteps();
            ChurchSceneBuilder.PostProcessing(world);

            System.IO.Directory.CreateDirectory(Folder + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            // subito dopo il capitolo 1 (se c'è), altrimenti in fondo
            int at = list.FindIndex(x => x.path.EndsWith("/Messa_Capitolo1.unity"));
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[FantaLandia Messa] Capitolo 2 creato: " + ScenePath);
        }

        // ------------------------------------------------------------------ materiali (texture "nel mondo")

        static Material Flat(string name, string hex, float smooth = 0.1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return EditorAssetUtil.Mat("Cap2 " + name, c, smooth);
        }

        static Material Tex(string name, string hex, ProceduralTextures.Kind kind, float tile, float smooth = 0.1f, float bigNoise = 0.12f) =>
            HouseKit.MT("Cap2 " + name, hex, kind, tile, smooth, bigNoise);

        static void Materials()
        {
            wallOut = Tex("Intonaco esterno", "#d9cdb4", ProceduralTextures.Kind.Plaster, 2f, 0.05f, 0.18f);
            wallIn = Tex("Intonaco interno", "#e8e1d2", ProceduralTextures.Kind.Plaster, 1.5f, 0.05f, 0.06f);
            floorWood = Tex("Parquet", "#8a6544", ProceduralTextures.Kind.Boards, 1.2f, 0.3f, 0.06f);
            floorTile = Tex("Piastrelle bagno", "#c9d6d6", ProceduralTextures.Kind.Slabs, 0.6f, 0.45f, 0.04f);
            ceiling = Tex("Soffitto", "#f0ece3", ProceduralTextures.Kind.Plaster, 2f, 0.02f, 0.04f);
            wood = Tex("Legno mobili", "#7a5232", ProceduralTextures.Kind.WoodGrain, 1f, 0.3f, 0.05f);
            woodDark = Tex("Legno scuro", "#4a3220", ProceduralTextures.Kind.WoodGrain, 1f, 0.3f, 0.05f);
            appliance = Flat("Smalto bianco", "#e8e6e0", 0.5f);
            trim = Flat("Cornici bianche", "#efebe2", 0.25f);
            glassMat = EditorAssetUtil.Glass("Cap2 Vetro", new Color(0.62f, 0.78f, 0.82f), 0.22f);
            // vetri vecchi, un po' opachi: niente riflesso accecante del sole
            if (glassMat.HasProperty("_Smoothness")) glassMat.SetFloat("_Smoothness", 0.35f);
            if (glassMat.HasProperty("_SpecularHighlights")) { glassMat.SetFloat("_SpecularHighlights", 0f); glassMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
            EditorUtility.SetDirty(glassMat);
            roofMat = Tex("Coppi", "#9a4f36", ProceduralTextures.Kind.Shingles, 1.2f, 0.1f, 0.15f);
            grassMat = Tex("Prato", "#6b8c40", ProceduralTextures.Kind.Grass, 3f, 0.05f, 0.2f);
            gravelMat = Tex("Ghiaia", "#a39b8f", ProceduralTextures.Kind.Gravel, 1.2f, 0.05f, 0.15f);
            dirtMat = Tex("Sterrato", "#8a7356", ProceduralTextures.Kind.Gravel, 2f, 0.03f, 0.2f);
            fieldMat = Tex("Terra del campo", "#9c8450", ProceduralTextures.Kind.Grass, 5f, 0.03f, 0.2f);
            fenceMat = Tex("Recinto", "#8a6f50", ProceduralTextures.Kind.VerticalBoards, 1f, 0.08f, 0.1f);
            kennelMat = Tex("Cuccia", "#a0683a", ProceduralTextures.Kind.Boards, 0.8f, 0.1f, 0.1f);
            concrete = Tex("Cemento", "#a8a49a", ProceduralTextures.Kind.Concrete, 1.5f, 0.1f, 0.15f);
            dark = Flat("Buio", "#1a1512");
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ terreno

        static void Ground(Transform g)
        {
            // la terra sotto il grano, il prato del cortile, la strada sterrata verso sud
            Floor("Terra del campo", g, new Vector3(-4500f, -0.3f, -4500f), new Vector3(4500f, 0f, 4500f), fieldMat, Surface.Grass); // fino alle montagne
            Floor("Prato del cortile", g, new Vector3(YardX0, 0f, YardZ0), new Vector3(YardX1, 0.02f, YardZ1), grassMat, Surface.Grass);
            Floor("Strada sterrata", g, new Vector3(GateX0 - 0.2f, 0f, -220f), new Vector3(GateX1 + 0.2f, 0.03f, YardZ0), dirtMat, Surface.Gravel);

            // il grano tutto intorno (non sulla strada né nel cortile)
            const float E = 110f, gap = 0.6f;
            var rects = new[]
            {
                new Vector4(-E, -E - 60f, YardX0 - gap, E),                       // ovest
                new Vector4(YardX1 + gap, -E - 60f, E, E),                        // est
                new Vector4(YardX0 - gap, YardZ1 + gap, YardX1 + gap, E),         // nord, dietro casa
                new Vector4(YardX0 - gap, -E - 60f, GateX0 - 0.2f - gap, YardZ0 - gap),  // sud, a sinistra della strada
                new Vector4(GateX1 + 0.2f + gap, -E - 60f, YardX1 + gap, YardZ0 - gap),  // sud, a destra della strada
            };
            var wheat = new GameObject("Grano (spighe)").AddComponent<CropField>();
            wheat.transform.SetParent(g, false);
            wheat.material = EditorAssetUtil.WindMat("Grano al vento", Color.white, 0.08f, 0f, 1.2f, true);
            wheat.rects = rects;
            wheat.density = 1.2f;
            wheat.tuftWidth = 0.4f;
            wheat.heightRange = new Vector2(0.85f, 1.15f);
            wheat.seed = 202;

            // l'erbetta a ovest (più alta e fitta del prato)
            // l'erbetta su tutto il prato del cortile, tranne casa, ghiaia e cuccia
            var lawn = new GameObject("Erbetta (tutto il prato)").AddComponent<CropField>();
            lawn.transform.SetParent(g, false);
            lawn.material = wheat.material;
            lawn.rects = Subtract(new Vector4(YardX0 + 0.3f, YardZ0 + 0.3f, YardX1 - 0.3f, YardZ1 - 0.3f),
                new Vector4(X0 - 0.4f, Z0 - 1.1f, X1 + 0.4f, Z1 + 1.0f),                     // la casa con i gradini
                new Vector4(ParkX0 - 0.2f, ParkZ0 - 0.2f, ParkX1 + 0.2f, Z0 - 1.1f),         // lo spiazzo e la ghiaia verso il portone
                new Vector4(DriveX0 - 0.2f, YardZ0, DriveX1 + 0.2f, ParkZ0 - 0.2f),             // il vialetto dal cancello
                new Vector4(KennelPos.x - 0.75f, KennelPos.z - 0.85f, KennelPos.x + 1.2f, KennelPos.z + 0.85f)); // la cuccia e la ciotola
            lawn.groundY = 0.02f;
            lawn.density = 2.2f;
            lawn.tuftWidth = 0.22f;
            lawn.heightRange = new Vector2(0.12f, 0.26f);
            lawn.bottomColor = new Color32(62, 92, 40, 255);
            lawn.topColors = new[] { new Color32(104, 150, 62, 255), new Color32(118, 160, 70, 255), new Color32(92, 136, 56, 255) };
            lawn.seed = 31;
        }

        /// <summary>Il rettangolo 'outer' (x0, z0, x1, z1) meno i buchi, in rettangoli (strisce lungo Z).</summary>
        static Vector4[] Subtract(Vector4 outer, params Vector4[] holes)
        {
            var xs = new List<float> { outer.x, outer.z };
            var zs = new List<float> { outer.y, outer.w };
            foreach (var h in holes)
            {
                xs.Add(Mathf.Clamp(h.x, outer.x, outer.z)); xs.Add(Mathf.Clamp(h.z, outer.x, outer.z));
                zs.Add(Mathf.Clamp(h.y, outer.y, outer.w)); zs.Add(Mathf.Clamp(h.w, outer.y, outer.w));
            }
            xs.Sort(); zs.Sort();
            var result = new List<Vector4>();
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float a = xs[i], b = xs[i + 1];
                if (b - a < 0.05f) continue;
                float run = float.NaN, last = 0f;
                for (int j = 0; j < zs.Count - 1; j++)
                {
                    float c = zs[j], d = zs[j + 1];
                    if (d - c < 0.01f) continue;
                    float cx = (a + b) * 0.5f, cz = (c + d) * 0.5f;
                    bool hole = false;
                    foreach (var h in holes) if (cx > h.x && cx < h.z && cz > h.y && cz < h.w) { hole = true; break; }
                    if (!hole && float.IsNaN(run)) run = c;
                    if (hole && !float.IsNaN(run)) { result.Add(new Vector4(a, run, b, c)); run = float.NaN; }
                    last = d;
                }
                if (!float.IsNaN(run)) result.Add(new Vector4(a, run, b, last));
            }
            return result.ToArray();
        }

        /// <summary>
        /// Le montagne a U del capitolo 1, girate: la curva chiusa davanti alla casa (a sud, a circa 3 km), i due bracci a
        /// est e a ovest; dietro la casa la pianura. Lontane, velate dalla foschia.
        /// </summary>
        static void Mountains(Transform g)
        {
            Material forest = EditorAssetUtil.Mat("Messa Bosco di montagna", new Color(0.24f, 0.33f, 0.2f), 0.05f);
            Material rock = HouseKit.MT("Messa Montagna", "#6b6e78", ProceduralTextures.Kind.StoneBlocks, 40f, 0.05f, 0.3f);
            Material snow = EditorAssetUtil.Mat("Messa Neve sulle cime", new Color(0.92f, 0.94f, 0.97f), 0.3f);
            g.localRotation = Quaternion.Euler(0f, 90f, 0f);   // la curva della U (verso +X nel capitolo 1) va a sud, davanti alla casa
            MessaTerrain.Mountains(g, forest, rock, snow);
        }

        // ------------------------------------------------------------------ recinto e cancello

        static void Fence(Transform g)
        {
            const float h = 1.35f;
            HouseKit.Fence(g, "Recinto davanti (sinistra)", new Vector3(YardX0, 0f, YardZ0), new Vector3(GateX0, 0f, YardZ0), h, fenceMat, fenceMat, false);
            HouseKit.Fence(g, "Recinto davanti (destra)", new Vector3(GateX1, 0f, YardZ0), new Vector3(YardX1, 0f, YardZ0), h, fenceMat, fenceMat, false);
            HouseKit.Fence(g, "Recinto est", new Vector3(YardX1, 0f, YardZ0), new Vector3(YardX1, 0f, YardZ1), h, fenceMat, fenceMat, false);
            HouseKit.Fence(g, "Recinto dietro", new Vector3(YardX0, 0f, YardZ1), new Vector3(YardX1, 0f, YardZ1), h, fenceMat, fenceMat, false);
            HouseKit.Fence(g, "Recinto ovest", new Vector3(YardX0, 0f, YardZ0), new Vector3(YardX0, 0f, YardZ1), h, fenceMat, fenceMat, false);

            // il cancello a due ante (si aprono come porte)
            float leaf = (GateX1 - GateX0) * 0.5f - 0.03f;
            Box("Pilastro del cancello", g, new Vector3(GateX0 - 0.2f, 0f, YardZ0 - 0.2f), new Vector3(GateX0 + 0.05f, 1.65f, YardZ0 + 0.2f), wallOut);
            Box("Pilastro del cancello", g, new Vector3(GateX1 - 0.05f, 0f, YardZ0 - 0.2f), new Vector3(GateX1 + 0.2f, 1.65f, YardZ0 + 0.2f), wallOut);
            Box("Cappello del pilastro", g, new Vector3(GateX0 - 0.24f, 1.65f, YardZ0 - 0.24f), new Vector3(GateX0 + 0.09f, 1.72f, YardZ0 + 0.24f), concrete);
            Box("Cappello del pilastro", g, new Vector3(GateX1 - 0.09f, 1.65f, YardZ0 - 0.24f), new Vector3(GateX1 + 0.24f, 1.72f, YardZ0 + 0.24f), concrete);
            gateL = SlatLeaf(g, "Cancello (anta sinistra)", new Vector3(GateX0 + 0.07f, 0.06f, YardZ0), 0f, leaf - 0.06f, 1.4f, fenceMat);
            gateR = SlatLeaf(g, "Cancello (anta destra)", new Vector3(GateX1 - 0.07f, 0.06f, YardZ0), 180f, leaf - 0.06f, 1.4f, fenceMat);
            gateL.openAngle = 90f; gateR.openAngle = 90f;
            HouseKit.Place(VoxelFurniture.Get("Cassetta posta"), g, new Vector3(GateX1 + 0.7f, 0f, YardZ0 - 0.45f), 180f);
        }

        // ------------------------------------------------------------------ la casa: muri, solai, scale, tetto, porte

        static Opening D(float center, float width) => new Opening(center - width * 0.5f, center + width * 0.5f, F0, F0 + 2.15f, OpeningKind.Door);
        static Opening W(float center, float width, float sill = 0.9f, float top = 2.2f) => new Opening(center - width * 0.5f, center + width * 0.5f, F0 + sill, F0 + top, OpeningKind.Window);
        static Opening W1(float center, float width) => new Opening(center - width * 0.5f, center + width * 0.5f, 0.9f, 2.1f, OpeningKind.Window); // primo piano (muro da F1)

        static void Structure(Transform s)
        {
            float h = F2;                      // i muri esterni salgono da terra fino al tetto
            float zi0 = Z0 + ET, zi1 = Z1 - ET, xi0 = X0 + ET, xi1 = X1 - ET;

            // fondamenta e pavimenti
            Box("Fondamenta", s, new Vector3(X0, -0.3f, Z0), new Vector3(X1, F0 - 0.02f, Z1), concrete);
            // lo zoccolo: solo una fascia di cemento fuori dai muri (non un blocco pieno, che coprirebbe il pavimento)
            // (interrotto alle porte: lì si entra)
            Box("Zoccolo davanti", s, new Vector3(X0 - 0.03f, -0.05f, Z0 - 0.03f), new Vector3(4.95f - 0.45f - 0.09f, 0.45f, Z0 + 0.01f), concrete);
            Box("Zoccolo davanti", s, new Vector3(4.95f + 0.45f + 0.09f, -0.05f, Z0 - 0.03f), new Vector3(X1 + 0.03f, 0.45f, Z0 + 0.01f), concrete);
            Box("Zoccolo dietro", s, new Vector3(X0 - 0.03f, -0.05f, Z1 - 0.01f), new Vector3(5.1f - 0.45f - 0.09f, 0.45f, Z1 + 0.03f), concrete);
            Box("Zoccolo dietro", s, new Vector3(5.1f + 0.45f + 0.09f, -0.05f, Z1 - 0.01f), new Vector3(X1 + 0.03f, 0.45f, Z1 + 0.03f), concrete);
            Box("Zoccolo ovest", s, new Vector3(X0 - 0.03f, -0.05f, Z0), new Vector3(X0 + 0.01f, 0.45f, Z1), concrete);
            Box("Zoccolo est", s, new Vector3(X1 - 0.01f, -0.05f, Z0), new Vector3(X1 + 0.03f, 0.45f, Z1), concrete);
            Floor("Pavimento bagno", s, new Vector3(xi0, F0 - 0.02f, zi0), new Vector3(BathX, F0, ClosetZ), floorTile, Surface.Concrete);
            Floor("Pavimento scabuzzino", s, new Vector3(xi0, F0 - 0.02f, ClosetZ), new Vector3(BathX, F0, zi1), floorWood, Surface.Wood);
            Floor("Pavimento (ingresso, salotto, cucina)", s, new Vector3(BathX, F0 - 0.02f, zi0), new Vector3(xi1, F0, zi1), floorWood, Surface.Wood);

            // muri esterni: piano terra (da terra a F1) e primo piano (da F1 al tetto) separati, perché le finestre una
            // sopra l'altra nello stesso muro si coprirebbero a vicenda
            float up = h - F1;
            Wall(s, "Facciata (portone)", true, Z0 + ET * 0.5f, X0, X1, 0f, F1, ET, wallOut, new[] { D(4.95f, 0.9f), W(6.4f, 1.1f) }, glassMat, trim);
            Wall(s, "Facciata (primo piano)", true, Z0 + ET * 0.5f, X0, X1, F1, up, ET, wallOut, new[] { W1(1.6f, 1.0f), W1(6.4f, 1.0f), W1(10.6f, 1.2f) }, glassMat, trim);
            Wall(s, "Retro (porta secondaria)", true, Z1 - ET * 0.5f, X0, X1, 0f, F1, ET, wallOut, new[] { D(5.1f, 0.9f), W(6.45f, 1.0f) }, glassMat, trim);
            Wall(s, "Retro (primo piano)", true, Z1 - ET * 0.5f, X0, X1, F1, up, ET, wallOut, new[] { W1(1.6f, 1.0f), W1(9.5f, 1.2f) }, glassMat, trim);
            Wall(s, "Lato ovest (bagno)", false, X0 + ET * 0.5f, Z0 + ET, Z1 - ET, 0f, F1, ET, wallOut, new[] { W(1.5f, 0.7f, 1.25f, 2.05f) }, glassMat, trim);
            Wall(s, "Lato ovest (primo piano)", false, X0 + ET * 0.5f, Z0 + ET, Z1 - ET, F1, up, ET, wallOut, new[] { W1(4f, 1.0f) }, glassMat, trim);
            Wall(s, "Lato est (salotto)", false, X1 - ET * 0.5f, Z0 + ET, Z1 - ET, 0f, F1, ET, wallOut, new[] { W(4.2f, 1.1f), W(6.85f, 1.1f) }, glassMat, trim);
            Wall(s, "Lato est (primo piano)", false, X1 - ET * 0.5f, Z0 + ET, Z1 - ET, F1, up, ET, wallOut, new[] { W1(2f, 1.0f), W1(6f, 1.0f) }, glassMat, trim);

            // muri interni del piano terra
            float ih = F1 - SlabT - F0;
            Wall(s, "Muro bagno/scabuzzino - scale", false, BathX, zi0, zi1, F0, ih, IT, wallIn,
                 new[] { new Opening(0.62f, 1.42f, 0f, 2.12f, OpeningKind.Door), new Opening(5.95f, 6.75f, 0f, 2.12f, OpeningKind.Door) }, null, trim);
            Wall(s, "Muro bagno - scabuzzino", true, ClosetZ, xi0, BathX - IT * 0.5f, F0, ih, IT, wallIn, null);
            Wall(s, "Muro delle scale (lato corridoio)", false, StairX1 + IT * 0.5f, StairZ0, StairZ1, F0, ih, IT, wallIn, null);
            Wall(s, "Muro divisore", false, DividerX, DividerZ, zi1, F0, ih, IT, wallIn, null);
            Wall(s, "Muro divisore (piede)", true, DividerZ + IT * 0.5f, DividerX - IT * 0.5f, DividerX + 1.0f, F0, ih, IT, wallIn, null);

            // solaio del primo piano (col buco delle scale) e soffitto del primo piano
            // il buco comincia subito dopo i primi gradini: sopra le scale c'è sempre più di 2 m (la NavMesh dei personaggi
            // non si interrompe sotto il bordo del solaio)
            Rect stairHole = new Rect(StairX0, StairZ0 + 0.3f, StairX1 + IT - StairX0, StairZ1 - StairZ0 - 0.3f);
            Slab(s, "Solaio del primo piano", xi0, xi1, zi0, zi1, F1 - SlabT, F1, ceiling, stairHole);
            Box("Soffitto del primo piano", s, new Vector3(xi0, F2 - 0.15f, zi0), new Vector3(xi1, F2, zi1), ceiling);

            // le scale (piene, salgono verso il retro) e il parapetto attorno al buco di sopra
            Stairs(s, "Scale per il primo piano", false, StairZ0, 1, StairX0, StairX1, F0, Steps, StepRise, StepRun, F0 - 0.02f, woodDark, Surface.Wood);
            NoCol(SlopedBox("Corrimano", s, new Vector3(StairX1 - 0.06f, F0 + 0.95f, StairZ0), new Vector3(StairX1 - 0.06f, F1 + 0.95f, StairZ1), 0.06f, 0.05f, woodDark));
            Box("Parapetto (lato corridoio)", s, new Vector3(StairX1, F1, stairHole.yMin), new Vector3(StairX1 + IT, F1 + 1f, StairZ1), wallIn);
            Box("Pavimento del primo piano", s, new Vector3(X0 + ET, F1, Z0 + ET), new Vector3(X1 - ET, F1 + 0.005f, stairHole.yMin - IT), floorWood);
            Box("Parapetto (davanti)", s, new Vector3(StairX0, F1, stairHole.yMin - IT), new Vector3(StairX1 + IT, F1 + 1f, stairHole.yMin), wallIn);
            Box("Parapetto (lato bagno)", s, new Vector3(StairX0 - IT, F1, stairHole.yMin), new Vector3(StairX0, F1 + 1f, StairZ1), wallIn);

            // il cancelletto in fondo alle scale (chiuso)
            var gate = stairGate = SlatLeaf(s, "Cancelletto delle scale", new Vector3(StairX0 + 0.02f, F0 + 0.02f, StairZ0 - 0.06f), 0f, StairX1 - StairX0 - 0.04f, 0.95f, trim);
            gate.locked = true;
            gate.lockedText = "Il cancelletto è chiuso";

            // le porte
            GameObject outer = VoxelAssetLibrary.Load("Porta"), inner = VoxelFurniture.Get("Porta interna");
            frontDoor = DoorAt(s, "Porta d'entrata", outer, new Vector3(4.95f - 0.45f, F0, Z0 + ET * 0.5f), 0f);
            frontDoor.openAngle = 80f;   // aperta non chiude il passaggio verso le scale
            backDoor = DoorAt(s, "Porta secondaria (sul retro)", outer, new Vector3(5.1f - 0.45f, F0, Z1 - ET * 0.5f), 0f);
            backDoor.openAngle = 80f;
            // nei muri lungo Z: con yaw -90 l'anta va verso +Z dal cardine
            DoorAt(s, "Porta bagno", inner, new Vector3(BathX, F0, 0.62f), -90f);
            DoorAt(s, "Porta scabuzzino", inner, new Vector3(BathX, F0, 5.95f), -90f);

            // gradini fuori dalle porte e tetto
            Floor("Gradino del portone", s, new Vector3(4.15f, 0f, Z0 - 0.75f), new Vector3(5.75f, F0 - 0.01f, Z0 + 0.01f), concrete, Surface.Concrete);
            Floor("Gradino della porta sul retro", s, new Vector3(4.3f, 0f, Z1 - 0.01f), new Vector3(5.9f, F0 - 0.01f, Z1 + 0.75f), concrete, Surface.Concrete);
            // la pensilina sopra il portone
            Box("Pensilina del portone", s, new Vector3(4.1f, F0 + 2.45f, Z0 - 1.0f), new Vector3(5.8f, F0 + 2.55f, Z0), roofMat);
            Box("Mensola della pensilina", s, new Vector3(4.15f, F0 + 2.2f, Z0 - 0.5f), new Vector3(4.25f, F0 + 2.45f, Z0), woodDark);
            Box("Mensola della pensilina", s, new Vector3(5.65f, F0 + 2.2f, Z0 - 0.5f), new Vector3(5.75f, F0 + 2.45f, Z0), woodDark);
            SteppedRoof(s, "Tetto", X0 - 0.4f, X1 + 0.4f, Z0 - 0.4f, Z1 + 0.4f, F2, 9, 0.3f, true, roofMat, wallOut);
        }

        /// <summary>Una porta vera (prefab voxel, cardine sul bordo sinistro) che si apre: come in Guys Night.</summary>
        static HorrorDoor DoorAt(Transform parent, string name, GameObject prefab, Vector3 hingePos, float yaw)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = hingePos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var hinge = new GameObject("Cardine").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(0f, 0.015f, 0f); // un filo sopra il pavimento
            HouseKit.Place(prefab, hinge, Vector3.zero, 0f);
            return Hinged(root, hinge);
        }

        /// <summary>Un'anta a stecche (cancello del cortile, cancelletto delle scale): telaio, stecche verticali, cardine a sinistra.</summary>
        static HorrorDoor SlatLeaf(Transform parent, string name, Vector3 hingePos, float yaw, float width, float height, Material m)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = hingePos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var hinge = new GameObject("Cardine").transform;
            hinge.SetParent(root.transform, false);
            const float t = 0.045f, bar = 0.07f;
            Box("Montante", hinge, new Vector3(0f, 0f, -t), new Vector3(bar, height, t), m);
            Box("Montante", hinge, new Vector3(width - bar, 0f, -t), new Vector3(width, height, t), m);
            Box("Traverso", hinge, new Vector3(0f, 0.08f, -t), new Vector3(width, 0.08f + bar, t), m);
            Box("Traverso", hinge, new Vector3(0f, height - bar, -t), new Vector3(width, height, t), m);
            int n = Mathf.Max(2, Mathf.RoundToInt((width - 2f * bar) / 0.13f));
            for (int i = 1; i < n; i++)
            {
                float x = bar + (width - 2f * bar) * i / n;
                Box("Stecca", hinge, new Vector3(x - 0.022f, 0.08f, -t * 0.6f), new Vector3(x + 0.022f, height - 0.02f, t * 0.6f), m);
            }
            return Hinged(root, hinge);
        }

        static HorrorDoor Hinged(GameObject root, Transform hinge)
        {
            var door = root.AddComponent<HorrorDoor>();
            door.hinge = hinge;
            door.hingeSign = 1f;
            HorrorTestSceneBuilder.SetLayer(root, HorrorTestSceneBuilder.DoorLayer);
            doors.Add(door);
            return door;
        }

        // ------------------------------------------------------------------ mobili (voxel di Guys Night: fronte verso +Z, perno al centro della base)

        static GameObject Vol(Transform g, string name, float x0, float z0, float x1, float z1, float y0, float y1, Material m) =>
            Box(name, g, new Vector3(x0, F0 + y0, z0), new Vector3(x1, F0 + y1, z1), m);

        static GameObject Put(Transform g, string prefab, float x, float z, float yaw, float y = 0f, bool library = false) =>
            HouseKit.Place(library ? VoxelAssetLibrary.Load(prefab) : VoxelFurniture.Get(prefab), g, new Vector3(x, F0 + y, z), yaw);

        static void Furniture(Transform f)
        {
            float xi0 = X0 + ET, xi1 = X1 - ET, zi0 = Z0 + ET, zi1 = Z1 - ET;

            // salotto: il divano guarda la TV (est), tavolino in mezzo, poltrona di lato
            var liv = Group("Salotto", f);
            Put(liv, "Tappeto", 10.55f, 5.9f, 92f);
            Put(liv, "Divano", 9.75f, 5.9f, 90f);
            CoffeeTable(liv, new Vector3(10.95f, F0, 5.85f));
            Put(liv, "Mobile TV", xi1 - 0.25f, 5.6f, -90f, 0f, true);
            tv = BuildTv(liv, new Vector3(xi1 - 0.27f, F0 + 0.5f, 5.6f), -90f);
            sofaSeat = SofaSeat(liv, new Vector3(9.85f, F0, 5.9f), 90f);
            Put(liv, "Poltrona", 11.2f, 4.15f, 40f, 0f, true);
            Put(liv, "Lampada stelo", 9.45f, 7.4f, 0f, 0f, true);
            GameObject shade = Put(liv, "Lampada paralume", 9.45f, 7.4f, 0f, 1.44f, true);
            PointLight(shade.transform, "Luce della lampada", new Vector3(0f, 0.1f, 0f), 3.5f, 0.6f, Warm, false);
            Put(liv, "Libreria", DividerX + IT * 0.5f + 0.15f, 6.4f, 90f);
            Plant(liv, new Vector3(DividerX + IT * 0.5f + 0.35f, F0, zi1 - 0.35f), 11);
            Put(liv, "Orologio", DividerX + IT * 0.5f + 0.01f, 5.0f, 90f, 1.9f);

            // cucina con l'isola: frigo, lavello e fornello lungo la facciata, bancone lungo il lato est
            var kit = Group("Cucina", f);
            Put(kit, "Frigo", 8.9f, zi0 + 0.35f, 0f);
            Put(kit, "Bancone lavello", 10.3f, zi0 + 0.3f, 0f);
            Put(kit, "Fornello", 11.65f, zi0 + 0.3f, 0f);   // lascia 15 cm prima del bancone d'angolo: lo sportello non si taglia
            // (il bancone d'angolo accanto al fornello è stato tolto)
            Put(kit, "Isola cucina", 10.3f, 2.5f, 180f);
            // la pattumiera della cucina (piccola, accanto al frigo)
            Vol(kit, "Pattumiera", 8.25f, zi0 + 0.05f, 8.57f, zi0 + 0.37f, 0f, 0.45f, Flat("Pattumiera", "#8a8f94", 0.4f));
            Vol(kit, "Pattumiera (coperchio)", 8.23f, zi0 + 0.03f, 8.59f, zi0 + 0.39f, 0.45f, 0.48f, Flat("Coperchio pattumiera", "#5a5f64", 0.4f));
            Vol(kit, "Pensili", 9.3f, zi0, xi1, zi0 + 0.34f, 1.45f, 2.15f, wood);
            Vol(kit, "Cappa", 11.35f, zi0, 11.95f, zi0 + 0.45f, 1.55f, 1.75f, appliance);
            Vol(kit, "Sgabello", 9.85f, 3.15f, 10.2f, 3.5f, 0f, 0.65f, woodDark);
            Vol(kit, "Sgabello", 10.55f, 3.15f, 10.9f, 3.5f, 0f, 0.65f, woodDark);

            // bagno
            var bath = Group("Bagno", f);
            Put(bath, "WC", xi0 + 0.27f, 2.75f, 90f);
            Put(bath, "Lavandino", xi0, 3.7f, 90f);
            Vol(bath, "Specchio", xi0, 3.45f, xi0 + 0.02f, 3.95f, 1.15f, 1.8f, glassMat);
            Put(bath, "Vasca", xi0 + 0.85f, ClosetZ - IT * 0.5f - 0.4f, 180f);
            Put(bath, "Cesto bucato", 2.5f, 4.6f, -20f);
            Vol(bath, "Mobiletto", BathX - IT * 0.5f - 0.4f, 2.0f, BathX - IT * 0.5f, 2.8f, 0f, 0.8f, appliance);
            Vol(bath, "Tappetino del bagno", 0.9f, 4.25f, 1.9f, 4.85f, 0f, 0.012f, Flat("Tappetino azzurro", "#6f9fb8"));

            // scabuzzino: scaffali, scatoloni, scopa
            var cl = Group("Scabuzzino", f);
            Put(cl, "Scaffale", xi0 + 0.2f, 6.75f, 90f);
            Put(cl, "Scaffale", 1.35f, zi1 - 0.2f, 180f);
            Put(cl, "Tanica", 1.3f, 6.95f, 20f);
            Put(cl, "Lavatrice", 2.45f, zi1 - 0.4f, 180f);
            Vol(cl, "Scatolone", 1.2f, 6.2f, 1.7f, 6.65f, 0f, 0.45f, Flat("Cartone", "#b08a5a"));
            Vol(cl, "Scopa", 0.75f, 5.95f, 0.8f, 6.0f, 0f, 1.3f, woodDark);

            // ingresso e corridoio
            var hall = Group("Ingresso", f);
            Put(hall, "Tavolino ingresso", StairX1 + IT + 0.2f, 3.2f, 90f);
            Put(hall, "Telefono", StairX1 + IT + 0.2f, 3.05f, 90f, 0.8f);
            Clues(f);
            revolver = RevolverCabinet(f);
            Put(hall, "Scarpe", 5.85f, zi0 + 0.35f, 10f);
            CoatRack(hall, new Vector3(7.25f, F0, zi0 + 0.35f));
            ShoeCabinet(hall, new Vector3(DividerX - IT * 0.5f, F0, 4.75f));
            Vol(hall, "Zerbino", 4.5f, zi0 + 0.05f, 5.4f, zi0 + 0.65f, 0f, 0.012f, Flat("Zerbino", "#6b5235"));
            Plant(hall, new Vector3(DividerX - IT * 0.5f - 0.32f, F0, zi1 - 0.32f), 23);
        }

        /// <summary>Una pianta in vaso: vaso di coccio, terra, fusto e una chioma folta di foglie (cubetti di verdi diversi).</summary>
        static void Plant(Transform parent, Vector3 at, int seed)
        {
            var g = Group("Pianta in vaso", parent);
            g.position = at;
            var rng = new System.Random(seed);
            Material pot = Flat("Vaso di coccio", "#a85a38"), soil = Flat("Terra del vaso", "#3a2a1c"), stem = Flat("Fusto", "#5a4428");
            Material[] leaves = { Flat("Foglia scura", "#2f5a2a"), Flat("Foglia", "#3d7034"), Flat("Foglia chiara", "#4f8a3e") };
            Box("Vaso", g, new Vector3(-0.2f, 0f, -0.2f), new Vector3(0.2f, 0.36f, 0.2f), pot);
            Box("Bordo del vaso", g, new Vector3(-0.23f, 0.33f, -0.23f), new Vector3(0.23f, 0.4f, 0.23f), pot);
            NoCol(Box("Terra", g, new Vector3(-0.19f, 0.36f, -0.19f), new Vector3(0.19f, 0.385f, 0.19f), soil));
            NoCol(Box("Fusto", g, new Vector3(-0.025f, 0.38f, -0.025f), new Vector3(0.025f, 1.0f, 0.025f), stem));
            for (int i = 0; i < 70; i++)
            {
                // foglie in una chioma a uovo (più larga in mezzo), qualcuna che pende in basso
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble());
                float y = 0.75f + (float)rng.NextDouble() * 0.75f;
                float w = Mathf.Sin(Mathf.InverseLerp(0.7f, 1.55f, y) * Mathf.PI) * 0.42f + 0.08f;
                var c = new Vector3(Mathf.Cos(a) * r * w, y, Mathf.Sin(a) * r * w);
                float sz = 0.07f + (float)rng.NextDouble() * 0.06f;
                var leaf = NoCol(Box("Foglia", g, c - new Vector3(sz, sz * 0.45f, sz), c + new Vector3(sz, sz * 0.45f, sz), leaves[rng.Next(leaves.Length)]));
                leaf.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 50f - 25f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 50f - 25f);
            }
        }

        /// <summary>L'attaccapanni a stelo accanto al portone, con la giacca del papà e un cappello.</summary>
        static void CoatRack(Transform parent, Vector3 at)
        {
            var g = Group("Attaccapanni", parent);
            g.position = at;
            Box("Base", g, new Vector3(-0.22f, 0f, -0.22f), new Vector3(0.22f, 0.04f, 0.22f), woodDark);
            Box("Stelo", g, new Vector3(-0.03f, 0.04f, -0.03f), new Vector3(0.03f, 1.8f, 0.03f), woodDark);
            Box("Pomello", g, new Vector3(-0.045f, 1.8f, -0.045f), new Vector3(0.045f, 1.86f, 0.045f), woodDark);
            for (int i = 0; i < 4; i++)
            {
                var hook = NoCol(Box("Gancio", g, new Vector3(-0.015f, 1.66f, 0.03f), new Vector3(0.015f, 1.7f, 0.17f), woodDark));
                hook.transform.RotateAround(at, Vector3.up, i * 90f);
            }
            NoCol(Box("Giacca", g, new Vector3(-0.2f, 0.95f, 0.04f), new Vector3(0.2f, 1.66f, 0.2f), Flat("Giacca di flanella", "#7a2a22")));
            NoCol(Box("Cappello", g, new Vector3(-0.17f, 1.6f, -0.24f), new Vector3(0.05f, 1.72f, -0.03f), Flat("Cappello di paglia", "#c9b07a")));
        }

        /// <summary>
        /// Un muro invisibile che ferma solo il figliolo: sul layer "Ignore Raycast" (come il giocatore), che la NavMesh
        /// non vede (i personaggi ci passano) e il mirino nemmeno (le porte dietro si possono usare).
        /// </summary>
        static GameObject PlayerWall(Transform parent, string name, Vector3 min, Vector3 max, bool active)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            var col = go.AddComponent<BoxCollider>();
            col.size = max - min;
            go.layer = 2;
            go.SetActive(active);
            return go;
        }

        /// <summary>Il tavolino del salotto, ordinato: piano di legno, gambe, ripiano sotto con due riviste; sopra solo il telecomando.</summary>
        static void CoffeeTable(Transform parent, Vector3 at)
        {
            var g = Group("Tavolino", parent);
            g.position = at;
            Box("Piano", g, new Vector3(-0.3f, 0.38f, -0.5f), new Vector3(0.3f, 0.42f, 0.5f), wood);
            foreach (float x in new[] { -0.26f, 0.22f })
                foreach (float z in new[] { -0.46f, 0.42f })
                    Box("Gamba", g, new Vector3(x, 0f, z), new Vector3(x + 0.04f, 0.38f, z + 0.04f), woodDark);
            Box("Ripiano", g, new Vector3(-0.26f, 0.1f, -0.46f), new Vector3(0.26f, 0.12f, 0.46f), woodDark);
            NoCol(Box("Rivista", g, new Vector3(-0.12f, 0.12f, -0.3f), new Vector3(0.1f, 0.13f, -0.02f), Flat("Rivista rossa", "#b83a32")));
            NoCol(Box("Rivista", g, new Vector3(-0.08f, 0.13f, -0.25f), new Vector3(0.13f, 0.138f, 0.01f), Flat("Rivista blu", "#3a5a9a")));
            NoCol(Box("Telecomando", g, new Vector3(0.12f, 0.42f, 0.3f), new Vector3(0.17f, 0.44f, 0.45f), Flat("Telecomando", "#1c1c1e", 0.3f)));
        }

        /// <summary>Il bancone lungo il lato est della cucina: zoccolo rientrato, tre ante con le maniglie, piano di lavoro che sporge.</summary>
        static void CornerCounter(Transform parent, float x0, float z0, float x1, float z1)
        {
            var g = Group("Bancone d'angolo", parent);
            Material top = Flat("Piano di lavoro", "#cfc6b4", 0.35f), door = Flat("Ante della cucina", "#b9a17c", 0.2f),
                     line = Flat("Fessure delle ante", "#3a2e22"), handle = Flat("Maniglie", "#9a9a9e", 0.6f), plinth = Flat("Zoccolo della cucina", "#3a2e22");
            Box("Zoccolo", g, new Vector3(x0 + 0.07f, F0, z0), new Vector3(x1, F0 + 0.1f, z1), plinth);
            Box("Mobile", g, new Vector3(x0 + 0.02f, F0 + 0.1f, z0), new Vector3(x1, F0 + 0.86f, z1), door);
            Box("Piano", g, new Vector3(x0 - 0.02f, F0 + 0.86f, z0), new Vector3(x1, F0 + 0.9f, z1 + 0.02f), top);
            int n = 3;
            float w = (z1 - z0) / n;
            for (int i = 0; i <= n; i++)
            {
                float z = z0 + i * w;
                NoCol(Box("Fessura", g, new Vector3(x0 + 0.015f, F0 + 0.12f, z - 0.004f), new Vector3(x0 + 0.025f, F0 + 0.84f, z + 0.004f), line));
            }
            NoCol(Box("Fessura", g, new Vector3(x0 + 0.015f, F0 + 0.7f, z0), new Vector3(x0 + 0.025f, F0 + 0.708f, z1), line));   // i cassettini in alto (chiusi)
            for (int i = 0; i < n; i++)
            {
                float zc = z0 + (i + 0.5f) * w;
                NoCol(Box("Maniglia", g, new Vector3(x0 - 0.01f, F0 + 0.6f, zc - 0.08f), new Vector3(x0 + 0.02f, F0 + 0.62f, zc + 0.08f), handle));
                NoCol(Box("Pomello", g, new Vector3(x0 - 0.005f, F0 + 0.77f, zc - 0.02f), new Vector3(x0 + 0.02f, F0 + 0.79f, zc + 0.02f), handle));
            }
            // sopra: il tagliere e il barattolo del caffè
            NoCol(Box("Tagliere", g, new Vector3(x0 + 0.12f, F0 + 0.9f, z0 + 1.2f), new Vector3(x0 + 0.42f, F0 + 0.92f, z0 + 1.6f), Flat("Tagliere", "#a8804e")));
            NoCol(Box("Barattolo", g, new Vector3(x0 + 0.3f, F0 + 0.9f, z0 + 0.5f), new Vector3(x0 + 0.42f, F0 + 1.05f, z0 + 0.62f), Flat("Barattolo del caffè", "#8a3a2a", 0.4f)));
        }

        /// <summary>La scarpiera dell'ingresso (contro il muro divisore): due ante a ribalta con le maniglie, piedini, sopra un vaso di fiori secchi e le chiavi.</summary>
        static void ShoeCabinet(Transform parent, Vector3 wallPoint)
        {
            var g = Group("Scarpiera", parent);
            g.position = wallPoint;
            g.rotation = Quaternion.Euler(0f, -90f, 0f);   // il fronte guarda il corridoio (-X)
            Material body = Flat("Scarpiera", "#6e4a2c", 0.25f), front = Flat("Ante della scarpiera", "#7e5634", 0.25f),
                     dark = Flat("Fessure della scarpiera", "#2a1c12"), brass = Flat("Ottone", "#c9a24a", 0.6f);
            // in locale: X lungo il muro (1.1 m), Z verso il corridoio (0.34 m), il retro contro il muro
            Box("Corpo", g, new Vector3(-0.55f, 0.06f, 0f), new Vector3(0.55f, 0.88f, 0.34f), body);
            Box("Piano", g, new Vector3(-0.57f, 0.88f, -0.01f), new Vector3(0.57f, 0.92f, 0.36f), dark);
            foreach (float x in new[] { -0.5f, 0.46f })
                foreach (float z in new[] { 0.03f, 0.27f })
                    Box("Piedino", g, new Vector3(x, 0f, z), new Vector3(x + 0.04f, 0.06f, z + 0.04f), dark);
            for (int i = 0; i < 2; i++)
            {
                float a = -0.53f + i * 0.54f, b = a + 0.52f;
                NoCol(Box("Anta", g, new Vector3(a, 0.1f, 0.34f), new Vector3(b, 0.84f, 0.355f), front));
                NoCol(Box("Riquadro", g, new Vector3(a + 0.05f, 0.16f, 0.355f), new Vector3(b - 0.05f, 0.78f, 0.36f), body));
                NoCol(Box("Maniglia", g, new Vector3((a + b) * 0.5f - 0.07f, 0.74f, 0.36f), new Vector3((a + b) * 0.5f + 0.07f, 0.765f, 0.38f), brass));
            }
            NoCol(Box("Vaso", g, new Vector3(0.25f, 0.92f, 0.1f), new Vector3(0.37f, 1.12f, 0.22f), Flat("Vaso di ceramica", "#3a5a7a", 0.5f)));
            for (int k = 0; k < 5; k++)
            {
                var stem = NoCol(Box("Fiore secco", g, new Vector3(0.3f + k * 0.006f, 1.1f, 0.15f), new Vector3(0.31f + k * 0.006f, 1.38f + (k % 2) * 0.06f, 0.16f), Flat("Fiori secchi", "#b8a060")));
                stem.transform.localRotation = Quaternion.Euler((k - 2) * 7f, 0f, (k - 2) * 9f);
            }
            NoCol(Box("Chiavi", g, new Vector3(-0.3f, 0.92f, 0.12f), new Vector3(-0.22f, 0.935f, 0.2f), Flat("Chiavi", "#b0b0b4", 0.7f)));
            NoCol(Box("Centrino", g, new Vector3(-0.45f, 0.92f, 0.04f), new Vector3(0.05f, 0.925f, 0.3f), Flat("Centrino", "#ece6d8")));
        }

        static GameObject NoCol(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            return go;
        }

        static void Lights(Transform g)
        {
            float top = F1 - SlabT;
            void Room(string name, Vector3 p, float range, float intensity, Color c, bool shadows)
            {
                HouseKit.Place(VoxelFurniture.Get("Plafoniera"), g, new Vector3(p.x, top, p.z), 0f);
                PointLight(g, name, new Vector3(p.x, top - 0.35f, p.z), range, intensity, c, shadows);
            }
            Room("Luce salotto", new Vector3(10.2f, 0f, 5.8f), 8f, 1.6f, Warm, true);
            Room("Luce cucina", new Vector3(10.6f, 0f, 2.0f), 7f, 1.5f, Warm, false);
            Room("Luce ingresso", new Vector3(5.8f, 0f, 2.5f), 7f, 1.2f, Warm, false);
            Room("Luce corridoio sul retro", new Vector3(5.6f, 0f, 6.6f), 6f, 0.9f, Warm, false);
            Room("Luce bagno", new Vector3(1.6f, 0f, 3f), 6f, 1.1f, new Color(0.95f, 0.97f, 1f), false);
            Room("Luce scabuzzino", new Vector3(1.6f, 0f, 6.8f), 3f, 0.35f, Warm, false);
        }

        // ------------------------------------------------------------------ cortile: macchina, cuccia, vialetto

        static void Yard(Transform g, out Vector3 carSide)
        {
            // vialetto di ghiaia: dal cancello alla macchina e al portone
            Floor("Ghiaia del vialetto (dal cancello)", g, new Vector3(DriveX0, 0.02f, YardZ0), new Vector3(DriveX1, 0.035f, ParkZ0), gravelMat, Surface.Gravel);
            Floor("Ghiaia davanti a casa (posto macchina)", g, new Vector3(ParkX0, 0.02f, ParkZ0), new Vector3(ParkX1, 0.035f, ParkZ1), gravelMat, Surface.Gravel);
            Floor("Ghiaia verso il portone", g, new Vector3(4.2f, 0.02f, ParkZ1), new Vector3(5.7f, 0.035f, Z0 - 0.74f), gravelMat, Surface.Gravel);

            // la macchina della mamma (muso verso est, come nello schizzo)
            var car = HouseKit.Place(CarBuilder.MomCar(), g, new Vector3(1.2f, 0.035f, -3.8f), 0f);
            car.name = "Macchina della mamma";
            carSide = new Vector3(0.6f, 0.035f, -2.35f);        // lato guida (nord)
            // la macchina di Jeff: fuori dal cancello, sulla strada (compare quando arriva)
            var cars = CarBuilder.ParkingCars();
            jeffCar = HouseKit.Place(cars[3 % cars.Count], g, new Vector3(5.0f, 0.03f, -29.5f), -90f); // dove si ferma (la regia la fa arrivare da lontano)
            jeffCar.name = "Macchina di Jeff";

            // la cuccia del cane sull'erbetta (l'apertura guarda la casa)
            var k = Group("Cuccia del cane", g);
            k.localPosition = KennelPos;
            Part(k, "Corpo", new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 1.1f), kennelMat, true);
            Part(k, "Tetto", new Vector3(0f, 0.86f, 0f), new Vector3(1.1f, 0.12f, 1.3f), roofMat, true);
            Part(k, "Ingresso (buio)", new Vector3(0.452f, 0.3f, 0f), new Vector3(0.01f, 0.5f, 0.42f), dark, false);
            Part(k, "Ciotola", new Vector3(0.85f, 0.04f, 0.45f), new Vector3(0.24f, 0.08f, 0.24f), Flat("Ciotola rossa", "#b3332e"), false);
            Part(k, "Paletto della catena", new Vector3(0.6f, 0.25f, -0.7f), new Vector3(0.05f, 0.5f, 0.05f), woodDark, false);

            // alberi lungo il recinto e qualche cespuglio sotto le finestre (lontano da dove si cammina)
            var trees = Group("Alberi e cespugli", g);
            GameObject tree = VoxelFurniture.Get("Albero"), bush = VoxelFurniture.Get("Cespuglio");
            var rng = new System.Random(2024);
            foreach (var p in new[] { new Vector2(-16f, -19f), new Vector2(-17f, 15f), new Vector2(-9f, 19f), new Vector2(18f, 19f),
                                      new Vector2(29f, 16f), new Vector2(29f, 2f), new Vector2(28f, -14f), new Vector2(20f, -20f),
                                      new Vector2(-15f, -6f), new Vector2(-4f, 12.5f) })
                HouseKit.Place(tree, trees, new Vector3(p.x, 0.02f, p.y), (float)rng.NextDouble() * 360f);
            foreach (var p in new[] { new Vector2(1.6f, -0.75f), new Vector2(7.6f, -0.75f), new Vector2(10.4f, -0.75f), new Vector2(13.75f, 2.2f),
                                      new Vector2(13.75f, 5.5f), new Vector2(-0.75f, 5.2f), new Vector2(9.5f, 8.75f) })
                HouseKit.Place(bush, trees, new Vector3(p.x, 0.02f, p.y), (float)rng.NextDouble() * 360f);

            // dietro casa: barbecue e sedie da giardino; il bidone accanto alla porta sul retro
            var back = Group("Dietro casa", g);
            HouseKit.Place(VoxelFurniture.Get("Barbecue"), back, new Vector3(9f, 0.02f, 11.5f), 180f);
            HouseKit.Place(VoxelFurniture.Get("Sedia da giardino"), back, new Vector3(7.2f, 0.02f, 12.3f), 150f);
            HouseKit.Place(VoxelFurniture.Get("Sedia da giardino"), back, new Vector3(8.2f, 0.02f, 13.0f), 200f);
            HouseKit.Place(VoxelFurniture.Get("Bidone"), back, new Vector3(6.3f, 0.02f, Z1 + 0.55f), 10f);
        }

        static void Part(Transform parent, string name, Vector3 local, Vector3 size, Material m, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        // ------------------------------------------------------------------ NavMesh e segnaposti

        static void BuildNavMesh()
        {
            var go = new GameObject("NavMesh (casa e cortile)");
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(6.5f, 2f, -4f);
            surface.size = new Vector3(58f, 10f, 56f);   // cortile, casa e i primi 8 m di strada
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << 2) | (1 << HorrorTestSceneBuilder.DoorLayer) | (1 << HorrorTestSceneBuilder.CharacterLayer));
            go.AddComponent<RuntimeNavMeshBaker>();
        }

        /// <summary>
        /// I suoni registrati del capitolo 2 (Assets/_Project/Messa/Audio, nomi nel LEGGIMI, sezione "CAPITOLO 2"):
        /// agganciati a HomeSounds. Dove manca il file resta il segnaposto generato. Vento, insetti e portiera sono gli
        /// stessi file del capitolo 1; il bussare forte e il battito vengono da Guys Night se non ce ne sono di nuovi.
        /// </summary>
        static void Sounds()
        {
            AudioClip Rec(string n) => ChurchSceneBuilder.Rec(n);
            AudioClip[] Recs(string n) => ChurchSceneBuilder.Recs(n);
            AudioClip Gn(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ChurchSceneBuilder.Recorded}/{n}.ogg");
            var s = new GameObject("Suoni registrati (casa)").AddComponent<HomeSounds>();
            s.brake = Rec("frenata");
            s.handBrake = Rec("freno a mano");
            s.carDoor = Rec("portiera") ?? Rec("chiudere portiera macchina");
            s.engine = Rec("motore") ?? Rec("motore loop");
            s.driveAway = Rec("macchina che parte");
            s.wind = Rec("vento");
            s.insects = Rec("insetti");
            s.rain = Rec("pioggia") ?? Rec("pioggia leggera");
            s.thunders = Recs("tuono");
            // i tuoni registrati: prima quello forte (vicino), poi quello leggero (lontano)
            if (s.thunders.Length == 0) s.thunders = new[] { Rec("tuono pesante"), Rec("tuono leggero") }.Where(c => c != null).ToArray();
            s.barks = Recs("abbaio");
            s.ballBounces = Recs("palla");
            s.mumbles = Recs("borbottii");
            s.knocks = Recs("bussare forte");
            if (s.knocks.Length == 0 && Gn("bussare_forte") != null) s.knocks = new[] { Gn("bussare_forte") };
            s.drawerOpen = Rec("cassetto aperto");
            s.drawerClose = Rec("cassetto chiuso");
            s.gunshot = Rec("revolver") ?? Rec("revolver sparo");
            s.bodyFall = Rec("caduta") ?? Rec("caduta corpo");
            s.heartbeat = Rec("battito") ?? Gn("battito");
            s.breathing = Rec("respiro") ?? Gn("respiro");
            s.ringing = Rec("fischio") ?? Rec("ronzio dopo sparo");
            s.chapterIntro = Rec("apertura casa") ?? Rec("apertura capitolo");
            s.tension = Rec("tensione");
            int found = new Object[] { s.brake, s.handBrake, s.carDoor, s.engine, s.driveAway, s.wind, s.insects, s.rain, s.drawerOpen, s.drawerClose, s.gunshot, s.bodyFall, s.chapterIntro, s.tension }
                .Count(o => o != null) + s.thunders.Length + s.barks.Length + s.ballBounces.Length + s.mumbles.Length;
            Debug.Log($"[Capitolo 2] Suoni registrati trovati in {ChurchSceneBuilder.MessaAudio}: {found} (gli altri sono segnaposto generati)");
        }

        // ------------------------------------------------------------------ personaggi, cane, palla

        internal static CharacterMotor Npc(Transform parent, GameObject prefab, string name, string id, Vector3 pos, float yaw)
        {
            var m = HorrorTestSceneBuilder.BuildNpc(parent, prefab, name, id, pos, yaw);
            m.GetComponent<NpcActor>().keepPersonalSpace = false;
            var rig = m.GetComponentInChildren<FantaLandia.Characters.Body.BodyRig>();
            if (rig != null) rig.gameObject.AddComponent<Gestures>(); // scompigliare i capelli, il revolver
            var spk = m.GetComponent<FantaLandia.Horror.Dialogue.NpcSpeaker>();
            if (spk != null) spk.audienceRadius = 8f;
            return m;
        }

        /// <summary>
        /// Leone: cane di media taglia color miele, a blocchi. Il muso guarda +Z. Ogni pezzo che si muove ha il perno dove
        /// si attacca: anche e ginocchia (zampe a due segmenti), il busto (respira), la testa, la mandibola con la lingua,
        /// le orecchie a penzoloni, la coda in due pezzi. La palla sta tra le mascelle ("Bocca").
        /// </summary>
        static Dog BuildDog(Transform parent, Vector3 at)
        {
            Material fur = Flat("Pelo di Leone", "#c8954a"), furDark = Flat("Pelo scuro di Leone", "#9a6e34"), furLight = Flat("Pelo chiaro di Leone", "#e2c08a"),
                     nose = Flat("Naso", "#1a1412", 0.5f), eye = Flat("Occhio del cane", "#140e0a", 0.7f), eyeShine = Flat("Luce dell'occhio", "#f0f0f0", 0.9f),
                     collar = Flat("Collare", "#b3332e", 0.3f), tag = Flat("Medaglietta", "#d8b84a", 0.7f),
                     mouthIn = Flat("Bocca del cane", "#5a2226"), tongueMat = Flat("Lingua del cane", "#d8707a", 0.4f);
            var root = new GameObject("Leone (il cane)");
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.25f; agent.height = 0.7f; agent.speed = 4.6f; agent.acceleration = 14f; agent.angularSpeed = 540f;
            agent.stoppingDistance = 0.1f; agent.autoTraverseOffMeshLink = true;
            var dog = root.AddComponent<Dog>();
            Transform Pivot(string name, Transform p, Vector3 local, Vector3 euler = default)
            {
                var t = new GameObject(name).transform; t.SetParent(p, false); t.localPosition = local; t.localRotation = Quaternion.Euler(euler); return t;
            }

            var body = Pivot("Corpo", root.transform, Vector3.zero);
            dog.body = body;
            var chest = Pivot("Busto", body, new Vector3(0f, 0.45f, 0f));
            dog.chest = chest;
            Part(chest, "Busto", new Vector3(0f, 0f, 0f), new Vector3(0.3f, 0.27f, 0.62f), fur, false);
            Part(chest, "Groppa", new Vector3(0f, 0.01f, -0.24f), new Vector3(0.28f, 0.25f, 0.18f), fur, false);
            Part(chest, "Schiena", new Vector3(0f, 0.13f, -0.02f), new Vector3(0.2f, 0.03f, 0.5f), furDark, false);
            Part(chest, "Pancia", new Vector3(0f, -0.13f, 0.02f), new Vector3(0.22f, 0.04f, 0.44f), furLight, false);
            Part(chest, "Petto", new Vector3(0f, 0.02f, 0.3f), new Vector3(0.26f, 0.25f, 0.08f), furLight, false);
            Part(body, "Collo", new Vector3(0f, 0.55f, 0.31f), new Vector3(0.17f, 0.17f, 0.15f), fur, false);
            Part(body, "Collare", new Vector3(0f, 0.56f, 0.31f), new Vector3(0.19f, 0.045f, 0.17f), collar, false);
            Part(body, "Medaglietta", new Vector3(0f, 0.515f, 0.4f), new Vector3(0.035f, 0.04f, 0.01f), tag, false);

            // le zampe: anca (perno in alto), segmento sopra, ginocchio, segmento sotto, piede
            var legs = new List<Transform>();
            var knees = new List<Transform>();
            foreach (var (name, x, z, front) in new[] { ("anteriore sinistra", -0.1f, 0.22f, true), ("anteriore destra", 0.1f, 0.22f, true),
                                                        ("posteriore sinistra", -0.1f, -0.24f, false), ("posteriore destra", 0.1f, -0.24f, false) })
            {
                var hip = Pivot("Zampa " + name, body, new Vector3(x, 0.4f, z), new Vector3(front ? 0f : -14f, 0f, 0f));
                Part(hip, "Coscia", new Vector3(0f, -0.09f, 0f), new Vector3(front ? 0.08f : 0.1f, 0.2f, front ? 0.08f : 0.11f), fur, false);
                var knee = Pivot("Ginocchio " + name, hip, new Vector3(0f, -0.19f, 0f), new Vector3(front ? 0f : 26f, 0f, 0f));
                Part(knee, "Stinco", new Vector3(0f, -0.08f, 0f), new Vector3(0.07f, 0.17f, 0.07f), front ? fur : furDark, false);
                Part(knee, "Piede", new Vector3(0f, -0.17f, 0.025f), new Vector3(0.09f, 0.035f, 0.12f), furLight, false);
                legs.Add(hip);
                knees.Add(knee);
            }
            dog.legs = legs.ToArray();
            dog.knees = knees.ToArray();

            // la testa
            var head = Pivot("Testa", body, new Vector3(0f, 0.62f, 0.38f));
            Part(head, "Cranio", new Vector3(0f, 0.05f, 0.04f), new Vector3(0.21f, 0.19f, 0.2f), fur, false);
            Part(head, "Fronte", new Vector3(0f, 0.1f, 0.13f), new Vector3(0.15f, 0.06f, 0.04f), furDark, false);
            Part(head, "Muso", new Vector3(0f, 0.015f, 0.2f), new Vector3(0.13f, 0.075f, 0.14f), furLight, false);
            Part(head, "Naso", new Vector3(0f, 0.04f, 0.275f), new Vector3(0.055f, 0.035f, 0.02f), nose, false);
            Part(head, "Occhio sinistro", new Vector3(-0.058f, 0.09f, 0.145f), new Vector3(0.036f, 0.036f, 0.012f), eye, false);
            Part(head, "Occhio destro", new Vector3(0.058f, 0.09f, 0.145f), new Vector3(0.036f, 0.036f, 0.012f), eye, false);
            Part(head, "Luce occhio sinistro", new Vector3(-0.052f, 0.097f, 0.152f), new Vector3(0.01f, 0.01f, 0.004f), eyeShine, false);
            Part(head, "Luce occhio destro", new Vector3(0.064f, 0.097f, 0.152f), new Vector3(0.01f, 0.01f, 0.004f), eyeShine, false);
            Part(head, "Sopracciglio sinistro", new Vector3(-0.058f, 0.118f, 0.145f), new Vector3(0.04f, 0.012f, 0.014f), furDark, false);
            Part(head, "Sopracciglio destro", new Vector3(0.058f, 0.118f, 0.145f), new Vector3(0.04f, 0.012f, 0.014f), furDark, false);
            var ears = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                var ear = Pivot(side < 0 ? "Orecchio sinistro" : "Orecchio destro", head, new Vector3(side * 0.1f, 0.13f, 0.02f), new Vector3(0f, 0f, side * 18f));
                Part(ear, "Orecchio", new Vector3(side * 0.012f, -0.055f, 0f), new Vector3(0.035f, 0.13f, 0.09f), furDark, false);
                ears.Add(ear);
            }
            dog.ears = ears.ToArray();
            // la mandibola (perno dietro, sotto il muso) con la lingua
            var jaw = Pivot("Mandibola", head, new Vector3(0f, -0.025f, 0.13f));
            Part(jaw, "Mandibola", new Vector3(0f, -0.012f, 0.065f), new Vector3(0.115f, 0.03f, 0.13f), furLight, false);
            Part(jaw, "Dentro la bocca", new Vector3(0f, 0.004f, 0.06f), new Vector3(0.09f, 0.006f, 0.11f), mouthIn, false);
            var tongue = Pivot("Lingua", jaw, new Vector3(0f, 0.01f, 0.08f));
            Part(tongue, "Lingua", new Vector3(0f, -0.012f, 0.05f), new Vector3(0.055f, 0.012f, 0.1f), tongueMat, false);
            tongue.localRotation = Quaternion.Euler(28f, 0f, 0f);
            dog.jaw = jaw;
            dog.tongue = tongue;
            dog.head = head;
            dog.mouth = Pivot("Bocca (la palla)", jaw, new Vector3(0f, 0.045f, 0.15f));

            // la coda in due pezzi
            var tail = Pivot("Coda", body, new Vector3(0f, 0.55f, -0.33f), new Vector3(-35f, 0f, 0f));
            Part(tail, "Coda", new Vector3(0f, 0f, -0.08f), new Vector3(0.055f, 0.055f, 0.16f), fur, false);
            var tip = Pivot("Punta della coda", tail, new Vector3(0f, 0f, -0.16f), new Vector3(-12f, 0f, 0f));
            Part(tip, "Coda", new Vector3(0f, 0f, -0.07f), new Vector3(0.045f, 0.045f, 0.14f), fur, false);
            Part(tip, "Punta", new Vector3(0f, 0f, -0.15f), new Vector3(0.04f, 0.04f, 0.03f), furLight, false);
            dog.tail = tail;
            dog.tailTip = tip;

            dog.kennelPoint = KennelPos + new Vector3(0.95f, -0.02f, 0f);
            dog.kennelYaw = 90f;
            HorrorTestSceneBuilder.SetLayer(root, HorrorTestSceneBuilder.CharacterLayer);
            return dog;
        }

        /// <summary>
        /// La palla di Leone: una palla da tennis un po' consumata (giallo-verde, feltro, la cucitura bianca che gira
        /// attorno). La texture la disegna il codice; la sfera è quella liscia di Unity.
        /// </summary>
        static Ball BuildBall(Transform parent, Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Palla di Leone";
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * 0.136f;
            go.GetComponent<MeshRenderer>().sharedMaterial = BallMaterial();
            var bounce = new PhysicsMaterial("Palla che rimbalza") { bounciness = 0.6f, dynamicFriction = 0.7f, staticFriction = 0.7f, bounceCombine = PhysicsMaterialCombine.Maximum };
            go.GetComponent<Collider>().sharedMaterial = bounce;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.06f; rb.linearDamping = 0.2f; rb.angularDamping = 0.8f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var ball = go.AddComponent<Ball>();
            ball.yard = new Vector4(YardX0, YardZ0, YardX1, YardZ1);
            ball.radius = 0.068f;
            return ball;
        }

        static Material BallMaterial()
        {
            const string texPath = Folder + "/Generated/Palla da tennis.asset";
            EditorAssetUtil.EnsureFolder(Folder + "/Generated");
            const int W = 128, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Palla da tennis", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(5);
            var felt = new Color(0.82f, 0.86f, 0.22f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)H;
                    // la cucitura: una curva che sale e scende due volte attorno alla palla
                    float seam = 0.5f + 0.2f * Mathf.Sin(u * Mathf.PI * 4f);
                    float dist = Mathf.Abs(v - seam) * H;
                    // il feltro: rumore fine, un po' più scuro e sporco verso i "poli" (dove rotola per terra)
                    float n = (float)rng.NextDouble() * 0.12f - 0.06f + (Mathf.PerlinNoise(u * 18f, v * 9f) - 0.5f) * 0.12f;
                    float dirt = Mathf.PerlinNoise(u * 5f + 3f, v * 5f) * 0.18f;
                    Color c = felt * (1f + n - dirt);
                    c = Color.Lerp(c, new Color(0.55f, 0.45f, 0.3f), dirt * 0.5f);
                    if (dist < 1.6f) c = Color.Lerp(new Color(0.93f, 0.92f, 0.86f), c, Mathf.Clamp01(dist - 0.6f));
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply(true);
            var old = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (old != null) { EditorUtility.CopySerialized(tex, old); tex = old; }
            else AssetDatabase.CreateAsset(tex, texPath);
            Material m = Flat("Palla da tennis", "#ffffff", 0.08f);
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ TV, divano, indizi, revolver

        /// <summary>La TV di Guys Night che trasmette "Lucia e il buio" (la accende la regia quando si entra in casa).</summary>
        static CrtTv BuildTv(Transform parent, Vector3 pos, float yaw)
        {
            GameObject tvGo = HouseKit.Place(VoxelAssetLibrary.Load("TV"), parent, pos, yaw);
            var crt = tvGo.AddComponent<CrtTv>();
            VoxelAssetLibrary.ScreenRect(out Vector3 sc, out Vector2 ss);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Schermo";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(tvGo.transform, false);
            quad.transform.localPosition = sc;
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            quad.transform.localScale = new Vector3(ss.x, ss.y, 1f);
            crt.screen = quad.GetComponent<Renderer>();
            crt.screen.sharedMaterial = EditorAssetUtil.Unlit("Cap2 Schermo TV", Color.white);
            crt.screenLight = PointLight(tvGo.transform, "Luce schermo", new Vector3(0f, 0.3f, 0.6f), 5f, 1.4f, Color.white, true);
            crt.channel = TvChannel.Off;
            var voice = new GameObject("Voce TV");
            voice.transform.SetParent(tvGo.transform, false);
            voice.transform.position = quad.transform.position + Vector3.down * 1.6f;
            voice.AddComponent<FantaLandia.Horror.Dialogue.NpcSpeaker>().speakerId = "tv";
            return crt;
        }

        /// <summary>Il posto del figliolo sul divano, davanti alla TV.</summary>
        static Seat SofaSeat(Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject("Posto sul divano (il figliolo)");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var front = new GameObject("Davanti").transform;
            front.SetParent(go.transform, false);
            front.localPosition = new Vector3(0f, 0f, 0.75f);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.55f, 0.1f);
            col.size = new Vector3(1.6f, 0.5f, 0.7f);
            go.layer = HorrorTestSceneBuilder.DoorLayer;
            var seat = go.AddComponent<Seat>();
            seat.front = front;
            seat.height = 0.45f;
            seat.label = "Siediti sul divano";
            seat.group = "divano";
            return seat;
        }

        /// <summary>Una scritta su un foglio (TextMesh, piccola): per gli indizi.</summary>
        static void Writing(Transform parent, string text, Vector3 local, Quaternion rot, float size, Color color)
        {
            var go = new GameObject("Scritta");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        /// <summary>
        /// Gli indizi al piano terra (si guardano, non si prendono): il volantino della chiesa sul frigo e il calendario
        /// con le domeniche segnate (cucina), la lettera della banca e il giornale su Chicago (tavolino del salotto),
        /// la foto di famiglia con una persona ritagliata (ingresso, accanto al telefono), le pillole della mamma (bagno).
        /// </summary>
        static void Clues(Transform f)
        {
            var g = Group("Indizi", f);
            Material paper = Flat("Carta", "#efe9da"), news = Flat("Carta di giornale", "#d9d3c2"), red = Flat("Segno rosso", "#b3262a"),
                     frame = Flat("Cornice della foto", "#6a4527"), photo = Flat("Foto", "#9ab0a8"), orange = Flat("Flacone delle pillole", "#d07a20", 0.5f);
            Color ink = new Color(0.1f, 0.1f, 0.12f);
            float zi0 = Z0 + ET, xi1 = X1 - ET;

            // il volantino della chiesa sul frigo (calamita rossa)
            var flyer = Group("Volantino della chiesa (sul frigo)", g);
            flyer.position = new Vector3(9.05f, F0 + 1.35f, zi0 + 0.705f);
            NoCol(Box("Foglio", flyer, new Vector3(-0.11f, -0.15f, 0f), new Vector3(0.11f, 0.15f, 0.004f), paper));
            NoCol(Box("Calamita", flyer, new Vector3(-0.02f, 0.12f, 0.004f), new Vector3(0.02f, 0.15f, 0.015f), red));
            // niente scritte sul volantino (si vede solo il foglio)

            // il calendario sul muro est della cucina: luglio, tutte le domeniche cerchiate di rosso
            var cal = Group("Calendario (le domeniche segnate)", g);
            cal.position = new Vector3(xi1 - 0.005f, F0 + 1.55f, 3.25f);
            cal.rotation = Quaternion.Euler(0f, 90f, 0f);
            NoCol(Box("Foglio", cal, new Vector3(-0.18f, -0.25f, -0.004f), new Vector3(0.18f, 0.25f, 0f), paper));
            // niente scritta del mese sul calendario
            for (int w = 0; w < 5; w++)
                for (int d = 0; d < 7; d++)
                {
                    Vector3 c = new Vector3(-0.15f + d * 0.05f, 0.1f - w * 0.07f, -0.006f);
                    NoCol(Box("Giorno", cal, c - new Vector3(0.016f, 0.02f, 0f), c + new Vector3(0.016f, 0.02f, 0.001f), d == 6 ? red : news));
                }

            // la foto di famiglia accanto al telefono: il papà è stato ritagliato via (resta il buco bianco)
            var ph = Group("Foto di famiglia (ritagliata)", g);
            ph.position = new Vector3(StairX1 + IT + 0.2f, F0 + 0.8f, 3.45f);
            ph.rotation = Quaternion.Euler(-10f, -90f, 0f);
            NoCol(Box("Cornice", ph, new Vector3(-0.1f, 0f, -0.01f), new Vector3(0.1f, 0.15f, 0.01f), frame));
            NoCol(Box("Foto", ph, new Vector3(-0.085f, 0.015f, -0.012f), new Vector3(0.085f, 0.135f, -0.01f), photo));
            NoCol(Box("La mamma", ph, new Vector3(-0.06f, 0.025f, -0.014f), new Vector3(-0.025f, 0.11f, -0.012f), Flat("Foto (la mamma)", "#c89a8a")));
            NoCol(Box("Il figliolo", ph, new Vector3(-0.015f, 0.025f, -0.014f), new Vector3(0.01f, 0.08f, -0.012f), Flat("Foto (il figliolo)", "#5a7aa8")));
            NoCol(Box("Ritagliato via", ph, new Vector3(0.02f, 0.02f, -0.015f), new Vector3(0.07f, 0.125f, -0.013f), paper));

            // le pillole della mamma sul mobiletto del bagno
            var pills = Group("Pillole della mamma", g);
            pills.position = new Vector3(BathX - IT * 0.5f - 0.2f, F0 + 0.8f, 2.5f);
            NoCol(Box("Flacone", pills, new Vector3(-0.025f, 0f, -0.025f), new Vector3(0.025f, 0.09f, 0.025f), orange));
            NoCol(Box("Tappo", pills, new Vector3(-0.027f, 0.09f, -0.027f), new Vector3(0.027f, 0.11f, 0.027f), paper));
            NoCol(Box("Pillola", pills, new Vector3(0.05f, 0f, 0.02f), new Vector3(0.062f, 0.008f, 0.032f), paper));
        }

        /// <summary>
        /// Il mobile della cucina (una credenza contro il piede del muro divisore) col cassetto aperto: dentro si vede il
        /// revolver di Giustino. Non si può prendere; lo prende il papà nella storia. Torna il revolver (il perno è
        /// sull'impugnatura, la canna verso +Z).
        /// </summary>
        static Transform RevolverCabinet(Transform f)
        {
            var g = Group("Mobile della cucina (il revolver)", f);
            float zf = DividerZ - 0.02f;                   // il fronte del piede del muro divisore (lato cucina)
            // la credenza: sotto le ante, sopra il vano del cassetto (il cassetto chiuso ne chiude il fronte)
            Box("Credenza (sotto)", g, new Vector3(7.45f, F0, zf - 0.45f), new Vector3(8.55f, F0 + 0.6f, zf), wood);
            Box("Credenza (fianco)", g, new Vector3(7.45f, F0 + 0.6f, zf - 0.45f), new Vector3(7.56f, F0 + 0.85f, zf), wood);
            Box("Credenza (fianco)", g, new Vector3(8.44f, F0 + 0.6f, zf - 0.45f), new Vector3(8.55f, F0 + 0.85f, zf), wood);
            Box("Credenza (fondo)", g, new Vector3(7.45f, F0 + 0.6f, zf - 0.05f), new Vector3(8.55f, F0 + 0.85f, zf), wood);
            Box("Piano", g, new Vector3(7.42f, F0 + 0.85f, zf - 0.48f), new Vector3(8.58f, F0 + 0.89f, zf), woodDark);
            Box("Anta", g, new Vector3(7.5f, F0 + 0.08f, zf - 0.47f), new Vector3(7.98f, F0 + 0.58f, zf - 0.45f), woodDark);
            Box("Anta", g, new Vector3(8.02f, F0 + 0.08f, zf - 0.47f), new Vector3(8.5f, F0 + 0.58f, zf - 0.45f), woodDark);
            // il cassetto (chiuso: si apre e si chiude; dentro il revolver)
            var drawerGo = new GameObject("Cassetto (il revolver)");
            drawerGo.transform.SetParent(g, false);
            drawerGo.transform.position = new Vector3(8f, F0 + 0.62f, zf - 0.04f);
            drawerGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);        // la sua Z guarda la cucina (verso cui si apre)
            Transform d = drawerGo.transform;
            Box("Fondo", d, new Vector3(-0.4f, 0f, 0.02f), new Vector3(0.4f, 0.015f, 0.4f), wood);
            Box("Fronte", d, new Vector3(-0.42f, 0f, 0.4f), new Vector3(0.42f, 0.17f, 0.44f), woodDark);
            Box("Lato", d, new Vector3(-0.4f, 0f, 0.02f), new Vector3(-0.38f, 0.14f, 0.4f), wood);
            Box("Lato", d, new Vector3(0.38f, 0f, 0.02f), new Vector3(0.4f, 0.14f, 0.4f), wood);
            Box("Retro", d, new Vector3(-0.4f, 0f, 0.02f), new Vector3(0.4f, 0.14f, 0.04f), wood);
            NoCol(Box("Pomello", d, new Vector3(-0.03f, 0.07f, 0.44f), new Vector3(0.03f, 0.1f, 0.47f), Flat("Ottone", "#c9a24a", 0.6f)));
            drawer = drawerGo.AddComponent<Drawer>();
            drawer.travel = 0.24f;

            var gun = Group("Revolver", d);
            gun.localPosition = new Vector3(0.05f, 0.04f, 0.22f);
            gun.localRotation = Quaternion.Euler(0f, 70f, 90f);  // sdraiato nel cassetto
            Material steel = Flat("Acciaio brunito", "#2a2c30", 0.6f), grip = Flat("Calcio di legno", "#5a3a22", 0.3f);
            NoCol(Box("Calcio", gun, new Vector3(-0.016f, -0.1f, -0.04f), new Vector3(0.016f, 0f, 0f), grip));
            NoCol(Box("Telaio", gun, new Vector3(-0.015f, -0.01f, -0.03f), new Vector3(0.015f, 0.035f, 0.07f), steel));
            NoCol(Box("Tamburo", gun, new Vector3(-0.022f, 0f, 0.015f), new Vector3(0.022f, 0.04f, 0.06f), steel));
            NoCol(Box("Canna", gun, new Vector3(-0.008f, 0.018f, 0.07f), new Vector3(0.008f, 0.034f, 0.2f), steel));
            NoCol(Box("Grilletto", gun, new Vector3(-0.004f, -0.04f, 0.005f), new Vector3(0.004f, -0.01f, 0.012f), steel));
            return gun;
        }
    }
}
