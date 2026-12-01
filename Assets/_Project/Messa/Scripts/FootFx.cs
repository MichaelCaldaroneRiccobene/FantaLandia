using FantaLandia.Horror.Audio;
using FantaLandia.Horror.World;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// I piedi che alzano le cose: a ogni passo (quando il piede si stacca) nell'erba volano su dei frammenti verdi,
    /// sulla ghiaia un filo di polvere e qualche sassolino, sul marciapiede e sul sagrato appena un po' di polvere.
    /// Si mette su chi cammina (il figliolo); i passi si contano dalla strada fatta.
    /// </summary>
    public class FootFx : MonoBehaviour
    {
        [Tooltip("Lunghezza di un passo (m)")]
        public float stride = 0.62f;
        public float footSpread = 0.11f;

        Vector3 last;
        float walked;
        int side = 1;

        void Start() => last = transform.position;

        void Update()
        {
            Vector3 p = transform.position;
            Vector3 d = p - last;
            last = p;
            if (Mathf.Abs(d.y) > 0.15f || Time.deltaTime <= 0f) return;   // salti, teletrasporti, scale
            d.y = 0f;
            float step = d.magnitude;
            if (step > 1.5f) return;                                         // teletrasporto
            walked += step;
            if (walked < stride) return;
            walked = 0f;
            side = -side;
            float speed = step / Time.deltaTime;
            Vector3 dir = step > 1e-4f ? d / step : transform.forward;
            Vector3 foot = p + Vector3.Cross(Vector3.up, dir) * (side * footSpread);
            if (!Physics.Raycast(foot + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return;
            var surf = hit.collider.GetComponentInParent<FootstepSurface>();
            if (surf == null) return;
            float k = Mathf.Clamp(speed / 1.6f, 0.6f, 1.8f);                // correndo se ne alzano di più
            Vector3 kick = dir * 0.35f * k;                                    // il piede spinge in avanti
            switch (surf.surface)
            {
                case Surface.Grass:
                    MessaFx.Bits(hit.point, new Color(0.3f, 0.48f, 0.18f), new Color(0.52f, 0.66f, 0.28f), Mathf.RoundToInt(5 * k), 1.1f * k, 0.45f, 0.03f, 0.9f, kick);
                    if (Random.value < 0.25f) MessaFx.Bits(hit.point, new Color(0.42f, 0.32f, 0.2f), new Color(0.5f, 0.4f, 0.26f), 1, 0.8f, 0.3f, 0.025f, 0.8f, kick); // un granello di terra
                    break;
                case Surface.Gravel:
                    MessaFx.Dust(hit.point, new Color(0.7f, 0.66f, 0.6f, 0.35f), Mathf.RoundToInt(2 * k), 0.35f, 0.22f, 1.2f);
                    MessaFx.Bits(hit.point, new Color(0.45f, 0.43f, 0.4f), new Color(0.65f, 0.62f, 0.58f), Mathf.RoundToInt(2 * k), 0.7f * k, 0.35f, 0.025f, 0.8f, kick);
                    break;
                case Surface.Concrete:
                    if (Random.value < 0.35f) MessaFx.Dust(hit.point, new Color(0.75f, 0.72f, 0.66f, 0.18f), 1, 0.2f, 0.18f, 1f);
                    break;
            }
        }
    }
}
