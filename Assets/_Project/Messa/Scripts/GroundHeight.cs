using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// L'altezza del terreno della valle (la usano il generatore della scena e, in gioco, l'erba, il grano e gli
    /// insetti). Piatto (0) attorno alla chiesa e al posteggio e lungo la strada; da lì in fuori colline dolci di
    /// qualche metro; lungo i due lati della strada un fosso (non davanti all'accesso al posteggio).
    /// Oltre il quadrato del terreno ondulato (±2600 m) di nuovo piatto: lì ci sono lastre semplici fin sotto le montagne.
    /// </summary>
    public static class GroundHeight
    {
        public const float Extent = 2600f;
        // il rettangolo piatto della chiesa, del posteggio e dell'oratorio
        public const float FlatX0 = 14f, FlatX1 = 150f, FlatZ0 = -90f, FlatZ1 = 120f;

        static float Smooth(float t) => t <= 0f ? 0f : t >= 1f ? 1f : t * t * (3f - 2f * t);

        public static bool InFlatRect(float x, float z) => x > FlatX0 && x < FlatX1 && z > FlatZ0 && z < FlatZ1;

        public static float At(float x, float z)
        {
            float ax = Mathf.Abs(x);
            float edge = Mathf.Min(Extent - ax, Extent - Mathf.Abs(z));
            if (edge <= 0f) return 0f;
            float dx = Mathf.Max(0f, Mathf.Max(FlatX0 - x, x - FlatX1)), dz = Mathf.Max(0f, Mathf.Max(FlatZ0 - z, z - FlatZ1));
            float rectMask = Smooth(Mathf.Sqrt(dx * dx + dz * dz) / 90f);
            float roadMask = Smooth((ax - 14f) / 50f);
            float edgeMask = Smooth(edge / 300f);
            float hills = (Mathf.PerlinNoise(x * 0.0035f + 11.3f, z * 0.0035f + 3.7f) - 0.42f) * 10f
                        + (Mathf.PerlinNoise(x * 0.011f + 5.1f, z * 0.011f + 9.4f) - 0.5f) * 3f;
            float h = hills * rectMask * roadMask * edgeMask;
            // il fosso lungo la strada (da 5,5 a 8,5 m dal centro, profondo 45 cm), interrotto davanti all'accesso al posteggio
            if (ax > 5.5f && ax < 8.5f)
            {
                float keep = x > 0f ? Smooth((Mathf.Abs(z - 54f) - 8f) / 4f) : 1f;
                h -= Mathf.Sin((ax - 5.5f) / 3f * Mathf.PI) * 0.45f * keep;
            }
            return h;
        }
    }
}
