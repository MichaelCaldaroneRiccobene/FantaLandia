using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>Gira piano su se stesso (la pedana della scena di prova delle macchine).</summary>
    public class Turntable : MonoBehaviour
    {
        public float degreesPerSecond = 12f;
        void Update() => transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
    }
}
