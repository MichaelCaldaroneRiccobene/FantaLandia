using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Suoni segnaposto del capitolo 2 (la casa), generati dal codice: la frenata sulla ghiaia, il freno a mano, il
    /// motore che riparte, i tuoni, la pioggia, il revolver, i borbottii dei genitori dietro la porta di sopra,
    /// l'abbaio di Leone, la palla che rimbalza. Si sostituiscono con le registrazioni come quelli della chiesa.
    /// </summary>
    public static class HomeAudio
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
            float k = gain / peak;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
            c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            cache[name] = c;
            return c;
        }

        /// <summary>Come Build, ma la coda sfuma nell'inizio: il loop si chiude senza stacco.</summary>
        static AudioClip BuildLoop(string name, float seconds, System.Action<float[], System.Random> fill, int seed = 1)
        {
            if (cache.TryGetValue(name, out AudioClip c) && c != null) return c;
            int n = Mathf.CeilToInt(seconds * Rate), x = Rate / 2;
            var raw = new float[n + x];
            fill(raw, new System.Random(seed));
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = raw[i];
            for (int i = 0; i < x; i++) { float t = i / (float)x; d[i] = raw[i] * t + raw[n + i] * (1f - t); }
            float peak = 0.0001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < n; i++) d[i] *= 0.9f / peak;
            c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            cache[name] = c;
            return c;
        }

        static float Noise(System.Random r) => (float)r.NextDouble() * 2f - 1f;

        /// <summary>Un passa-basso semplice (una "camera" o un muro in mezzo).</summary>
        static void LowPass(float[] d, float cutoff)
        {
            float a = Mathf.Clamp01(2f * Mathf.PI * cutoff / Rate);
            float y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        /// <summary>La macchina che arriva e frena sulla ghiaia (lo stridio dei sassi, poi si ferma).</summary>
        public static AudioClip Brake() => Build("Frenata sulla ghiaia", 2.4f, (d, r) =>
        {
            float lp = 0f, engine = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float slide = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((1.5f - t) / 0.6f);
                lp += 0.25f * (Noise(r) - lp);
                float crunch = (r.NextDouble() < 0.02 * slide ? Noise(r) * 2.5f : 0f);
                engine += 2f * Mathf.PI * Mathf.Lerp(48f, 30f, Mathf.Clamp01(t / 1.6f)) / Rate;
                float motor = (Mathf.Sin(engine) + 0.4f * Mathf.Sin(engine * 2f)) * 0.25f * Mathf.Clamp01((2.2f - t) / 0.6f);
                d[i] = lp * slide * 0.9f + crunch * slide + motor;
            }
        }, 3);

        /// <summary>Il freno a mano tirato: il cricchetto (una raffica di clic) e il colpo finale.</summary>
        public static AudioClip HandBrake() => Build("Freno a mano", 0.7f, (d, r) =>
        {
            for (int k = 0; k < 9; k++)
            {
                int s = (int)((0.03f + k * 0.045f) * Rate);
                for (int i = 0; i < 500 && s + i < d.Length; i++) d[s + i] += Noise(r) * Mathf.Exp(-i / 70f) * (0.5f + k * 0.04f);
            }
            int e = (int)(0.48f * Rate);
            for (int i = 0; i < 3000 && e + i < d.Length; i++) d[e + i] += (Noise(r) * 0.5f + Mathf.Sin(i * 0.05f)) * Mathf.Exp(-i / 500f);
        }, 5);

        /// <summary>Il motore che si accende e la macchina che se ne va (si allontana piano).</summary>
        public static AudioClip DriveAway() => Build("Macchina che parte", 7f, (d, r) =>
        {
            float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float start = t < 0.8f ? Mathf.Abs(Mathf.Sin(t * 40f)) * (t / 0.8f) : 1f;          // il motorino d'avviamento
                float f = t < 0.8f ? 20f : Mathf.Lerp(38f, 70f, Mathf.Clamp01((t - 1f) / 3f));
                ph += 2f * Mathf.PI * f / Rate;
                lp += 0.05f * (Noise(r) - lp);
                float vol = t < 2.5f ? 1f : Mathf.Clamp01((7f - t) / 4.5f);
                d[i] = ((Mathf.Sin(ph) + 0.5f * Mathf.Sin(ph * 2f) + 0.3f * Mathf.Sign(Mathf.Sin(ph * 0.5f))) * 0.5f + lp * 0.8f) * start * vol;
            }
        }, 7);

        /// <summary>Un tuono: lo schiocco (se vicino) e il brontolio lungo che rotola via.</summary>
        public static AudioClip Thunder(int variant) => Build("Tuono " + variant, 6f, (d, r) =>
        {
            float lp = 0f, lp2 = 0f;
            float crack = variant == 0 ? 1f : 0.3f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                lp += 0.02f * (n - lp);
                lp2 += 0.004f * (n - lp2);
                float roll = Mathf.Clamp01(t / 0.3f) * Mathf.Exp(-t / 2.2f) * (0.7f + 0.3f * Mathf.Sin(t * 3.1f + variant) * Mathf.Sin(t * 1.3f));
                float snap = crack * Mathf.Exp(-t / 0.08f) * n;
                d[i] = lp * roll * 1.6f + lp2 * roll * 6f + snap * 0.8f;
            }
        }, 11 + variant);

        /// <summary>La pioggia (loop): un fruscio fitto con le gocce che picchiettano.</summary>
        public static AudioClip Rain(bool heavy) => BuildLoop(heavy ? "Pioggia forte" : "Pioggia leggera", 12f, (d, r) =>
        {
            float lp = 0f, hp = 0f;
            double dropChance = heavy ? 0.006 : 0.0018;
            for (int i = 0; i < d.Length; i++)
            {
                float n = Noise(r);
                lp += 0.3f * (n - lp);
                hp = n - lp;
                d[i] += lp * (heavy ? 0.5f : 0.25f) + hp * 0.08f;
                if (r.NextDouble() < dropChance)
                {
                    float amp = 0.3f + (float)r.NextDouble() * 0.6f, f = 2000f + (float)r.NextDouble() * 3000f;
                    for (int k = 0; k < 600 && i + k < d.Length; k++) d[i + k] += Mathf.Sin(k * 2f * Mathf.PI * f / Rate) * Mathf.Exp(-k / 90f) * amp;
                }
            }
        }, heavy ? 13 : 17);

        /// <summary>Lo sparo del revolver: il colpo secco, il rimbombo nella stanza.</summary>
        public static AudioClip Gunshot() => Build("Revolver", 1.6f, (d, r) =>
        {
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                lp += 0.08f * (n - lp);
                d[i] = n * Mathf.Exp(-t / 0.012f) * 1.4f + lp * Mathf.Exp(-t / 0.25f) * 2.5f + Mathf.Sin(t * 2f * Mathf.PI * 60f) * Mathf.Exp(-t / 0.15f) * 0.6f;
            }
            // la stanza: qualche eco
            var c = (float[])d.Clone();
            foreach (var (delay, g) in new[] { (0.035f, 0.4f), (0.08f, 0.3f), (0.15f, 0.2f) })
            {
                int off = (int)(delay * Rate);
                for (int i = off; i < d.Length; i++) d[i] += c[i - off] * g;
            }
        }, 19);

        /// <summary>
        /// I borbottii dei genitori dietro la porta di sopra: due voci (una grave, una più acuta) che si alternano,
        /// sillabe senza parole, molto attutite. Ogni variante è una frase diversa.
        /// </summary>
        public static AudioClip Mumble(int variant) => Build("Borbottii " + variant, 2.6f + variant * 0.4f, (d, r) =>
        {
            bool male = variant % 2 == 0;
            float f0 = male ? 105f : 195f;
            int syll = 5 + r.Next(5);
            float t0 = 0.1f;
            for (int s = 0; s < syll; s++)
            {
                float len = 0.12f + (float)r.NextDouble() * 0.16f;
                float pitch = f0 * (1f + (float)r.NextDouble() * 0.35f) * (variant >= 4 ? 1.25f : 1f); // alla fine alzano la voce
                float formant = 500f + (float)r.NextDouble() * 900f;
                int a = (int)(t0 * Rate), n = (int)(len * Rate);
                float ph = 0f;
                for (int i = 0; i < n && a + i < d.Length; i++)
                {
                    float u = i / (float)n;
                    float env = Mathf.Sin(u * Mathf.PI);
                    ph += 2f * Mathf.PI * pitch * (1f - 0.1f * u) / Rate;
                    float saw = (ph / Mathf.PI % 2f) - 1f;
                    float voice = saw * 0.6f + Mathf.Sin(ph * formant / pitch) * 0.25f;
                    d[a + i] += voice * env;
                }
                t0 += len + 0.02f + (float)r.NextDouble() * 0.1f;
            }
            LowPass(d, 420f); // la porta chiusa e il soffitto in mezzo
            LowPass(d, 600f);
        }, 23 + variant);

        /// <summary>Leone che abbaia (due o tre "bau" di un cane di media taglia).</summary>
        public static AudioClip Bark(int variant) => Build("Abbaio " + variant, 1.1f, (d, r) =>
        {
            int barks = 1 + variant % 3;
            for (int b = 0; b < barks; b++)
            {
                int a = (int)((0.05f + b * 0.3f) * Rate), n = (int)(0.17f * Rate);
                float ph = 0f, f = 430f + variant * 25f;
                for (int i = 0; i < n && a + i < d.Length; i++)
                {
                    float u = i / (float)n;
                    float env = Mathf.Clamp01(u / 0.08f) * Mathf.Exp(-u * 4f);
                    ph += 2f * Mathf.PI * f * (1.25f - 0.5f * u) / Rate;
                    float tone = Mathf.Sin(ph) + 0.6f * Mathf.Sin(ph * 2f) + 0.3f * Mathf.Sin(ph * 3.1f);
                    d[a + i] += (tone * 0.7f + Noise(r) * 0.4f) * env;
                }
            }
            LowPass(d, 3000f);
        }, 29 + variant);

        /// <summary>
        /// La musica quando Giustino prende il revolver (circa 40 s): parte bassissima e cresce fino allo sparo. Un bordone
        /// grave e dissonante col tremolo che accelera, un battito sordo che va sempre più veloce (da 60 a 150 al
        /// minuto), archi acuti che entrano piano e salgono di tono. La regia la ferma di colpo al primo sparo.
        /// </summary>
        public static AudioClip Tension() => Build("Tensione (il revolver)", 40f, (d, r) =>
        {
            float total = d.Length / (float)Rate;
            float p1 = 0f, p2 = 0f, p3 = 0f, beatPh = 0f, lp = 0f;
            float[] strings = { 659.3f, 698.5f, 784f, 830.6f };          // mi, fa, sol, sol#: un grappolo che stride
            float[] sp = new float[strings.Length];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, u = t / total;
                float grow = u * u;                                         // cresce sempre più in fretta verso la fine
                // il bordone: due seghe gravi stonate di poco, col tremolo
                p1 += 2f * Mathf.PI * 55f / Rate; p2 += 2f * Mathf.PI * 58.3f / Rate; p3 += 2f * Mathf.PI * 41.2f / Rate;
                float saw = (Mathf.Repeat(p1 / Mathf.PI, 2f) - 1f) + (Mathf.Repeat(p2 / Mathf.PI, 2f) - 1f) * 0.8f + Mathf.Sin(p3) * 0.9f;
                lp += 0.02f * (saw - lp);
                float trem = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(2f, 9f, u));
                float drone = lp * trem * (0.25f + 0.75f * u);
                // il battito: un colpo sordo, sempre più veloce
                float bpm = Mathf.Lerp(60f, 150f, u);
                beatPh += bpm / 60f / Rate;
                float bt = Mathf.Repeat(beatPh, 1f) / (bpm / 60f);           // secondi dall'ultimo colpo
                float kick = Mathf.Sin(2f * Mathf.PI * 52f * bt * (1f - bt * 2f)) * Mathf.Exp(-bt * 14f) * (0.3f + 0.7f * u);
                // gli archi: entrano a metà e salgono di un tono
                float str = 0f;
                for (int k = 0; k < strings.Length; k++)
                {
                    sp[k] += 2f * Mathf.PI * strings[k] * (1f + 0.12f * u) * (1f + 0.004f * Mathf.Sin(t * 5.5f + k)) / Rate;
                    str += Mathf.Sin(sp[k]) + 0.3f * Mathf.Sin(sp[k] * 2f);
                }
                str *= 0.12f * Mathf.Clamp01((u - 0.35f) / 0.5f);
                d[i] = (drone * 0.8f + kick * 0.9f + str) * (0.15f + 0.85f * grow) + Noise(r) * 0.01f * u;
            }
        }, 37);

        /// <summary>La palla che rimbalza sull'erba o sulla ghiaia (un tonfo sordo).</summary>
        public static AudioClip BallBounce() => Build("Palla che rimbalza", 0.25f, (d, r) =>
        {
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = (Mathf.Sin(t * 2f * Mathf.PI * 120f) * 0.8f + Noise(r) * 0.3f) * Mathf.Exp(-t / 0.035f);
            }
        }, 31);
    }
}
