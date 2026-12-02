using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Horror.Audio
{
    /// <summary>
    /// I suoni di fuori (la notte in periferia, l'incendio della centrale): quando Muark è in casa con le porte chiuse,
    /// o in cantina, si sentono ovattati e più bassi. Chi li crea li registra qui; la regia dice quanto sono ovattati.
    /// </summary>
    public static class OutdoorSounds
    {
        class Entry { public AudioSource source; public float baseVolume; public AudioLowPassFilter filter; }
        static readonly List<Entry> entries = new List<Entry>();
        static float muffle, volume = 1f;

        public static void Register(AudioSource source, float baseVolume)
        {
            if (source == null) return;
            entries.RemoveAll(e => e.source == null);
            var f = source.GetComponent<AudioLowPassFilter>();
            if (f == null) f = source.gameObject.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f;
            entries.Add(new Entry { source = source, baseVolume = baseVolume, filter = f });
            Apply();
        }

        /// <summary>Cambia il volume di base di un suono registrato (per esempio la notte che si spegne).</summary>
        public static void SetBase(AudioSource source, float baseVolume)
        {
            foreach (var e in entries) if (e.source == source) e.baseVolume = baseVolume;
            Apply();
        }

        public static float GetBase(AudioSource source)
        {
            foreach (var e in entries) if (e.source == source) return e.baseVolume;
            return source != null ? source.volume : 0f;
        }

        /// <summary>
        /// 'targetMuffle' 0 = aperto (fuori), 1 = chiuso del tutto; 'targetVolume' moltiplica il volume.
        /// Va chiamato ogni frame: si avvicina piano ai valori (aprire una porta non fa uno scatto).
        /// </summary>
        public static void Update(float targetMuffle, float targetVolume, float dt)
        {
            muffle = Mathf.MoveTowards(muffle, targetMuffle, dt * 2.5f);
            volume = Mathf.MoveTowards(volume, targetVolume, dt * 1.5f);
            Apply();
        }

        static void Apply()
        {
            // scala esponenziale: già a metà si tagliano gli acuti (i grilli della notte sono tutti alti)
            float cutoff = 22000f * Mathf.Pow(500f / 22000f, muffle);
            foreach (var e in entries)
            {
                if (e.source == null) continue;
                e.filter.cutoffFrequency = cutoff;
                e.source.volume = e.baseVolume * volume * FantaLandia.Horror.UI.GameSettings.Effects * FantaLandia.Horror.UI.GameSettings.Ambient;
            }
        }

        /// <summary>Quanto sono ovattati adesso i suoni di fuori (frequenza di taglio e volume), per chi li gestisce da sé.</summary>
        public static float Cutoff => 22000f * Mathf.Pow(500f / 22000f, muffle);
        public static float Volume => volume;

        /// <summary>Cambio di scena: si ricomincia da zero.</summary>
        public static void Clear() { entries.Clear(); muffle = 0f; volume = 1f; }
    }
}
