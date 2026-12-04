using FantaLandia.Horror.Audio;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// I suoni del capitolo 4 (la strada). Il generatore della scena aggancia qui i file registrati che trova in
    /// Assets/_Project/Messa/Audio (i nomi sono nel LEGGIMI, sezione "CAPITOLO 4"); dove il file non c'è il gioco usa il
    /// segnaposto generato dal codice (RoadAudio e gli altri). Un solo oggetto per scena. Battito, respiro e scricchiolio
    /// sono quelli dei capitoli 2 e 3.
    /// </summary>
    public class RoadSounds : MonoBehaviour
    {
        public static RoadSounds Instance { get; private set; }

        [Header("La macchina")]
        public AudioClip engineDies;           // il motore che tossisce e si spegne
        public AudioClip fuelChime;            // la spia della benzina
        public AudioClip crank;                // il motorino d'avviamento che non parte
        public AudioClip rainOnRoof;           // loop: la pioggia sul tetto, da dentro
        public AudioClip[] claws;              // le unghie sulla carrozzeria
        public AudioClip hoodThump;            // qualcosa che salta sul cofano

        [Header("Il revolver")]
        public AudioClip cock;                 // il cane che si arma
        public AudioClip dryFire;              // il clic a vuoto

        [Header("I militari")]
        public AudioClip rifle;                // lo sparo del fucile
        public AudioClip flamethrower;         // loop: il lanciafiamme
        public AudioClip fire;                 // loop: il fuoco che crepita
        public AudioClip truck;                // loop: il camion al minimo
        public AudioClip helicopter;           // loop: l'elicottero
        public AudioClip[] radio;              // la radio dei militari
        public AudioClip carDoor;              // la portiera che si apre

        [Header("Musica")]
        public AudioClip tension;              // il papà col revolver: cresce fino al clic
        public AudioClip rescue;               // arrivano i militari
        public AudioClip dread;                // loop: dopo il primo sparo del militare
        public AudioClip chapterIntro;         // il titolo all'inizio

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        static RoadSounds I => Instance;
        static AudioClip Or(AudioClip recorded, System.Func<AudioClip> generated) => recorded != null ? recorded : generated();
        static AudioClip Pick(AudioClip[] set) => set != null && set.Length > 0 ? set[Random.Range(0, set.Length)] : null;

        public static AudioClip EngineDies() => Or(I?.engineDies, RoadAudio.EngineDies);
        public static AudioClip FuelChime() => Or(I?.fuelChime, StationAudio.FuelChime);
        public static AudioClip Crank() => Or(I?.crank, RoadAudio.Crank);
        public static AudioClip RainOnRoof() => Or(I?.rainOnRoof, RoadAudio.RainOnRoof);
        public static AudioClip Claws() => Or(Pick(I?.claws), () => RoadAudio.Claws(Random.Range(0, 3)));
        public static AudioClip HoodThump() => Or(I?.hoodThump, RoadAudio.HoodThump);
        public static AudioClip Cock() => Or(I?.cock, RoadAudio.Cock);
        public static AudioClip DryFire() => Or(I?.dryFire, RoadAudio.DryFire);
        public static AudioClip Rifle() => Or(I?.rifle, RoadAudio.Rifle);
        public static AudioClip Flamethrower() => Or(I?.flamethrower, RoadAudio.Flamethrower);
        public static AudioClip Fire() => Or(I?.fire, RoadAudio.FireCrackle);
        public static AudioClip Truck() => Or(I?.truck, RoadAudio.TruckEngine);
        public static AudioClip Helicopter() => Or(I?.helicopter, RoadAudio.Helicopter);
        public static AudioClip Radio() => Or(Pick(I?.radio), () => RoadAudio.RadioChatter(Random.Range(0, 4)));
        public static AudioClip CarDoor() => Or(I?.carDoor, ChurchSounds.CarDoor);
        public static AudioClip Tension() => Or(I?.tension, HomeSounds.Tension);
        public static AudioClip Rescue() => Or(I?.rescue, RoadAudio.Rescue);
        public static AudioClip Dread() => Or(I?.dread, RoadAudio.Dread);
        public static AudioClip ChapterIntro() => Or(I?.chapterIntro, ChurchSounds.ChapterIntro);
    }
}
