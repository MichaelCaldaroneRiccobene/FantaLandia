using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Suoni segnaposto del capitolo 3 (la stazione di servizio), generati dal codice: il rock alla radio, la sigla
    /// dell'edizione straordinaria, il bip dello scanner della cassa, la porta sul retro che sbatte, lo scricchiolio e
    /// lo strillo delle creature, le urla, la spia della benzina. Si sostituiscono con le registrazioni.
    /// </summary>
    public static class StationAudio
    {
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        static AudioClip Build(string name, float seconds, System.Action<float[], System.Random> fill, int seed = 1, float gain = 0.9f)
        {
            if (cache.TryGetValue(name, out AudioClip c) && c != null) return c;
            var d = new float[Mathf.CeilToInt(seconds * Rate)];
            fill(d, new System.Random(seed));
            float peak = 0.0001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < d.Length; i++) d[i] *= gain / peak;
            c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            cache[name] = c;
            return c;
        }

        static float Noise(System.Random r) => (float)r.NextDouble() * 2f - 1f;
        static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static void LowPass(float[] d, float cutoff)
        {
            float a = Mathf.Clamp01(2f * Mathf.PI * cutoff / Rate), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        /// <summary>
        /// Il rock della radio (loop di 16 battute a 130 bpm): batteria, basso, chitarra distorta su mi-sol-la-do.
        /// Passato da una radiolina: niente bassi profondi, niente acuti.
        /// </summary>
        public static AudioClip RockRadio() => Build("Rock alla radio", 16 * 4 * 60f / 130f, (d, r) =>
        {
            float beat = 60f / 130f;
            int[] roots = { 40, 40, 43, 45, 40, 40, 48, 47, 40, 40, 43, 45, 48, 47, 45, 43 };
            for (int bar = 0; bar < 16; bar++)
            {
                float f = Freq(roots[bar]);
                for (int b = 0; b < 8; b++)                                            // ottavi
                {
                    int s0 = (int)((bar * 4 + b * 0.5f) * beat * Rate), n = (int)(beat * 0.5f * Rate);
                    for (int i = 0; i < n && s0 + i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        float env = Mathf.Exp(-t * 3f);
                        float ph = 2f * Mathf.PI * f * t;
                        float gtr = Mathf.Clamp((Mathf.Sin(ph) + Mathf.Sin(ph * 1.5f) + Mathf.Sin(ph * 2f)) * 2.5f, -1f, 1f) * 0.35f * env; // power chord distorto
                        float bass = Mathf.Sin(ph * 0.5f) * 0.4f * env;
                        d[s0 + i] += gtr + bass;
                    }
                }
                for (int b = 0; b < 4; b++)                                            // cassa sull'1 e il 3, rullante sul 2 e il 4
                {
                    int s0 = (int)((bar * 4 + b) * beat * Rate);
                    for (int i = 0; i < 6000 && s0 + i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        d[s0 + i] += b % 2 == 0 ? Mathf.Sin(2f * Mathf.PI * (90f - 40f * t) * t) * Mathf.Exp(-t * 18f) * 0.7f
                                                : Noise(r) * Mathf.Exp(-t * 22f) * 0.45f;
                    }
                    for (int h = 0; h < 2; h++)                                       // charleston
                    {
                        int s1 = s0 + (int)(h * beat * 0.5f * Rate);
                        for (int i = 0; i < 1500 && s1 + i < d.Length; i++) d[s1 + i] += Noise(r) * Mathf.Exp(-i / 200f) * 0.12f;
                    }
                }
            }
            LowPass(d, 3500f);                                                       // la radiolina
            float hp = 0f;
            for (int i = 0; i < d.Length; i++) { hp += 0.02f * (d[i] - hp); d[i] -= hp; }
        }, 41, 0.8f);

        /// <summary>La sigla dell'edizione straordinaria: tre note di ottoni sintetici e un "beep" di telegrafo.</summary>
        public static AudioClip NewsSting() => Build("Edizione straordinaria", 2.4f, (d, r) =>
        {
            int[] notes = { 67, 72, 76 };
            for (int k = 0; k < notes.Length; k++)
            {
                int s0 = (int)(k * 0.3f * Rate), n = (int)((k == 2 ? 1.4f : 0.3f) * Rate);
                float f = Freq(notes[k]);
                for (int i = 0; i < n && s0 + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float ph = 2f * Mathf.PI * f * t;
                    d[s0 + i] += (Mathf.Repeat(ph / Mathf.PI, 2f) - 1f) * 0.4f * Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 1.5f);
                }
            }
            LowPass(d, 3000f);
        }, 43);

        /// <summary>Il bip dello scanner della cassa.</summary>
        public static AudioClip Beep() => Build("Bip della cassa", 0.12f, (d, r) =>
        {
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 2700f * i / Rate)) * 0.4f * Mathf.Clamp01((d.Length - i) / 300f);
        }, 45, 0.6f);

        /// <summary>La porta sul retro che sbatte col vento (dal magazzino, attutita).</summary>
        public static AudioClip BackDoorBang() => Build("Porta che sbatte", 1.2f, (d, r) =>
        {
            for (int k = 0; k < 2; k++)
            {
                int s0 = (int)(k * 0.35f * Rate);
                for (int i = 0; i < 20000 && s0 + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[s0 + i] += (Noise(r) * 0.6f + Mathf.Sin(2f * Mathf.PI * 70f * t)) * Mathf.Exp(-t * (k == 0 ? 9f : 14f)) * (k == 0 ? 1f : 0.5f);
                }
            }
            LowPass(d, 900f);
        }, 47);

        /// <summary>
        /// Lo scricchiolio delle creature: tante zampette secche che grattano e ticchettano, un "crrr" che sale.
        /// </summary>
        public static AudioClip Creak() => Build("Scricchiolio delle creature", 3f, (d, r) =>
        {
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float density = 0.004f + 0.02f * (t / 3f);
                if (r.NextDouble() < density)
                {
                    float f = 1500f + (float)r.NextDouble() * 2500f, a = 0.3f + (float)r.NextDouble() * 0.7f;
                    for (int k = 0; k < 220 && i + k < d.Length; k++) d[i + k] += Mathf.Sin(k * 2f * Mathf.PI * f / Rate) * Mathf.Exp(-k / 40f) * a;
                }
                d[i] += Noise(r) * 0.04f * Mathf.Abs(Mathf.Sin(t * 37f)) * (t / 3f);
            }
        }, 49);

        /// <summary>Lo strillo di una creatura (acuto, gorgogliante).</summary>
        public static AudioClip Screech(int variant) => Build("Strillo di creatura " + variant, 0.9f, (d, r) =>
        {
            float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, u = t / 0.9f;
                float f = (1400f + variant * 150f) * (1f + 0.3f * Mathf.Sin(t * 60f)) * (1f - 0.35f * u);
                ph += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-u * 2.5f);
                d[i] = (Mathf.Sin(ph) * 0.6f + Mathf.Sin(ph * 2.03f) * 0.3f + Noise(r) * 0.35f) * env;
            }
        }, 51 + variant);

        /// <summary>Un urlo umano di terrore (voce sintetica: una vocale "aaa" che sale e si spezza).</summary>
        public static AudioClip Scream(bool female) => Build(female ? "Urlo di donna" : "Urlo d'uomo", 1.6f, (d, r) =>
        {
            float ph = 0f;
            float f0 = female ? 520f : 260f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, u = t / 1.6f;
                float f = f0 * (1f + 0.25f * Mathf.Sin(u * Mathf.PI)) * (1f + 0.02f * Mathf.Sin(t * 38f) + 0.01f * Noise(r));
                ph += 2f * Mathf.PI * f / Rate;
                float saw = Mathf.Repeat(ph / Mathf.PI, 2f) - 1f;
                float formant = Mathf.Sin(ph * 3.1f) * 0.4f + Mathf.Sin(ph * 5.2f) * 0.2f;
                float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((1.6f - t) / 0.5f);
                d[i] = (saw * 0.5f + formant + Noise(r) * 0.15f) * env;
            }
            LowPass(d, female ? 4200f : 3000f);
        }, female ? 53 : 55);

        /// <summary>La spia della benzina in macchina: due rintocchi elettronici.</summary>
        public static AudioClip FuelChime() => Build("Spia della benzina", 1.4f, (d, r) =>
        {
            for (int k = 0; k < 2; k++)
            {
                int s0 = (int)(k * 0.55f * Rate);
                for (int i = 0; i < 0.5f * Rate && s0 + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[s0 + i] += (Mathf.Sin(2f * Mathf.PI * 1320f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 2640f * t)) * Mathf.Exp(-t * 6f) * 0.5f;
                }
            }
        }, 57);
    }
}
