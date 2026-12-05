using UnityEngine;
using UnityEngine.SceneManagement;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Il salvataggio della storia: a che capitolo si è arrivati (si riparte dal suo inizio con "Continua") e fino a
    /// quale capitolo si è giocato (quelli si possono rigiocare da "Capitoli"). Si salva da solo all'inizio e alla fine
    /// di ogni capitolo (PlayerPrefs). Il menu principale è la scena "Menu".
    /// </summary>
    public static class SaveGame
    {
        public const string MenuScene = "Menu";

        public class Chapter { public string title, line, scene; }

        /// <summary>I capitoli del gioco (quelli senza scena arrivano più avanti).</summary>
        public static readonly Chapter[] Chapters =
        {
            new Chapter { title = "La Chiesa", line = "Sabato mattina, la messa con la mamma.", scene = "Messa_Capitolo1" },
            new Chapter { title = "Capitolo 2", line = "A casa, in mezzo al grano.", scene = "Messa_Capitolo2" },
            new Chapter { title = "Capitolo 3", line = "La stazione di servizio, di notte, sotto la pioggia.", scene = "Messa_Capitolo3" },
            new Chapter { title = "Capitolo 4", line = "La strada, senza benzina, nella nebbia.", scene = "Messa_Capitolo4" },
        };

        public static bool HasSave => PlayerPrefs.GetInt("fl_save_has", 0) == 1;
        /// <summary>Il capitolo da cui riparte "Continua" (1 = il primo).</summary>
        public static int Current => Mathf.Clamp(PlayerPrefs.GetInt("fl_save_chapter", 1), 1, Chapters.Length);
        /// <summary>Fin dove si è giocato: i capitoli da 1 a questo si possono rigiocare.</summary>
        public static int Reached => Mathf.Clamp(PlayerPrefs.GetInt("fl_save_reached", 0), 0, Chapters.Length);
        /// <summary>Il capitolo che si sta giocando adesso finisce (per sapere se tornare al menu).</summary>
        public static bool Finished(int chapter) => PlayerPrefs.GetInt("fl_save_done" + chapter, 0) == 1;

        public static bool Available(int chapter)
        {
            if (chapter < 1 || chapter > Chapters.Length) return false;
            string s = Chapters[chapter - 1].scene;
            return !string.IsNullOrEmpty(s) && Application.CanStreamedLevelBeLoaded(s);
        }

        /// <summary>All'inizio di un capitolo: si riparte da qui, e da qui in giù si può rigiocare.</summary>
        public static void ChapterStarted(int chapter)
        {
            PlayerPrefs.SetInt("fl_save_has", 1);
            PlayerPrefs.SetInt("fl_save_chapter", chapter);
            PlayerPrefs.SetInt("fl_save_reached", Mathf.Max(Reached, chapter));
            PlayerPrefs.Save();
        }

        /// <summary>Alla fine di un capitolo: "Continua" porta al successivo, che si sblocca.</summary>
        public static void ChapterFinished(int chapter)
        {
            int next = Mathf.Min(chapter + 1, Chapters.Length);
            PlayerPrefs.SetInt("fl_save_done" + chapter, 1);
            PlayerPrefs.SetInt("fl_save_has", 1);
            PlayerPrefs.SetInt("fl_save_chapter", next);
            PlayerPrefs.SetInt("fl_save_reached", Mathf.Max(Reached, next));
            PlayerPrefs.Save();
        }

        /// <summary>Nuova partita: si riparte dal capitolo 1 (i capitoli già giocati restano sbloccati).</summary>
        public static void NewGame()
        {
            PlayerPrefs.SetInt("fl_save_has", 1);
            PlayerPrefs.SetInt("fl_save_chapter", 1);
            PlayerPrefs.SetInt("fl_save_reached", Mathf.Max(Reached, 1));
            PlayerPrefs.Save();
        }

        public static bool Load(int chapter)
        {
            if (!Available(chapter)) return false;
            SceneManager.LoadScene(Chapters[chapter - 1].scene);
            return true;
        }

        /// <summary>Finito un capitolo si passa subito al successivo (se c'è), senza tornare al menu.</summary>
        public static void NextChapter(int finished)
        {
            if (!Load(finished + 1)) BackToMenu();
        }

        public static void BackToMenu()
        {
            if (Application.CanStreamedLevelBeLoaded(MenuScene)) SceneManager.LoadScene(MenuScene);
        }
    }
}
