using FantaLandia.Horror.Dialogue;
using FantaLandia.Horror.UI;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Quanto aspettare dopo una battuta: il tempo per leggerla, o (se c'è la voce registrata della battuta, nella lingua
    /// scelta) quanto dura la voce più un attimo, così la battuta dopo non parla sopra.
    /// </summary>
    public static class MessaTalk
    {
        public static float Wait(string speakerId, string text, float readSeconds)
        {
            if (string.IsNullOrEmpty(speakerId) || string.IsNullOrEmpty(text)) return readSeconds;
            var clip = DialogueSystem.VoiceFor(Speakers.Find(speakerId), Loc.T(text));
            return clip != null ? Mathf.Max(readSeconds, clip.length + 0.25f) : readSeconds;
        }
    }
}
