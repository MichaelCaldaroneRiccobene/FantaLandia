using System.Collections.Generic;
using FantaLandia.Characters;
using FantaLandia.Horror.Player;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Una porta fatta di un grande tessuto che chiude tutto il vano, diviso in strisce appese in alto. Ogni striscia è
    /// una catena di giunti (le "ossa"): chi passa la spinge dove la tocca, la parte sotto segue quella sopra con un po'
    /// di ritardo, le strisce si aprono anche di lato e tornano giù ondeggiando. Non ha collisioni.
    /// Il tessuto si stende lungo l'asse X locale; dall'altra parte del vano c'è +Z / −Z.
    /// Le catene le costruisce il generatore della scena: strips[i] è il primo giunto (in alto); i giunti successivi
    /// sono figli che si chiamano "Giunto".
    /// </summary>
    public class CurtainDoor : MonoBehaviour
    {
        public Transform[] strips;
        public float height = 3.4f;
        [Tooltip("Distanza a cui chi passa sposta un pezzo di tessuto")]
        public float reach = 0.75f;
        public float maxAngle = 30f;
        [Tooltip("Quanto pesa la stoffa: più è alto, più è lenta, si apre meno e torna giù senza ondeggiare")]
        [Range(0f, 1f)] public float heaviness = 0.85f;

        class Strip
        {
            public Transform[] joints;
            public Vector3[] rest;        // centro di ogni pezzo a riposo, in coordinate della tenda
            public float[] ax, vx, az, vz; // angoli assoluti (avanti/indietro e di lato) e velocità
        }

        Strip[] chains;
        float[] ownX, ownZ;
        readonly List<Transform> movers = new List<Transform>();
        readonly List<Vector3> near = new List<Vector3>();
        readonly HashSet<Transform> inCloth = new HashSet<Transform>();   // chi sta passando adesso (per il fruscio)
        Transform player;
        float halfWidth = 1f, nextSwish;

        void Start()
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) { movers.Add(fpc.transform); player = fpc.transform; }
            foreach (var m in FindObjectsByType<CharacterMotor>(FindObjectsSortMode.None)) movers.Add(m.transform);

            chains = new Strip[strips.Length];
            for (int i = 0; i < strips.Length; i++)
            {
                var list = new List<Transform>();
                for (Transform t = strips[i]; t != null; t = NextJoint(t)) list.Add(t);
                int n = list.Count;
                float seg = height / n;
                var c = new Strip { joints = list.ToArray(), rest = new Vector3[n], ax = new float[n], vx = new float[n], az = new float[n], vz = new float[n] };
                Vector3 top = transform.InverseTransformPoint(strips[i].position);
                for (int k = 0; k < n; k++) c.rest[k] = top + Vector3.down * (seg * (k + 0.5f));
                chains[i] = c;
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(top.x) + 0.2f);
            }
        }

        static Transform NextJoint(Transform t)
        {
            foreach (Transform child in t) if (child.name == "Giunto") return child;
            return null;
        }

        void Update()
        {
            if (chains == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // chi è vicino alla tenda (in coordinate della tenda): petto e gambe toccano il tessuto
            near.Clear();
            foreach (var m in movers)
            {
                if (m == null) continue;
                Vector3 l = transform.InverseTransformPoint(m.position);
                if (Mathf.Abs(l.z) > reach || Mathf.Abs(l.x) > halfWidth) inCloth.Remove(m);
                if (Mathf.Abs(l.z) > reach + 0.5f || Mathf.Abs(l.x) > 6f) continue;
                near.Add(l + Vector3.up * 0.4f);
                near.Add(l + Vector3.up * 1.1f);
                // chi entra nel tessuto lo fa frusciare (una volta per passaggio; non tutti insieme quando esce la folla)
                bool inside = Mathf.Abs(l.z) < reach * 0.6f && Mathf.Abs(l.x) < halfWidth;
                if (inside && inCloth.Add(m) && Time.time > nextSwish)
                {
                    nextSwish = Time.time + 0.35f;
                    FantaLandia.Horror.Audio.HorrorAudio.PlayAt(ChurchSounds.Curtain(), m.position + Vector3.up * 1.2f,
                        m == player ? 0.55f : 0.3f, Random.Range(0.9f, 1.1f), 14f);
                }
            }

            for (int si = 0; si < chains.Length; si++)
            {
                var c = chains[si];
                int n = c.joints.Length;
                Strip left = si > 0 ? chains[si - 1] : null, right = si < chains.Length - 1 ? chains[si + 1] : null;

                // ferma e lontana da tutti: non serve calcolarla (le tende sono fatte di migliaia di pezzi)
                bool touched = false;
                foreach (var p in near) if (Mathf.Abs(p.x - c.rest[0].x) < reach + 0.4f) { touched = true; break; }
                if (!touched && Mathf.Abs(c.ax[n - 1]) < 0.05f && Mathf.Abs(c.vx[n - 1]) < 0.05f && Mathf.Abs(c.az[n - 1]) < 0.05f && Mathf.Abs(c.vz[n - 1]) < 0.05f
                    && (left == null || Mathf.Abs(left.ax[n - 1]) < 0.05f) && (right == null || Mathf.Abs(right.ax[n - 1]) < 0.05f))
                    continue;

                // prima: dove viene toccata (ogni pezzo la sua spinta). Una striscia spinta a metà ruota tutta dal punto
                // in cui è appesa: anche i pezzi sopra il contatto si inclinano (quasi quanto quello toccato)
                if (ownX == null || ownX.Length < n) { ownX = new float[n]; ownZ = new float[n]; }
                float baseX = 0f, baseZ = 0f;
                for (int k = 0; k < n; k++)
                {
                    float tx = 0f, tz = 0f;
                    if (touched)
                        foreach (var p in near)
                        {
                            Vector3 d = p - c.rest[k];
                            if (Mathf.Abs(d.y) > height / n + 0.45f) continue;
                            float flat = new Vector2(d.x, d.z).magnitude;
                            if (flat > reach) continue;
                            float f = 1f - flat / reach;
                            f = f * f * (3f - 2f * f);
                            float a = (d.z >= 0f ? 1f : -1f) * maxAngle * f;
                            float side = (d.x >= 0f ? 1f : -1f) * maxAngle * Mathf.Lerp(0.4f, 0.12f, heaviness) * f;
                            if (Mathf.Abs(a) > Mathf.Abs(tx)) tx = a;
                            if (Mathf.Abs(side) > Mathf.Abs(tz)) tz = side;
                        }
                    ownX[k] = tx; ownZ[k] = tz;
                    // l'inclinazione dal punto d'appoggio: serve meno angolo se il contatto è in basso (braccio più lungo)
                    float lever = Mathf.Lerp(1f, 0.55f, k / (float)Mathf.Max(1, n - 1));
                    if (Mathf.Abs(tx) * lever > Mathf.Abs(baseX)) baseX = tx * lever;
                    if (Mathf.Abs(tz) * lever > Mathf.Abs(baseZ)) baseZ = tz * lever;
                }

                float parentX = 0f, parentZ = 0f;
                for (int k = 0; k < n; k++)
                {
                    float tx = ownX[k], tz = ownZ[k];
                    // tutta la striscia si inclina dal punto in cui è appesa (anche sopra il contatto)
                    if (Mathf.Abs(baseX) > Mathf.Abs(tx)) tx = baseX;
                    if (Mathf.Abs(baseZ) > Mathf.Abs(tz)) tz = baseZ;
                    // il pezzo sotto segue quello sopra (il tessuto pende dal punto in cui è stato spinto); con tanti giunti il calo per giunto è piccolo
                    // (la stoffa pesante pende: il pezzo sotto segue meno quello sopra e il fondo torna verso il basso)
                    if (k > 0)
                    {
                        float follow = Mathf.Lerp(0.993f, 0.965f, heaviness);
                        if (Mathf.Abs(c.ax[k - 1]) * follow > Mathf.Abs(tx)) tx = c.ax[k - 1] * follow;
                        if (Mathf.Abs(c.az[k - 1]) * follow > Mathf.Abs(tz)) tz = c.az[k - 1] * follow;
                    }
                    // la stoffa è una sola: le strisce accanto si tirano dietro questa (l'onda si allarga di lato)
                    float nbX = 0f, nbZ = 0f; int nb = 0;
                    if (left != null) { nbX += left.ax[k]; nbZ += left.az[k]; nb++; }
                    if (right != null) { nbX += right.ax[k]; nbZ += right.az[k]; nb++; }
                    if (nb > 0)
                    {
                        nbX /= nb; nbZ /= nb;
                        float pull = Mathf.Lerp(0.9f, 0.7f, heaviness);
                        if (Mathf.Abs(nbX) * pull > Mathf.Abs(tx)) tx = Mathf.Lerp(tx, nbX * pull, 0.6f);
                        if (Mathf.Abs(nbZ) * pull > Mathf.Abs(tz)) tz = Mathf.Lerp(tz, nbZ * pull, 0.6f);
                    }
                    // molla smorzata: i pezzi in basso sono più morbidi. Pesante = molla più lenta e smorzata quasi del tutto
                    // (si sposta piano e torna giù senza rimbalzare)
                    float u = k / (float)Mathf.Max(1, n - 1);
                    float stiff = Mathf.Lerp(Mathf.Lerp(48f, 20f, u), Mathf.Lerp(18f, 11f, u), heaviness);
                    float damp = Mathf.Lerp(Mathf.Lerp(7.5f, 3.2f, u), 2.1f * Mathf.Sqrt(stiff), heaviness);
                    c.vx[k] += ((tx - c.ax[k]) * stiff - c.vx[k] * damp) * dt;
                    c.ax[k] += c.vx[k] * dt;
                    c.vz[k] += ((tz - c.az[k]) * stiff - c.vz[k] * damp) * dt;
                    c.az[k] += c.vz[k] * dt;
                    // ogni giunto ruota di quanto in più piega rispetto al pezzo sopra
                    c.joints[k].localRotation = Quaternion.Euler(c.ax[k] - parentX, 0f, c.az[k] - parentZ);
                    parentX = c.ax[k];
                    parentZ = c.az[k];
                }
            }
        }
    }
}
