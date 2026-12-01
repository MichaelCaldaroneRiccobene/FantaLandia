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
            () => Adult("Fedele_1", false, "#c99a7a", "#3a2a1a", HairStyle.Short, Top.LongSleeve, "#e8e4d8", Bottom.Slacks, "#3a3a44", Shoes.Loafers, "#2a1a10", 0.3f),
            () => Adult("Fedele_2", true, "#e8c4ae", "#8a6a4a", HairStyle.Bob, Top.Cardigan, "#7a8aa8", Bottom.Slacks, "#2e3448", Shoes.Loafers, "#3a2a20", 0.1f),
            () => Adult("Fedele_3", false, "#a87a5a", "#1a1410", HairStyle.Buzz, Top.LongSleeve, "#8aa0b8", Bottom.Slacks, "#4a3a2a", Shoes.Loafers, "#1a1410", 0.5f),
            () => Adult("Fedele_4", true, "#d8b49a", "#c8c4bc", HairStyle.Curly, Top.Cardigan, "#a86a6a", Bottom.Slacks, "#4a4a52", Shoes.Loafers, "#2a2a2a", 0.3f),
            () => Adult("Fedele_5", false, "#e0b898", "#9a9690", HairStyle.Bald, Top.Cardigan, "#6a5a3a", Bottom.Slacks, "#5a5048", Shoes.Loafers, "#2a1a10", 0.6f),
            () => Adult("Fedele_6", true, "#8a5a3e", "#1a1210", HairStyle.Ponytail, Top.LongSleeve, "#d8c890", Bottom.Slacks, "#3a3020", Shoes.Loafers, "#1a1410", 0f),
            () => Adult("Fedele_7", false, "#d4a888", "#6a4a2a", HairStyle.Short, Top.Flannel, "#5a2a2a", Bottom.Jeans, "#33465e", Shoes.HighTops, "#3a2a1a", 0.2f),
            () => Adult("Fedele_8", true, "#f0d0b8", "#d8b060", HairStyle.Long, Top.LongSleeve, "#e0b8c8", Bottom.Slacks, "#6a6070", Shoes.Loafers, "#4a3a3a", 0f),
        };

        public static readonly System.Func<Shape>[] Kids =
        {
            () => Child(Adult("Bambino_1", false, "#e0b898", "#5a3a20", HairStyle.Short, Top.LongSleeve, "#8a9ab8", Bottom.Slacks, "#2e3448", Shoes.Loafers, "#2a1a10", 0f)),
            () => Child(Adult("Bambina_1", true, "#f0d0b8", "#c89048", HairStyle.Ponytail, Top.Cardigan, "#d8a0b0", Bottom.Slacks, "#4a3a52", Shoes.Loafers, "#4a2a2a", 0f)),
            () => Child(Adult("Bambino_2", false, "#9a6a4a", "#1a1210", HairStyle.Buzz, Top.LongSleeve, "#e8e4d8", Bottom.Slacks, "#3a3a44", Shoes.Sneakers, "#e8e8e8", 0f)),
        };

        /// <summary>Il figliolo: camicia bianca della domenica, pantaloni blu scuri, scarpe buone. Capelli castani spettinati.</summary>
        public static Shape Figliolo()
        {
            Shape s = Child(Male());
            s.id = "Messa_Figliolo"; s.displayName = "Figliolo";
            s.skin = C("#e6b898"); s.hair = C("#6a4424"); s.pupil = C("#5a7aa0");
            s.hairStyle = HairStyle.Short;
            s.outfit = new Outfit
            {
                top = Top.LongSleeve, topColor = C("#eeeae0"), topColor2 = C("#d8d4c8"),
                bottom = Bottom.Slacks, bottomColor = C("#2a3450"),
                shoes = Shoes.Loafers, shoeColor = C("#3a2418"), shoeColor2 = C("#3a2418"),
            };
            return s;
        }

        /// <summary>Marilù: capelli raccolti, golfino color crema sopra una camicetta, gonna-pantalone scura.</summary>
        public static Shape Marilu()
        {
            Shape s = Female();
            s.id = "Messa_Marilu"; s.displayName = "Marilù";
            s.skin = C("#ecc8ae"); s.hair = C("#7a4a2a"); s.pupil = C("#4a6a8a"); s.lips = C("#b05a64");
            s.hairStyle = HairStyle.Bob;
            s.outfit = new Outfit
            {
                top = Top.Cardigan, topColor = C("#e8dcc0"), topColor2 = C("#a83a4a"),
                bottom = Bottom.Slacks, bottomColor = C("#3a3448"),
                shoes = Shoes.Loafers, shoeColor = C("#2a1a1a"), shoeColor2 = C("#2a1a1a"),
            };
            return s;
        }

        /// <summary>Jeff: si riconosce dalla giacca di jeans chiara e dal cappello (il dettaglio che il figliolo ricorderà).</summary>
        public static Shape Jeff()
        {
            Shape s = Male();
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

        public static Shape Earl()
        {
            Shape s = Adult("Messa_Earl", false, "#c89070", "#9a968c", HairStyle.Short, Top.LongSleeve, "#c8d8c0", Bottom.Slacks, "#4a4a3a", Shoes.Loafers, "#2a1a10", 0.45f);
            s.displayName = "Earl"; s.beard = BeardStyle.Full;
            return s;
        }

        public static Shape Peggy()
        {
            Shape s = Adult("Messa_Peggy", true, "#f0ccb4", "#e0c890", HairStyle.Curly, Top.Cardigan, "#c88a50", Bottom.Slacks, "#5a4030", Shoes.Loafers, "#3a2a1a", 0.35f);
            s.displayName = "Peggy";
            return s;
        }

        /// <summary>Il pastore: tonaca nera lunga con il colletto bianco, capelli grigi pettinati.</summary>
        public static Shape Pastore()
        {
            Shape s = Male();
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

        /// <summary>
        /// Proporzioni da bambino di 8-9 anni (circa 1,3 m): tutto più corto e stretto, la testa meno (resta grande
        /// rispetto al corpo, come nei bambini); niente pancia né barba.
        /// </summary>
        public static Shape Child(Shape s)
        {
            const float k = 0.72f, kw = 0.78f, kh = 0.88f;
            s.ankleH *= k; s.shinLen *= k; s.thighLen *= k; s.hipJointDrop *= k; s.hipJointX *= kw;
            s.thighW *= kw; s.shinW *= kw; s.footW *= kw; s.footLen *= k;
            s.pelvisW *= kw; s.pelvisD *= kw; s.pelvisH *= k;
            s.absW *= kw; s.absD *= kw; s.absH *= k;
            s.chestW *= kw; s.chestD *= kw; s.chestH *= k;
            s.shoulderX *= kw; s.shoulderDrop *= k;
            s.upperArmLen *= k; s.upperArmW *= kw; s.forearmLen *= k; s.forearmW *= kw; s.handLen *= k;
            s.neckW *= kw; s.neckH *= k;
            s.headW *= kh; s.headH *= kh; s.headD *= kh;
            s.belly = 0f;
            s.beard = BeardStyle.None;
            return s;
        }
    }
}
