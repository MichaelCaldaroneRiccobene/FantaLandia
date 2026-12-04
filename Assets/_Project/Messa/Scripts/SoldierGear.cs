using FantaLandia.Characters;
using FantaLandia.Characters.Body;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// L'arma di un militare tenuta con due mani (il fucile con la torcia, o la lancia del lanciafiamme col tubo che va
    /// alle bombole sulla schiena). Ogni fotogramma mette l'arma davanti al petto e ci porta le mani (IK): abbassata
    /// davanti a sé (Low), o imbracciata e puntata su un punto (Aim). L'arma ha il perno sull'impugnatura dietro e la
    /// canna verso +Z; "Impugnatura" e "Astina" sono i punti dove vanno le mani.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class SoldierGear : MonoBehaviour
    {
        public enum Mode { Low, Aim }

        public Transform weapon;
        public Transform rearGrip, foreGrip;
        public Transform muzzle;                 // la bocca della canna (o l'ugello)
        public Light flashlight;
        public bool flamer;
        [Tooltip("Dove esce il tubo dalle bombole (sulla schiena)")]
        public Transform tankOutlet;
        public LineRenderer hose;
        public Material beamMaterial;

        public Mode mode = Mode.Low;
        public Vector3 aimPoint;
        [Tooltip("Quanto trema la mira (0 = ferma)")]
        public float shake;

        public FlameJet Jet { get; private set; }

        ProceduralBodyAnimator anim;
        BodyRig rig;
        float aimW;
        Vector3 lastDir;

        void Start()
        {
            anim = GetComponentInChildren<ProceduralBodyAnimator>();
            rig = GetComponentInChildren<BodyRig>();
            if (flamer && muzzle != null) Jet = FireFx.MakeJet(muzzle);
            if (flashlight != null && beamMaterial != null) LightBeam.Make(flashlight.transform, 9f, 1.4f, beamMaterial, 0.05f);
            lastDir = transform.forward;
        }

        public void Aim(Vector3 point) { mode = Mode.Aim; aimPoint = point; }
        public void Lower() => mode = Mode.Low;

        void Update()
        {
            if (rig == null || weapon == null) return;
            Transform chest = rig.Joint(BodyPart.Chest);
            if (chest == null) return;
            Vector3 fwd = transform.forward, right = transform.right, up = Vector3.up;
            aimW = Mathf.MoveTowards(aimW, mode == Mode.Aim ? 1f : 0f, Time.deltaTime * 2.5f);
            float e = aimW * aimW * (3f - 2f * aimW);

            // imbracciato: il calcio contro la spalla destra, la canna verso il punto
            Vector3 shoulder = chest.position + right * 0.15f + up * 0.1f;
            Vector3 aimDir = (aimPoint - shoulder).normalized;
            if (shake > 0f)
                aimDir = Quaternion.Euler((Mathf.PerlinNoise(Time.time * 3f, 1f) - 0.5f) * shake, (Mathf.PerlinNoise(2f, Time.time * 3f) - 0.5f) * shake, 0f) * aimDir;
            Vector3 aimGrip = shoulder + aimDir * (flamer ? 0.32f : 0.36f) + Vector3.down * 0.06f;
            // abbassato: davanti alla pancia, la canna in giù e un po' di traverso
            Vector3 lowDir = (fwd * 1f + Vector3.down * 0.75f - right * 0.3f).normalized;
            if (flamer) lowDir = (fwd * 1f + Vector3.down * 0.35f - right * 0.1f).normalized;
            Vector3 lowGrip = chest.position + right * 0.13f + fwd * 0.22f - up * 0.2f;

            Vector3 dir = Vector3.Slerp(lowDir, aimDir, e);
            lastDir = Vector3.Slerp(lastDir, dir, 1f - Mathf.Exp(-14f * Time.deltaTime));
            Vector3 grip = Vector3.Lerp(lowGrip, aimGrip, e);
            weapon.SetPositionAndRotation(grip, Quaternion.LookRotation(lastDir, up));

            if (anim != null)
            {
                if (rearGrip != null) anim.SetExternalHandIK(1, rearGrip.position, right * 1f + Vector3.down * 0.9f - fwd * 0.3f, 1f);
                if (foreGrip != null) anim.SetExternalHandIK(-1, foreGrip.position, -right * 0.8f + Vector3.down * 1f, 1f);
            }
        }

        void LateUpdate()
        {
            if (hose == null || tankOutlet == null || weapon == null) return;
            // il tubo: dalle bombole sulla schiena giù lungo il fianco, fino al fondo della lancia
            Vector3 a = tankOutlet.position, b = weapon.position - weapon.forward * 0.25f;
            Vector3 mid = (a + b) * 0.5f + Vector3.down * 0.35f + transform.right * 0.12f;
            const int N = 10;
            hose.positionCount = N;
            for (int i = 0; i < N; i++)
            {
                float t = i / (N - 1f);
                hose.SetPosition(i, (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b);
            }
        }
    }

    /// <summary>
    /// Il fascio di luce visibile nella nebbia: un cono trasparente (additivo) che parte dalla lampada e sfuma. Le luci
    /// di Unity da sole nella nebbia non lasciano la striscia: questo la finge.
    /// </summary>
    public static class LightBeam
    {
        public static GameObject Make(Transform from, float length, float endRadius, Material mat, float startRadius = 0.06f, float alpha = 1f)
        {
            var go = new GameObject("Fascio di luce");
            go.transform.SetParent(from, false);
            go.AddComponent<MeshFilter>().sharedMesh = Cone(length, startRadius, endRadius, alpha);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>Un cono aperto lungo +Z, con l'alfa dei vertici che va da pieno (in cima) a zero (in fondo).</summary>
        static Mesh Cone(float length, float r0, float r1, float alpha)
        {
            const int Seg = 20, Rings = 6;
            var v = new Vector3[(Seg + 1) * (Rings + 1)];
            var c = new Color[v.Length];
            var tris = new System.Collections.Generic.List<int>();
            for (int j = 0; j <= Rings; j++)
            {
                float t = j / (float)Rings;
                float rad = Mathf.Lerp(r0, r1, t);
                float a = alpha * Mathf.Pow(1f - t, 1.6f) * Mathf.Clamp01(t * 8f + 0.3f);
                for (int i = 0; i <= Seg; i++)
                {
                    float ang = i / (float)Seg * Mathf.PI * 2f;
                    int k = j * (Seg + 1) + i;
                    v[k] = new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, t * length);
                    c[k] = new Color(1f, 1f, 1f, a);
                }
            }
            for (int j = 0; j < Rings; j++)
                for (int i = 0; i < Seg; i++)
                {
                    int a0 = j * (Seg + 1) + i, a1 = a0 + 1, b0 = a0 + Seg + 1, b1 = b0 + 1;
                    tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                    tris.AddRange(new[] { a0, a1, b0, a1, b1, b0 });   // anche dall'interno
                }
            var m = new Mesh { name = "Cono di luce" };
            m.vertices = v;
            m.colors = c;
            m.triangles = tris.ToArray();
            m.RecalculateBounds();
            return m;
        }
    }
}
