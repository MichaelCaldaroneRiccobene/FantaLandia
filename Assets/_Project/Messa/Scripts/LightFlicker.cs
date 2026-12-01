using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>Una luce di candela che tremola (intensità che oscilla un po', a scatti morbidi).</summary>
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        public float amount = 0.18f;
        public float speed = 7f;
        Light l;
        float baseIntensity, seed;

        void Awake()
        {
            l = GetComponent<Light>();
            baseIntensity = l.intensity;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * speed) * 0.7f + Mathf.PerlinNoise(seed + 7f, Time.time * speed * 2.7f) * 0.3f;
            l.intensity = baseIntensity * (1f + (n - 0.5f) * 2f * amount);
        }
    }
}
