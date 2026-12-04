using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Suoni segnaposto del capitolo 4 (la strada), generati dal codice: il motorino d'avviamento che non parte, il
    /// cane del revolver che scatta a vuoto, la pioggia sul tetto della macchina, le unghie sulla carrozzeria, il fucile,
    /// il lanciafiamme, il fuoco, i camion, l'elicottero, la radio dei militari, la musica della salvezza e quella dopo.
    /// Si sostituiscono con le registrazioni (RoadSounds, nomi nel LEGGIMI).
    /// </summary>
    public static class RoadAudio
    {
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        static AudioClip Build(string name, float seconds, System.Action<float[], System.Random> fill, int seed = 1, float gain = 0.9f)
        {
            if (cache.TryGetValue(name, out AudioClip c) && c != null) return c;
            var d = new float[Mathf.CeilToInt(seconds * Rate)];
            fill(d, new System.Random(seed));
            Normalize(d, gain);
            c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            cache[name] = c;
            return c;
        }

        /// <summary>Come Build, ma la coda sfuma nell'inizio: il loop si chiude senza stacco.</summary>
        static AudioClip BuildLoop(string name, float seconds, System.Action<float[], System.Random> fill, int seed = 1, float gain = 0.9f)
        {
            if (cache.TryGetValue(name, out AudioClip c) && c != null) return c;
            int n = Mathf.CeilToInt(seconds * Rate), x = Rate / 2;
            var raw = new float[n + x];
            fill(raw, new System.Random(seed));
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = raw[i];
            for (int i = 0; i < x; i++) { float t = i / (float)x; d[i] = raw[i] * t + raw[n + i] * (1f - t); }
            Normalize(d, gain);
            c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            cache[name] = c;
            return c;
        }

        static void Normalize(float[] d, float gain)
        {
            float peak = 0.0001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < d.Length; i++) d[i] *= gain / peak;
        }

        static float Noise(System.Random r) => (float)r.NextDouble() * 2f - 1f;

        static void LowPass(float[] d, float cutoff)
        {
            float a = Mathf.Clamp01(2f * Mathf.PI * cutoff / Rate), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        static void HighPass(float[] d, float cutoff)
        {
            float a = Mathf.Clamp01(2f * Mathf.PI * cutoff / Rate), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] -= y; }
        }

        static void Echo(float[] d, params (float delay, float gain)[] taps)
        {
            var c = (float[])d.Clone();
            foreach (var (delay, g) in taps)
            {
                int off = (int)(delay * Rate);
                for (int i = off; i < d.Length; i++) d[i] += c[i - off] * g;
            }
        }

        // ------------------------------------------------------------------ la macchina

        /// <summary>Il motore che tossisce, perde colpi e si spegne (con la spia della benzina che suona).</summary>
        public static AudioClip EngineDies() => Build("Il motore si spegne", 5.5f, (d, r) =>
        {
            float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, u = t / 4.2f;
                float rpm = Mathf.Lerp(32f, 7f, Mathf.Clamp01(u)) * (1f + 0.25f * Mathf.Sin(t * 9f) * u);
                // perde colpi: buchi sempre più lunghi
                float miss = Mathf.PerlinNoise(t * 6f, 1.3f) < 0.25f + 0.45f * u ? 0.1f : 1f;
                ph += rpm / Rate;
                float fire = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * ph), 5f) * miss;
                float v = fire * (Mathf.Sin(2f * Mathf.PI * ph * 2f) + Noise(r) * 0.35f);
                lp += 0.05f * (v - lp);
                d[i] = lp * Mathf.Clamp01(1f - (u - 0.9f) * 6f);
            }
            // gli ultimi due colpi, secchi
            foreach (float at in new[] { 3.9f, 4.35f })
            {
                int s0 = (int)(at * Rate);
                for (int i = 0; i < Rate / 6 && s0 + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[s0 + i] += (Mathf.Sin(2f * Mathf.PI * 48f * t) + Noise(r) * 0.5f) * Mathf.Exp(-t * 22f) * 0.8f;
                }
            }
            LowPass(d, 900f);
        }, 401);

        /// <summary>Il motorino d'avviamento che gira a vuoto: rrr-rrr-rrr, sempre più debole, poi un clic.</summary>
        public static AudioClip Crank() => Build("Motorino d'avviamento", 2.6f, (d, r) =>
        {
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                if (t > 2.1f) break;
                float slow = Mathf.Lerp(1f, 0.6f, t / 2.1f);
                float whirr = Mathf.Sin(2f * Mathf.PI * 130f * slow * t) * 0.5f + Noise(r) * 0.25f;
                float cyc = Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 4.2f * slow * t)), 2f);     // i giri del motore
                d[i] = whirr * (0.35f + 0.65f * cyc) * Mathf.Clamp01(t * 20f) * Mathf.Clamp01((2.1f - t) * 8f);
            }
            int c0 = (int)(2.3f * Rate);
            for (int i = 0; i < 600 && c0 + i < d.Length; i++) d[c0 + i] += Noise(r) * Mathf.Exp(-i / 90f) * 0.7f;
            LowPass(d, 2500f);
        }, 402);

        /// <summary>La pioggia battente sul tetto della macchina, da dentro: tamburellare fitto e cupo.</summary>
        public static AudioClip RainOnRoof() => BuildLoop("Pioggia sul tetto della macchina", 10f, (d, r) =>
        {
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                lp += 0.06f * (Noise(r) - lp);
                d[i] = lp * 0.5f;
            }
            // le gocce grosse sulla lamiera
            int drops = (int)(d.Length / (float)Rate * 90f);
            for (int k = 0; k < drops; k++)
            {
                int s0 = r.Next(d.Length - 2000);
                float f = 900f + (float)r.NextDouble() * 1400f, a = 0.2f + (float)r.NextDouble() * 0.6f;
                for (int i = 0; i < 1600; i++)
                {
                    float t = i / (float)Rate;
                    d[s0 + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 180f) * a;
                }
            }
            LowPass(d, 3200f);
        }, 403);

        /// <summary>Unghie che grattano la lamiera, piano (le creature sulla macchina).</summary>
        public static AudioClip Claws(int variant) => Build("Unghie sulla carrozzeria " + variant, 1.4f, (d, r) =>
        {
            int scratches = 3 + variant;
            for (int k = 0; k < scratches; k++)
            {
                int s0 = (int)((0.05f + k * 0.28f + (float)r.NextDouble() * 0.1f) * Rate);
                float len = 0.12f + (float)r.NextDouble() * 0.15f, f = 2200f + (float)r.NextDouble() * 1800f;
                for (int i = 0; i < len * Rate && s0 + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float chatter = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 38f * t));
                    d[s0 + i] += (Noise(r) * 0.6f + Mathf.Sin(2f * Mathf.PI * f * t) * 0.3f) * chatter * Mathf.Sin(Mathf.PI * t / len);
                }
            }
            HighPass(d, 900f);
            LowPass(d, 5000f);
        }, 410 + variant);

        /// <summary>Qualcosa di pesante che salta sul cofano: un colpo sordo di lamiera.</summary>
        public static AudioClip HoodThump() => Build("Colpo sul cofano", 1.2f, (d, r) =>
        {
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = (Mathf.Sin(2f * Mathf.PI * 70f * t) * 1.2f + Mathf.Sin(2f * Mathf.PI * 183f * t) * 0.5f + Noise(r) * 0.4f * Mathf.Exp(-t * 40f)) * Mathf.Exp(-t * 7f);
            }
            LowPass(d, 1500f);
        }, 404);

        // ------------------------------------------------------------------ il revolver vuoto

        /// <summary>Il cane del revolver che scatta a vuoto: un clic metallico secco, piccolo.</summary>
        public static AudioClip DryFire() => Build("Revolver: clic a vuoto", 0.35f, (d, r) =>
        {
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = (Noise(r) * 0.7f + Mathf.Sin(2f * Mathf.PI * 3400f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 5200f * t) * 0.3f) * Mathf.Exp(-t * 260f);
                float t2 = t - 0.012f;
                if (t2 > 0f) d[i] += Mathf.Sin(2f * Mathf.PI * 2100f * t2) * Mathf.Exp(-t2 * 120f) * 0.5f;    // il tamburo che gira
            }
            HighPass(d, 600f);
        }, 405, 0.7f);

        /// <summary>Il cane che si arma (il pollice lo tira indietro): due scatti.</summary>
        public static AudioClip Cock() => Build("Revolver: si arma", 0.5f, (d, r) =>
        {
            foreach (float at in new[] { 0.02f, 0.21f })
            {
                int s0 = (int)(at * Rate);
                for (int i = 0; s0 + i < d.Length && i < Rate / 10; i++)
                {
                    float t = i / (float)Rate;
                    d[s0 + i] += (Noise(r) * 0.6f + Mathf.Sin(2f * Mathf.PI * 2800f * t) * 0.5f) * Mathf.Exp(-t * 320f);
                }
            }
            HighPass(d, 500f);
        }, 406, 0.55f);

        // ------------------------------------------------------------------ i militari

        /// <summary>Il fucile: più pesante del revolver, con la coda che rimbomba sui campi.</summary>
        public static AudioClip Rifle() => Build("Fucile", 2.6f, (d, r) =>
        {
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                lp += 0.05f * (n - lp);
                d[i] = n * Mathf.Exp(-t / 0.008f) * 1.6f + lp * Mathf.Exp(-t / 0.4f) * 3.2f + Mathf.Sin(2f * Mathf.PI * 45f * t) * Mathf.Exp(-t / 0.2f) * 0.9f;
            }
            Echo(d, (0.12f, 0.35f), (0.31f, 0.25f), (0.6f, 0.15f), (1.0f, 0.08f));   // l'eco sui campi
        }, 407);

        /// <summary>Il lanciafiamme che soffia: un ruggito di gas, con lo sfrigolio. In loop.</summary>
        public static AudioClip Flamethrower() => BuildLoop("Lanciafiamme", 4f, (d, r) =>
        {
            float a = 0f, b = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                a += 0.12f * (n - a);
                b += 0.015f * (n - b);
                float flutter = 0.8f + 0.2f * Mathf.PerlinNoise(t * 14f, 0.5f);
                d[i] = (a * 0.6f + b * 2.4f) * flutter + (r.NextDouble() < 0.0015 ? Noise(r) * 0.8f : 0f);
            }
        }, 408);

        /// <summary>Il fuoco che brucia per terra: crepitio e scoppiettii. In loop.</summary>
        public static AudioClip FireCrackle() => BuildLoop("Fuoco che crepita", 8f, (d, r) =>
        {
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                lp += 0.02f * (Noise(r) - lp);
                d[i] = lp * 1.2f;
            }
            int pops = (int)(d.Length / (float)Rate * 14f);
            for (int k = 0; k < pops; k++)
            {
                int s0 = r.Next(d.Length - 800);
                float a = 0.3f + (float)r.NextDouble() * 0.9f;
                for (int i = 0; i < 700; i++) d[s0 + i] += Noise(r) * Mathf.Exp(-i / 60f) * a;
            }
        }, 409);

        /// <summary>Il camion militare che arriva e resta acceso: diesel grosso, al minimo. In loop.</summary>
        public static AudioClip TruckEngine() => BuildLoop("Camion militare", 3f, (d, r) =>
        {
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float fire = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 22f * t), 6f);
                float v = fire * (Mathf.Sin(2f * Mathf.PI * 44f * t) + Noise(r) * 0.5f) + Mathf.Sin(2f * Mathf.PI * 22f * t) * 0.4f;
                lp += 0.03f * (v - lp);
                d[i] = lp;
            }
        }, 411);

        /// <summary>L'elicottero sopra la nebbia: le pale che battono, lontane. In loop.</summary>
        public static AudioClip Helicopter() => BuildLoop("Elicottero", 4f, (d, r) =>
        {
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float blade = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 11f * t), 10f);
                lp += 0.04f * (Noise(r) - lp);
                d[i] = lp * (0.25f + 1.6f * blade) + Mathf.Sin(2f * Mathf.PI * 33f * t) * blade * 0.4f;
            }
            LowPass(d, 700f);
        }, 412);

        /// <summary>La radio dei militari: fruscio, uno squelch, voci incomprensibili e filtrate. Ogni variante è diversa.</summary>
        public static AudioClip RadioChatter(int variant) => Build("Radio dei militari " + variant, 2.6f, (d, r) =>
        {
            float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float on = t > 0.12f && t < 2.3f ? 1f : 0f;
                // una voce che non si capisce: sillabe di una sega filtrata
                float syl = Mathf.PerlinNoise(t * 7f + variant * 3f, 0.7f);
                float pitch = 110f + 40f * Mathf.PerlinNoise(t * 3f, variant);
                ph += pitch / Rate;
                float voice = (Mathf.Repeat(ph, 1f) - 0.5f) * Mathf.Clamp01((syl - 0.35f) * 4f);
                d[i] = voice * on + Noise(r) * (0.12f + 0.25f * on);
            }
            // lo squelch all'inizio e alla fine
            foreach (float at in new[] { 0.0f, 2.3f })
            {
                int s0 = (int)(at * Rate);
                for (int i = 0; i < Rate / 12 && s0 + i < d.Length; i++) d[s0 + i] += Noise(r) * 0.8f * (1f - i / (Rate / 12f));
            }
            HighPass(d, 400f);
            LowPass(d, 2800f);
        }, 413 + variant);

        // ------------------------------------------------------------------ la musica

        /// <summary>
        /// La musica della salvezza, quando arrivano i militari: accordi maggiori che si aprono (archi e un corno),
        /// sempre più pieni. Si interrompe di colpo (lo fa la regia).
        /// </summary>
        public static AudioClip Rescue() => Build("La salvezza (musica)", 26f, (d, r) =>
        {
            float total = d.Length / (float)Rate;
            int[][] chords = { new[] { 48, 55, 60, 64 }, new[] { 53, 57, 60, 65 }, new[] { 50, 57, 62, 65 }, new[] { 55, 59, 62, 67 }, new[] { 48, 55, 64, 72 } };
            float[] ph = new float[8];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, u = t / total;
                int ci = Mathf.Min(chords.Length - 1, (int)(t / 5.2f));
                float local = t - ci * 5.2f;
                float swell = Mathf.Clamp01(local / 1.6f) * (0.55f + 0.45f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(local / 5.2f)));
                float v = 0f;
                for (int k = 0; k < chords[ci].Length; k++)
                {
                    float f = 440f * Mathf.Pow(2f, (chords[ci][k] - 69) / 12f) * (1f + 0.003f * Mathf.Sin(t * 5f + k));
                    ph[k] += 2f * Mathf.PI * f / Rate;
                    v += Mathf.Sin(ph[k]) + 0.35f * Mathf.Sin(ph[k] * 2f) + 0.15f * Mathf.Sin(ph[k] * 3f);
                }
                // il corno, una quinta sopra, nella seconda metà
                float hf = 440f * Mathf.Pow(2f, (chords[ci][2] + 12 - 69) / 12f);
                ph[6] += 2f * Mathf.PI * hf / Rate;
                v += Mathf.Sin(ph[6]) * 0.6f * Mathf.Clamp01((u - 0.4f) * 3f);
                d[i] = v * swell * (0.35f + 0.65f * u) + Noise(r) * 0.003f;
            }
            LowPass(d, 4200f);
        }, 414);

        /// <summary>Dopo il primo sparo: un bordone grave che preme, quasi fermo. In loop.</summary>
        public static AudioClip Dread() => BuildLoop("Il dopo (bordone)", 12f, (d, r) =>
        {
            float p1 = 0f, p2 = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                p1 += 2f * Mathf.PI * 41.2f / Rate; p2 += 2f * Mathf.PI * 43.6f / Rate;
                float v = Mathf.Sin(p1) + Mathf.Sin(p2) * 0.8f + Noise(r) * 0.08f;
                lp += 0.01f * (v - lp);
                d[i] = lp * (0.8f + 0.2f * Mathf.Sin(t * 0.9f));
            }
        }, 415);
    }
}
