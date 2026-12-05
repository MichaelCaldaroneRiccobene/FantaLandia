using UnityEngine;

namespace FantaLandia.Horror.Audio
{
    /// <summary>
    /// I suoni registrati (Assets/_Project/Horror/Audio, preparati da Tools/Audio/prepara_suoni.py in Audio/Gioco).
    /// Il generatore della scena li aggancia qui; dove c'è un suono registrato il gioco usa quello, altrimenti quello
    /// generato dal codice (ProceduralAudio). Un solo oggetto per scena.
    /// </summary>
    public class SoundLibrary : MonoBehaviour
    {
        public static SoundLibrary Instance { get; private set; }

        [Header("Passi (camminando / correndo)")]
        public AudioClip[] woodWalk, woodRun;
        public AudioClip[] tileWalk, tileRun;
        public AudioClip[] grassWalk, grassRun;
        public AudioClip[] rubbleWalk, rubbleRun;   // calcinacci e terra (capitolo 2)
        public AudioClip[] gravelWalk, gravelRun;   // la ghiaia (il posteggio della chiesa)
        [Tooltip("Capitolo 2: sui pavimenti di legno ci sono calcinacci e polvere (si usano i passi sulla terra sporca)")]
        public bool woodIsRubble;

        [Tooltip("Capitolo 2: sopra questa altezza (il piano terra distrutto) i passi sono sulla sabbia")]
        public AudioClip[] sandWalk, sandRun;
        public float sandAboveY = float.MaxValue;

        [Header("Porte e colpi")]
        public AudioClip doorCreak;
        [Tooltip("Quanto forte il cigolio delle porte (1 = normale)")]
        public float doorCreakVolume = 1f;
        public AudioClip knock;          // bussare normale (alla porta di Tom)
        public AudioClip knockHard;      // bussare forte, disperato (il fattorino)
        public AudioClip punches;        // pugni su una porta incastrata (Tom)
        public AudioClip[] woodCreaks;   // scricchiolii del legno della casa

        [Header("Ambienti (in loop)")]
        public AudioClip night;          // notte in periferia: grilli, vento
        public AudioClip fire;           // l'incendio della centrale, da lontano
        public AudioClip sirens;
        public AudioClip hum;            // il ronzio della cantina (lampadine e generatore)
        public AudioClip dog;            // un cane che abbaia da qualche parte

        [Header("Muark e la creatura")]
        public AudioClip heartbeat;
        public AudioClip breathing;
        public AudioClip creatureThroughCeiling; // il ruggito sentito dalla cantina
        public AudioClip helicopter;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        static AudioClip Pick(AudioClip[] set) => set != null && set.Length > 0 ? set[Random.Range(0, set.Length)] : null;

        /// <summary>Un passo registrato per quella superficie (null: si usa quello generato).</summary>
        public AudioClip Step(Surface surface, bool running)
        {
            switch (surface)
            {
                case Surface.Wood:
                    if (woodIsRubble && rubbleWalk != null && rubbleWalk.Length > 0) return Pick(running && rubbleRun != null && rubbleRun.Length > 0 ? rubbleRun : rubbleWalk);
                    return Pick(running && woodRun != null && woodRun.Length > 0 ? woodRun : woodWalk);
                case Surface.Concrete: return Pick(running && tileRun != null && tileRun.Length > 0 ? tileRun : tileWalk);
                case Surface.Grass: return Pick(running && grassRun != null && grassRun.Length > 0 ? grassRun : grassWalk);
                case Surface.Gravel:
                    if (gravelWalk != null && gravelWalk.Length > 0) return Pick(running && gravelRun != null && gravelRun.Length > 0 ? gravelRun : gravelWalk);
                    return Pick(running && tileRun != null && tileRun.Length > 0 ? tileRun : tileWalk);
                case Surface.Carpet: // la moquette del primo piano: i passi morbidi della sabbia
                    return sandWalk != null && sandWalk.Length > 0 ? Pick(running && sandRun != null && sandRun.Length > 0 ? sandRun : sandWalk) : null;
                default: return null;
            }
        }

        public AudioClip Creak() => Pick(woodCreaks);

        /// <summary>Un passo sulla sabbia se il piede è sopra 'sandAboveY' (e non sull'erba); altrimenti null.</summary>
        public AudioClip SandStep(Vector3 foot, Surface surface, bool running)
        {
            if (foot.y < sandAboveY || surface == Surface.Grass || sandWalk == null || sandWalk.Length == 0) return null;
            return Pick(running && sandRun != null && sandRun.Length > 0 ? sandRun : sandWalk);
        }
    }
}
