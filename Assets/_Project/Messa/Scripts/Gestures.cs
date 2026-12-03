using FantaLandia.Characters.Body;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Gesti delle mani di un personaggio, sopra l'animazione procedurale: l'applauso (tutti insieme, comandato dalla
    /// regia con ApplaudFor) e il "vieni qui" della mamma (Beckon). Funziona anche da seduti.
    /// </summary>
    [RequireComponent(typeof(BodyRig))]
    public class Gestures : MonoBehaviour
    {
        /// <summary>Fino a quando applaudono tutti (tempo di gioco).</summary>
        public static float ClapUntil;
        public static void ApplaudFor(float seconds) => ClapUntil = Time.time + seconds;

        [Tooltip("Fuma: tiene la sigaretta nella mano destra e ogni tanto se la porta alla bocca (poi butta fuori il fumo)")]
        public bool smoker;
        float smokeW, puffW, nextPuff, puffUntil;
        bool puffing;

        ProceduralBodyAnimator anim;
        BodyRig rig;
        float beckonUntil, phase, clapRate, clapStartDelay, clapStopEarly;
        float clapW, beckonW; // quanto è "dentro" il gesto (le mani ci arrivano e se ne vanno piano)

        void Awake()
        {
            anim = GetComponent<ProceduralBodyAnimator>();
            rig = GetComponent<BodyRig>();
            phase = Random.value * 10f;
            clapRate = Random.Range(10f, 14f);      // ognuno batte le mani al suo ritmo
            clapStartDelay = Random.Range(0f, 0.5f);
            clapStopEarly = Random.Range(0f, 1.2f);
        }

        /// <summary>Il gesto "vieni qui": la mano destra si alza davanti e si richiude verso il petto, più volte.</summary>
        public void Beckon(float seconds = 1.6f) => beckonUntil = Time.time + seconds;

        /// <summary>Allunga la mano destra verso un punto per qualche secondo, strofinando piano (scompigliare i capelli, accarezzare il cane).</summary>
        public void Reach(Vector3 point, float seconds = 1.8f) { reachPoint = point; reachUntil = Time.time + seconds; }

        /// <summary>Bussa con il pugno su un punto (la porta) per qualche secondo: il braccio va avanti e indietro.</summary>
        public void Knock(Vector3 point, float seconds = 1.5f) { knockPoint = point; knockUntil = Time.time + seconds; }
        Vector3 knockPoint;
        float knockUntil, knockW;

        /// <summary>Punta il braccio destro (il revolver) verso un punto; null lo abbassa.</summary>
        public void AimAt(Vector3? point) => aimAt = point;

        /// <summary>La mano destra (per metterci in mano qualcosa, come il revolver).</summary>
        public Transform RightHand => rig != null ? rig.Joint(BodyPart.HandR) : null;

        Vector3 reachPoint;
        float reachUntil, reachW, aimW;
        Vector3? aimAt;
        Vector3 lastAim;

        void Update()
        {
            if (anim == null || rig == null) return;
            Transform chest = rig.Joint(BodyPart.Chest);
            if (chest == null) return;
            Vector3 fwd = transform.forward, right = transform.right, up = Vector3.up;
            Vector3 c = chest.position + fwd * 0.28f + up * 0.02f;
            float t = Time.time;

            // il braccio teso col revolver: vince su tutto
            aimW = Mathf.MoveTowards(aimW, aimAt.HasValue ? 1f : 0f, Time.deltaTime * 4f);
            if (aimAt.HasValue) lastAim = aimAt.Value;
            if (aimW > 0.001f)
            {
                float aw = aimW * aimW * (3f - 2f * aimW);
                Vector3 shoulder = chest.position + right * 0.17f + up * 0.12f;
                Vector3 dir = (lastAim - shoulder).normalized;
                Vector3 wrist = shoulder + dir * 0.55f;
                Quaternion palm = Quaternion.LookRotation(dir, up) * Quaternion.Euler(0f, 0f, -90f);
                anim.SetExternalHandIK(1, wrist, right + Vector3.down * 0.6f, aw, palm);
                return;
            }
            knockW = Mathf.MoveTowards(knockW, t < knockUntil ? 1f : 0f, Time.deltaTime * 5f);
            if (knockW > 0.001f)
            {
                float kw = knockW * knockW * (3f - 2f * knockW);
                float hit = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 9f)), 3f);            // colpi secchi
                Vector3 dirToDoor = (knockPoint - chest.position).normalized;
                Vector3 wrist = Vector3.Lerp(knockPoint - dirToDoor * 0.22f, knockPoint - dirToDoor * 0.04f, hit);
                anim.SetExternalHandIK(1, wrist, right + Vector3.down * 0.6f, kw);
                return;
            }
            reachW = Mathf.MoveTowards(reachW, t < reachUntil ? 1f : 0f, Time.deltaTime * 3f);
            if (reachW > 0.001f)
            {
                float rw = reachW * reachW * (3f - 2f * reachW);
                Vector3 rub = right * (Mathf.Sin(t * 9f) * 0.05f) + fwd * (Mathf.Cos(t * 9f) * 0.03f);
                anim.SetExternalHandIK(1, reachPoint + up * 0.06f + rub, right + Vector3.down * 0.5f, rw);
                return;
            }

            bool clapping = t < ClapUntil - clapStopEarly && t > ClapUntil - 4.5f + clapStartDelay;
            clapW = Mathf.MoveTowards(clapW, clapping ? 1f : 0f, Time.deltaTime * 3.5f);
            beckonW = Mathf.MoveTowards(beckonW, t < beckonUntil ? 1f : 0f, Time.deltaTime * 3f);
            if (clapW > 0.001f)
            {
                float cw = clapW * clapW * (3f - 2f * clapW);
                phase += Time.deltaTime * clapRate;
                // le mani si aprono e si richiudono; chiuse restano a 9 cm (lo spessore di due mani: si toccano, non si compenetrano)
                float open = 0.045f + 0.07f * Mathf.Abs(Mathf.Sin(phase));
                Vector3 fingers = (fwd + up * 0.7f).normalized;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 wrist = c + fwd * 0.12f + up * 0.06f + right * (side * open);
                    Vector3 pole = right * side * 1.2f + fwd * 0.2f + Vector3.down * 0.35f; // gomiti in fuori, non dentro il busto
                    // palmo in giù, poi girato attorno alle dita di 90° verso l'altra mano
                    Quaternion palm = Quaternion.AngleAxis(-side * 90f, fingers) * ProceduralBodyAnimator.PalmDown(side, fingers);
                    anim.SetExternalHandIK(side, wrist, pole, cw, palm);
                }
                return;
            }

            if (smoker)
            {
                // la mano con la sigaretta davanti alla pancia; ogni 7-11 s alla bocca per un tiro, poi il fumo
                if (nextPuff == 0f) nextPuff = t + Random.Range(1f, 6f);
                if (t > nextPuff) { nextPuff = t + Random.Range(7f, 11f); puffUntil = t + 2.2f; puffing = true; }
                Transform head = rig.Joint(BodyPart.Head);
                Vector3 mouth = (head != null ? head.position : chest.position + up * 0.35f) + fwd * 0.13f - up * 0.07f + right * 0.02f;
                if (puffing && t > puffUntil)
                {
                    puffing = false;
                    MessaFx.Dust(mouth + fwd * 0.05f, new Color(0.85f, 0.86f, 0.88f, 0.3f), 5, 0.22f, 0.07f, 1.8f); // butta fuori il fumo
                }
                smokeW = Mathf.MoveTowards(smokeW, 1f, Time.deltaTime);
                puffW = Mathf.MoveTowards(puffW, t < puffUntil - 0.5f ? 1f : 0f, Time.deltaTime * 1.8f);
                float pw = puffW * puffW * (3f - 2f * puffW);
                Vector3 rest = chest.position + fwd * 0.24f + right * 0.16f - up * 0.3f;
                Vector3 wrist = Vector3.Lerp(rest, mouth, pw);
                Vector3 pole = right * 1f + Vector3.down * 0.7f - fwd * 0.2f;
                anim.SetExternalHandIK(1, wrist, pole, smokeW);
                return;
            }

            if (beckonW > 0.001f)
            {
                float bw = beckonW * beckonW * (3f - 2f * beckonW);
                phase += Time.deltaTime * 7f;
                float k = 0.5f + 0.5f * Mathf.Sin(phase);                     // avanti… e verso di sé
                Vector3 wrist = chest.position + up * 0.12f + right * 0.2f + fwd * Mathf.Lerp(0.22f, 0.5f, k);
                Vector3 pole = right - fwd * 0.2f + Vector3.down * 0.5f;
                Quaternion palm = Quaternion.LookRotation(up, -fwd) * Quaternion.Euler(-60f * k, 0f, 0f); // palmo verso l'alto, dita che chiamano
                anim.SetExternalHandIK(1, wrist, pole, bw, palm);
            }
        }
    }
}
