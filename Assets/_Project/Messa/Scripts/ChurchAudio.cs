using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Suoni segnaposto generati dal codice per il capitolo della messa (verranno sostituiti da registrazioni):
    /// la musica d'organo, il ronzio dei pali della luce, il cinguettio degli uccelli, gli applausi e le risate
    /// dei fedeli, i sassi calciati.
    /// </summary>
    public static class ChurchAudio
    {
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        static AudioClip Build(string name, float seconds, System.Action<float[], System.Random> fill, int seed = 1)
        {
            if (cache.TryGetValue(name, out AudioClip c) && c != null) return c;
            var d = new float[Mathf.CeilToInt(seconds * Rate)];
            fill(d, new System.Random(seed));
            float peak = 0.0001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            float k = 0.9f / peak;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
            c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            cache[name] = c;
            return c;
        }

        static float Noise(System.Random r) => (float)r.NextDouble() * 2f - 1f;
        static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        /// <summary>
        /// L'organo della chiesa: accordi lenti, quasi tutti minori (malinconia), con un passaggio in maggiore
        /// che apre uno spiraglio di speranza. In loop (circa 48 secondi).
        /// </summary>
        public static AudioClip Organ()
        {
            // la minore - fa - re minore - mi | la minore - fa - do (speranza) - sol - la minore - re minore - mi - la minore
            int[][] chords =
            {
                new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 }, new[] { 38, 57, 62, 65 }, new[] { 40, 56, 59, 64 },
                new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 }, new[] { 48, 55, 60, 64 }, new[] { 43, 55, 59, 62 },
                new[] { 45, 57, 60, 64 }, new[] { 38, 57, 62, 65 }, new[] { 40, 56, 59, 64 }, new[] { 45, 57, 60, 64 },
            };
            const float chordLen = 4f;
            return Build("Organo della chiesa", chords.Length * chordLen, (d, r) =>
            {
                float total = d.Length / (float)Rate;
                for (int c = 0; c < chords.Length; c++)
                {
                    int s0 = (int)(c * chordLen * Rate), s1 = Mathf.Min(d.Length, (int)((c + 1) * chordLen * Rate + 0.6f * Rate));
                    foreach (int note in chords[c])
                    {
                        float f = Freq(note);
                        float ph = (float)r.NextDouble() * 6f;
                        for (int i = s0; i < s1; i++)
                        {
                            float t = (i - s0) / (float)Rate;
                            float env = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((chordLen + 0.6f - t) / 0.9f);
                            float w = 2f * Mathf.PI * f * t + ph;
                            // canne d'organo: fondamentale, ottava, quinta sopra, un po' di vibrato lento
                            float vib = 1f + 0.002f * Mathf.Sin(2f * Mathf.PI * 4.5f * t);
                            float s = Mathf.Sin(w * vib) + 0.45f * Mathf.Sin(2f * w) + 0.22f * Mathf.Sin(3f * w) + 0.1f * Mathf.Sin(4f * w);
                            d[i % d.Length] += s * env * (note < 50 ? 0.55f : 0.32f);
                        }
                    }
                }
                // riverbero povero: qualche eco della navata
                var copy = (float[])d.Clone();
                foreach (var (delay, g) in new[] { (0.11f, 0.35f), (0.23f, 0.25f), (0.41f, 0.18f), (0.67f, 0.12f) })
                {
                    int off = (int)(delay * Rate);
                    for (int i = 0; i < d.Length; i++) d[i] += copy[(i - off + d.Length) % d.Length] * g;
                }
                _ = total;
            }, 11);
        }

        /// <summary>Il ronzio elettrico dei pali della luce (50/60 Hz con armoniche, in loop).</summary>
        public static AudioClip PoleBuzz()
        {
            return Build("Ronzio del palo", 2f, (d, r) =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float w = 2f * Mathf.PI * 60f * t;
                    d[i] = 0.5f * Mathf.Sin(w * 2f) + 0.3f * Mathf.Sin(w * 4f) + 0.18f * Mathf.Sign(Mathf.Sin(w * 2f)) * 0.3f + Noise(r) * 0.04f;
                }
            }, 3);
        }

        /// <summary>Il vento sui campi: fruscio basso con raffiche lente, in loop (20 secondi).</summary>
        public static AudioClip Wind()
        {
            const string name = "Vento sui campi";
            if (cache.TryGetValue(name, out AudioClip c) && c != null) return c;
            var r = new System.Random(13);
            int n = 20 * Rate, x = Rate;
            var d = new float[n + x];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.02f;
                lp2 += (lp - lp2) * 0.05f;
                float gust = 0.45f + 0.35f * Mathf.Sin(2f * Mathf.PI * t * 3f / 20f) + 0.2f * Mathf.Sin(2f * Mathf.PI * t * 7f / 20f + 1f);
                d[i] = (lp * 0.7f + lp2 * 2f) * gust;
            }
            // loop senza scatti: il secondo in più viene sfumato sopra l'inizio, poi tagliato
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < x; i++) { float k = i / (float)x; o[i] = d[n + i] * (1f - k) + d[i] * k; }
            float peak = 0.0001f;
            foreach (float v in o) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < n; i++) o[i] *= 0.9f / peak;
            c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(o, 0);
            cache[name] = c;
            return c;
        }

        /// <summary>Un cinguettio (variante 0..5): rapidi trilli che salgono e scendono.</summary>
        public static AudioClip Chirp(int variant)
        {
            return Build("Uccello " + variant, 0.6f + variant * 0.08f, (d, r) =>
            {
                int notes = 2 + variant % 4;
                float baseF = 2600f + variant * 350f;
                float len = d.Length / (float)Rate;
                for (int n = 0; n < notes; n++)
                {
                    float start = n * len / notes, dur = len / notes * 0.7f;
                    float f0 = baseF * (0.9f + (float)r.NextDouble() * 0.3f), f1 = f0 * (variant % 2 == 0 ? 1.35f : 0.75f);
                    float ph = 0f;
                    for (int i = (int)(start * Rate); i < Mathf.Min(d.Length, (int)((start + dur) * Rate)); i++)
                    {
                        float u = (i / (float)Rate - start) / dur;
                        float f = Mathf.Lerp(f0, f1, u) + 300f * Mathf.Sin(u * 40f);
                        ph += 2f * Mathf.PI * f / Rate;
                        d[i] += Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * u);
                    }
                }
            }, 20 + variant);
        }

        /// <summary>Un applauso della folla (tanti battiti di mani sparsi), circa 4 secondi.</summary>
        public static AudioClip Applause()
        {
            return Build("Applauso", 4.5f, (d, r) =>
            {
                int claps = 900;
                for (int k = 0; k < claps; k++)
                {
                    float t = (float)r.NextDouble();
                    float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1f - t) / 0.45f);
                    if (r.NextDouble() > env) continue;
                    int s0 = (int)(t * (d.Length - Rate / 20));
                    float amp = 0.3f + (float)r.NextDouble() * 0.7f;
                    float bright = 0.4f + (float)r.NextDouble() * 0.5f;
                    float lp = 0f;
                    for (int i = 0; i < Rate / 25; i++)
                    {
                        float n = Noise(r);
                        lp += (n - lp) * bright;
                        d[s0 + i] += lp * amp * Mathf.Exp(-i / (Rate * 0.006f));
                    }
                }
            }, 7);
        }

        /// <summary>
        /// Una risata collettiva (segnaposto: tante voci "ah-ah" sovrapposte, sillabe vocali brevi a toni diversi), circa 3 secondi.
        /// </summary>
        public static AudioClip Laughter()
        {
            return Build("Risata dei fedeli", 3.2f, (d, r) =>
            {
                int voices = 28;
                for (int v = 0; v < voices; v++)
                {
                    float f0 = (float)(r.NextDouble() < 0.5 ? 110 + r.NextDouble() * 60 : 200 + r.NextDouble() * 90);
                    float start = (float)r.NextDouble() * 0.6f;
                    int syll = 3 + r.Next(5);
                    float rate = 4.5f + (float)r.NextDouble() * 2.5f;
                    float amp = 0.3f + (float)r.NextDouble() * 0.7f;
                    for (int s = 0; s < syll; s++)
                    {
                        float t0 = start + s / rate, dur = 0.6f / rate;
                        float fall = 1f - s * 0.04f;
                        float ph = 0f;
                        for (int i = (int)(t0 * Rate); i < Mathf.Min(d.Length, (int)((t0 + dur) * Rate)); i++)
                        {
                            float u = (i / (float)Rate - t0) / dur;
                            float f = f0 * fall * (1f + 0.08f * (1f - u));
                            ph += 2f * Mathf.PI * f / Rate;
                            // vocale "a": armoniche rinforzate attorno a 800 Hz, più un soffio
                            float voice = 0f;
                            for (int h = 1; h <= 8; h++) voice += Mathf.Sin(ph * h) / h * (1f + 1.5f * Mathf.Exp(-Mathf.Pow(f * h - 800f, 2f) / 120000f));
                            float env = Mathf.Sin(Mathf.PI * u);
                            d[i] += (voice * 0.6f + Noise(r) * 0.25f) * env * amp * Mathf.Clamp01(1f - (t0 - start) / 2.6f);
                        }
                    }
                }
            }, 9);
        }

        /// <summary>
        /// Il brusio di tanta gente che chiacchiera (segnaposto): tante voci di uomini e donne, sillabe con vocali diverse,
        /// pause e risatine, filtrato come da qualche metro. In loop (14 secondi, senza scatti).
        /// </summary>
        public static AudioClip Murmur()
        {
            const string name = "Brusio della gente";
            if (cache.TryGetValue(name, out AudioClip clip) && clip != null) return clip;
            var r = new System.Random(31);
            int n = 14 * Rate, x = Rate;
            var d = new float[n + x];
            float[] formant = { 700f, 400f, 300f, 550f, 850f };   // a, e, i, o, a aperta
            for (int v = 0; v < 26; v++)
            {
                bool female = r.NextDouble() < 0.5;
                float f0 = female ? 190f + (float)r.NextDouble() * 70f : 100f + (float)r.NextDouble() * 45f;
                float amp = 0.3f + (float)r.NextDouble() * 0.7f;
                float t = (float)r.NextDouble() * 1.5f;
                while (t < (n + x) / (float)Rate - 0.4f)
                {
                    // una frase: 3-9 sillabe, poi una pausa
                    int syll = 3 + r.Next(7);
                    for (int sy = 0; sy < syll; sy++)
                    {
                        float dur = 0.09f + (float)r.NextDouble() * 0.12f;
                        float f = f0 * (1f + 0.12f * ((float)r.NextDouble() - 0.5f)) * (1f - sy * 0.012f);
                        float form = formant[r.Next(formant.Length)];
                        float ph = 0f;
                        int s0 = (int)(t * Rate), s1 = Mathf.Min(d.Length, (int)((t + dur) * Rate));
                        for (int i = s0; i < s1; i++)
                        {
                            float u = (i - s0) / (float)(s1 - s0);
                            ph += 2f * Mathf.PI * f / Rate;
                            float voice = 0f;
                            for (int h = 1; h <= 7; h++) voice += Mathf.Sin(ph * h) / h * (1f + 2f * Mathf.Exp(-Mathf.Pow(f * h - form, 2f) / 90000f));
                            d[i] += (voice * 0.5f + Noise(r) * 0.12f) * Mathf.Sin(Mathf.PI * u) * amp;
                        }
                        t += dur + 0.02f;
                    }
                    t += 0.25f + (float)r.NextDouble() * 1.4f;
                }
            }
            // da qualche metro: niente acuti
            float lp = 0f;
            for (int i = 0; i < d.Length; i++) { lp += (d[i] - lp) * 0.25f; d[i] = lp; }
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < x; i++) { float k = i / (float)x; o[i] = d[n + i] * (1f - k) + d[i] * k; }
            float peak = 0.0001f;
            foreach (float s in o) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < n; i++) o[i] *= 0.9f / peak;
            clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(o, 0);
            cache[name] = clip;
            return clip;
        }

        /// <summary>
        /// La musica drammatica dell'apertura (segnaposto, circa 14 secondi): un bordone basso di archi in re minore che
        /// cresce, colpi di timpano lenti, un accordo dissonante che sale verso la fine e si spegne.
        /// </summary>
        public static AudioClip DramaticIntro()
        {
            return Build("Apertura drammatica", 14f, (d, r) =>
            {
                float len = d.Length / (float)Rate;
                // archi: re basso + la + fa (re minore), più tardi un si bemolle che stride; sega filtrata, vibrato lento
                var voices = new (float f, float start, float amp)[] { (73.4f, 0f, 1f), (110f, 0.5f, 0.7f), (87.3f, 2f, 0.6f), (146.8f, 4f, 0.5f), (174.6f, 7f, 0.45f), (233.1f, 9.5f, 0.4f), (220f, 9.5f, 0.35f) };
                foreach (var v in voices)
                {
                    float ph = (float)r.NextDouble(), lp = 0f;
                    for (int i = (int)(v.start * Rate); i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        float vib = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5f * t + v.f);
                        ph += v.f * vib / Rate;
                        float saw = (ph % 1f) * 2f - 1f;
                        lp += (saw - lp) * 0.06f;                                    // archi morbidi, niente ronzio
                        float swell = Mathf.Clamp01((t - v.start) / 3.5f) * Mathf.Clamp01((len - t) / 2.2f);
                        float tremolo = t > 9.5f ? 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 7f * t) : 1f;
                        d[i] += lp * v.amp * swell * swell * tremolo * (0.4f + 0.6f * t / len);
                    }
                }
                // timpani: colpi bassi sempre più vicini
                foreach (float hit in new[] { 0.2f, 3.2f, 5.8f, 8f, 9.6f, 10.8f, 11.6f })
                {
                    int s0 = (int)(hit * Rate);
                    float lp2 = 0f;
                    for (int i = 0; i < Rate * 2 && s0 + i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        lp2 += (Noise(r) - lp2) * 0.03f;
                        float f = 58f * (1f + 0.15f * Mathf.Exp(-t * 20f));
                        d[s0 + i] += (Mathf.Sin(2f * Mathf.PI * f * t) * 1.6f + lp2 * 1.2f) * Mathf.Exp(-t * 2.6f) * (0.6f + hit / 14f);
                    }
                }
            }, 41);
        }

        /// <summary>
        /// La musica del menu: rilassante, in loop senza giunture (32 s). Quattro accordi lenti (Do maj7, La m7, Fa maj7,
        /// Sol6) tenuti da un tappeto morbido che sfuma da uno all'altro, un basso caldo, e sopra un carillon che gioca
        /// piano con le note dell'accordo (qualche nota salta, a caso).
        /// </summary>
        public static AudioClip MenuMusic()
        {
            return Build("Musica del menu", 32f, (d, r) =>
            {
                int n = d.Length;
                const float ChordLen = 8f;
                int[][] chords = { new[] { 60, 64, 67, 71 }, new[] { 57, 60, 64, 67 }, new[] { 53, 57, 60, 64 }, new[] { 55, 59, 62, 64 } };
                void Add(int i, float v) { d[((i % n) + n) % n] += v; }   // in loop: quello che sborda torna all'inizio
                for (int c = 0; c < 4; c++)
                {
                    int s0 = (int)((c * ChordLen - 1.5f) * Rate), len = (int)((ChordLen + 3f) * Rate);
                    // il tappeto: le quattro note, entrano e escono in 1,5 s (si sovrappongono all'accordo vicino)
                    foreach (int m in chords[c])
                    {
                        float f = Freq(m), ph = (float)r.NextDouble() * 6.28f;
                        for (int k = 0; k < len; k++)
                        {
                            float t = k / (float)Rate;
                            float env = Mathf.Clamp01(t / 1.5f) * Mathf.Clamp01((len / (float)Rate - t) / 1.5f);
                            env = env * env * (3f - 2f * env);
                            float w = 2f * Mathf.PI * f * t + ph;
                            float vib = 1f + 0.002f * Mathf.Sin(t * 4.5f + m);
                            Add(s0 + k, (Mathf.Sin(w * vib) + 0.25f * Mathf.Sin(2f * w) + 0.08f * Mathf.Sin(3f * w)) * env * 0.11f);
                        }
                    }
                    // il basso: la nota dell'accordo un'ottava sotto
                    float fb = Freq(chords[c][0] - 12);
                    for (int k = 0; k < len; k++)
                    {
                        float t = k / (float)Rate;
                        float env = Mathf.Clamp01(t / 1f) * Mathf.Clamp01((len / (float)Rate - t) / 1.5f);
                        Add(s0 + k, Mathf.Sin(2f * Mathf.PI * fb * t) * env * 0.16f);
                    }
                    // il carillon: crome sulle note dell'accordo un'ottava sopra, con qualche pausa
                    for (int step = 0; step < 16; step++)
                    {
                        if (r.NextDouble() < 0.35) continue;
                        int note = chords[c][(step * 3 + c) % 4] + 12 + (step % 8 == 6 ? 12 : 0);
                        float f = Freq(note), start = c * ChordLen + step * 0.5f + (float)(r.NextDouble() - 0.5) * 0.02f;
                        int b0 = (int)(start * Rate);
                        float vel = 0.6f + (float)r.NextDouble() * 0.4f;
                        for (int k = 0; k < (int)(2.2f * Rate); k++)
                        {
                            float t = k / (float)Rate;
                            float w = 2f * Mathf.PI * f * t;
                            float tone = Mathf.Sin(w) + 0.35f * Mathf.Sin(2.01f * w) * Mathf.Exp(-t * 6f) + 0.12f * Mathf.Sin(4.2f * w) * Mathf.Exp(-t * 12f);
                            Add(b0 + k, tone * Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t * 400f) * vel * 0.12f);
                        }
                    }
                }
            }, 77);
        }

        /// <summary>Un sasso calciato sulla ghiaia.</summary>
        public static AudioClip Pebble()
        {
            return Build("Sasso", 0.35f, (d, r) =>
            {
                for (int k = 0; k < 6; k++)
                {
                    int s0 = (int)((k * 0.05f + (float)r.NextDouble() * 0.02f) * Rate);
                    float f = 1800f + (float)r.NextDouble() * 2200f;
                    for (int i = 0; i < Rate / 40 && s0 + i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        d[s0 + i] += (Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + Noise(r) * 0.5f) * Mathf.Exp(-t * 120f) * (1f - k * 0.13f);
                    }
                }
            }, 5);
        }

        /// <summary>La portiera della macchina che si chiude.</summary>
        public static AudioClip CarDoor()
        {
            return Build("Portiera", 0.6f, (d, r) =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    lp += (Noise(r) - lp) * 0.08f;
                    d[i] = (lp * 2.5f + Mathf.Sin(2f * Mathf.PI * 70f * t) * 0.8f) * Mathf.Exp(-t * 14f) + Mathf.Sin(2f * Mathf.PI * 900f * t) * 0.15f * Mathf.Exp(-t * 60f);
                }
            }, 4);
        }
            // ------------------------------------------------------------------ segnaposto (finché non c'è il file registrato)

        /// <summary>Come Build, ma in loop senza scatti: il secondo in più viene sfumato sopra l'inizio.</summary>
        static AudioClip BuildLoop(string name, float seconds, System.Action<float[], System.Random> fill, int seed = 1)
        {
            if (cache.TryGetValue(name, out AudioClip c) && c != null) return c;
            int n = Mathf.CeilToInt(seconds * Rate), x = Rate;
            var d = new float[n + x];
            fill(d, new System.Random(seed));
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < x; i++) { float k = i / (float)x; o[i] = d[n + i] * (1f - k) + d[i] * k; }
            float peak = 0.0001f;
            foreach (float v in o) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < n; i++) o[i] *= 0.9f / peak;
            c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(o, 0);
            cache[name] = c;
            return c;
        }

        // le parziali di una campana (rispetto alla nota): l'"hum" un'ottava sotto, la terza minore, la quinta, la
        // "nominale" un'ottava sopra e le alte che si spengono in fretta
        static readonly float[] BellRatio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.51f, 2.66f, 3.01f, 4.07f };
        static readonly float[] BellAmp = { 0.5f, 0.45f, 0.35f, 0.2f, 0.6f, 0.25f, 0.18f, 0.15f, 0.1f };
        static readonly float[] BellDecay = { 0.32f, 0.55f, 0.8f, 1.1f, 0.85f, 1.6f, 1.9f, 2.3f, 3f };

        static float[] BellStrike(float f, float seconds, System.Random r)
        {
            var d = new float[Mathf.CeilToInt(seconds * Rate)];
            for (int p = 0; p < BellRatio.Length; p++)
            {
                float fr = f * BellRatio[p], beat = fr * 1.0015f, ph = (float)r.NextDouble() * 6.28f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Exp(-t * BellDecay[p]) * Mathf.Clamp01(t * 600f);
                    d[i] += BellAmp[p] * env * (Mathf.Sin(2f * Mathf.PI * fr * t + ph) + 0.5f * Mathf.Sin(2f * Mathf.PI * beat * t + ph));
                }
            }
            for (int i = 0; i < Rate / 50 && i < d.Length; i++) d[i] += Noise(r) * 0.5f * (1f - i / (Rate / 50f));   // il colpo del batacchio
            return d;
        }

        /// <summary>Un rintocco della campana (lungo, si spegne in circa 7 secondi).</summary>
        public static AudioClip BellToll() => Build("Campana rintocco", 7f, (d, r) =>
        {
            var s = BellStrike(294f, 7f, r);
            for (int i = 0; i < d.Length; i++) d[i] = s[i];
        }, 21);

        /// <summary>Le campane a festa: due campane che si alternano per una ventina di secondi, poi la coda.</summary>
        public static AudioClip BellPeal() => Build("Campane a festa", 26f, (d, r) =>
        {
            var hi = BellStrike(330f, 6f, r);
            var lo = BellStrike(262f, 6f, r);
            float t0 = 0f;
            for (int k = 0; t0 < 19f; k++)
            {
                var s = k % 2 == 0 ? hi : lo;
                int start = (int)(t0 * Rate);
                float vel = 0.75f + (float)r.NextDouble() * 0.25f;
                for (int i = 0; i < s.Length && start + i < d.Length; i++) d[start + i] += s[i] * vel;
                t0 += 0.85f + (float)r.NextDouble() * 0.12f;
            }
        }, 22);

        /// <summary>Gli insetti d'estate: il frinire delle cicale che sale e scende, e due grilli. In loop (20 secondi).</summary>
        public static AudioClip Insects() => BuildLoop("Insetti d'estate", 20f, (d, r) =>
        {
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.5f;
                float swell = 0.35f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / 7f) + 0.2f * Mathf.Sin(2f * Mathf.PI * t / 3.3f + 1f);
                float buzz = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 95f * t);
                d[i] = lp * Mathf.Sin(2f * Mathf.PI * 4700f * t) * buzz * swell * 0.5f;
            }
            foreach (var (rate, freq, gain) in new[] { (0.78f, 4300f, 0.35f), (1.13f, 3900f, 0.25f) })
                for (float t0 = (float)r.NextDouble(); t0 < d.Length / (float)Rate - 0.2f; t0 += rate)
                    for (int p = 0; p < 3; p++)
                    {
                        int s0 = (int)((t0 + p * 0.035f) * Rate);
                        for (int i = 0; i < Rate / 45 && s0 + i < d.Length; i++)
                        {
                            float t = i / (float)Rate;
                            d[s0 + i] += Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Sin(Mathf.PI * i / (Rate / 45f)) * gain;
                        }
                    }
        }, 23);

        static void Clink(float[] d, int s0, float f, float gain, System.Random r)
        {
            for (int i = 0; i < Rate / 12 && s0 + i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[s0 + i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * f * 1.73f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2.41f * t)
                              + Noise(r) * 0.2f) * Mathf.Exp(-t * 55f) * gain;
            }
        }

        /// <summary>L'accendino a benzina: si apre il coperchio, la rotella che gratta, la fiamma, si richiude.</summary>
        public static AudioClip Lighter() => Build("Accendino", 1.5f, (d, r) =>
        {
            Clink(d, 0, 3100f, 0.8f, r);
            int s0 = (int)(0.35f * Rate);
            for (int i = 0; i < Rate / 12; i++) if (r.NextDouble() < 0.08) d[s0 + i] += Noise(r) * 0.9f;   // la rotella
            float lp = 0f;
            int f0 = (int)(0.42f * Rate);
            for (int i = 0; i < Rate / 2; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.08f;
                d[f0 + i] += lp * Mathf.Clamp01(t * 30f) * Mathf.Exp(-t * 5f) * 1.6f;   // la fiamma
            }
            Clink(d, (int)(1.22f * Rate), 2500f, 0.55f, r);
        }, 24);

        /// <summary>Una boccata di fumo buttata fuori (variante 0..2).</summary>
        public static AudioClip Exhale(int variant) => Build("Boccata " + variant, 1.3f + variant * 0.3f, (d, r) =>
        {
            float a = 0f, b = 0f, len = d.Length / (float)Rate;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                a += (n - a) * 0.22f; b += (n - b) * 0.015f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len)) * Mathf.Clamp01(t * 12f);
                d[i] = (a - b) * env * env;
            }
        }, 30 + variant);

        /// <summary>Un mazzo di chiavi che tintinna (le chiavi della mamma).</summary>
        public static AudioClip Keys() => Build("Chiavi", 1.2f, (d, r) =>
        {
            for (int k = 0; k < 16; k++)
            {
                float t = (float)r.NextDouble() * 0.9f * (k < 6 ? 0.4f : 1f);
                Clink(d, (int)(t * Rate), 2600f + (float)r.NextDouble() * 4200f, 0.3f + (float)r.NextDouble() * 0.4f, r);
            }
        }, 25);

        /// <summary>Un colpo di tosse (variante 0..3: uno o più colpi, voce più grave o più acuta).</summary>
        public static AudioClip Cough(int variant) => Build("Tosse " + variant, 0.9f, (d, r) =>
        {
            int hits = 1 + variant % 3;
            float pitch = variant % 2 == 0 ? 120f : 200f;
            for (int h = 0; h < hits; h++)
            {
                int s0 = (int)((0.02f + h * 0.24f) * Rate);
                float a = 0f, b = 0f, ph = 0f, gain = 1f - h * 0.25f;
                for (int i = 0; i < (int)(0.22f * Rate) && s0 + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float n = Noise(r);
                    a += (n - a) * 0.3f; b += (n - b) * 0.03f;
                    ph += pitch * (1f - t) / Rate;
                    float voice = (ph % 1f) * 2f - 1f;
                    float env = Mathf.Clamp01(t * 150f) * Mathf.Exp(-t * 16f);
                    d[s0 + i] += ((a - b) * 1.4f + voice * 0.25f) * env * gain;
                }
            }
        }, 40 + variant);

        /// <summary>Uno starnuto: "ah..." che sale, poi il colpo.</summary>
        public static AudioClip Sneeze() => Build("Starnuto", 1.3f, (d, r) =>
        {
            float a = 0f, b = 0f, ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                if (t < 0.6f)
                {
                    a += (n - a) * 0.15f;
                    ph += Mathf.Lerp(190f, 290f, t / 0.6f) / Rate;
                    float env = Mathf.SmoothStep(0f, 1f, t / 0.6f) * 0.35f;
                    d[i] = (a * 0.6f + Mathf.Sin(2f * Mathf.PI * ph) * 0.5f) * env;
                }
                else
                {
                    float u = t - 0.6f;
                    a += (n - a) * 0.7f; b += (n - b) * 0.05f;
                    ph += 260f * (1f - u) / Rate;
                    d[i] = ((a - b) * 1.3f + Mathf.Sin(2f * Mathf.PI * ph) * 0.3f) * Mathf.Clamp01(u * 300f) * Mathf.Exp(-u * 9f);
                }
            }
        }, 45);

        /// <summary>Una tenda pesante spostata passando: un fruscio di stoffa (variante 0..2).</summary>
        public static AudioClip Curtain(int variant) => Build("Tenda " + variant, 0.9f + variant * 0.2f, (d, r) =>
        {
            float a = 0f, b = 0f, rustle = 0f, len = d.Length / (float)Rate;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                a += (n - a) * 0.12f; b += (n - b) * 0.01f;
                rustle += (Mathf.Abs(Noise(r)) - rustle) * 0.002f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len));
                d[i] = (a - b) * env * (0.4f + rustle * 2f);
            }
        }, 50 + variant);
    }
}
