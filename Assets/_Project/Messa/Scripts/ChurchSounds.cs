using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// I suoni del capitolo della chiesa. Il generatore della scena aggancia qui i file registrati che trova in
    /// Assets/_Project/Messa/Audio (i nomi da usare sono nel LEGGIMI di quella cartella); dove il file non c'è, il
    /// gioco usa il segnaposto generato dal codice (ChurchAudio). Un solo oggetto per scena.
    /// </summary>
    public class ChurchSounds : MonoBehaviour
    {
        public static ChurchSounds Instance { get; private set; }

        [Header("Campane")]
        public AudioClip bellToll;           // un rintocco
        public AudioClip bellPeal;           // le campane a festa

        [Header("Fuori")]
        public AudioClip wind;               // loop
        public AudioClip insects;            // loop: cicale e grilli
        public AudioClip poleBuzz;           // loop: il ronzio dei pali della luce
        public AudioClip[] birds;            // cinguettii singoli
        public AudioClip lighter;            // l'accendino dei fumatori
        public AudioClip[] exhales;          // boccate di fumo
        public AudioClip[] pebbles;          // il sasso calciato

        [Header("La macchina")]
        public AudioClip carDoor;
        public AudioClip keys;               // le chiavi della mamma

        [Header("In chiesa")]
        public AudioClip organ;              // loop
        public AudioClip murmur;             // loop: la gente che chiacchiera piano
        public AudioClip laughter;
        public AudioClip applause;
        public AudioClip[] coughs;
        public AudioClip sneeze;
        public AudioClip[] pewCreaks;        // la panca che scricchiola
        public AudioClip[] curtains;         // la tenda spostata passando

        [Header("Musica")]
        public AudioClip chapterIntro;       // l'apertura col titolo

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        static ChurchSounds I => Instance;
        static AudioClip Or(AudioClip recorded, System.Func<AudioClip> generated) => recorded != null ? recorded : generated();
        static AudioClip Pick(AudioClip[] set) => set != null && set.Length > 0 ? set[Random.Range(0, set.Length)] : null;

        public static AudioClip BellToll() => Or(I?.bellToll, ChurchAudio.BellToll);
        public static AudioClip BellPeal() => Or(I?.bellPeal, ChurchAudio.BellPeal);
        public static AudioClip Wind() => Or(I?.wind, ChurchAudio.Wind);
        public static AudioClip Insects() => Or(I?.insects, ChurchAudio.Insects);
        public static AudioClip PoleBuzz() => Or(I?.poleBuzz, ChurchAudio.PoleBuzz);
        public static AudioClip Bird() => Or(Pick(I?.birds), () => ChurchAudio.Chirp(Random.Range(0, 6)));
        public static AudioClip Lighter() => Or(I?.lighter, ChurchAudio.Lighter);
        public static AudioClip Exhale() => Or(Pick(I?.exhales), () => ChurchAudio.Exhale(Random.Range(0, 3)));
        public static AudioClip Pebble() => Or(Pick(I?.pebbles), ChurchAudio.Pebble);
        public static AudioClip CarDoor() => Or(I?.carDoor, ChurchAudio.CarDoor);
        public static AudioClip Keys() => Or(I?.keys, ChurchAudio.Keys);
        public static AudioClip Organ() => Or(I?.organ, ChurchAudio.Organ);
        public static AudioClip Murmur() => Or(I?.murmur, ChurchAudio.Murmur);
        public static AudioClip Laughter() => Or(I?.laughter, ChurchAudio.Laughter);
        public static AudioClip Applause() => Or(I?.applause, ChurchAudio.Applause);
        public static AudioClip Cough() => Or(Pick(I?.coughs), () => ChurchAudio.Cough(Random.Range(0, 4)));
        public static AudioClip Sneeze() => Or(I?.sneeze, ChurchAudio.Sneeze);
        public static AudioClip PewCreak() => Or(Pick(I?.pewCreaks), () => FantaLandia.Horror.Audio.ProceduralAudio.WoodCreak(Random.Range(0, 4)));
        public static AudioClip Curtain() => Or(Pick(I?.curtains), () => ChurchAudio.Curtain(Random.Range(0, 3)));
        public static AudioClip ChapterIntro() => Or(I?.chapterIntro, ChurchAudio.DramaticIntro);
    }
}
