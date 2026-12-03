using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// La sfera delle nuvole segue la camera (le nuvole sono "nel mondo": le calcola lo shader).
    /// L'impostazione "Nuvole": spente, leggere (meno copertura), piene.
    /// La regia può far arrivare il temporale con <see cref="Storm"/> (0 sereno, 1 coperto): le nuvole diventano più
    /// fitte, più spesse e grigie.
    /// </summary>
    [ExecuteAlways]
    public class CloudDome : MonoBehaviour
    {
        /// <summary>Quanto è coperto il cielo dal temporale (0 sereno, 1 nuvoloni grigi ovunque).</summary>
        public static float Storm;

        MeshRenderer mr;
        MaterialPropertyBlock block;
        float baseCoverage = -1f, baseDensity, appliedStorm = -1f;
        Color baseSky;
        int applied = -1;

        void OnDisable() { if (Application.isPlaying) Storm = 0f; }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.position = cam.transform.position;
            if (!Application.isPlaying) return;
            if (mr == null) mr = GetComponent<MeshRenderer>();
            if (mr == null) return;
            int c = FantaLandia.Horror.UI.GameSettings.Clouds;
            if (c == applied && Mathf.Abs(Storm - appliedStorm) < 0.002f) return;
            applied = c;
            appliedStorm = Storm;
            mr.enabled = c > 0;
            if (baseCoverage < 0f)
            {
                Material m = mr.sharedMaterial;
                baseCoverage = m != null && m.HasProperty("_Coverage") ? m.GetFloat("_Coverage") : 0.4f;
                baseDensity = m != null && m.HasProperty("_Density") ? m.GetFloat("_Density") : 0.006f;
                baseSky = m != null && m.HasProperty("_SkyColor") ? m.GetColor("_SkyColor") : new Color(0.55f, 0.67f, 0.88f);
            }
            if (block == null) block = new MaterialPropertyBlock();
            mr.GetPropertyBlock(block);
            float cov = c == 1 ? baseCoverage * 0.7f : baseCoverage;
            float s = Mathf.Clamp01(Storm);
            block.SetFloat("_Coverage", Mathf.Lerp(cov, 0.92f, s));
            block.SetFloat("_Density", baseDensity * (1f + 2.5f * s));
            block.SetColor("_SkyColor", Color.Lerp(baseSky, new Color(0.3f, 0.32f, 0.36f), s));
            mr.SetPropertyBlock(block);
        }
    }
}
