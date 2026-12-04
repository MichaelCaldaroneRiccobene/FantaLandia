using System.Collections.Generic;
using FantaLandia.EditorTools;
using UnityEditor;
using UnityEngine;
using static FantaLandia.EditorTools.BlockyCharacterBuilder;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// I personaggi del capitolo della messa (anni '90, vestiti della domenica). Prima versione: verranno
    /// caratterizzati meglio. Il figliolo e gli altri bambini hanno proporzioni da bambino (circa 1,3 m).
    /// Menu: FantaLandia Messa > Crea personaggi.
    /// </summary>
    public static class MessaCast
    {
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return c; }

        [MenuItem("FantaLandia Messa/Crea personaggi")]
        public static Dictionary<string, GameObject> BuildAll()
        {
            var d = new Dictionary<string, GameObject>
            {
                ["figliolo"] = Build(Figliolo()),
                ["marilu"] = Build(Marilu()),
                ["jeff"] = Build(Jeff()),
                ["giustino"] = Build(Giustino()),
                ["cassiera"] = Build(Cassiera()),
                ["commesso"] = Build(Commesso()),
                ["cliente"] = Build(Cliente()),
                ["earl"] = Build(Earl()),
                ["peggy"] = Build(Peggy()),
                ["pastore"] = Build(Pastore()),
                ["hank"] = Build(Hank()),
                ["walt"] = Build(Walt()),
                ["doris"] = Build(Doris()),
            };
            // i fedeli: un po' di varietà (uomini, donne, anziani) e qualche bambino
            for (int i = 0; i < Congregation.Length; i++) d["fedele" + i] = Build(Congregation[i]());
            for (int i = 0; i < Kids.Length; i++) d["bambino" + i] = Build(Kids[i]());
            Debug.Log("[FantaLandia Messa] Personaggi creati");
            return d;
        }

        public static readonly System.Func<Shape>[] Congregation =
        {
            () => Farmer(Adult("Fedele_1", false, "#c99a7a", "#3a2a1a", HairStyle.Short, Top.Flannel, "#7a2a22", Bottom.Jeans, "#34465e", Shoes.HighTops, "#5a3a1a", 0.35f), "#2a2a2a", true, "#3a5a2a"),
            () => Farmer(Adult("Fedele_2", true, "#e8c4ae", "#8a6a4a", HairStyle.Bob, Top.Cardigan, "#a89060", Bottom.Slacks, "#5a4a3a", Shoes.Loafers, "#4a3020", 0.1f), "#e8e0d0"),
            () => Farmer(Adult("Fedele_3", false, "#a87a5a", "#1a1410", HairStyle.Buzz, Top.Flannel, "#3a5a3a", Bottom.Jeans, "#3a4a60", Shoes.HighTops, "#6a4a2a", 0.5f), "#1a1a1a", true, "#b8a888"),
            () => Farmer(Adult("Fedele_4", true, "#d8b49a", "#c8c4bc", HairStyle.Curly, Top.Cardigan, "#7a4a3a", Bottom.Slacks, "#4a3e34", Shoes.Loafers, "#2a2018", 0.3f), "#d8c8a8"),
            () => Farmer(Adult("Fedele_5", false, "#e0b898", "#9a9690", HairStyle.Bald, Top.LongSleeve, "#c8b890", Bottom.Jeans, "#3a4658", Shoes.HighTops, "#4a3018", 0.6f), "#1a1a1a", true, "#8a2a22"),
            () => Farmer(Adult("Fedele_6", true, "#8a5a3e", "#1a1210", HairStyle.Ponytail, Top.Flannel, "#6a3a5a", Bottom.Jeans, "#3a4a66", Shoes.HighTops, "#5a3a22", 0f), "#2a1a2a"),
            () => Farmer(Adult("Fedele_7", false, "#d4a888", "#6a4a2a", HairStyle.Short, Top.Flannel, "#8a6a2a", Bottom.Jeans, "#33465e", Shoes.HighTops, "#3a2a1a", 0.2f), "#1a1a1a", true, "#2a3a6a"),
            () => Farmer(Adult("Fedele_8", true, "#f0d0b8", "#d8b060", HairStyle.Long, Top.Cardigan, "#6a7a4a", Bottom.Slacks, "#5a4a40", Shoes.Loafers, "#4a3a2a", 0f), "#e8dcc0"),
        };

        /// <summary>Gente di campagna: il secondo colore (quadri della flanella, bordi) e, per gli uomini, il cappellino.</summary>
        static Shape Farmer(Shape s, string second, bool cap = false, string capColor = "#3a5a2a")
        {
            s.outfit.topColor2 = C(second);
            if (cap) { s.outfit.hat = Hat.Cap; s.outfit.hatColor = C(capColor); }
            return s;
        }

        public static readonly System.Func<Shape>[] Kids =
        {
            () => Child(Adult("Bambino_1", false, "#e0b898", "#5a3a20", HairStyle.Short, Top.LongSleeve, "#8a9ab8", Bottom.Slacks, "#2e3448", Shoes.Loafers, "#2a1a10", 0f)),
            () => Child(Adult("Bambina_1", true, "#f0d0b8", "#c89048", HairStyle.Ponytail, Top.Cardigan, "#d8a0b0", Bottom.Slacks, "#4a3a52", Shoes.Loafers, "#4a2a2a", 0f)),
            () => Child(Adult("Bambino_2", false, "#9a6a4a", "#1a1210", HairStyle.Buzz, Top.LongSleeve, "#e8e4d8", Bottom.Slacks, "#3a3a44", Shoes.Sneakers, "#e8e8e8", 0f)),
        };

        /// <summary>Il figliolo: camicia bianca della domenica, pantaloni blu scuri, scarpe buone. Capelli castani spettinati.</summary>
        public static Shape Figliolo()
        {
            Shape s = Child(Male(), 0.66f);
            s.id = "Messa_Figliolo"; s.displayName = "Figliolo";
            s.skin = C("#e6b898"); s.hair = C("#6a4424"); s.pupil = C("#5a7aa0");
            s.hairStyle = HairStyle.Short;
            s.outfit = new Outfit
            {
                top = Top.Flannel, topColor = C("#5a7aa8"), topColor2 = C("#e8e4d8"),
                bottom = Bottom.Jeans, bottomColor = C("#3a4a6a"),
                shoes = Shoes.Sneakers, shoeColor = C("#e8e4dc"), shoeColor2 = C("#8a2a22"),
            };
            return s;
        }

        /// <summary>Marilù, donna di campagna: coda di cavallo, camicia di flanella rosa e crema, jeans, stivaletti di cuoio.</summary>
        public static Shape Marilu()
        {
            Shape s = Tall(Female(), 0.97f);
            s.id = "Messa_Marilu"; s.displayName = "Marilù";
            s.skin = C("#ecc8ae"); s.hair = C("#7a4a2a"); s.pupil = C("#4a6a8a"); s.lips = C("#b05a64");
            s.hairStyle = HairStyle.Ponytail;
            s.outfit = new Outfit
            {
                top = Top.Flannel, topColor = C("#c89a8a"), topColor2 = C("#f0e6d6"),
                bottom = Bottom.Jeans, bottomColor = C("#4a5a76"),
                shoes = Shoes.HighTops, shoeColor = C("#6a4428"), shoeColor2 = C("#4a2c18"),
            };
            return s;
        }

        /// <summary>
        /// Giustino, il papà: contadino robusto, barba corta, camicia di flanella rossa e nera, jeans da lavoro, scarponi,
        /// cappellino da trattore. Alto e un po' di pancia.
        /// </summary>
        public static Shape Giustino()
        {
            Shape s = Tall(Male(), 1.07f);
            s.id = "Messa_Giustino"; s.displayName = "Giustino";
            s.skin = C("#c8916c"); s.hair = C("#4a3220"); s.pupil = C("#4a5a3a");
            s.hairStyle = HairStyle.Short; s.beard = BeardStyle.Stubble; s.belly = 0.4f;
            s.outfit = new Outfit
            {
                top = Top.Flannel, topColor = C("#8a2a22"), topColor2 = C("#1e1a18"),
                bottom = Bottom.Jeans, bottomColor = C("#34465e"),
                shoes = Shoes.HighTops, shoeColor = C("#5a3a1e"), shoeColor2 = C("#3a2412"),
                hat = Hat.Cap, hatColor = C("#3a5a2a"),
            };
            return s;
        }

        /// <summary>Jeff: si riconosce dalla giacca di jeans chiara e dal cappello (il dettaglio che il figliolo ricorderà).</summary>
        public static Shape Jeff()
        {
            Shape s = Tall(Male(), 1.05f);
            s.id = "Messa_Jeff"; s.displayName = "Jeff";
            s.skin = C("#d4a684"); s.hair = C("#8a7050"); s.pupil = C("#3a5a3a");
            s.hairStyle = HairStyle.Short; s.beard = BeardStyle.Mustache; s.belly = 0.25f;
            s.outfit = new Outfit
            {
                top = Top.LongSleeve, topColor = C("#7a9ac0"), topColor2 = C("#5a7aa0"),
                bottom = Bottom.Jeans, bottomColor = C("#3a4a66"),
                shoes = Shoes.HighTops, shoeColor = C("#6a4a2a"), shoeColor2 = C("#4a3018"),
                hat = Hat.Cap, hatColor = C("#e8e0c8"),
            };
            return s;
        }

/// <summary>Capitolo 3: la ragazza alla cassa del minimarket (coda di cavallo, polo rossa della divisa).</summary>
        public static Shape Cassiera() { var s = Adult("Messa_Cassiera", true, "#f0d0b8", "#3a2418", HairStyle.Ponytail, Top.TShirt, "#b3332e", Bottom.Jeans, "#2e3a52", Shoes.Sneakers, "#e8e8e8", 0f); s.displayName = "Cassiera"; return s; }

        /// <summary>Capitolo 3: il commesso (ragazzo, cappellino all'indietro, la stessa polo della divisa).</summary>
        public static Shape Commesso() { var s = Adult("Messa_Commesso", false, "#c8956c", "#2a1a10", HairStyle.Short, Top.TShirt, "#b3332e", Bottom.Jeans, "#3a4a66", Shoes.Sneakers, "#3a3a3a", 0.05f); s.displayName = "Commesso"; s.outfit.hat = Hat.CapBackwards; s.outfit.hatColor = C("#1e2a4a"); return s; }

        /// <summary>Capitolo 3: l'uomo in fila davanti al papà (camionista: giacca di jeans, cappellino).</summary>
        /// <summary>I militari del capitolo 4: mimetica verde oliva, anfibi neri (elmetto, maschera antigas e armi le mette il generatore della scena).</summary>
        public static Shape Soldato(int i)
        {
            string[] skins = { "#d8ac88", "#a87a58", "#e0b898", "#7a5238", "#c89a78" };
            var s = Adult("Messa_Soldato" + i, false, skins[i % skins.Length], "#2a2622", HairStyle.Buzz, Top.LongSleeve, "#4b5236", Bottom.Slacks, "#444a32", Shoes.HighTops, "#1c1c1c", 0.05f);
            s.displayName = "Militare";
            return s;
        }

        public static Shape Cliente() { var s = Adult("Messa_Cliente", false, "#d8ac88", "#6a6a6a", HairStyle.Short, Top.LongSleeve, "#5a7aa0", Bottom.Jeans, "#2e3a52", Shoes.HighTops, "#5a3a1a", 0.55f); s.displayName = "Cliente"; s.outfit.hat = Hat.Cap; s.outfit.hatColor = C("#c8c0a8"); return s; }

                public static Shape Earl()
        {
            Shape s = Farmer(Adult("Messa_Earl", false, "#c89070", "#9a968c", HairStyle.Short, Top.Flannel, "#4a5a3a", Bottom.Jeans, "#3a4658", Shoes.HighTops, "#5a3a1a", 0.45f), "#1a1a1a", true, "#8a6a3a");
            s.displayName = "Earl"; s.beard = BeardStyle.Full;
            return s;
        }

        public static Shape Peggy()
        {
            Shape s = Farmer(Adult("Messa_Peggy", true, "#f0ccb4", "#e0c890", HairStyle.Curly, Top.Cardigan, "#a8804a", Bottom.Slacks, "#5a4030", Shoes.Loafers, "#3a2a1a", 0.35f), "#e8dcc0");
            s.displayName = "Peggy";
            return s;
        }

        /// <summary>Il pastore: tonaca nera lunga con il colletto bianco, capelli grigi pettinati.</summary>
        public static Shape Pastore()
        {
            Shape s = Tall(Male(), 1.07f); // alto, si vede da lontano
            s.id = "Messa_Pastore"; s.displayName = "Pastore";
            s.skin = C("#e0bca0"); s.hair = C("#b8b4ac"); s.pupil = C("#6a7a8a");
            s.hairStyle = HairStyle.Short; s.beard = BeardStyle.None;
            s.outfit = new Outfit
            {
                top = Top.Robe, topColor = C("#16161a"), topColor2 = C("#f2f0ea"),
                bottom = Bottom.Slacks, bottomColor = C("#16161a"),
                shoes = Shoes.Loafers, shoeColor = C("#0e0e10"), shoeColor2 = C("#0e0e10"),
            };
            return s;
        }

        // i fumatori davanti alla chiesa
        public static Shape Hank() { var s = Adult("Messa_Hank", false, "#c08a68", "#4a3a2a", HairStyle.Short, Top.Flannel, "#8a3a2a", Bottom.Jeans, "#3a4a66", Shoes.HighTops, "#5a3a1a", 0.4f); s.displayName = "Hank"; s.outfit.hat = Hat.Cap; s.outfit.hatColor = C("#2a4a2a"); return s; }
        public static Shape Walt() { var s = Adult("Messa_Walt", false, "#d8b090", "#2a2018", HairStyle.Mullet, Top.TShirt, "#d8d0b8", Bottom.Jeans, "#4a5a76", Shoes.Sneakers, "#e8e8e8", 0.1f); s.displayName = "Walt"; return s; }
        public static Shape Doris() { var s = Adult("Messa_Doris", true, "#e8c0a4", "#a8a49c", HairStyle.Curly, Top.Cardigan, "#6a8a7a", Bottom.Slacks, "#3a3a42", Shoes.Loafers, "#2a1a1a", 0.3f); s.displayName = "Doris"; return s; }

        static Shape Adult(string id, bool female, string skin, string hair, HairStyle hs, Top top, string topCol, Bottom bottom, string botCol, Shoes shoes, string shoeCol, float belly)
        {
            Shape s = female ? Female() : Male();
            s.id = id; s.displayName = id;
            Tall(s, HeightFor(id));
            s.skin = C(skin); s.hair = C(hair);
            s.hairStyle = hs; s.belly = belly;
            if (!female) s.beard = BeardStyle.None;
            s.outfit = new Outfit
            {
                top = top, topColor = C(topCol), topColor2 = C(topCol) * 0.8f,
                bottom = bottom, bottomColor = C(botCol),
                shoes = shoes, shoeColor = C(shoeCol), shoeColor2 = C(shoeCol),
            };
            return s;
        }

        /// <summary>Un'altezza un po' diversa per ogni adulto (dal 92% al 108% dello standard), fissa per nome.</summary>
        static float HeightFor(string id)
        {
            int h = 17;
            foreach (char ch in id) h = h * 31 + ch;
            return 0.92f + (Mathf.Abs(h) % 1000) / 1000f * 0.16f;
        }

        /// <summary>Allunga o accorcia un adulto: gambe, busto, braccia e collo; larghezze appena (un alto non è più magro).</summary>
        public static Shape Tall(Shape s, float k)
        {
            float kw = Mathf.Lerp(1f, k, 0.35f);
            s.ankleH *= k; s.shinLen *= k; s.thighLen *= k; s.hipJointDrop *= k;
            s.pelvisH *= k; s.absH *= k; s.chestH *= k; s.neckH *= k;
            s.upperArmLen *= k; s.forearmLen *= k; s.handLen *= k; s.footLen *= Mathf.Lerp(1f, k, 0.6f);
            s.chestW *= kw; s.absW *= kw; s.pelvisW *= kw; s.shoulderX *= kw;
            s.thighW *= kw; s.shinW *= kw; s.upperArmW *= kw; s.forearmW *= kw;
            return s;
        }

        /// <summary>
        /// Proporzioni da bambino di 8-9 anni (circa 1,3 m): tutto più corto e stretto, la testa meno (resta grande
        /// rispetto al corpo, come nei bambini); niente pancia né barba.
        /// </summary>
        public static Shape Child(Shape s, float k = 0.72f)
        {
            // proporzioni da bambino: gambe e busto corti e stretti, la TESTA quasi come quella di un adulto
            // (nei bambini la testa è grande rispetto al corpo: è questo che li fa sembrare bambini), collo corto
            float kw = 0.76f, torso = k * 0.94f, head = 0.97f;
            s.ankleH *= k; s.shinLen *= k * 0.96f; s.thighLen *= k * 0.96f; s.hipJointDrop *= k; s.hipJointX *= kw;
            s.thighW *= kw; s.shinW *= kw; s.footW *= kw; s.footLen *= k;
            s.pelvisW *= kw; s.pelvisD *= kw; s.pelvisH *= torso;
            s.absW *= kw; s.absD *= kw; s.absH *= torso;
            s.chestW *= kw * 0.95f; s.chestD *= kw; s.chestH *= torso;
            s.shoulderX *= kw * 0.95f; s.shoulderDrop *= k;
            s.upperArmLen *= k; s.upperArmW *= kw; s.forearmLen *= k; s.forearmW *= kw; s.handLen *= k;
            s.neckW *= kw; s.neckH *= 0.5f;
            s.headW *= head; s.headH *= head * 0.96f; s.headD *= head;
            s.belly = 0f;
            s.beard = BeardStyle.None;
            s.child = true;               // petto piatto, viso paffuto
            s.headW *= 1.04f;             // testa un po' più tonda
            return s;
        }
    }
}
