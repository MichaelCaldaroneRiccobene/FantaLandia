using FantaLandia.Horror.Audio;
using UnityEngine;

namespace FantaLandia.Horror.World
{
    public enum AmbientClip { Night, TvStatic, Cartoon }

    /// <summary>Suono d'ambiente in loop generato dal codice (grilli e vento della notte, ecc.).</summary>
    public class AmbientSound : MonoBehaviour
    {
        public AmbientClip clip = AmbientClip.Night;
        [Range(0f, 1f)] public float volume = 0.35f;
        public bool spatial;

        void Start()
        {
            AudioClip c = clip == AmbientClip.Night ? ProceduralAudio.NightAmbience()
                        : clip == AmbientClip.TvStatic ? ProceduralAudio.TvStatic() : ProceduralAudio.CartoonMusic();
            // la notte in periferia: più bassa (-70%) e ovattata in casa
            float v = clip == AmbientClip.Night ? volume * 0.3f : volume;
            var src = HorrorAudio.CreateLoop(transform, c, v * FantaLandia.Horror.UI.GameSettings.Effects, spatial);
            src.Play();
            if (clip == AmbientClip.Night) OutdoorSounds.Register(src, v);
        }
    }
}
