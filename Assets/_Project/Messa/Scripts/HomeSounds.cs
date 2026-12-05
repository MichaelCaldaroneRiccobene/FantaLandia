using FantaLandia.Horror.Audio;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// I suoni del capitolo 2 (la casa). Il generatore della scena aggancia qui i file registrati che trova in
    /// Assets/_Project/Messa/Audio (i nomi sono nel LEGGIMI di quella cartella, sezione "CAPITOLO 2"); dove il file non
    /// c'è, il gioco usa il segnaposto generato dal codice (HomeAudio, ChurchAudio, ProceduralAudio). Un solo oggetto per scena.
    /// </summary>
    public class HomeSounds : MonoBehaviour
    {
        public static HomeSounds Instance { get; private set; }

        [Header("La macchina")]
        public AudioClip brake;              // la frenata sulla ghiaia
        public AudioClip handBrake;          // il freno a mano
        public AudioClip carDoor;            // la portiera
        public AudioClip engine;             // loop: il motore della macchina di Jeff che si avvicina
        public AudioClip driveAway;          // la macchina che parte (la fine)

        [Header("Fuori")]
        public AudioClip wind;               // loop
        public AudioClip insects;            // loop
        public AudioClip rain;               // loop: la pioggia leggera
        public AudioClip[] thunders;         // i tuoni
        public AudioClip[] barks;            // Leone che abbaia
        public AudioClip[] ballBounces;      // la palla che rimbalza

        [Header("In casa")]
        public AudioClip[] mumbles;          // i genitori che litigano di sopra (non si capisce cosa dicono)
        public AudioClip[] knocks;           // Jeff che bussa forte
        public AudioClip drawerOpen, drawerClose;
        public AudioClip gunshot;
        public AudioClip bodyFall;           // un corpo che cade a terra
        public AudioClip heartbeat;          // loop: il battito del figliolo
        public AudioClip breathing;          // loop: il respiro affannato del figliolo dopo gli spari
        public AudioClip ringing;            // il fischio nelle orecchie dopo gli spari

        [Header("Musica")]
        public AudioClip chapterIntro;       // l'apertura col titolo
        public AudioClip tension;            // quando il papà prende il revolver (cresce fino allo sparo)

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        static HomeSounds I => Instance;
        static AudioClip Or(AudioClip recorded, System.Func<AudioClip> generated) => recorded != null ? recorded : generated();
        static AudioClip Pick(AudioClip[] set) => set != null && set.Length > 0 ? set[Random.Range(0, set.Length)] : null;

        public static AudioClip Brake() => Or(I?.brake, HomeAudio.Brake);
        public static AudioClip HandBrake() => Or(I?.handBrake, HomeAudio.HandBrake);
        public static AudioClip CarDoor() => Or(I?.carDoor, ChurchSounds.CarDoor);
        public static AudioClip Engine() => Or(I?.engine, ProceduralAudio.EngineLoop);
        public static AudioClip DriveAway() => Or(I?.driveAway, HomeAudio.DriveAway);
        public static AudioClip Wind() => Or(I?.wind, ChurchSounds.Wind);
        public static AudioClip Insects() => Or(I?.insects, ChurchSounds.Insects);
        public static AudioClip Rain() => Or(I?.rain, () => HomeAudio.Rain(false));
        /// <summary>Il tuono: la variante 0 è quello vicino e forte, la 1 quello lontano (nell'ordine dei file: pesante, leggero).</summary>
        public static AudioClip Thunder(int variant) => Or(I != null && I.thunders != null && I.thunders.Length > 0 ? I.thunders[Mathf.Abs(variant) % I.thunders.Length] : null, () => HomeAudio.Thunder(variant));
        public static AudioClip Bark() => Or(Pick(I?.barks), () => HomeAudio.Bark(Random.Range(0, 4)));
        public static AudioClip BallBounce() => Or(Pick(I?.ballBounces), HomeAudio.BallBounce);
        public static AudioClip Mumble(int variant) => Or(I != null && I.mumbles != null && I.mumbles.Length > 0 ? I.mumbles[variant % I.mumbles.Length] : null, () => HomeAudio.Mumble(variant % 6));
        public static AudioClip Knock() => Or(Pick(I?.knocks), ProceduralAudio.Knock);
        public static AudioClip DrawerOpen() => Or(I?.drawerOpen, () => ProceduralAudio.WoodCreak(Random.Range(0, 4)));
        public static AudioClip DrawerClose() => Or(I?.drawerClose, ProceduralAudio.Thud);
        public static AudioClip Gunshot() => Or(I?.gunshot, HomeAudio.Gunshot);
        public static AudioClip BodyFall() => Or(I?.bodyFall, ProceduralAudio.Thud);
        public static AudioClip Heartbeat() => Or(I?.heartbeat, ProceduralAudio.Heartbeat);
        public static AudioClip Breathing() => I?.breathing;                       // senza file: niente respiro
        public static AudioClip Ringing() => Or(I?.ringing, ProceduralAudio.Tinnitus);
        public static AudioClip ChapterIntro() => Or(I?.chapterIntro, ChurchSounds.ChapterIntro);
        public static AudioClip Tension() => Or(I?.tension, HomeAudio.Tension);
    }
}
