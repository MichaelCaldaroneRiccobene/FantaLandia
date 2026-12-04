using FantaLandia.Horror.Audio;
using FantaLandia.Horror.UI;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Regia del capitolo 3 (la stazione di servizio). Per ora è solo il block out: salva che il capitolo è iniziato,
    /// scrive l'obiettivo nel quaderno di pausa e fa i suoni d'ambiente (pioggia forte fuori, attutita dentro).
    /// I segnaposti della storia sono nella scena (gruppo "Segnaposti della storia").
    /// </summary>
    public class StationDirector : MonoBehaviour
    {
        public const int Chapter = 3;
        [TextArea] public string objective = "Aspetta in fila col papà";
        [Tooltip("Il dentro del negozio (x0, z0, x1, z1)")]
        public Vector4 shop = new Vector4(0f, 0f, 16f, 10f);

        AudioSource rain;
        AudioLowPassFilter filter;
        Transform player;
        float inside = 1f;

        void Start()
        {
            SaveGame.ChapterStarted(Chapter);
            FantaLandia.Horror.Story.StoryDirector.Objective = objective;
            rain = HorrorAudio.CreateLoop(transform, HomeAudio.Rain(true), 0.5f * GameSettings.Effects, false);
            rain.Play();
            filter = rain.gameObject.AddComponent<AudioLowPassFilter>();
            var cam = Camera.main;
            if (cam != null) player = cam.transform;
        }

        void Update()
        {
            if (player == null) return;
            Vector3 p = player.position;
            bool isIn = p.x > shop.x && p.x < shop.z && p.z > shop.y && p.z < shop.w;
            inside = Mathf.MoveTowards(inside, isIn ? 1f : 0f, Time.deltaTime * 1.5f);
            rain.volume = Mathf.Lerp(0.6f, 0.35f, inside) * GameSettings.Effects;
            filter.cutoffFrequency = Mathf.Lerp(22000f, 1800f, inside);
        }
    }
}
