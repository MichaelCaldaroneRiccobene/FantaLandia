using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Regia del capitolo 2 (la casa). Per ora è solo il block out: salva che il capitolo è iniziato e scrive l'obiettivo
    /// nel quaderno di pausa. I segnaposti della storia sono già nella scena (gruppo "Segnaposti della storia").
    /// </summary>
    public class HomeDirector : MonoBehaviour
    {
        public const int Chapter = 2;
        [TextArea] public string objective = "Esplora la casa (block out)";

        void Start()
        {
            SaveGame.ChapterStarted(Chapter);
            FantaLandia.Horror.Story.StoryDirector.Objective = objective;
        }
    }
}
