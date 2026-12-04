using FantaLandia.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Sangue, sporco e vetri sporchi per le scene della messa (capitoli 2 e 3): texture generate dal codice e salvate
    /// in Messa/Generated, materiali URP opachi (niente riflessi a specchio).
    /// </summary>
    public static class MessaGrime
    {
        const string Folder = "Assets/_Project/Messa/Generated";

        static Texture2D SaveTex(Texture2D tex, string name)
        {
            EditorAssetUtil.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.asset";
            tex.Apply(true);
            var old = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (old != null) { EditorUtility.CopySerialized(tex, old); return old; }
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static Material SaveMat(string name, Shader sh)
        {
            EditorAssetUtil.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            return m;
        }

        // ------------------------------------------------------------------ sangue

        /// <summary>
        /// Il sangue: quattro schizzi diversi in una texture 2x2 (per BloodFx). Ognuno ha una macchia centrale dal bordo
        /// irregolare, raggi che partono in fuori, goccioline sparse (allungate nella direzione dello schizzo), il centro
        /// più scuro e rappreso. Rosso scuro quasi bruno, opaco: bagnato ma non uno specchio.
        /// </summary>
        public static Material Blood()
        {
            const int S = 512, C = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Sangue (schizzi)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int cell = 0; cell < 4; cell++)
            {
                var rng = new System.Random(900 + cell * 31);
                float baseR = 0.14f + (float)rng.NextDouble() * 0.06f;
                var ph = new float[5];
                for (int k = 0; k < ph.Length; k++) ph[k] = (float)rng.NextDouble() * 6.28f;
                // le gocce: (x, y, raggio, allungamento lungo il raggio)
                var drops = new System.Collections.Generic.List<Vector4>();
                int spikes = 5 + rng.Next(5);
                for (int i = 0; i < spikes; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, len = 0.2f + (float)rng.NextDouble() * 0.22f;
                    for (float t = 0.6f; t < 1f; t += 0.06f)
                        drops.Add(new Vector4(0.5f + Mathf.Cos(a) * len * t * 1.2f, 0.5f + Mathf.Sin(a) * len * t * 1.2f, 0.022f * (1.1f - t), a));
                }
                int n = 30 + rng.Next(30);
                for (int i = 0; i < n; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 0.2f + (float)rng.NextDouble() * 0.27f;
                    drops.Add(new Vector4(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r, 0.004f + (float)rng.NextDouble() * 0.018f, a));
                }
                int ox = (cell % 2) * C, oy = (cell / 2) * C;
                for (int y = 0; y < C; y++)
                    for (int x = 0; x < C; x++)
                    {
                        float u = (x + 0.5f) / C, v = (y + 0.5f) / C;
                        float dx = u - 0.5f, dy = v - 0.5f, ang = Mathf.Atan2(dy, dx), dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float wob = 0f;
                        for (int k = 0; k < ph.Length; k++) wob += Mathf.Sin(ang * (k + 2) + ph[k]) / (k + 2);
                        float edge = baseR * (1f + 0.45f * wob) * (0.9f + 0.2f * Mathf.PerlinNoise(u * 18f + cell, v * 18f));
                        float a2 = dist < edge ? 1f : 0f;
                        float coverInner = Mathf.Clamp01(1f - dist / Mathf.Max(0.001f, edge));
                        foreach (var dr in drops)
                        {
                            // goccia ellittica, allungata nella direzione in cui è volata
                            float cx = u - dr.x, cy = v - dr.y;
                            float ca = Mathf.Cos(dr.w), sa = Mathf.Sin(dr.w);
                            float along = cx * ca + cy * sa, across = -cx * sa + cy * ca;
                            if ((along * along) / (dr.z * dr.z * 3.2f) + (across * across) / (dr.z * dr.z) < 1f) { a2 = 1f; break; }
                        }
                        if (x < 2 || y < 2 || x > C - 3 || y > C - 3) a2 = 0f;
                        float mott = Mathf.PerlinNoise(u * 30f + cell * 3f, v * 30f) * 0.35f;
                        // il centro rappreso (più scuro e bruno), il bordo un filo più rosso, chiazze
                        Color c = Color.Lerp(new Color(0.32f, 0.025f, 0.02f), new Color(0.14f, 0.012f, 0.01f), Mathf.Clamp01(coverInner * 1.3f + mott - 0.2f));
                        px[(oy + y) * S + ox + x] = new Color(c.r, c.g, c.b, a2);
                    }
            }
            tex.SetPixels(px);
            tex = SaveTex(tex, "Sangue (schizzi)");
            var m = SaveMat("Sangue (schizzi)", Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Smoothness", 0.22f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ sporco

        /// <summary>
        /// Una macchia di sporco trasparente (per terra o sui muri): bordo sfumato e irregolare. 'streaks' = colature
        /// verticali (sporco sui muri che scende con la pioggia).
        /// </summary>
        public static Material Grime(string name, Color color, int seed, bool streaks)
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            float sx = seed * 0.37f, sy = seed * 0.71f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S;
                    float a;
                    if (streaks)
                    {
                        float col = Mathf.PerlinNoise(u * 14f + sx, 0.5f);
                        float fall = Mathf.Lerp(1f, 0.1f, 1f - v) * Mathf.Clamp01(col * 1.6f - 0.4f);
                        a = fall * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f) * (0.6f + 0.4f * Mathf.PerlinNoise(u * 40f, v * 4f + sy));
                    }
                    else
                    {
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                        float n = Mathf.PerlinNoise(u * 5f + sx, v * 5f + sy) * 0.7f + Mathf.PerlinNoise(u * 17f + sy, v * 17f + sx) * 0.3f;
                        a = Mathf.Clamp01((1f - d) * 1.6f + (n - 0.55f) * 1.4f) * Mathf.Clamp01((1f - d) * 2.5f);
                        a *= a;
                    }
                    // il bordo del quadrato sempre trasparente: niente riquadro visibile intorno alla macchia
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / 0.2f));
                    px[y * S + x] = new Color(color.r, color.g, color.b, Mathf.Clamp01(a) * color.a);
                }
            tex.SetPixels(px);
            tex = SaveTex(tex, "Sporco " + name);
            var m = SaveMat("Sporco " + name, Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent - 10;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Una macchia di sporco appoggiata a una superficie: un quad (senza collider) a 'center', che guarda 'normal'.</summary>
        public static GameObject Decal(Transform parent, string name, Vector3 center, Vector3 normal, Vector2 size, float spin, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = center + normal.normalized * 0.006f;
            Vector3 up = Mathf.Abs(Vector3.Dot(normal.normalized, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
            go.transform.rotation = Quaternion.LookRotation(-normal, up) * Quaternion.Euler(0f, 0f, spin);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ pavimento e vetri

        /// <summary>
        /// Il pavimento a piastrelle (8 x 8 piastrelle per texture, che copre 'tileMeters' metri): ogni piastrella ha la sua
        /// tinta, lo sporco va a chiazze larghe che attraversano le piastrelle, le fughe sono scure e sporche.
        /// Così la ripetizione non si vede.
        /// </summary>
        public static Texture2D FloorTiles(string name, int seed)
        {
            const int S = 512, N = 8, Tile = S / N;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(seed);
            var tint = new float[N * N];
            for (int i = 0; i < tint.Length; i++) tint[i] = 0.86f + (float)rng.NextDouble() * 0.16f;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int tx = x / Tile, ty = y / Tile, lx = x % Tile, ly = y % Tile;
                    float u = x / (float)S, v = y / (float)S;
                    float k = tint[ty * N + tx];
                    // lo sporco a chiazze (si ripete sulla texture, che però è grande 8 piastrelle)
                    float dirt = Mathf.PerlinNoise(u * 4f + seed, v * 4f) * 0.6f + Mathf.PerlinNoise(u * 13f, v * 13f + seed) * 0.4f;
                    k *= 1f - Mathf.Clamp01(dirt - 0.45f) * 0.6f;
                    k *= 0.97f + 0.06f * (float)rng.NextDouble();                   // grana
                    bool grout = lx < 2 || ly < 2;
                    if (grout) k *= 0.45f;
                    px[y * S + x] = new Color(k, k, k * 0.97f, 1f);
                }
            tex.SetPixels(px);
            return SaveTex(tex, name);
        }

        /// <summary>I vetri sporchi: grigi, un po' opachi, con aloni e colature (la texture nell'alfa).</summary>
        public static Material DirtyGlass(string name)
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S;
                    float smear = Mathf.PerlinNoise(u * 3f, v * 3f) * 0.6f + Mathf.PerlinNoise(u * 9f + 4f, v * 9f) * 0.4f;
                    float streak = Mathf.PerlinNoise(u * 30f, v * 1.5f) * (1f - v) * 0.5f;   // colature in basso
                    float a = Mathf.Clamp01(0.28f + smear * 0.35f + streak);
                    px[y * S + x] = new Color(0.52f + smear * 0.08f, 0.5f + smear * 0.06f, 0.44f, a);
                }
            tex.SetPixels(px);
            tex = SaveTex(tex, name);
            var m = SaveMat(name, Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetTextureScale("_BaseMap", new Vector2(0.6f, 0.6f));
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.85f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_Smoothness", 0.35f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
