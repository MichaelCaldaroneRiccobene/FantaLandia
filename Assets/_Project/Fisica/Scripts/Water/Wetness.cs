using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Fisica
{
    /// <summary>
    /// Il personaggio si bagna: ogni pezzo del corpo (scarpe, pantaloni, maglia, testa...) che finisce sotto il pelo
    /// dell'acqua diventa più scuro e lucido, poi si asciuga piano piano. Guadando si bagnano solo le gambe.
    /// Usa i MaterialPropertyBlock: i materiali condivisi non vengono toccati.
    /// </summary>
    public class Wetness : MonoBehaviour
    {
        [Tooltip("Secondi per asciugarsi del tutto")]
        public float dryTime = 45f;
        [Tooltip("Quanto si scurisce il colore da bagnato (0 = niente, 1 = nero)")]
        [Range(0f, 1f)] public float darken = 0.42f;
        public float wetSmoothness = 0.82f;

        class Part
        {
            public Renderer r;
            public Color[] baseColor;
            public float[] baseSmooth;
            public float wet;
            public float shown = -1f;
        }

        readonly List<Part> parts = new List<Part>();
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int SmoothId = Shader.PropertyToID("_Smoothness");

        /// <summary>Quanto è bagnato in media (0..1).</summary>
        public float Average { get; private set; }

        void Start()
        {
            block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                var p = new Part { r = r, baseColor = new Color[mats.Length], baseSmooth = new float[mats.Length] };
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    p.baseColor[i] = m == null ? Color.white : m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : m.HasProperty(ColorId) ? m.GetColor(ColorId) : Color.white;
                    p.baseSmooth[i] = m != null && m.HasProperty(SmoothId) ? m.GetFloat(SmoothId) : 0.2f;
                }
                parts.Add(p);
            }
        }

        /// <summary>Bagna tutto (per esempio sotto la pioggia o un secchio d'acqua).</summary>
        public void SoakAll(float amount = 1f)
        {
            foreach (var p in parts) p.wet = Mathf.Max(p.wet, amount);
        }

        void Update()
        {
            float dry = Time.deltaTime / Mathf.Max(1f, dryTime);
            float sum = 0f;
            foreach (var p in parts)
            {
                if (p.r == null) continue;
                Bounds b = p.r.bounds;
                WaterBody w = WaterBody.At(b.center);
                if (w != null && b.center.y < w.HeightAt(b.center)) p.wet = 1f;
                else p.wet = Mathf.Max(0f, p.wet - dry);
                sum += p.wet;
                if (Mathf.Abs(p.wet - p.shown) < 0.01f) continue;
                p.shown = p.wet;
                for (int i = 0; i < p.baseColor.Length; i++)
                {
                    p.r.GetPropertyBlock(block, i);
                    Color c = p.baseColor[i];
                    Color wc = new Color(c.r * (1f - darken * p.wet), c.g * (1f - darken * p.wet), c.b * (1f - darken * p.wet), c.a);
                    block.SetColor(BaseColorId, wc);
                    block.SetColor(ColorId, wc);
                    block.SetFloat(SmoothId, Mathf.Lerp(p.baseSmooth[i], wetSmoothness, p.wet));
                    p.r.SetPropertyBlock(block, i);
                }
            }
            Average = parts.Count > 0 ? sum / parts.Count : 0f;
        }
    }
}
