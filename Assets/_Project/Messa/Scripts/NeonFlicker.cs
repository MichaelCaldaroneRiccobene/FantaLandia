using FantaLandia.Horror.Audio;
using FantaLandia.Horror.UI;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Un neon (o un lampione) che fa i capricci: ogni tanto si spegne e si riaccende a scatti, con un ronzio; in mezzo
    /// trema appena. Spegne anche i tubi (i renderer luminosi) insieme alla luce.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class NeonFlicker : MonoBehaviour
    {
        public Renderer[] tubes = new Renderer[0];
        public Vector2 pause = new Vector2(2f, 7f);   // ogni quanto fa i capricci
        [Range(0f, 1f)] public float jitter = 0.06f;

        Light l;
        AudioSource buzz;
        float baseIntensity, next, until;
        int blinks;
        float blinkAt;
        bool on = true;

        void Awake()
        {
            l = GetComponent<Light>();
            baseIntensity = l.intensity;
            next = Time.time + Random.Range(pause.x, pause.y);
        }

        void Start()
        {
            // il ronzio (solo se c'è il file "ronzio neon"): si sente da vicino, e si spegne con la luce
            var clip = StationSounds.NeonBuzz();
            if (clip == null) return;
            buzz = HorrorAudio.CreateLoop(transform, clip, 0.25f * GameSettings.Effects, true, 6f);
            buzz.minDistance = 0.8f;
            buzz.time = Random.Range(0f, clip.length);
            buzz.Play();
        }

        void Update()
        {
            if (Time.time > next && blinks == 0)
            {
                blinks = Random.Range(2, 6);
                blinkAt = Time.time;
                next = Time.time + Random.Range(pause.x, pause.y);
            }
            if (blinks > 0 && Time.time >= blinkAt)
            {
                on = !on;
                if (on) blinks--;
                blinkAt = Time.time + (on ? Random.Range(0.03f, 0.12f) : Random.Range(0.04f, 0.25f));
                foreach (var r in tubes) if (r != null) r.enabled = on;
                if (buzz != null) buzz.volume = (on ? 0.25f : 0.03f) * GameSettings.Effects;
            }
            float n = (Mathf.PerlinNoise(Time.time * 23f, 0.3f) - 0.5f) * 2f * jitter;
            l.intensity = on ? baseIntensity * (1f + n) : baseIntensity * 0.04f;
        }
    }
}
