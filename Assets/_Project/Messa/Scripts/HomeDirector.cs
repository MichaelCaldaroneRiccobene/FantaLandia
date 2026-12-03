using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Regia del capitolo 2 (la casa). Per ora: salva che il capitolo è iniziato, scrive l'obiettivo nel quaderno di
    /// pausa e fa i suoni d'ambiente (vento e insetti d'estate fuori, attutiti quando si entra in casa).
    /// I segnaposti della storia sono nella scena (gruppo "Segnaposti della storia").
    /// </summary>
    public class HomeDirector : MonoBehaviour
    {
        public const int Chapter = 2;
        [TextArea] public string objective = "Esplora la casa";

        [Header("Ambiente")]
        [Tooltip("Il dentro della casa (x0, z0, x1, z1): lì vento e insetti si sentono piano")]
        public Vector4 house = new Vector4(0f, 0f, 13f, 8f);
        public float windVolume = 0.32f, insectsVolume = 0.16f;
        [Range(0f, 1f)] public float indoors = 0.25f;

        AudioSource wind, insects;
        Transform player;
        float inside;

        void Start()
        {
            SaveGame.ChapterStarted(Chapter);
            FantaLandia.Horror.Story.StoryDirector.Objective = objective;
            wind = Loop("Vento", ChurchSounds.Wind(), windVolume);
            insects = Loop("Insetti", ChurchSounds.Insects(), insectsVolume);
            var cam = Camera.main;
            if (cam != null) player = cam.transform;
        }

        AudioSource Loop(string name, AudioClip clip, float volume)
        {
            var src = new GameObject(name).AddComponent<AudioSource>();
            src.transform.SetParent(transform, false);
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = volume;
            src.time = clip != null ? Random.Range(0f, clip.length) : 0f;
            src.Play();
            return src;
        }

        void Update()
        {
            if (player == null) return;
            Vector3 p = player.position;
            bool isIn = p.x > house.x && p.x < house.z && p.z > house.y && p.z < house.w;
            inside = Mathf.MoveTowards(inside, isIn ? 1f : 0f, Time.deltaTime * 1.5f);
            float k = Mathf.Lerp(1f, indoors, inside);
            if (wind != null) wind.volume = windVolume * k;
            if (insects != null) insects.volume = insectsVolume * k;
        }
    }
}
