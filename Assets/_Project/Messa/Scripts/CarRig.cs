using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Le parti mobili della berlina: sterzo (ruote davanti e volante), ruote che girano con la velocità, le quattro
    /// portiere. Si regola dall'Inspector anche fuori dal Play (le ruote girano solo in Play), o da codice:
    /// <c>rig.sterzo = 0.5f; rig.ApriPortiera(0, 1f);</c>. Sinistra è il lato del guidatore (+Z della macchina).
    /// </summary>
    [ExecuteAlways]
    public class CarRig : MonoBehaviour
    {
        [Header("Sterzo")]
        [Tooltip("-1 tutto a sinistra, 1 tutto a destra")]
        [Range(-1f, 1f)] public float sterzo;
        [Tooltip("Gradi delle ruote davanti a sterzo tutto girato")]
        public float angoloRuote = 32f;
        [Tooltip("Giri del volante da dritto a sterzo tutto girato")]
        public float giriVolante = 1.25f;

        [Header("Ruote")]
        [Tooltip("Km/h: le ruote girano (solo in Play). Negativo = retromarcia")]
        public float velocita;

        [Header("Portiere (0 chiusa, 1 aperta)")]
        [Range(0f, 1f)] public float anterioreSinistra;
        [Range(0f, 1f)] public float anterioreDestra;
        [Range(0f, 1f)] public float posterioreSinistra;
        [Range(0f, 1f)] public float posterioreDestra;
        [Tooltip("Gradi di una portiera tutta aperta")]
        public float aperturaPortiere = 65f;

        [Header("Pezzi (li collega il generatore)")]
        public Transform volante;
        public Quaternion volanteRiposo = Quaternion.identity;
        public Transform[] sterzanti = new Transform[0];
        public Transform[] ruote = new Transform[0];
        public float raggioRuota = 0.3f;
        public Transform[] portiere = new Transform[0];
        public float[] latoPortiere = new float[0];

        float giro;

        /// <summary>Apre (1) o chiude (0) una portiera: 0 anteriore sinistra, 1 anteriore destra, 2 posteriore sinistra, 3 posteriore destra.</summary>
        public void ApriPortiera(int quale, float quanto)
        {
            quanto = Mathf.Clamp01(quanto);
            switch (quale)
            {
                case 0: anterioreSinistra = quanto; break;
                case 1: anterioreDestra = quanto; break;
                case 2: posterioreSinistra = quanto; break;
                case 3: posterioreDestra = quanto; break;
            }
        }

        public float Portiera(int quale) => quale switch { 0 => anterioreSinistra, 1 => anterioreDestra, 2 => posterioreSinistra, _ => posterioreDestra };

        void Update()
        {
            if (Application.isPlaying && raggioRuota > 0.01f)
                giro = Mathf.Repeat(giro + velocita / 3.6f / raggioRuota * Mathf.Rad2Deg * Time.deltaTime, 360f);
            Apply();
        }

        void OnValidate() => Apply();

        void Apply()
        {
            float s = Mathf.Clamp(sterzo, -1f, 1f);
            foreach (var t in sterzanti) if (t != null) t.localRotation = Quaternion.Euler(0f, s * angoloRuote, 0f);
            foreach (var t in ruote) if (t != null) t.localRotation = Quaternion.Euler(0f, 0f, -giro);
            if (volante != null) volante.localRotation = volanteRiposo * Quaternion.Euler(0f, 0f, -s * giriVolante * 360f);
            for (int i = 0; i < portiere.Length; i++)
            {
                if (portiere[i] == null) continue;
                float lato = i < latoPortiere.Length ? latoPortiere[i] : 1f;
                portiere[i].localRotation = Quaternion.Euler(0f, lato * Mathf.SmoothStep(0f, 1f, Portiera(i)) * aperturaPortiere, 0f);
            }
        }
    }
}
