using System.Collections.Generic;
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
    /// Capitolo 2 – la casa in mezzo al grano. BLOCK OUT: misure vere, volumi semplici a tinta unita (muri grigi, mobili
    /// arancioni, vetri azzurri come negli schizzi), porte che si aprono, NavMesh, segnaposti della storia.
    ///
    /// Nord (+Z) è l'alto degli schizzi. La casa va da x 0 a 13 e da z 0 (facciata col portone) a 8 (porta sul retro),
    /// due piani. Il cortile recintato va da x -20 a 33 e da z -24 a 22; il cancello è davanti al portone (24 m), da lì una
    /// strada sterrata dritta verso sud in mezzo al grano. Erbetta su tutto il prato, cuccia del cane a ovest vicino al recinto, la macchina davanti a sinistra.
    ///
    /// Piano terra (da ovest a est): bagno (con finestra) e scabuzzino dietro; le scale chiuse dal cancelletto; il
    /// corridoio dall'ingresso alla porta secondaria; il muro divisore, il salotto (divano verso la TV, due finestre a
    /// est) e la cucina con l'isola nell'angolo davanti. Il primo piano c'è ma è vuoto: per ora non ci si sale.
    ///
    /// Menu: FantaLandia Messa > Crea capitolo 2 (la casa, block out).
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
        const float GateX0 = 3.4f, GateX1 = 6.2f;
        // lo spiazzo di ghiaia davanti a casa (circa tre macchine di lunghezza) e la cuccia (vicino al recinto ovest)
        const float ParkX0 = -6.5f, ParkX1 = 7.5f, ParkZ0 = -9.5f, ParkZ1 = -2.2f;
        static readonly Vector3 KennelPos = new Vector3(YardX0 + 1.6f, 0.02f, 3.9f);

        static Material wallOut, wallIn, floorWood, floorTile, ceiling, furniture, furnitureDark, appliance, doorMat, glassMat, roofMat,
                        grassMat, gravelMat, dirtMat, fieldMat, fenceMat, kennelMat;
        static readonly List<HorrorDoor> doors = new List<HorrorDoor>();

        [MenuItem("FantaLandia Messa/Crea capitolo 2 (la casa, block out)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            doors.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorVisuals.ConfigurePipeline();
            Materials();

            var world = new GameObject("Mondo").transform;
            ChurchSceneBuilder.Sky();
            Ground(Group("Grano, cortile e strada", world));
            Fence(Group("Recinto e cancello", world));
            var house = Group("Casa", world);
            Structure(Group("Struttura", house));
            Furniture(Group("Mobili (volumi)", house));
            Lights(Group("Luci", house));
            Yard(Group("Cortile", world), out Vector3 carSide);
            BuildNavMesh();

            // --- personaggi
            Dictionary<string, GameObject> cast = MessaCast.BuildAll();
            var people = Group("Personaggi", world);
            var mom = HorrorTestSceneBuilder.BuildNpc(people, cast["marilu"], "Marilù", "marilu", carSide, 0f);
            mom.GetComponent<NpcActor>().keepPersonalSpace = false;
            ChurchSceneBuilder.Player(cast["figliolo"], new Vector3(5.6f, 0.06f, -4.6f), 0f);
            Markers(Group("Segnaposti della storia", world));

            MessaSky.Clouds(world);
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

            new GameObject("Regia capitolo 2").AddComponent<HomeDirector>();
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
            Debug.Log("[FantaLandia Messa] Capitolo 2 (block out) creato: " + ScenePath);
        }

        // ------------------------------------------------------------------ materiali (tinte unite da block out)

        static Material Flat(string name, string hex, float smooth = 0.1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return EditorAssetUtil.Mat("Cap2 " + name, c, smooth);
        }

        static void Materials()
        {
            wallOut = Flat("Muro esterno", "#b9b4ab");
            wallIn = Flat("Muro interno", "#dcd8cf");
            floorWood = Flat("Pavimento", "#8c7a66");
            floorTile = Flat("Pavimento bagno", "#9fb3b8");
            ceiling = Flat("Soffitto", "#ece9e2");
            furniture = Flat("Mobili", "#e0963c");           // arancione come i post-it degli schizzi
            furnitureDark = Flat("Mobili scuri", "#a86424");
            appliance = Flat("Elettrodomestici", "#e8e8e8", 0.4f);
            doorMat = Flat("Porte", "#5c4030");
            glassMat = EditorAssetUtil.Glass("Cap2 Vetro", new Color(0.36f, 0.88f, 0.9f), 0.35f);
            roofMat = Flat("Tetto", "#6b5249");
            grassMat = Flat("Erbetta", "#6f9443");
            gravelMat = Flat("Ghiaia", "#9d968b");
            dirtMat = Flat("Sterrato", "#8a7356");
            fieldMat = Flat("Terra del campo", "#a88f55");
            fenceMat = Flat("Recinto", "#8a6f50");
            kennelMat = Flat("Cuccia", "#e0963c");
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ terreno

        static void Ground(Transform g)
        {
            // la terra sotto il grano, il prato del cortile, la strada sterrata verso sud
            Floor("Terra del campo", g, new Vector3(-160f, -0.3f, -230f), new Vector3(170f, 0f, 160f), fieldMat, Surface.Grass);
            Floor("Prato del cortile", g, new Vector3(YardX0, 0f, YardZ0), new Vector3(YardX1, 0.02f, YardZ1), grassMat, Surface.Grass);
            Floor("Strada sterrata", g, new Vector3(GateX0 + 0.1f, 0f, -220f), new Vector3(GateX1 - 0.1f, 0.03f, YardZ0), dirtMat, Surface.Gravel);

            // il grano tutto intorno (non sulla strada né nel cortile)
            const float E = 110f, gap = 0.6f;
            var rects = new[]
            {
                new Vector4(-E, -E - 60f, YardX0 - gap, E),                       // ovest
                new Vector4(YardX1 + gap, -E - 60f, E, E),                        // est
                new Vector4(YardX0 - gap, YardZ1 + gap, YardX1 + gap, E),         // nord, dietro casa
                new Vector4(YardX0 - gap, -E - 60f, GateX0 - gap, YardZ0 - gap),  // sud, a sinistra della strada
                new Vector4(GateX1 + gap, -E - 60f, YardX1 + gap, YardZ0 - gap),  // sud, a destra della strada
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
                new Vector4(GateX0 - 0.2f, YardZ0, GateX1 + 0.2f, ParkZ0 - 0.2f),             // il vialetto dal cancello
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
            Box("Pilastro del cancello", g, new Vector3(GateX0 - 0.15f, 0f, YardZ0 - 0.15f), new Vector3(GateX0 + 0.05f, 1.65f, YardZ0 + 0.15f), wallOut);
            Box("Pilastro del cancello", g, new Vector3(GateX1 - 0.05f, 0f, YardZ0 - 0.15f), new Vector3(GateX1 + 0.15f, 1.65f, YardZ0 + 0.15f), wallOut);
            DoorLeaf(g, "Cancello (anta sinistra)", new Vector3(GateX0 + 0.07f, 0.05f, YardZ0), 0f, leaf - 0.06f, 1.4f, 0.05f, fenceMat);
            DoorLeaf(g, "Cancello (anta destra)", new Vector3(GateX1 - 0.07f, 0.05f, YardZ0), 180f, leaf - 0.06f, 1.4f, 0.05f, fenceMat);
        }

        // ------------------------------------------------------------------ la casa: muri, solai, scale, tetto, porte

        static Opening D(float center, float width) => new Opening(center - width * 0.5f, center + width * 0.5f, F0, F0 + 2.15f, OpeningKind.Door);
        static Opening W(float center, float width, float sill = 0.9f, float top = 2.2f) => new Opening(center - width * 0.5f, center + width * 0.5f, F0 + sill, F0 + top, OpeningKind.Window);
        static Opening W1(float center, float width) => new Opening(center - width * 0.5f, center + width * 0.5f, F1 + 0.9f, F1 + 2.1f, OpeningKind.Window);

        static void Structure(Transform s)
        {
            float h = F2;                      // i muri esterni salgono da terra fino al tetto
            float zi0 = Z0 + ET, zi1 = Z1 - ET, xi0 = X0 + ET, xi1 = X1 - ET;

            // fondamenta e pavimenti
            Box("Fondamenta", s, new Vector3(X0, -0.3f, Z0), new Vector3(X1, F0 - 0.02f, Z1), wallOut);
            Floor("Pavimento bagno", s, new Vector3(xi0, F0 - 0.02f, zi0), new Vector3(BathX, F0, ClosetZ), floorTile, Surface.Concrete);
            Floor("Pavimento scabuzzino", s, new Vector3(xi0, F0 - 0.02f, ClosetZ), new Vector3(BathX, F0, zi1), floorWood, Surface.Wood);
            Floor("Pavimento (ingresso, salotto, cucina)", s, new Vector3(BathX, F0 - 0.02f, zi0), new Vector3(xi1, F0, zi1), floorWood, Surface.Wood);

            // muri esterni (piano terra + primo piano in un pezzo solo)
            Wall(s, "Facciata (portone)", true, Z0 + ET * 0.5f, X0, X1, 0f, h, ET, wallOut,
                 new[] { D(4.95f, 1.0f), W(6.4f, 1.1f), W1(1.6f, 1.0f), W1(6.4f, 1.0f), W1(10.6f, 1.2f) }, glassMat);
            Wall(s, "Retro (porta secondaria)", true, Z1 - ET * 0.5f, X0, X1, 0f, h, ET, wallOut,
                 new[] { D(5.1f, 0.9f), W(6.45f, 1.0f), W1(1.6f, 1.0f), W1(9.5f, 1.2f) }, glassMat);
            Wall(s, "Lato ovest (bagno)", false, X0 + ET * 0.5f, Z0 + ET, Z1 - ET, 0f, h, ET, wallOut,
                 new[] { W(1.5f, 0.7f, 1.25f, 2.05f), W1(4f, 1.0f) }, glassMat);
            Wall(s, "Lato est (salotto)", false, X1 - ET * 0.5f, Z0 + ET, Z1 - ET, 0f, h, ET, wallOut,
                 new[] { W(4.2f, 1.1f), W(6.85f, 1.1f), W1(2f, 1.0f), W1(6f, 1.0f) }, glassMat);

            // muri interni del piano terra
            float ih = F1 - SlabT - F0;
            Wall(s, "Muro bagno/scabuzzino - scale", false, BathX, zi0, zi1, F0, ih, IT, wallIn,
                 new[] { new Opening(0.62f, 1.38f, 0f, 2.1f, OpeningKind.Door), new Opening(5.95f, 6.7f, 0f, 2.1f, OpeningKind.Door) });
            Wall(s, "Muro bagno - scabuzzino", true, ClosetZ, xi0, BathX - IT * 0.5f, F0, ih, IT, wallIn, null);
            Wall(s, "Muro delle scale (lato corridoio)", false, StairX1 + IT * 0.5f, StairZ0, StairZ1, F0, ih, IT, wallIn, null);
            Wall(s, "Muro divisore", false, DividerX, DividerZ, zi1, F0, ih, IT, wallIn, null);
            Wall(s, "Muro divisore (piede)", true, DividerZ + IT * 0.5f, DividerX - IT * 0.5f, DividerX + 1.0f, F0, ih, IT, wallIn, null);

            // solaio del primo piano (col buco delle scale) e soffitto del primo piano
            Rect stairHole = new Rect(StairX0, StairZ0 + 0.9f, StairX1 + IT - StairX0, StairZ1 - StairZ0 - 0.9f);
            Slab(s, "Solaio del primo piano", xi0, xi1, zi0, zi1, F1 - SlabT, F1, ceiling, stairHole);
            Box("Soffitto del primo piano", s, new Vector3(xi0, F2 - 0.15f, zi0), new Vector3(xi1, F2, zi1), ceiling);

            // le scale (piene, salgono verso il retro) e il parapetto attorno al buco di sopra
            Stairs(s, "Scale per il primo piano", false, StairZ0, 1, StairX0, StairX1, F0, Steps, StepRise, StepRun, F0 - 0.02f, floorWood, Surface.Wood);
            Box("Parapetto (lato corridoio)", s, new Vector3(StairX1, F1, stairHole.yMin), new Vector3(StairX1 + IT, F1 + 1f, StairZ1), wallIn);
            Box("Parapetto (davanti)", s, new Vector3(StairX0, F1, stairHole.yMin - IT), new Vector3(StairX1 + IT, F1 + 1f, stairHole.yMin), wallIn);
            Box("Parapetto (lato bagno)", s, new Vector3(StairX0 - IT, F1, stairHole.yMin), new Vector3(StairX0, F1 + 1f, StairZ1), wallIn);

            // il cancelletto in fondo alle scale (chiuso)
            var gate = DoorLeaf(s, "Cancelletto delle scale", new Vector3(StairX0 + 0.02f, F0 + 0.02f, StairZ0 - 0.06f), 0f, StairX1 - StairX0 - 0.04f, 0.95f, 0.04f, furnitureDark);
            gate.locked = true;
            gate.lockedText = "Il cancelletto è chiuso";

            // le porte
            DoorLeaf(s, "Porta d'entrata", new Vector3(4.95f - 0.5f, F0 + 0.01f, Z0 + ET * 0.5f), 0f, 1.0f, 2.14f, 0.06f, doorMat);
            DoorLeaf(s, "Porta secondaria (sul retro)", new Vector3(5.1f - 0.45f, F0 + 0.01f, Z1 - ET * 0.5f), 0f, 0.9f, 2.14f, 0.06f, doorMat);
            // nei muri lungo Z: con yaw -90 l'anta va verso +Z dal cardine
            DoorLeaf(s, "Porta bagno", new Vector3(BathX, F0 + 0.01f, 0.62f), -90f, 0.76f, 2.09f, 0.05f, doorMat);
            DoorLeaf(s, "Porta scabuzzino", new Vector3(BathX, F0 + 0.01f, 5.95f), -90f, 0.75f, 2.09f, 0.05f, doorMat);

            // gradini fuori dalle porte e tetto
            Floor("Gradino del portone", s, new Vector3(4.2f, 0f, Z0 - 0.9f), new Vector3(5.7f, F0 - 0.07f, Z0), wallOut, Surface.Concrete);
            Floor("Gradino della porta sul retro", s, new Vector3(4.45f, 0f, Z1), new Vector3(5.75f, F0 - 0.07f, Z1 + 0.8f), wallOut, Surface.Concrete);
            SteppedRoof(s, "Tetto", X0 - 0.4f, X1 + 0.4f, Z0 - 0.4f, Z1 + 0.4f, F2, 9, 0.3f, true, roofMat, wallOut);
        }

        /// <summary>
        /// Un'anta che si apre (HorrorDoor): il cardine in 'hinge', l'anta va lungo la X locale (ruotata di 'yaw').
        /// </summary>
        static HorrorDoor DoorLeaf(Transform parent, string name, Vector3 hingePos, float yaw, float width, float height, float thick, Material m)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = hingePos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var hinge = new GameObject("Cardine").transform;
            hinge.SetParent(root.transform, false);
            Box("Anta", hinge, new Vector3(0f, 0f, -thick * 0.5f), new Vector3(width, height, thick * 0.5f), m);
            Box("Maniglia", hinge, new Vector3(width - 0.14f, height * 0.47f, -thick * 0.5f - 0.05f), new Vector3(width - 0.06f, height * 0.47f + 0.04f, thick * 0.5f + 0.05f), appliance);
            var door = root.AddComponent<HorrorDoor>();
            door.hinge = hinge;
            door.hingeSign = 1f;
            HorrorTestSceneBuilder.SetLayer(root, HorrorTestSceneBuilder.DoorLayer);
            doors.Add(door);
            return door;
        }

        // ------------------------------------------------------------------ mobili (volumi)

        static GameObject Vol(Transform g, string name, float x0, float z0, float x1, float z1, float y0, float y1, Material m = null) =>
            Box(name, g, new Vector3(x0, F0 + y0, z0), new Vector3(x1, F0 + y1, z1), m != null ? m : furniture);

        static void Furniture(Transform f)
        {
            float xi0 = X0 + ET, xi1 = X1 - ET, zi0 = Z0 + ET, zi1 = Z1 - ET;

            // salotto: il divano guarda la TV (est), tavolino in mezzo
            var liv = Group("Salotto", f);
            Vol(liv, "Divano (seduta)", 9.25f, 4.9f, 10.15f, 6.9f, 0f, 0.45f);
            Vol(liv, "Divano (schienale)", 9.25f, 4.9f, 9.5f, 6.9f, 0.45f, 0.9f);
            Vol(liv, "Divano (bracciolo)", 9.5f, 4.9f, 10.15f, 5.1f, 0.45f, 0.62f);
            Vol(liv, "Divano (bracciolo)", 9.5f, 6.7f, 10.15f, 6.9f, 0.45f, 0.62f);
            Vol(liv, "Tavolino", 10.6f, 5.4f, 11.3f, 6.4f, 0f, 0.42f, furnitureDark);
            Vol(liv, "Mobile TV", 12.25f, 5.05f, xi1, 6.15f, 0f, 0.5f, furnitureDark);
            Vol(liv, "TV", 12.35f, 5.25f, 12.7f, 5.95f, 0.5f, 1.05f, appliance);
            Vol(liv, "Tappeto", 9.0f, 4.6f, 11.9f, 7.2f, 0f, 0.012f, furnitureDark);

            // cucina con l'isola
            var kit = Group("Cucina", f);
            Vol(kit, "Bancone lungo la facciata", 8.95f, zi0, xi1, zi0 + 0.62f, 0f, 0.9f);
            Vol(kit, "Bancone lungo il lato est", xi1 - 0.62f, zi0 + 0.62f, xi1, 2.9f, 0f, 0.9f);
            Vol(kit, "Pensili", 8.95f, zi0, xi1, zi0 + 0.35f, 1.45f, 2.15f);
            Vol(kit, "Frigorifero", 8.3f, zi0, 8.92f, zi0 + 0.68f, 0f, 1.85f, appliance);
            Vol(kit, "Fornelli", 10.6f, zi0 + 0.05f, 11.3f, zi0 + 0.57f, 0.9f, 0.93f, appliance);
            Vol(kit, "Isola", 9.7f, 1.95f, 11.5f, 2.85f, 0f, 0.92f);
            Vol(kit, "Sgabello", 10.1f, 3.05f, 10.45f, 3.4f, 0f, 0.65f, furnitureDark);
            Vol(kit, "Sgabello", 10.85f, 3.05f, 11.2f, 3.4f, 0f, 0.65f, furnitureDark);

            // bagno
            var bath = Group("Bagno", f);
            Vol(bath, "Water", xi0, 2.55f, xi0 + 0.65f, 2.95f, 0f, 0.42f, appliance);
            Vol(bath, "Lavandino", xi0, 3.4f, xi0 + 0.5f, 4.0f, 0f, 0.85f, appliance);
            Vol(bath, "Specchio", xi0, 3.45f, xi0 + 0.03f, 3.95f, 1.1f, 1.8f, glassMat);
            Vol(bath, "Vasca", xi0, ClosetZ - IT * 0.5f - 0.75f, xi0 + 1.7f, ClosetZ - IT * 0.5f, 0f, 0.55f, appliance);
            Vol(bath, "Mobiletto", BathX - IT * 0.5f - 0.4f, 2.0f, BathX - IT * 0.5f, 2.8f, 0f, 0.8f);

            // scabuzzino: scaffali e scatoloni
            var cl = Group("Scabuzzino", f);
            Vol(cl, "Scaffale", xi0, ClosetZ + 0.1f, xi0 + 0.45f, zi1, 0f, 2.0f);
            Vol(cl, "Scaffale (dietro)", xi0 + 0.45f, zi1 - 0.4f, BathX - IT * 0.5f - 0.6f, zi1, 0f, 1.6f);
            Vol(cl, "Scatolone", 1.6f, 6.4f, 2.1f, 6.85f, 0f, 0.45f, furnitureDark);
            Vol(cl, "Scopa e secchio", 2.35f, 7.3f, 2.75f, zi1, 0f, 1.3f, furnitureDark);

            // ingresso e corridoio
            var hall = Group("Ingresso", f);
            Vol(hall, "Attaccapanni", StairX1 + IT, 0.35f, StairX1 + IT + 0.3f, 0.95f, 0f, 1.8f, furnitureDark);
            Vol(hall, "Scarpiera", DividerX - 0.45f, 4.2f, DividerX - IT * 0.5f, 5.3f, 0f, 0.9f);
            Vol(hall, "Tappetino d'ingresso", 4.45f, zi0 + 0.05f, 5.45f, zi0 + 0.7f, 0f, 0.012f, furnitureDark);
        }

        static void Lights(Transform g)
        {
            float y = F1 - SlabT - 0.35f;
            PointLight(g, "Luce salotto", new Vector3(10.2f, y, 5.8f), 7f, 1.1f, Warm, true);
            PointLight(g, "Luce cucina", new Vector3(10.6f, y, 2.0f), 6f, 1.0f, Warm, false);
            PointLight(g, "Luce ingresso", new Vector3(5.8f, y, 2.5f), 6f, 0.8f, Warm, false);
            PointLight(g, "Luce corridoio sul retro", new Vector3(5.6f, y, 6.6f), 5f, 0.6f, Warm, false);
            PointLight(g, "Luce bagno", new Vector3(1.6f, y, 3f), 5f, 0.8f, Color.white, false);
            PointLight(g, "Luce scabuzzino", new Vector3(1.6f, y, 6.8f), 3f, 0.4f, Warm, false);
        }

        // ------------------------------------------------------------------ cortile: macchina, cuccia, vialetto

        static void Yard(Transform g, out Vector3 carSide)
        {
            // vialetto di ghiaia: dal cancello alla macchina e al portone
            Floor("Ghiaia del vialetto (dal cancello)", g, new Vector3(GateX0, 0.02f, YardZ0), new Vector3(GateX1, 0.035f, ParkZ0), gravelMat, Surface.Gravel);
            Floor("Ghiaia davanti a casa (posto macchina)", g, new Vector3(ParkX0, 0.02f, ParkZ0), new Vector3(ParkX1, 0.035f, ParkZ1), gravelMat, Surface.Gravel);
            Floor("Ghiaia verso il portone", g, new Vector3(4.2f, 0.02f, ParkZ1), new Vector3(5.7f, 0.035f, Z0 - 0.9f), gravelMat, Surface.Gravel);

            // la macchina della mamma (muso verso est, come nello schizzo)
            var car = HouseKit.Place(CarBuilder.MomCar(), g, new Vector3(1.2f, 0.035f, -3.8f), 0f);
            car.name = "Macchina della mamma";
            carSide = new Vector3(0.6f, 0.035f, -2.35f);        // lato guida (nord)

            // la cuccia del cane sull'erbetta
            var k = Group("Cuccia del cane", g);
            k.localPosition = KennelPos;
            Part(k, "Corpo", new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 1.1f), kennelMat, true);
            Part(k, "Tetto", new Vector3(0f, 0.86f, 0f), new Vector3(1.1f, 0.12f, 1.3f), roofMat, true);
            Part(k, "Ingresso (buio)", new Vector3(0.452f, 0.3f, 0f), new Vector3(0.01f, 0.5f, 0.42f), Flat("Buio", "#1a1512"), false);
            Part(k, "Ciotola", new Vector3(0.85f, 0.04f, 0.45f), new Vector3(0.24f, 0.08f, 0.24f), appliance, false);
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

        static void Markers(Transform g)
        {
            void M(string name, Vector3 p)
            {
                var t = new GameObject(name).transform;
                t.SetParent(g, false);
                t.position = p;
            }
            M("Inizio: davanti alla macchina", new Vector3(5.6f, 0f, -4.6f));
            M("Mamma: lato guida", new Vector3(0.6f, 0f, -2.35f));
            M("Cancello", new Vector3((GateX0 + GateX1) * 0.5f, 0f, YardZ0));
            M("Strada (lontano, verso sud)", new Vector3((GateX0 + GateX1) * 0.5f, 0f, -60f));
            M("Portone (fuori)", new Vector3(4.95f, 0f, -1.4f));
            M("Portone (dentro)", new Vector3(4.95f, F0, 1.0f));
            M("Porta secondaria (fuori)", new Vector3(5.1f, 0f, Z1 + 1.4f));
            M("Cuccia del cane", KennelPos + new Vector3(0.9f, -0.02f, 0f));
            M("Divano", new Vector3(9.8f, F0, 5.9f));
            M("TV", new Vector3(12.5f, F0, 5.6f));
            M("Cucina: isola", new Vector3(10.6f, F0, 3.3f));
            M("Cucina: fornelli", new Vector3(10.95f, F0, 1.2f));
            M("Bagno", new Vector3(1.6f, F0, 2.5f));
            M("Scabuzzino", new Vector3(1.8f, F0, 6.8f));
            M("Cancelletto delle scale", new Vector3((StairX0 + StairX1) * 0.5f, F0, StairZ0 - 0.6f));
            M("Primo piano (in cima alle scale)", new Vector3((StairX0 + StairX1) * 0.5f, F1, StairZ1 + 0.6f));
        }
    }
}
