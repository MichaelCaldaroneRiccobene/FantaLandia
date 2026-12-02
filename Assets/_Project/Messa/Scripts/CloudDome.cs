using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// La sfera delle nuvole segue la camera (le nuvole sono "nel mondo": le calcola lo shader).
    /// L'impostazione "Nuvole": spente, leggere (meno copertura), piene.
    /// </summary>
    [ExecuteAlways]
    public class CloudDome : MonoBehaviour
    {
        MeshRenderer mr;
        MaterialPropertyBlock block;
        float baseCoverage = -1f;
        int applied = -1;

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.position = cam.transform.position;
            if (!Application.isPlaying) return;
            if (mr == null) mr = GetComponent<MeshRenderer>();
            if (mr == null) return;
            int c = FantaLandia.Horror.UI.GameSettings.Clouds;
            if (c == applied) return;
            applied = c;
            mr.enabled = c > 0;
            if (baseCoverage < 0f) baseCoverage = mr.sharedMaterial != null && mr.sharedMaterial.HasProperty("_Coverage") ? mr.sharedMaterial.GetFloat("_Coverage") : 0.4f;
            if (block == null) block = new MaterialPropertyBlock();
            mr.GetPropertyBlock(block);
            block.SetFloat("_Coverage", c == 1 ? baseCoverage * 0.7f : baseCoverage);
            mr.SetPropertyBlock(block);
        }
    }
}
