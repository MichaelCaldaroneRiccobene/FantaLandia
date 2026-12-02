using FantaLandia.EditorTools;
using UnityEditor;
using UnityEngine;

namespace FantaLandia.Messa.EditorTools
{
    /// <summary>
    /// Le nuvole volumetriche: la texture 3D di rumore (si ripete senza giunture) e il materiale dello shader
    /// FantaLandia/VolumetricClouds, su una sfera grande attorno alla camera (CloudDome).
    /// </summary>
    public static class MessaSky
    {
        const string Folder = "Assets/_Project/Messa/Generated";

        static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 1274126177 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static int Wrap(int a, int n) => ((a % n) + n) % n;

        /// <summary>Distanza dal punto "cellulare" più vicino (Worley), ripetibile: 'cells' celle per lato.</summary>
        static float Worley(float u, float v, float w, int cells, int seed)
        {
            float px = u * cells, py = v * cells, pz = w * cells;
            int cx = Mathf.FloorToInt(px), cy = Mathf.FloorToInt(py), cz = Mathf.FloorToInt(pz);
            float best = 9f;
            for (int dz = -1; dz <= 1; dz++)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy, nz = cz + dz;
                        int wx = Wrap(nx, cells), wy = Wrap(ny, cells), wz = Wrap(nz, cells);
                        float fx = nx + Hash(wx, wy, wz, seed), fy = ny + Hash(wx, wy, wz, seed + 1), fz = nz + Hash(wx, wy, wz, seed + 2);
                        float d = (px - fx) * (px - fx) + (py - fy) * (py - fy) + (pz - fz) * (pz - fz);
                        if (d < best) best = d;
                    }
            return Mathf.Min(1f, Mathf.Sqrt(best));
        }

        static float Value(float u, float v, float w, int cells, int seed)
        {
            float px = u * cells, py = v * cells, pz = w * cells;
            int x0 = Mathf.FloorToInt(px), y0 = Mathf.FloorToInt(py), z0 = Mathf.FloorToInt(pz);
            float fx = px - x0, fy = py - y0, fz = pz - z0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float C(int x, int y, int z) => Hash(Wrap(x, cells), Wrap(y, cells), Wrap(z, cells), seed);
            float a = Mathf.Lerp(Mathf.Lerp(C(x0, y0, z0), C(x0 + 1, y0, z0), fx), Mathf.Lerp(C(x0, y0 + 1, z0), C(x0 + 1, y0 + 1, z0), fx), fy);
            float b = Mathf.Lerp(Mathf.Lerp(C(x0, y0, z0 + 1), C(x0 + 1, y0, z0 + 1), fx), Mathf.Lerp(C(x0, y0 + 1, z0 + 1), C(x0 + 1, y0 + 1, z0 + 1), fx), fy);
            return Mathf.Lerp(a, b, fz);
        }

        /// <summary>
        /// Texture 3D 64³: r = la forma (rumore morbido + celle gonfie, a cavolfiore), g = il dettaglio (celle piccole).
        /// </summary>
        public static Texture3D CloudNoise(int n = 64)
        {
            EditorAssetUtil.EnsureFolder(Folder);
            string path = Folder + "/Rumore nuvole 3D v2.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture3D>(path);
            if (existing != null && existing.width == n) return existing;
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var tex = new Texture3D(n, n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "Rumore nuvole 3D" };
            var cols = new Color32[n * n * n];
            for (int z = 0; z < n; z++)
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = x / (float)n, v = y / (float)n, w = z / (float)n;
                        float cells = (1f - Worley(u, v, w, 3, 11)) * 0.6f + (1f - Worley(u, v, w, 6, 23)) * 0.28f + (1f - Worley(u, v, w, 12, 37)) * 0.12f;
                        float soft = Value(u, v, w, 4, 5) * 0.6f + Value(u, v, w, 8, 7) * 0.3f + Value(u, v, w, 16, 9) * 0.1f;
                        // riportata su tutto 0..1 (prima stava quasi tutta tra 0,3 e 0,7: con poca copertura non usciva nessuna nuvola)
                        float shape = Mathf.Clamp01((soft * 0.55f + cells * 0.75f - 0.25f) * 1.25f);
                        shape = Mathf.Clamp01((shape - 0.3f) / 0.45f);
                        float detail = (1f - Worley(u, v, w, 8, 51)) * 0.55f + (1f - Worley(u, v, w, 16, 63)) * 0.3f + (1f - Worley(u, v, w, 32, 77)) * 0.15f;
                        cols[(z * n + y) * n + x] = new Color32((byte)(shape * 255f), (byte)(Mathf.Clamp01(detail) * 255f), 0, 255);
                    }
            tex.SetPixels32(cols);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        /// <summary>La sfera delle nuvole (raggio 7 km, sotto la distanza massima della camera), che segue la camera.</summary>
        public static GameObject Clouds(Transform parent)
        {
            Shader sh = Shader.Find("FantaLandia/VolumetricClouds");
            string matPath = Folder + "/Nuvole volumetriche.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else if (sh != null) mat.shader = sh;
            mat.SetTexture("_Noise", CloudNoise());
            // poche nuvole chiare e gonfie (i valori si rimettono a ogni generazione)
            mat.SetFloat("_Bottom", 1500f);
            mat.SetFloat("_Top", 2700f);
            mat.SetFloat("_Scale", 9000f);
            mat.SetFloat("_DetailScale", 1700f);
            mat.SetFloat("_Coverage", 0.42f);
            mat.SetFloat("_Density", 0.006f);
            mat.SetVector("_Wind", new Vector4(14f, 0f, 6f, 0f));
            mat.SetColor("_SkyColor", new Color(0.6f, 0.7f, 0.88f));
            mat.SetFloat("_MaxDistance", 45000f);
            EditorUtility.SetDirty(mat);

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Nuvole volumetriche";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 14000f;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<CloudDome>();
            return go;
        }
    }
}
