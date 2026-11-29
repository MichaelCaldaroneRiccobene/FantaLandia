using System.Collections.Generic;
using FantaLandia.EditorTools;
using UnityEditor;
using UnityEngine;

namespace FantaLandia.Horror.EditorTools
{
    /// <summary>
    /// Utilitarie anni '90 "vere" (non a cubetti): la carrozzeria è una superficie liscia costruita a sezioni lungo la
    /// macchina (fiancata con la cintura, padiglione rastremato, cofano, parabrezza inclinato, portellone), con i
    /// passaruota ricavati nella fiancata. Vetri trasparenti, interni scuri, ruote tonde con pneumatico e cerchio a
    /// cinque razze, paraurti, fari, fanali, mascherina, specchietti, maniglie, targhe, tergicristalli, antenna.
    /// Il muso guarda +X, il perno è al centro sotto le ruote. Salva i prefab dove li cerca VoxelFurniture.Get.
    /// </summary>
    public static class SmoothCars
    {
        const float L = 3.72f, HalfL = L * 0.5f;
        const float WheelR = 0.31f, WheelY = 0.31f, ArchR = 0.37f;
        static readonly float[] WheelX = { -1.18f, 1.22f };
        const float TrackZ = 0.70f;

        public static GameObject Hatchback(string name, string paintHex, int variant)
        {
            ColorUtility.TryParseHtmlString(paintHex, out Color paint);
            bool rusty = variant == 2 || variant == 5, rack = variant == 1 || variant == 4;
            Material paintM = Paint("Vernice " + name, paint, rusty ? 0.45f : 0.7f);
            Material glassM = EditorAssetUtil.Glass("Auto vetro scuro", new Color(0.16f, 0.22f, 0.27f), 0.5f);
            Material interiorM = EditorAssetUtil.Mat("Auto interni", new Color(0.13f, 0.135f, 0.15f), 0.15f);
            Material seatM = EditorAssetUtil.Mat("Auto sedili", new Color(0.24f, 0.26f, 0.3f), 0.1f);
            Material plasticM = EditorAssetUtil.Mat("Auto plastica nera", new Color(0.09f, 0.09f, 0.1f), 0.3f);
            Material rubberM = EditorAssetUtil.Mat("Auto pneumatico", new Color(0.05f, 0.05f, 0.055f), 0.15f);
            Material rimM = Metal("Auto cerchio", new Color(0.72f, 0.74f, 0.76f), 0.75f);
            Material chromeM = Metal("Auto cromo", new Color(0.82f, 0.84f, 0.86f), 0.92f);
            Material lensM = EditorAssetUtil.Mat("Auto faro", new Color(0.86f, 0.88f, 0.9f), 0.95f);
            Material redM = EditorAssetUtil.Mat("Auto fanale rosso", new Color(0.55f, 0.04f, 0.05f), 0.9f);
            Material amberM = EditorAssetUtil.Mat("Auto freccia", new Color(0.85f, 0.45f, 0.1f), 0.9f);
            Material plateM = EditorAssetUtil.Mat("Auto targa", new Color(0.9f, 0.88f, 0.78f), 0.4f);

            var root = new GameObject(name);
            // --- carrozzeria
            Mesh body = SaveMesh(BodyMesh(name), name + " Carrozzeria");
            var bodyGo = new GameObject("Carrozzeria");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = body;
            bodyGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { paintM, glassM, interiorM };

            // --- ruote
            Mesh tyre = SaveMesh(TyreMesh(), "Auto pneumatico"), rim = SaveMesh(RimMesh(), "Auto cerchio");
            foreach (float x in WheelX)
                foreach (int side in new[] { -1, 1 })
                {
                    var w = new GameObject("Ruota");
                    w.transform.SetParent(root.transform, false);
                    w.transform.localPosition = new Vector3(x, WheelY, side * TrackZ);
                    w.transform.localRotation = Quaternion.Euler(0f, side < 0 ? 180f : 0f, 0f); // il cerchio guarda fuori
                    w.AddComponent<MeshFilter>().sharedMesh = tyre;
                    w.AddComponent<MeshRenderer>().sharedMaterial = rubberM;
                    var r = new GameObject("Cerchio");
                    r.transform.SetParent(w.transform, false);
                    r.AddComponent<MeshFilter>().sharedMesh = rim;
                    r.AddComponent<MeshRenderer>().sharedMaterial = rimM;
                    // cinque razze e il mozzo
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * 72f;
                        var spoke = Part(r, "Razza", rimM, Vector3.zero, new Vector3(0.13f, 0.045f, 0.02f));
                        spoke.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                        spoke.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0.12f, 0f, 0.085f);
                    }
                    var hub = Part(r, "Mozzo", chromeM, new Vector3(0f, 0f, 0.09f), new Vector3(0.06f, 0.06f, 0.03f), true);
                    // il buio del passaruota dietro la ruota
                    Part(root, "Passaruota", plasticM, new Vector3(x, WheelY + 0.08f, side * 0.6f), new Vector3(0.78f, 0.5f, 0.02f));
                }

            // --- davanti: paraurti, mascherina, fari, frecce, targa, stemma
            Part(root, "Paraurti davanti", plasticM, new Vector3(HalfL - 0.04f, 0.33f, 0f), new Vector3(0.14f, 0.2f, 1.56f), true);
            Part(root, "Mascherina", plasticM, new Vector3(HalfL - 0.01f, 0.6f, 0f), new Vector3(0.04f, 0.12f, 0.62f));
            for (int k = -2; k <= 2; k++) Part(root, "Listello", chromeM, new Vector3(HalfL + 0.005f, 0.6f + k * 0.022f, 0f), new Vector3(0.01f, 0.008f, 0.6f));
            foreach (int s in new[] { -1, 1 })
            {
                Part(root, "Faro", lensM, new Vector3(HalfL - 0.03f, 0.62f, s * 0.52f), new Vector3(0.05f, 0.13f, 0.34f), true);
                Part(root, "Parabola", chromeM, new Vector3(HalfL - 0.02f, 0.62f, s * 0.47f), new Vector3(0.04f, 0.07f, 0.1f));
                Part(root, "Freccia", amberM, new Vector3(HalfL - 0.06f, 0.62f, s * 0.73f), new Vector3(0.07f, 0.1f, 0.06f), true);
                Part(root, "Fendinebbia", lensM, new Vector3(HalfL + 0.025f, 0.33f, s * 0.55f), new Vector3(0.02f, 0.06f, 0.14f));
            }
            Part(root, "Targa davanti", plateM, new Vector3(HalfL + 0.035f, 0.34f, 0f), new Vector3(0.01f, 0.11f, 0.5f));
            Part(root, "Stemma", chromeM, new Vector3(HalfL + 0.01f, 0.6f, 0f), new Vector3(0.02f, 0.05f, 0.07f));

            // --- dietro: paraurti, fanali (stop, freccia, retromarcia), targa, scarico, tergilunotto, maniglia
            Part(root, "Paraurti dietro", plasticM, new Vector3(-HalfL + 0.04f, 0.35f, 0f), new Vector3(0.14f, 0.22f, 1.56f), true);
            foreach (int s in new[] { -1, 1 })
            {
                Part(root, "Fanale", redM, new Vector3(-HalfL + 0.06f, 0.82f, s * 0.6f), new Vector3(0.06f, 0.2f, 0.26f), true);
                Part(root, "Freccia dietro", amberM, new Vector3(-HalfL + 0.055f, 0.93f, s * 0.6f), new Vector3(0.06f, 0.05f, 0.26f));
                Part(root, "Retromarcia", lensM, new Vector3(-HalfL + 0.055f, 0.73f, s * 0.53f), new Vector3(0.06f, 0.04f, 0.1f));
            }
            Part(root, "Targa dietro", plateM, new Vector3(-HalfL + 0.02f, 0.62f, 0f), new Vector3(0.01f, 0.11f, 0.5f));
            Part(root, "Maniglia portellone", chromeM, new Vector3(-HalfL + 0.05f, 0.76f, 0f), new Vector3(0.03f, 0.03f, 0.2f));
            var exhaust = Part(root, "Scarico", chromeM, new Vector3(-HalfL - 0.02f, 0.22f, 0.45f), new Vector3(0.14f, 0.06f, 0.06f));
            exhaust.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            exhaust.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            exhaust.transform.localScale = new Vector3(0.06f, 0.07f, 0.06f);
            var rearWiper = Part(root, "Tergilunotto", plasticM, new Vector3(-1.66f, 1.08f, 0.05f), new Vector3(0.015f, 0.015f, 0.36f));
            rearWiper.transform.localRotation = Quaternion.Euler(0f, 0f, -55f) * Quaternion.Euler(20f, 0f, 0f);

            // --- fianchi: modanatura, maniglie, specchietti
            foreach (int s in new[] { -1, 1 })
            {
                // la modanatura sta tra i due passaruota (prima attraversava le ruote)
                float m0 = WheelX[0] + ArchR + 0.04f, m1 = WheelX[1] - ArchR - 0.04f;
                Part(root, "Modanatura", plasticM, new Vector3((m0 + m1) * 0.5f, 0.5f, s * (HalfWidth(0f) + 0.008f)), new Vector3(m1 - m0, 0.05f, 0.02f), true);
                // le giunture delle portiere (fessure scure sulla fiancata)
                foreach (float x in new[] { 0.86f, -0.27f, -0.95f })
                {
                    float y0 = Bottom(x) + 0.09f, y1 = 0.86f;
                    Part(root, "Giuntura portiera", plasticM, new Vector3(x, (y0 + y1) * 0.5f, s * (HalfWidth(x) + 0.001f)), new Vector3(0.008f, y1 - y0, 0.004f));
                }
                Part(root, "Giuntura sotto i vetri", plasticM, new Vector3(-0.04f, 0.875f, s * (HalfWidth(0f) + 0.001f)), new Vector3(1.84f, 0.008f, 0.004f));
                foreach (float hx in new[] { -0.14f, -0.84f }) // una maniglia per portiera, verso il fondo della portiera
                    Part(root, "Maniglia", chromeM, new Vector3(hx, 0.8f, s * (HalfWidth(hx) + 0.012f)), new Vector3(0.14f, 0.028f, 0.025f), true);
                Part(root, "Specchietto", paintM, new Vector3(0.84f, 0.98f, s * 0.86f), new Vector3(0.1f, 0.1f, 0.16f), true);
                Part(root, "Specchio", glassM, new Vector3(0.79f, 0.98f, s * 0.88f), new Vector3(0.01f, 0.08f, 0.12f));
                Part(root, "Braccio specchietto", plasticM, new Vector3(0.86f, 0.94f, s * 0.77f), new Vector3(0.06f, 0.03f, 0.08f));
            }
            // --- tergicristalli e antenna
            foreach (float z in new[] { -0.32f, 0.18f })
            {
                var wiper = Part(root, "Tergicristallo", plasticM, new Vector3(0.9f, 0.92f, z), new Vector3(0.015f, 0.015f, 0.48f));
                wiper.transform.localRotation = Quaternion.Euler(0f, -8f, 0f) * Quaternion.Euler(0f, 0f, 38f);
            }
            var antenna = Part(root, "Antenna", plasticM, new Vector3(-0.85f, 1.6f, 0.45f), new Vector3(0.008f, 0.4f, 0.008f));
            antenna.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            if (rack)
                foreach (int s in new[] { -1, 1 })
                {
                    Part(root, "Barra tetto", plasticM, new Vector3(-0.35f, 1.47f, s * 0.52f), new Vector3(1.25f, 0.035f, 0.04f));
                    foreach (float x in new[] { -0.92f, 0.22f }) Part(root, "Piede barra", plasticM, new Vector3(x, 1.44f, s * 0.52f), new Vector3(0.06f, 0.05f, 0.06f));
                }
            if (rusty) // un po' di ruggine sui brancardi e sui passaruota
                for (int k = 0; k < 9; k++)
                {
                    float x = Mathf.Lerp(-1.5f, 1.5f, (k * 0.37f) % 1f);
                    int s = k % 2 == 0 ? 1 : -1;
                    Part(root, "Ruggine", EditorAssetUtil.Mat("Auto ruggine", new Color(0.42f, 0.24f, 0.13f), 0.05f),
                         new Vector3(x, 0.3f + (k % 3) * 0.04f, s * (0.795f + 0.004f)), new Vector3(0.06f + (k % 4) * 0.03f, 0.04f, 0.01f));
                }

            // --- dentro: sedili, divanetto, cruscotto, volante, leva del cambio
            foreach (int s in new[] { -1, 1 })
            {
                Part(root, "Seduta", seatM, new Vector3(0.05f, 0.58f, s * 0.36f), new Vector3(0.5f, 0.14f, 0.46f));
                var back = Part(root, "Schienale", seatM, new Vector3(-0.22f, 0.9f, s * 0.36f), new Vector3(0.12f, 0.6f, 0.46f));
                back.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                Part(root, "Poggiatesta", seatM, new Vector3(-0.3f, 1.25f, s * 0.36f), new Vector3(0.1f, 0.18f, 0.26f));
            }
            Part(root, "Divanetto", seatM, new Vector3(-0.95f, 0.58f, 0f), new Vector3(0.5f, 0.14f, 1.2f));
            var bench = Part(root, "Schienale dietro", seatM, new Vector3(-1.2f, 0.86f, 0f), new Vector3(0.12f, 0.52f, 1.2f));
            bench.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);
            Part(root, "Cruscotto", interiorM, new Vector3(0.72f, 0.9f, 0f), new Vector3(0.36f, 0.2f, 1.36f));
            var wheelS = Part(root, "Volante", plasticM, new Vector3(0.52f, 1.0f, 0.36f), new Vector3(0.36f, 0.02f, 0.36f));
            wheelS.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            wheelS.transform.localRotation = Quaternion.Euler(0f, 0f, 60f);
            wheelS.transform.localScale = new Vector3(0.36f, 0.015f, 0.36f);
            Part(root, "Leva del cambio", plasticM, new Vector3(0.3f, 0.68f, 0f), new Vector3(0.03f, 0.18f, 0.03f));

            // --- collisione: una scatola (la macchina è un ostacolo, non ci si sale)
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.72f, 0f);
            bc.size = new Vector3(L, 1.4f, 1.62f);
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;

            string path = $"{VoxelAssetLibrary.Folder}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ la carrozzeria a sezioni

        // il profilo di lato: altezza del tetto/cofano lungo la macchina (x dal portellone al muso)
        static readonly Vector2[] TopKeys =
        {
            new Vector2(-1.86f, 0.64f), new Vector2(-1.82f, 0.95f), new Vector2(-1.74f, 1.06f), new Vector2(-1.5f, 1.27f),
            new Vector2(-1.0f, 1.41f), new Vector2(0.15f, 1.43f), new Vector2(0.55f, 1.2f), new Vector2(0.95f, 0.93f),
            new Vector2(1.35f, 0.87f), new Vector2(1.72f, 0.76f), new Vector2(1.86f, 0.6f),
        };

        static float Lerp(Vector2[] keys, float x)
        {
            if (x <= keys[0].x) return keys[0].y;
            for (int i = 1; i < keys.Length; i++)
                if (x <= keys[i].x) return Mathf.Lerp(keys[i - 1].y, keys[i].y, (x - keys[i - 1].x) / (keys[i].x - keys[i - 1].x));
            return keys[keys.Length - 1].y;
        }

        static float Bottom(float x)
        {
            float y = 0.22f + 0.08f * Mathf.Clamp01((Mathf.Abs(x) - 1.6f) / 0.26f);   // sotto i paraurti risale
            foreach (float wx in WheelX)
            {
                float d = x - wx;
                if (Mathf.Abs(d) < ArchR) y = Mathf.Max(y, WheelY + Mathf.Sqrt(ArchR * ArchR - d * d));
            }
            return y;
        }

        static float HalfWidth(float x) => 0.8f * (1f - 0.1f * Mathf.Pow(Mathf.Abs(x) / HalfL, 6f));

        enum Region { Bottom, BottomCorner, LowerSide, UpperSide, TopCorner, Top }

        static Mesh BodyMesh(string name)
        {
            const int N = 90;                  // sezioni lungo la macchina
            // profilo del tetto: interpolato e poi addolcito (niente spigoli tra un punto e l'altro)
            var top = new float[N];
            for (int i = 0; i < N; i++) top[i] = Lerp(TopKeys, Mathf.Lerp(-HalfL, HalfL, i / (N - 1f)));
            for (int pass = 0; pass < 4; pass++)
            {
                var t2 = (float[])top.Clone();
                for (int i = 2; i < N - 2; i++) t2[i] = (top[i - 2] + top[i - 1] * 2f + top[i] * 3f + top[i + 1] * 2f + top[i + 2]) / 9f;
                top = t2;
            }

            var verts = new List<Vector3>();
            var regions = new List<Region>();
            int ring = 0;
            for (int i = 0; i < N; i++)
            {
                float x = Mathf.Lerp(-HalfL, HalfL, i / (N - 1f));
                float yb = Bottom(x), yt = top[i], wb = HalfWidth(x);
                float belt = Mathf.Min(0.87f, yt);
                float rb = Mathf.Min(0.07f, (yt - yb) * 0.25f);
                float rt = Mathf.Min(0.13f, Mathf.Max(0.03f, (yt - yb) * 0.3f));
                belt = Mathf.Min(belt, yt - rt);
                float g = Mathf.Clamp01((yt - belt - rt) / 0.25f);   // quanto padiglione c'è qui (0 sul cofano)
                float wt = Mathf.Lerp(wb - 0.02f, 0.63f, g);
                var right = new List<(Vector2 p, Region r)>
                {
                    (new Vector2(yb, 0f), Region.Bottom),
                    (new Vector2(yb, wb - rb), Region.BottomCorner),
                };
                foreach (float a in new[] { -60f, -30f, 0f })
                    right.Add((new Vector2(yb + rb + rb * Mathf.Sin(a * Mathf.Deg2Rad), wb - rb + rb * Mathf.Cos(a * Mathf.Deg2Rad)), a < 0f ? Region.BottomCorner : Region.LowerSide));
                right.Add((new Vector2(belt, wb), Region.UpperSide));
                right.Add((new Vector2(yt - rt, wt), Region.TopCorner));
                foreach (float a in new[] { 30f, 60f, 90f })
                    right.Add((new Vector2(yt - rt + rt * Mathf.Sin(a * Mathf.Deg2Rad), wt - rt + rt * Mathf.Cos(a * Mathf.Deg2Rad)), a < 90f ? Region.TopCorner : Region.Top));
                right.Add((new Vector2(yt, 0f), Region.Top));
                // anello chiuso: lato destro dal basso al tetto, poi il sinistro dal tetto in giù
                var loop = new List<(Vector3 v, Region r)>();
                foreach (var q in right) loop.Add((new Vector3(x, q.p.x, q.p.y), q.r));
                for (int k = right.Count - 2; k >= 1; k--)
                {
                    var q = right[k];
                    // la regione di un segmento è quella del suo primo punto: a sinistra, percorrendo all'indietro, quella del punto prima
                    loop.Add((new Vector3(x, q.p.x, -q.p.y), right[k - 1].r));
                }
                ring = loop.Count;
                foreach (var q in loop) { verts.Add(q.v); regions.Add(q.r); }
            }

            var paint = new List<int>();
            var glass = new List<int>();
            var insideQuads = new List<int>(); // indici (sui vertici di fuori) dei pezzi da vedere anche da dentro
            for (int i = 0; i < N - 1; i++)
                for (int k = 0; k < ring; k++)
                {
                    int a = i * ring + k, b = i * ring + (k + 1) % ring, c = (i + 1) * ring + (k + 1) % ring, d = (i + 1) * ring + k;
                    float x = (verts[a].x + verts[d].x) * 0.5f;
                    bool isGlass = IsGlass(regions[a], x);
                    var list = isGlass ? glass : paint;
                    list.AddRange(new[] { a, d, c, a, c, b });
                    if (!isGlass) insideQuads.AddRange(new[] { a, c, d, a, b, c });
                }

            // le normali della superficie esterna da sola (prima le facce interne usavano gli stessi vertici al
            // contrario: le normali si annullavano e la vernice veniva a strisce bianche e nere)
            var outer = new Mesh();
            outer.SetVertices(verts);
            outer.subMeshCount = 2;
            outer.SetTriangles(paint, 0);
            outer.SetTriangles(glass, 1);
            outer.RecalculateNormals();
            var normals = new List<Vector3>(outer.normals);
            Object.DestroyImmediate(outer);

            // gli interni: copie dei vertici con la normale girata verso dentro
            int baseInside = verts.Count;
            for (int v = 0; v < baseInside; v++) { verts.Add(verts[v]); normals.Add(-normals[v]); }
            var inside = new List<int>();
            foreach (int idx in insideQuads) inside.Add(baseInside + idx);

            // i due tappi (davanti e dietro): vertici propri, normale dritta (niente sfumature strane sugli spigoli)
            foreach (int end in new[] { 0, N - 1 })
            {
                float sx = end == 0 ? -1f : 1f;
                int center = verts.Count;
                verts.Add(new Vector3(sx * HalfL, (Bottom(sx * HalfL) + top[end]) * 0.5f, 0f));
                normals.Add(new Vector3(sx, 0f, 0f));
                int first = verts.Count;
                for (int k = 0; k < ring; k++) { verts.Add(verts[end * ring + k]); normals.Add(new Vector3(sx, 0f, 0f)); }
                for (int k = 0; k < ring; k++)
                {
                    if (end == 0) paint.AddRange(new[] { center, first + k, first + (k + 1) % ring });
                    else paint.AddRange(new[] { center, first + (k + 1) % ring, first + k });
                }
            }

            var mesh = new Mesh { name = name + " Carrozzeria" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(paint, 0);
            mesh.SetTriangles(glass, 1);
            mesh.SetTriangles(inside, 2);
            mesh.RecalculateBounds();
            return mesh;
        }

        // i finestrini: laterali davanti e dietro, parabrezza e lunotto
        static bool IsGlass(Region r, float x) =>
            (r == Region.UpperSide && (InRange(x, -0.95f, -0.33f) || InRange(x, -0.2f, 0.86f)))
            || (r == Region.Top && (InRange(x, 0.32f, 0.92f) || InRange(x, -1.72f, -1.04f)));

        static bool InRange(float x, float a, float b) => x > a && x < b;

        // ------------------------------------------------------------------ ruote

        /// <summary>Lo pneumatico: un profilo arrotondato fatto girare attorno all'asse Z (il fianco verso +Z).</summary>
        static Mesh TyreMesh()
        {
            Vector2[] profile = // (raggio, z)
            {
                new Vector2(0.2f, -0.095f), new Vector2(0.27f, -0.1f), new Vector2(0.3f, -0.085f), new Vector2(0.31f, -0.04f),
                new Vector2(0.31f, 0.04f), new Vector2(0.3f, 0.085f), new Vector2(0.27f, 0.1f), new Vector2(0.21f, 0.1f),
            };
            return Lathe(profile, 32, "Auto pneumatico");
        }

        /// <summary>Il cerchio: disco leggermente incavato con il bordo rialzato (guarda +Z; razze e mozzo sono pezzi a parte).</summary>
        static Mesh RimMesh()
        {
            Vector2[] disc = { new Vector2(0.215f, 0.08f), new Vector2(0.205f, 0.085f), new Vector2(0.18f, 0.065f), new Vector2(0.06f, 0.07f), new Vector2(0.05f, 0.08f), new Vector2(0.0f, 0.075f) };
            return Lathe(disc, 32, "Auto cerchio");
        }

        static Mesh Lathe(Vector2[] profile, int segments, string name)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int s = 0; s <= segments; s++)
            {
                float a = s * Mathf.PI * 2f / segments;
                foreach (var p in profile) verts.Add(new Vector3(Mathf.Cos(a) * p.x, Mathf.Sin(a) * p.x, p.y));
            }
            int n = profile.Length;
            for (int s = 0; s < segments; s++)
                for (int k = 0; k < n - 1; k++)
                {
                    int a = s * n + k, b = a + 1, c = (s + 1) * n + k + 1, d = (s + 1) * n + k;
                    tris.AddRange(new[] { a, c, b, a, d, c });
                }
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ pezzi e materiali

        static GameObject Part(GameObject root, string name, Material m, Vector3 pos, Vector3 size, bool rounded = false) =>
            Part(root.transform, name, m, pos, size, rounded);

        static GameObject Part(Transform root, string name, Material m, Vector3 pos, Vector3 size, bool rounded = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (rounded) go.GetComponent<MeshFilter>().sharedMesh = RoundedCube();
            return go;
        }

        static Mesh roundedCube;

        /// <summary>Un cubo 1x1x1 con gli spigoli smussati (per paraurti, fari, fanali, specchietti).</summary>
        static Mesh RoundedCube()
        {
            if (roundedCube != null) return roundedCube;
            const string path = VoxelAssetLibrary.Folder + "/Auto cubo smussato.asset";
            roundedCube = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (roundedCube != null) return roundedCube;
            // una sfera "gonfiata" verso il cubo: superellissoide
            var verts = new List<Vector3>();
            var tris = new List<int>();
            const int U = 24, V = 12;
            for (int v = 0; v <= V; v++)
                for (int u = 0; u <= U; u++)
                {
                    float th = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, v / (float)V), ph = u * Mathf.PI * 2f / U;
                    float cy = Mathf.Sin(th), cr = Mathf.Cos(th);
                    Vector3 p = new Vector3(cr * Mathf.Cos(ph), cy, cr * Mathf.Sin(ph));
                    p = new Vector3(Shape(p.x), Shape(p.y), Shape(p.z)) * 0.5f;
                    verts.Add(p);
                }
            for (int v = 0; v < V; v++)
                for (int u = 0; u < U; u++)
                {
                    int a = v * (U + 1) + u, b = a + 1, c = a + U + 2, d = a + U + 1;
                    tris.AddRange(new[] { a, c, b, a, d, c });
                }
            roundedCube = new Mesh { name = "Auto cubo smussato" };
            roundedCube.SetVertices(verts);
            roundedCube.SetTriangles(tris, 0);
            roundedCube.RecalculateNormals();
            roundedCube.RecalculateBounds();
            EditorAssetUtil.EnsureFolder(VoxelAssetLibrary.Folder);
            AssetDatabase.CreateAsset(roundedCube, path);
            return roundedCube;
        }

        static float Shape(float c) => Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.3f);

        /// <summary>Salva la mesh come asset (aggiornando quella che c'era: le scene che la usano non la perdono) e la restituisce.</summary>
        static Mesh SaveMesh(Mesh m, string name)
        {
            string path = $"{VoxelAssetLibrary.Folder}/{name}.asset";
            EditorAssetUtil.EnsureFolder(VoxelAssetLibrary.Folder);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { m.name = name; AssetDatabase.CreateAsset(m, path); return m; }
            EditorUtility.CopySerialized(m, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(m);
            return existing;
        }

        static Material Paint(string name, Color c, float gloss)
        {
            var m = EditorAssetUtil.Mat(name, c, gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.15f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Metal(string name, Color c, float gloss)
        {
            var m = EditorAssetUtil.Mat(name, c, gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.9f);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
