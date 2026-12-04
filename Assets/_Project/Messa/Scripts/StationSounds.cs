using FantaLandia.Horror.Audio;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// I suoni del capitolo 3 (la stazione di servizio). Il generatore della scena aggancia qui i file registrati che trova
    /// in Assets/_Project/Messa/Audio (i nomi sono nel LEGGIMI di quella cartella, sezione "CAPITOLO 3"); dove il file non
    /// c'è, il gioco usa il segnaposto generato dal codice (StationAudio e gli altri). Un solo oggetto per scena.
    /// Lo sparo, il battito e il respiro sono quelli del capitolo 2 (HomeSounds).
    /// </summary>
    public class StationSounds : MonoBehaviour
    {
        public static StationSounds Instance { get; private set; }

        [Header("Fuori")]
        public AudioClip rain;                 // loop: la pioggia forte
        public AudioClip neonBuzz;             // loop: il ronzio dei neon e dei lampioni che sfarfallano

        [Header("La cassa e la radio")]
        public AudioClip radioRock;            // loop: il rock alla radio
        public AudioClip newsSting;            // la sigla dell'edizione straordinaria
        public AudioClip radioVoice;           // la voce del giornalista (tutto il notiziario in un file)
        public AudioClip radioStatic;          // loop: la radio disturbata dopo la notizia
        public AudioClip[] beeps;              // il bip della cassa

        [Header("Il magazzino e le creature")]
        public AudioClip[] backDoorBangs;      // la porta sul retro che sbatte
        public AudioClip creak;                // loop: lo scricchiolio delle creature
        public AudioClip[] screeches;          // gli strilli delle creature
        public AudioClip bite;                 // la creatura che morde il commesso
        public AudioClip bodyFall;             // il commesso che cade sulla schiena

        [Header("Le persone")]
        public AudioClip[] femaleScreams;      // la cassiera
        public AudioClip[] maleScreams;        // il commesso, l'uomo in fila

        [Header("Musica")]
        public AudioClip chapterIntro;         // l'apertura col titolo

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        static StationSounds I => Instance;
        static AudioClip Or(AudioClip recorded, System.Func<AudioClip> generated) => recorded != null ? recorded : generated();
        static AudioClip Pick(AudioClip[] set) => set != null && set.Length > 0 ? set[Random.Range(0, set.Length)] : null;
        static AudioClip At(AudioClip[] set, int i) => set != null && set.Length > 0 ? set[Mathf.Abs(i) % set.Length] : null;

        public static AudioClip Rain() => Or(I?.rain, () => HomeAudio.Rain(true));
        public static AudioClip NeonBuzz() => I?.neonBuzz;                          // senza file: niente ronzio
        public static AudioClip RockRadio() => Or(I?.radioRock, StationAudio.RockRadio);
        public static AudioClip NewsSting() => Or(I?.newsSting, StationAudio.NewsSting);
        public static AudioClip RadioVoice() => I?.radioVoice;                      // senza file: solo i sottotitoli
        public static AudioClip RadioStatic() => Or(I?.radioStatic, ProceduralAudio.TvStatic);
        public static AudioClip Beep() => Or(Pick(I?.beeps), StationAudio.Beep);
        public static AudioClip BackDoorBang() => Or(Pick(I?.backDoorBangs), StationAudio.BackDoorBang);
        public static AudioClip Creak() => Or(I?.creak, StationAudio.Creak);
        public static AudioClip Screech(int variant) => Or(At(I?.screeches, variant), () => StationAudio.Screech(variant));
        public static AudioClip Bite() => I?.bite;                                  // senza file: niente
        public static AudioClip BodyFall() => Or(I?.bodyFall, ProceduralAudio.Thud);
        public static AudioClip Scream(bool female) => Or(Pick(female ? I?.femaleScreams : I?.maleScreams), () => StationAudio.Scream(female));
        public static AudioClip ChapterIntro() => Or(I?.chapterIntro, ChurchSounds.ChapterIntro);
    }
}
