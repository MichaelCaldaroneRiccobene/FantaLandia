using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>La sfera delle nuvole segue la camera (le nuvole sono "nel mondo": le calcola lo shader).</summary>
    [ExecuteAlways]
    public class CloudDome : MonoBehaviour
    {
        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.position = cam.transform.position;
        }
    }
}
