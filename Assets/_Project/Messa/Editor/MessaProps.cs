using System.Collections.Generic;
using FantaLandia.EditorTools;
using FantaLandia.Horror.Voxel;
using UnityEditor;
using UnityEngine;
using static FantaLandia.Horror.EditorTools.VoxelAssetLibrary;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Gli oggetti voxel del capitolo 1 (stesso stile "cubettoso" di Guys Night): le macchine di campagna anni '90
    /// (berlina, station wagon, pick-up), i pali della luce, il pulpito, l'altare, la croce, i candelabri, la campana,
    /// i lampadari, il rosone, la console dell'organo, l'acquasantiera, le cose dell'oratorio, la bacheca e il cartello.
    /// Ogni oggetto ha il fronte verso +Z (le macchine: il muso verso +X) e il perno al centro della base.
    /// Menu: FantaLandia Messa > Crea oggetti voxel della messa (li rifà anche il generatore della scena).
    /// </summary>
    public static class MessaProps
    {
        public enum Body { Sedan, Wagon, Pickup }

        public const string MomCar = "Messa Station wagon della mamma";
        public static readonly string[] Cars =
        {
            "Messa Berlina rossa", "Messa Berlina blu", "Messa Berlina beige", "Messa Station wagon verde", "Messa Station wagon marrone",
            "Messa Pick-up rosso", "Messa Pick-up azzurro", "Messa Pick-up bianco", "Messa Pick-up verde",
        };

        [MenuItem("FantaLandia Messa/Crea oggetti voxel della messa")]
        public static void BuildAll()
        {
            Vehicle(MomCar, "#9ea8b8", Body.Wagon, 0);
            Vehicle("Messa Berlina rossa", "#8e2a26", Body.Sedan, 0);
            Vehicle("Messa Berlina blu", "#2c3e62", Body.Sedan, 3);
            Vehicle("Messa Berlina beige", "#c4b28a", Body.Sedan, 1);
            Vehicle("Messa Station wagon verde", "#3e5a3a", Body.Wagon, 1);
            Vehicle("Messa Station wagon marrone", "#6a4a32", Body.Wagon, 2);
            Vehicle("Messa Pick-up rosso", "#9a2a22", Body.Pickup, 0);
            Vehicle("Messa Pick-up azzurro", "#5a7c9a", Body.Pickup, 1);
            Vehicle("Messa Pick-up bianco", "#d6d4ca", Body.Pickup, 2);
            Vehicle("Messa Pick-up verde", "#34503a", Body.Pickup, 3);
            UtilityPole(); Pulpit(); Altar(); Candlestick(); BigCross(); Bell(); Chandelier(); RoseWindow(); OrganConsole(); HolyWaterFont();
            ParkBench(); Swing(); Slide(); PicketFence(); NoticeBoard(); ChurchSign();
            AssetDatabase.SaveAssets();
            Debug.Log("[FantaLandia Messa] Oggetti voxel creati in " + Folder);
        }

        public static GameObject Get(string name)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab");
            if (p == null) { BuildAll(); p = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab"); }
            return p;
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.06f;

        // ------------------------------------------------------------------ le macchine

        /// <summary>
        /// Macchina di campagna anni '90 a cubetti da 6 cm (4,9-5,2 x 1,4 x 1,7 m), il muso guarda +X.
        /// Berlina (bagagliaio), station wagon (tetto lungo, portellone) o pick-up (cabina singola e cassone).
        /// Passaruota, ruote con il copricerchio (le berline con la fascia bianca), paraurti cromati, mascherina a
        /// listelli, fari, frecce, stop, targhe, modanature, maniglie, specchietti, tergicristalli, antenna; dentro (dai
        /// vetri trasparenti) i divanetti, il cruscotto e il volante (guida a sinistra: lato +Z).
        /// variant: 2 e 3 arrugginite; il pick-up 0 ha una balla di fieno nel cassone, la wagon 1 le barre sul tetto.
        /// </summary>
        public static GameObject Vehicle(string name, string paintHex, Body body, int variant)
        {
            var v = new VoxelBuilder(0.06f) { shadeVariation = 0.012f };
            ColorUtility.TryParseHtmlString(paintHex, out Color paintCol);
            Color darkCol = paintCol * 0.55f; darkCol.a = 1f;
            int paint = v.C(paintCol), paintDark = v.C(darkCol), glass = v.C("#2b3a47"), trim = v.C("#1c1d20"), plastic = v.C("#2c2c2f"),
                tyre = v.C("#151515"), tyreSide = v.C("#262626"), rim = v.C("#a9adb2"), rimDark = v.C("#55585d"), hub = v.C("#3a3c40"),
                lens = v.C("#e8ecef"), reflector = v.C("#b3b8be"), amber = v.C("#d8862a"), red = v.C("#a3161a"), white = v.C("#efeee6"),
                plate = v.C("#ebe5c6"), ink = v.C("#2a2a66"), chrome = v.C("#cdd0d4"), dash = v.C("#1f2125"), carpet = v.C("#25272b"),
                rust = v.C("#7a4a2a"), wiper = v.C("#0f0f10"), bedLiner = v.C("#232325"), hay = v.C("#c9a85a"), twine = v.C("#8a6a3a"),
                seat = v.C(variant % 2 == 0 ? "#6a5440" : "#3c414a"), seatDark = v.C(variant % 2 == 0 ? "#54402e" : "#2b2f37");
            bool pickup = body == Body.Pickup, wagon = body == Body.Wagon, sedan = body == Body.Sedan;
            bool rusty = variant >= 2, rack = wagon && variant % 2 == 1, chromeBumpers = !(pickup && variant == 1);
            var rng = new System.Random(variant * 31 + (int)body * 7 + 3);

            int L = pickup ? 86 : 82;            // dal retro (x 1) al muso (x L)
            int belt = pickup ? 14 : 13;         // la cintura: finisce la lamiera, iniziano i vetri
            int roof = belt + 9;
            const int Z0 = 1, Z1 = 28;           // i fianchi (compresi)
            const float wheelR = 6f, wheelY = 6f;
            int[] wheelX = { 16, L - 16 };
            int bedEnd = 40;

            // il profilo dell'abitacolo: parabrezza (Xf) e lunotto (Xb) a ogni altezza
            int Xf(int y) => pickup ? 62 - Mathf.RoundToInt((y - belt) * 0.9f) : 58 - Mathf.RoundToInt((y - belt) * 0.9f);
            int Xb(int y) => pickup ? 42 : wagon ? 4 + (y - belt) / 3 : 20 + Mathf.RoundToInt((y - belt) * 0.8f);
            int Zl(int y) => y >= belt + 6 ? Z0 + 2 : Z0 + 1;
            int Zr(int y) => y >= belt + 6 ? Z1 - 2 : Z1 - 1;
            int bPillar = wagon ? 36 : 38;

            // --- la scocca, con gli spigoli arrotondati e il cofano che scende un filo verso il muso
            v.Fill(1, 3, Z0, L + 1, belt, Z1 + 1, paint);
            foreach (int x in new[] { 1, L })
            {
                v.Carve(x, 3, Z0, x + 1, belt, Z0 + 2); v.Carve(x, 3, Z1 - 1, x + 1, belt, Z1 + 1);
                v.Carve(x, belt - 1, Z0, x + 1, belt, Z1 + 1);
            }
            foreach (int x in new[] { 2, L - 1 }) { v.Carve(x, 3, Z0, x + 1, belt, Z0 + 1); v.Carve(x, 3, Z1, x + 1, belt, Z1 + 1); }
            v.Carve(L - 3, belt - 1, Z0, L, belt, Z1 + 1);

            // --- il cassone del pick-up: pavimento, sponde con il bordo, sponda dietro con la maniglia
            if (pickup)
            {
                v.Carve(3, 7, Z0 + 2, bedEnd, belt, Z1 - 1);
                v.Paint(3, 6, Z0 + 2, bedEnd, 7, Z1 - 1, bedLiner);
                v.Fill(2, belt, Z0, bedEnd + 1, belt + 1, Z0 + 2, trim);
                v.Fill(2, belt, Z1 - 1, bedEnd + 1, belt + 1, Z1 + 1, trim);
                v.Fill(0, belt - 3, 12, 1, belt - 2, 18, chrome);
            }

            // --- passaruota (e, nel cassone, la copertura della ruota dietro)
            foreach (int xc in wheelX)
                for (int x = xc - 10; x <= xc + 10; x++)
                    for (int y = 0; y <= belt; y++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - xc) * (x + 0.5f - xc) + (y + 0.5f - wheelY) * (y + 0.5f - wheelY));
                        for (int z = Z0; z <= Z1; z++)
                        {
                            bool well = z <= Z0 + 5 || z >= Z1 - 5;
                            if (d < 7.8f && well) v.Clear(x, y, z);
                            else if (d < 7.8f && (z == Z0 + 6 || z == Z1 - 6) && v.Has(x, y, z)) v.Set(x, y, z, trim);
                            else if (d < 8.9f && (z == Z0 || z == Z1) && v.Has(x, y, z)) v.Set(x, y, z, pickup ? paintDark : plastic);
                            if (pickup && x > 2 && x < bedEnd && y >= 6 && d >= 7.8f && d < 9f && well && z > Z0 + 1 && z < Z1 - 1)
                                v.Set(x, y, z, bedLiner);
                        }
                    }

            // --- ruote: gomma, fianco (fascia bianca sulle berline), copricerchio a raggi, mozzo
            foreach (int xc in wheelX)
                foreach (bool left in new[] { true, false })
                {
                    int z0 = left ? Z0 : Z1 - 4, z1 = left ? Z0 + 5 : Z1 + 1, face = left ? Z0 : Z1;
                    for (int x = xc - 7; x <= xc + 7; x++)
                        for (int y = 0; y <= 12; y++)
                        {
                            float dx = x + 0.5f - xc, dy = y + 0.5f - wheelY, d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d > wheelR) continue;
                            for (int z = z0; z < z1; z++) v.Set(x, y, z, tyre);
                            int c;
                            if (d < 1.4f) c = hub;
                            else if (d < 3.9f) c = Mathf.Sin(Mathf.Atan2(dy, dx) * 5f) > 0.35f ? rimDark : rim;
                            else if (d < 4.6f) c = rim;
                            else if (sedan && d < 5.3f) c = white;
                            else c = tyreSide;
                            v.Set(x, y, face, c);
                        }
                }

            // --- l'abitacolo: guscio di vetri e montanti, vuoto dentro
            for (int y = belt; y < roof; y++)
                for (int x = Xb(y); x <= Xf(y); x++)
                    for (int z = Zl(y); z <= Zr(y); z++)
                    {
                        bool frontShell = x >= Xf(y) - 1, backShell = x <= Xb(y) + 1, side = z == Zl(y) || z == Zr(y);
                        if (!frontShell && !backShell && !side) continue;
                        int c;
                        if (y == belt) c = frontShell ? trim : paint;                         // cintura e base del parabrezza
                        else if (frontShell) c = side ? paint : glass;                       // parabrezza e montanti A
                        else if (backShell) c = side || y <= belt + 1 ? paint : glass;      // lunotto e montanti dietro
                        else if (y == belt + 1) c = trim;                                    // guarnizione sotto i finestrini
                        else if (y == roof - 1) c = paint;                                   // gocciolatoio
                        else if (!pickup && x >= bPillar && x <= bPillar + 1) c = paint;     // montante B
                        else if (sedan && x <= Xb(y) + 4) c = paint;                         // montante C, largo
                        else if (wagon && (x == 19 || x == 20 || x <= Xb(y) + 2)) c = paint; // montanti C e D
                        else if (pickup && x <= Xb(y) + 3) c = paint;
                        else c = glass;
                        v.Set(x, y, z, c);
                    }
            for (int x = Xb(roof); x <= Xf(roof); x++)
                for (int z = Z0 + 2; z <= Z1 - 2; z++)
                {
                    bool corner = (x == Xb(roof) || x == Xf(roof)) && (z == Z0 + 2 || z == Z1 - 2);
                    if (!corner) v.Set(x, roof, z, paint);
                }

            // --- dentro: moquette, cruscotto, volante (a sinistra = lato +Z), divanetti
            v.Paint(Xb(belt) + 2, belt - 1, Z0 + 2, Xf(belt) - 1, belt, Z1 - 1, carpet);
            int dashX = Xf(belt) - 8;
            for (int y = belt; y <= belt + 3; y++) v.Fill(dashX, y, Z0 + 2, Mathf.Min(dashX + 5, Xf(y) - 1), y + 1, Z1 - 1, dash);
            int sx = dashX - 2, zc = Z1 - 7;
            for (int y = belt + 2; y <= belt + 5; y++) { v.Set(sx, y, zc - 2, trim); v.Set(sx, y, zc + 2, trim); }
            for (int z = zc - 2; z <= zc + 2; z++) { v.Set(sx, belt + 2, z, trim); v.Set(sx, belt + 5, z, trim); }
            v.Fill(sx + 1, belt + 3, zc, dashX, belt + 4, zc + 1, trim);
            int fs = pickup ? Xb(belt) + 4 : 40;                                    // divanetto davanti
            v.Fill(fs, belt, Z0 + 3, fs + 6, belt + 2, Z1 - 2, seat);
            v.Fill(fs - 2, belt, Z0 + 3, fs, belt + 7, Z1 - 2, seat);
            v.Fill(fs - 2, belt + 6, Z0 + 3, fs, belt + 7, Z1 - 2, seatDark);
            if (!pickup)                                                            // divanetto dietro
            {
                int rs = wagon ? 24 : 28;
                v.Fill(rs, belt, Z0 + 3, rs + 6, belt + 2, Z1 - 2, seat);
                v.Fill(rs - 2, belt, Z0 + 3, rs, belt + 6, Z1 - 2, seat);
                v.Fill(rs - 2, belt + 5, Z0 + 3, rs, belt + 6, Z1 - 2, seatDark);
            }

            // --- il muso: paraurti, mascherina a listelli, fari tondi, frecce, targa
            int bump = chromeBumpers ? chrome : plastic;
            v.Fill(L + 1, 3, Z0 + 1, L + 2, 7, Z1, bump);
            v.Paint(L, 6, 8, L + 1, belt - 2, Z1 - 7, trim);
            for (int z = 8; z < Z1 - 7; z += 2) v.Paint(L, 7, z, L + 1, belt - 2, z + 1, chrome);
            foreach (int z0 in new[] { Z0 + 1, Z1 - 7 })
            {
                v.Paint(L, 7, z0, L + 1, belt - 2, z0 + 6, lens);
                v.Paint(L, 8, z0 + 2, L + 1, belt - 3, z0 + 4, reflector);
                v.Paint(L, 5, z0, L + 1, 6, z0 + 4, amber);
            }
            v.Fill(L + 2, 4, 12, L + 3, 6, 18, plate);
            for (int z = 13; z < 17; z += 2) v.Set(L + 2, 5, z, ink);

            // --- il retro: paraurti, fanali (stop, freccia, retromarcia), targa, scarico
            v.Fill(-1, 3, Z0 + 1, 1, 7, Z1, bump);
            foreach (int z0 in new[] { Z0 + 1, Z1 - 4 })
            {
                v.Paint(1, 7, z0, 2, belt - 1, z0 + 4, red);
                v.Paint(1, 7, z0, 2, 8, z0 + 4, white);
                v.Paint(1, belt - 2, z0, 2, belt - 1, z0 + 4, amber);
            }
            v.Fill(0, 8, 12, 1, 10, 18, plate);
            for (int z = 13; z < 17; z += 2) v.Set(0, 9, z, ink);
            v.Fill(-2, 3, 6, -1, 4, 8, hub);

            // --- i fianchi: modanatura cromata, brancardo, linee delle portiere, maniglie, specchietti, sportellino benzina
            int[] gaps = pickup ? new[] { 62, 42 } : wagon ? new[] { 58, 36, 20 } : new[] { 58, 38, 22 };
            int[] handles = pickup ? new[] { 45 } : wagon ? new[] { 39, 23 } : new[] { 41, 25 };
            foreach (int z in new[] { Z0, Z1 })
            {
                v.Paint(4, 8, z, L - 2, 9, z + 1, chrome);
                v.Paint(3, 3, z, L - 1, 4, z + 1, plastic);
                foreach (int gx in gaps) v.Paint(gx, 4, z, gx + 1, belt, z + 1, paintDark);
                int outZ = z == Z0 ? Z0 - 1 : Z1 + 1;
                foreach (int hx in handles) v.Fill(hx, belt - 2, outZ, hx + 3, belt - 1, outZ + 1, chrome);
                int mx = Xf(belt + 1) - 3, mz = z == Z0 ? Z0 - 1 : Z1;
                v.Fill(mx, belt + 1, mz, mx + 3, belt + 3, mz + 2, chromeBumpers ? chrome : trim);
            }
            v.Paint(10, 9, Z1, 13, 11, Z1 + 1, paintDark);

            // --- tergicristalli, antenna, barre sul tetto, il fieno nel cassone
            for (int z = 6; z <= 12; z++) v.Set(Xf(belt) + 1, belt, z, wiper);
            for (int z = 16; z <= 22; z++) v.Set(Xf(belt) + 1, belt, z, wiper);
            v.Fill(L - 12, belt, Z0 + 2, L - 11, belt + 9, Z0 + 3, wiper);
            if (rack)
                foreach (int z in new[] { Z0 + 4, Z1 - 4 })
                {
                    v.Fill(8, roof + 2, z, 46, roof + 3, z + 1, trim);
                    foreach (int x in new[] { 8, 45 }) v.Set(x, roof + 1, z, trim);
                }
            if (pickup && variant == 0)
            {
                v.Fill(8, 7, Z0 + 5, 24, 16, Z1 - 5, hay);
                foreach (int x in new[] { 12, 19 }) v.Paint(x, 7, Z0 + 5, x + 1, 16, Z1 - 5, twine);
            }

            // --- ruggine sui bordi bassi (le più vecchie)
            if (rusty)
                for (int k = 0; k < 110; k++)
                {
                    int x = 3 + rng.Next(L - 4), y = 3 + rng.Next(5), z = rng.Next(2) == 0 ? Z0 : Z1;
                    if (v.Has(x, y, z)) v.Paint(x, y, z, x + 1, y + 1, z + 1, rust);
                }

            Color glassC = v.Palette[glass], chromeC = v.Palette[chrome], rimC = v.Palette[rim], lensC = v.Palette[lens];
            return Save(name, v, new Vector3((L + 2) * 0.5f * v.size, 0f, (Z0 + Z1 + 1) * 0.5f * v.size), true, c =>
            {
                if (Near(c, glassC)) return EditorAssetUtil.Glass("Auto vetro", glassC, 0.42f);
                if (Near(c, paintCol) || Near(c, darkCol)) return EditorAssetUtil.Mat("Vernice auto " + ColorUtility.ToHtmlStringRGB(c), c, 0.62f);
                if (Near(c, chromeC) || Near(c, rimC)) return EditorAssetUtil.Mat("Cromo " + ColorUtility.ToHtmlStringRGB(c), c, 0.85f);
                if (Near(c, lensC)) return EditorAssetUtil.Mat("Faro " + ColorUtility.ToHtmlStringRGB(c), c, 0.9f);
                return null;
            });
        }

        // ------------------------------------------------------------------ i pali della luce

        /// <summary>Palo della luce di legno (cubetti da 10 cm, 9,4 m): traversa lungo Z, saette, isolatori di vetro verde, trasformatore, targhetta.</summary>
        public static GameObject UtilityPole()
        {
            var v = new VoxelBuilder(0.1f);
            int wood = v.C("#5a4632"), woodDark = v.C("#463626"), metal = v.C("#6d7177"), ins = v.C("#4f8a6a"), box = v.C("#8a8e94"),
                boxDark = v.C("#6a6e74"), tag = v.C("#c9b23a"), stepC = v.C("#3a3a3c");
            v.Fill(0, 0, 0, 3, 92, 3, wood);
            for (int y = 2; y < 90; y += 9) v.Paint(0, y, 0, 1, y + 4, 1, woodDark);          // venature e crepe del legno
            for (int y = 5; y < 88; y += 11) v.Paint(2, y, 2, 3, y + 3, 3, woodDark);
            v.Fill(0, 84, -8, 3, 86, 11, wood);                                                // traversa
            for (int i = 0; i < 6; i++) { v.Set(1, 78 + i, -1 - i, metal); v.Set(1, 78 + i, 3 + i, metal); } // saette
            foreach (int z in new[] { -7, 9 }) v.Fill(1, 86, z, 2, 88, z + 1, ins);
            v.Fill(1, 92, 1, 2, 94, 2, ins);
            v.Fill(3, 66, -1, 8, 76, 4, box);                                                  // trasformatore
            foreach (int x in new[] { 3, 7 }) foreach (int z in new[] { -1, 3 }) v.Carve(x, 66, z, x + 1, 76, z + 1);
            v.Fill(3, 76, 0, 8, 77, 3, boxDark);
            v.Set(5, 77, 0, ins); v.Set(5, 77, 2, ins);
            v.Fill(3, 70, 1, 4, 72, 2, metal);
            v.Fill(3, 14, 1, 4, 16, 2, tag);                                                   // targhetta col numero
            for (int y = 24; y < 60; y += 6) v.Set(y % 12 == 0 ? 3 : -1, y, 1, stepC);         // i pioli per salire
            return Save("Messa Palo della luce", v, new Vector3(0.15f, 0f, 0.15f));
        }

        /// <summary>Dove si attaccano i fili, in coordinate del palo: i due isolatori della traversa e quello in cima.</summary>
        public static readonly Vector3[] PoleWireAnchors = { new Vector3(0f, 8.8f, -0.8f), new Vector3(0f, 9.4f, 0f), new Vector3(0f, 8.8f, 0.8f) };

        // ------------------------------------------------------------------ la chiesa

        /// <summary>Il pulpito di legno (1,2 x 1,15 x 0,8 m): pannelli in rilievo, croce dorata, leggio inclinato con la Bibbia aperta e il nastro.</summary>
        public static GameObject Pulpit()
        {
            var v = new VoxelBuilder(0.05f);
            int wood = v.C("#5a3a22"), woodDark = v.C("#3e2816"), gold = v.C("#c9a640"), page = v.C("#efe8d6"), cover = v.C("#4a1414"), ribbon = v.C("#a01e1e");
            v.Fill(0, 0, 0, 24, 2, 16, woodDark);
            v.Fill(1, 2, 1, 23, 20, 15, wood);
            foreach (int x0 in new[] { 2, 9, 16 })
            {
                v.Fill(x0, 4, 15, x0 + 6, 17, 16, woodDark);
                v.Carve(x0 + 1, 5, 15, x0 + 5, 16, 16);
            }
            v.Fill(11, 6, 15, 13, 15, 16, gold);
            v.Fill(10, 11, 15, 14, 13, 16, gold);
            v.Fill(0, 20, 0, 24, 21, 17, woodDark);
            for (int i = 0; i < 4; i++) v.Fill(2, 21, 1 + i * 4, 22, 22 + i, 5 + i * 4, wood);
            for (int i = 0; i < 4; i++) v.Fill(6, 22 + i, 2 + i * 4, 18, 23 + i, 5 + i * 4, i == 0 ? cover : page);
            v.Fill(11, 22, 2, 13, 26, 15, cover);
            v.Fill(12, 16, 0, 13, 22, 1, ribbon);
            return Save("Messa Pulpito", v, BottomCenter(v, 24, 16));
        }

        /// <summary>L'altare di marmo (2 x 1 x 0,9 m) con la tovaglia bianca, il pizzo, il drappo rosso e la croce d'oro.</summary>
        public static GameObject Altar()
        {
            var v = new VoxelBuilder(0.05f);
            int marble = v.C("#dcd6cc"), marbleDark = v.C("#b9b2a6"), cloth = v.C("#f3f0e8"), lace = v.C("#ffffff"), runner = v.C("#8a1a26"), gold = v.C("#c9a640");
            v.Fill(0, 0, 0, 40, 2, 18, marbleDark);
            v.Fill(2, 2, 2, 38, 18, 16, marble);
            foreach (int x in new[] { 1, 36 }) foreach (int z in new[] { 1, 14 }) v.Fill(x, 2, z, x + 3, 18, z + 3, marbleDark);
            v.Fill(0, 18, 0, 40, 20, 18, cloth);
            v.Fill(0, 12, 18, 40, 20, 19, cloth);
            v.Fill(-1, 12, 0, 0, 20, 18, cloth);
            v.Fill(40, 12, 0, 41, 20, 18, cloth);
            for (int x = 0; x < 40; x += 2) v.Set(x, 11, 18, lace);
            v.Fill(17, 6, 19, 23, 20, 20, runner);
            v.Fill(17, 20, 0, 23, 21, 18, runner);
            v.Fill(19, 9, 20, 21, 17, 21, gold);
            v.Fill(18, 13, 20, 22, 15, 21, gold);
            v.Fill(17, 21, 7, 23, 22, 11, gold);                                                // croce d'oro sull'altare
            v.Fill(19, 22, 8, 21, 34, 10, gold);
            v.Fill(16, 29, 8, 24, 31, 10, gold);
            return Save("Messa Altare", v, BottomCenter(v, 40, 18));
        }

        /// <summary>Candelabro d'ottone alto 1,45 m con la candela accesa (la fiamma emette luce).</summary>
        public static GameObject Candlestick()
        {
            var v = new VoxelBuilder(0.04f);
            int brass = v.C("#b8913a"), brassDark = v.C("#8a6a28"), wax = v.C("#f2ecd8"), flame = v.C("#ffcf6a");
            v.Fill(0, 0, 0, 7, 1, 7, brassDark);
            v.Fill(1, 1, 1, 6, 2, 6, brass);
            v.Fill(2, 2, 2, 5, 3, 5, brass);
            v.Fill(3, 3, 3, 4, 26, 4, brass);
            foreach (int y in new[] { 10, 18 }) v.Fill(2, y, 2, 5, y + 1, 5, brassDark);
            v.Fill(1, 26, 1, 6, 27, 6, brass);
            v.Fill(2, 27, 2, 5, 35, 5, wax);
            v.Set(3, 35, 3, flame); v.Set(3, 36, 3, flame);
            Color flameC = v.Palette[flame];
            return Save("Messa Candelabro", v, BottomCenter(v, 7, 7), true,
                c => Near(c, flameC) ? EditorAssetUtil.Emissive("Messa Fiamma", c, 3f) : null);
        }

        /// <summary>La grande croce di legno sul muro dietro il pastore (cubetti da 10 cm, 6 x 3,4 m), con i bordi più scuri.</summary>
        public static GameObject BigCross()
        {
            var v = new VoxelBuilder(0.1f);
            int wood = v.C("#5e4028"), edge = v.C("#3e2a18");
            v.Fill(15, 0, 0, 19, 60, 3, wood);
            v.Fill(0, 40, 0, 34, 44, 3, wood);
            v.Paint(15, 0, 2, 16, 60, 3, edge); v.Paint(18, 0, 2, 19, 60, 3, edge);
            v.Paint(0, 40, 2, 34, 41, 3, edge); v.Paint(0, 43, 2, 34, 44, 3, edge);
            return Save("Messa Croce grande", v, BottomCenter(v, 34, 3), false);
        }

        /// <summary>La campana di bronzo (cubetti da 5 cm, 1,15 m con il ceppo di legno), cava, con il batacchio.</summary>
        public static GameObject Bell()
        {
            var v = new VoxelBuilder(0.05f);
            int bronze = v.C("#8a6a38"), bronzeDark = v.C("#6a4e28"), iron = v.C("#2a2a2c"), wood = v.C("#4a3420");
            float R(int y) => y <= 1 ? 9.5f : y <= 4 ? 9f - (y - 1) * 0.8f : y <= 14 ? 6.6f - (y - 4) * 0.08f : 5.8f - (y - 14) * 0.8f;
            for (int y = 0; y <= 17; y++)
                for (int x = -10; x <= 10; x++)
                    for (int z = -10; z <= 10; z++)
                    {
                        float d = Mathf.Sqrt(x * x + z * z);
                        if (d > R(y)) continue;
                        if (y < 17 && d < R(y) - 1.6f) continue;
                        v.Set(x, y, z, y == 1 || y == 13 ? bronzeDark : bronze);
                    }
            v.Fill(0, 2, 0, 1, 17, 1, iron);
            v.Fill(-1, 1, -1, 2, 4, 2, iron);
            v.Fill(-1, 18, -1, 2, 20, 2, bronzeDark);
            v.Fill(-12, 20, -2, 13, 23, 3, wood);
            return Save("Messa Campana", v, new Vector3(0.5f * v.size, 0f, 0.5f * v.size), false);
        }

        /// <summary>Lampadario d'ottone a corona (diametro 1 m) con sei candele elettriche accese. Il perno è in alto (si appende).</summary>
        public static GameObject Chandelier()
        {
            var v = new VoxelBuilder(0.05f);
            int brass = v.C("#b8913a"), brassDark = v.C("#8a6a28"), wax = v.C("#f2ecd8"), bulb = v.C("#ffe2a0");
            for (int x = -10; x <= 10; x++)
                for (int z = -10; z <= 10; z++)
                {
                    float d = Mathf.Sqrt(x * x + z * z);
                    if (d > 8.5f && d < 10f) v.Set(x, 0, z, brass);
                }
            v.Fill(0, -6, 0, 1, 12, 1, brassDark);                                              // asta
            v.Fill(-1, -7, -1, 2, -5, 2, brass);                                                // pomo sotto
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f * Mathf.Deg2Rad;
                int x = Mathf.RoundToInt(Mathf.Cos(a) * 9.2f), z = Mathf.RoundToInt(Mathf.Sin(a) * 9.2f);
                for (int i = 1; i <= 9; i++) v.Set(Mathf.RoundToInt(x * i / 9f), Mathf.RoundToInt(6f - i * 0.6f), Mathf.RoundToInt(z * i / 9f), brassDark); // bracci
                v.Fill(x, 1, z, x + 1, 4, z + 1, wax);
                v.Set(x, 4, z, bulb);
            }
            Color bulbC = v.Palette[bulb];
            return Save("Messa Lampadario", v, new Vector3(0.5f * v.size, 12f * v.size, 0.5f * v.size), false,
                c => Near(c, bulbC) ? EditorAssetUtil.Emissive("Messa Lampadina calda", c, 2.5f) : null);
        }

        /// <summary>Il rosone della facciata (cubetti da 10 cm, diametro 2,6 m): cornice di pietra, raggi, vetri colorati. Fronte +Z.</summary>
        public static GameObject RoseWindow()
        {
            var v = new VoxelBuilder(0.1f);
            int stone = v.C("#9a948a"), stoneDark = v.C("#7a746a"), teal = v.C("#3aa89a"), gold = v.C("#d8b048"), redG = v.C("#a83a3a"), blue = v.C("#3a5aa8");
            for (int x = -13; x <= 13; x++)
                for (int y = -13; y <= 13; y++)
                {
                    float d = Mathf.Sqrt(x * x + y * y);
                    if (d > 13f) continue;
                    float a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
                    int c;
                    if (d > 11.2f) c = stone;
                    else if (d < 2.2f) c = gold;
                    else if (d < 3.2f) c = stoneDark;
                    else if (Mathf.Abs(Mathf.DeltaAngle(a, Mathf.Round(a / 30f) * 30f)) * d * Mathf.Deg2Rad < 0.6f) c = stoneDark; // i raggi
                    else if (d > 7f && d < 7.9f) c = stoneDark;
                    else c = d < 7f ? (Mathf.FloorToInt((a + 360f) / 30f) % 2 == 0 ? teal : blue) : (Mathf.FloorToInt((a + 375f) / 30f) % 2 == 0 ? redG : gold);
                    v.Set(x, y, 0, c);
                    if (d > 11.2f) v.Set(x, y, 1, stone);
                }
            return Save("Messa Rosone", v, new Vector3(0.5f * v.size, 0.5f * v.size, 0.5f * v.size), false,
                c => Near(c, v.Palette[stone]) || Near(c, v.Palette[stoneDark]) ? null : EditorAssetUtil.Emissive("Messa Vetro rosone " + ColorUtility.ToHtmlStringRGB(c), c, 0.35f));
        }

        /// <summary>La console dell'organo (1,5 m): due tastiere, i registri, il leggio e la panca. Fronte (le tastiere) verso +Z.</summary>
        public static GameObject OrganConsole()
        {
            var v = new VoxelBuilder(0.05f);
            int wood = v.C("#4a2e1a"), woodDark = v.C("#36200f"), white = v.C("#f0ece0"), black = v.C("#141414"), stopC = v.C("#d8d0b8"), pedal = v.C("#2a1a0e");
            v.Fill(0, 0, 0, 30, 16, 12, wood);
            v.Carve(2, 8, 8, 28, 16, 12);
            v.Fill(2, 8, 8, 28, 9, 12, white);
            v.Fill(2, 11, 6, 28, 12, 10, white);
            for (int x = 3; x < 28; x++) if (x % 3 != 0) { v.Set(x, 9, 9, black); v.Set(x, 12, 7, black); }
            v.Fill(0, 16, 0, 30, 30, 3, wood);
            v.Fill(4, 20, 3, 26, 26, 4, woodDark);                                              // leggio con lo spartito
            v.Fill(8, 21, 4, 22, 25, 5, white);
            for (int x = 3; x < 28; x += 3) { v.Set(x, 14, 3, stopC); v.Set(x + 1, 16, 3, stopC); }
            for (int x = 3; x < 28; x += 2) v.Fill(x, 0, 12, x + 1, 1, 16, pedal);              // pedaliera
            v.Fill(2, 7, 17, 28, 9, 23, woodDark);                                              // panca
            foreach (int x in new[] { 2, 26 }) v.Fill(x, 0, 17, x + 2, 7, 23, woodDark);
            return Save("Messa Console organo", v, BottomCenter(v, 30, 23));
        }

        /// <summary>L'acquasantiera: una conchiglia di marmo su una colonnina, con l'acqua.</summary>
        public static GameObject HolyWaterFont()
        {
            var v = new VoxelBuilder(0.05f);
            int marble = v.C("#dcd6cc"), marbleDark = v.C("#b9b2a6"), water = v.C("#6a9ab0");
            v.Fill(-3, 0, -3, 4, 2, 4, marbleDark);
            v.Fill(-1, 2, -1, 2, 15, 2, marble);
            for (int x = -5; x <= 5; x++)
                for (int z = -5; z <= 5; z++)
                {
                    float d = Mathf.Sqrt(x * x + z * z);
                    if (d > 5.4f) continue;
                    v.Set(x, 15, z, marbleDark);
                    v.Set(x, 16, z, marble);
                    if (d > 4.2f) v.Set(x, 17, z, marble);
                    else v.Set(x, 17, z, water);
                }
            return Save("Messa Acquasantiera", v, new Vector3(0.5f * v.size, 0f, 0.5f * v.size));
        }

        // ------------------------------------------------------------------ oratorio, bacheca, cartello

        /// <summary>Panchina del giardino (1,8 m): listelli di legno, fianchi di ghisa verde con i braccioli.</summary>
        public static GameObject ParkBench()
        {
            var v = new VoxelBuilder(0.05f);
            int iron = v.C("#2e3a2e"), slat = v.C("#8a5a32"), slatDark = v.C("#6e4626");
            foreach (int x0 in new[] { 2, 32 })
            {
                v.Fill(x0, 0, 1, x0 + 2, 1, 11, iron);
                v.Fill(x0, 1, 2, x0 + 2, 9, 3, iron);
                v.Fill(x0, 1, 9, x0 + 2, 9, 10, iron);
                v.Fill(x0, 9, 9, x0 + 2, 13, 10, iron);
                v.Fill(x0, 13, 2, x0 + 2, 14, 11, iron);
                v.Fill(x0, 9, 0, x0 + 2, 19, 1, iron);
            }
            for (int z = 1; z < 11; z += 2) v.Fill(0, 9, z, 36, 10, z + 1, (z / 2) % 2 == 0 ? slat : slatDark);
            for (int y = 11; y < 19; y += 2) v.Fill(0, y, 0, 36, y + 1, 1, (y / 2) % 2 == 0 ? slat : slatDark);
            return Save("Messa Panchina", v, BottomCenter(v, 36, 11));
        }

        /// <summary>L'altalena dell'oratorio (4,2 m): telaio ad A azzurro, due seggiolini con le catene. Lunga lungo X.</summary>
        public static GameObject Swing()
        {
            var v = new VoxelBuilder(0.05f);
            int metal = v.C("#3a5a8a"), chain = v.C("#5a5c60"), seatC = v.C("#1e1e1e"), cap = v.C("#c9a23a");
            v.Fill(0, 50, -1, 84, 52, 1, metal);
            foreach (int x0 in new[] { 0, 82 })
            {
                for (int y = 0; y < 50; y++)
                {
                    int off = Mathf.RoundToInt((50 - y) * 0.28f);
                    v.Fill(x0, y, -off - 1, x0 + 2, y + 1, -off + 1, metal);
                    v.Fill(x0, y, off - 1, x0 + 2, y + 1, off + 1, metal);
                }
                v.Fill(x0, 20, -8, x0 + 2, 21, 9, metal);
                v.Fill(x0, 52, -1, x0 + 2, 53, 1, cap);
            }
            foreach (int s in new[] { 22, 50 })
            {
                for (int y = 17; y < 50; y++) { v.Set(s, y, 0, chain); v.Set(s + 11, y, 0, chain); }
                v.Fill(s, 16, -3, s + 12, 17, 3, seatC);
            }
            return Save("Messa Altalena", v, new Vector3(42f * v.size, 0f, 0f));
        }

        /// <summary>Lo scivolo (3,2 m): scaletta coi pioli gialli, pianerottolo blu, scivolo rosso con le sponde. Si scende verso +Z.</summary>
        public static GameObject Slide()
        {
            var v = new VoxelBuilder(0.05f);
            int red = v.C("#c0392b"), yellow = v.C("#e0b030"), metal = v.C("#8a8e94"), blue = v.C("#2e5fa0");
            v.Fill(0, 0, 0, 2, 40, 2, metal); v.Fill(14, 0, 0, 16, 40, 2, metal);
            for (int y = 4; y < 30; y += 5) v.Fill(2, y, 0, 14, y + 1, 2, yellow);
            v.Fill(0, 30, 2, 16, 32, 14, blue);
            v.Fill(0, 0, 12, 2, 30, 14, metal); v.Fill(14, 0, 12, 16, 30, 14, metal);
            v.Fill(0, 32, 2, 1, 38, 14, metal); v.Fill(15, 32, 2, 16, 38, 14, metal);
            v.Fill(0, 38, 2, 1, 39, 14, yellow); v.Fill(15, 38, 2, 16, 39, 14, yellow);
            for (int z = 14; z < 60; z++)
            {
                int y = 30 - Mathf.RoundToInt((z - 14) * 28f / 46f);
                v.Fill(2, y, z, 14, y + 1, z + 1, red);
                v.Fill(1, y, z, 2, y + 3, z + 1, red);
                v.Fill(14, y, z, 15, y + 3, z + 1, red);
            }
            v.Fill(2, 2, 60, 14, 3, 64, red);
            v.Fill(3, 0, 36, 5, 16, 38, metal); v.Fill(11, 0, 36, 13, 16, 38, metal);
            return Save("Messa Scivolo", v, BottomCenter(v, 16, 64));
        }

        /// <summary>Un pezzo di staccionata bianca a punta (2,5 m lungo X, dall'origine): due traverse e i paletti stretti.</summary>
        public static GameObject PicketFence()
        {
            var v = new VoxelBuilder(0.05f);
            int white = v.C("#e8e4da"), shade = v.C("#cfcabc");
            v.Fill(0, 6, 0, 50, 8, 1, shade);
            v.Fill(0, 16, 0, 50, 18, 1, shade);
            for (int x = 1; x < 50; x += 4)
            {
                v.Fill(x, 0, 1, x + 2, 22, 2, white);
                v.Set(x, 22, 1, white);
            }
            return Save("Messa Staccionata", v, new Vector3(0f, 0f, v.size));
        }

        /// <summary>La bacheca della parrocchia: due pali, il pannello di sughero con gli avvisi, un tettuccio.</summary>
        public static GameObject NoticeBoard()
        {
            var v = new VoxelBuilder(0.05f);
            int wood = v.C("#5a3a22"), woodDark = v.C("#3e2816"), cork = v.C("#b08a5a"), paperA = v.C("#efe8d6"), paperB = v.C("#e8d26a"),
                paperC = v.C("#a8c8e0"), ink = v.C("#3a3a3a"), pin = v.C("#c0392b");
            v.Fill(0, 0, 0, 2, 40, 2, wood); v.Fill(30, 0, 0, 32, 40, 2, wood);
            v.Fill(0, 18, 0, 32, 37, 2, woodDark);
            v.Fill(2, 20, 2, 30, 35, 3, cork);
            v.Fill(-1, 37, -1, 33, 39, 4, woodDark);
            v.Fill(3, 26, 3, 11, 34, 4, paperA); for (int y = 27; y < 33; y += 2) v.Fill(4, y, 4, 10, y + 1, 5, ink); v.Set(7, 33, 4, pin);
            v.Fill(13, 22, 3, 19, 30, 4, paperB); for (int y = 23; y < 29; y += 2) v.Fill(14, y, 4, 18, y + 1, 5, ink); v.Set(16, 29, 4, pin);
            v.Fill(21, 25, 3, 28, 33, 4, paperC); v.Fill(23, 27, 4, 26, 31, 5, pin); v.Set(24, 32, 4, pin);
            return Save("Messa Bacheca", v, BottomCenter(v, 32, 4));
        }

        static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            ['C'] = new[] { "###", "#..", "#..", "#..", "###" },
            ['H'] = new[] { "#.#", "#.#", "###", "#.#", "#.#" },
            ['I'] = new[] { "###", ".#.", ".#.", ".#.", "###" },
            ['E'] = new[] { "###", "#..", "##.", "#..", "###" },
            ['S'] = new[] { "###", "#..", "###", "..#", "###" },
            ['A'] = new[] { ".#.", "#.#", "###", "#.#", "#.#" },
            ['M'] = new[] { "#.#", "###", "###", "#.#", "#.#" },
            ['O'] = new[] { "###", "#.#", "#.#", "#.#", "###" },
            ['R'] = new[] { "##.", "#.#", "##.", "#.#", "#.#" },
            ['1'] = new[] { ".#.", "##.", ".#.", ".#.", "###" },
            ['0'] = new[] { "###", "#.#", "#.#", "#.#", "###" },
        };

        /// <summary>Scrive a cubetti (caratteri 3 x 5, ogni pixel 'scale' cubetti) sulla faccia z, a partire da (x0, y0) in basso a sinistra.</summary>
        static void Text(VoxelBuilder v, string s, int x0, int y0, int z, int color, int scale)
        {
            int x = x0;
            foreach (char ch in s)
            {
                if (Font.TryGetValue(ch, out string[] g))
                    for (int row = 0; row < 5; row++)
                        for (int col = 0; col < 3; col++)
                            if (g[row][col] == '#')
                                v.Fill(x + col * scale, y0 + (4 - row) * scale, z, x + (col + 1) * scale, y0 + (5 - row) * scale, z + 1, color);
                x += 4 * scale;
            }
        }

        /// <summary>Il cartello della chiesa sulla strada: "CHIESA" e "MESSA ORE 10", bianco con la cornice verde, su due pali.</summary>
        public static GameObject ChurchSign()
        {
            var v = new VoxelBuilder(0.05f);
            int white = v.C("#eeeae0"), green = v.C("#2a4a32"), post = v.C("#4a3420"), gold = v.C("#c9a640");
            v.Fill(4, 0, 0, 6, 20, 2, post); v.Fill(48, 0, 0, 50, 20, 2, post);
            v.Fill(0, 18, 0, 54, 44, 2, green);
            v.Fill(2, 20, 1, 52, 42, 3, white);
            Text(v, "CHIESA", 4, 31, 3, green, 2);
            Text(v, "MESSA ORE 10", 3, 23, 3, green, 1);
            v.Fill(26, 44, 0, 28, 53, 2, gold);                                                 // la croce sopra il cartello
            v.Fill(23, 49, 0, 31, 51, 2, gold);
            return Save("Messa Cartello chiesa", v, BottomCenter(v, 54, 3));
        }
    }
}
