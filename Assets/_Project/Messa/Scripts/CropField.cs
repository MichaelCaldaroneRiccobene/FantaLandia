using System.Collections.Generic;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Un campo coltivato generato all'avvio: tanti ciuffi (due rettangoli incrociati) sparsi in uno o più
    /// rettangoli piatti, divisi a blocchi. Il grano (giallo oro, alto, con la spiga più chiara in cima) o l'erba alta
    /// dei campi verdi. L'ondeggiamento al vento lo fa lo shader FantaLandia/WindVegetation (colore dei vertici:
    /// alfa 0 alla base, 255 in cima = quanto si piega).
    /// </summary>
    public class CropField : MonoBehaviour
    {
        public Material material;
        [Tooltip("I rettangoli del campo: x = x0, y = z0, z = x1, w = z1")]
        public Vector4[] rects;
        public float groundY = 0.04f;
        [Tooltip("Ciuffi per metro quadro")]
        public float density = 1.5f;
        public float chunkSize = 18f;
        public Vector2 heightRange = new Vector2(0.75f, 1.0f);
        public float tuftWidth = 0.32f;
        public Color32 bottomColor = new Color32(150, 120, 50, 255);
        public Color32[] topColors = { new Color32(222, 186, 92, 255), new Color32(234, 200, 110, 255), new Color32(206, 170, 80, 255) };
        public int seed = 7;

        void Start()
        {
            if (material == null || rects == null) return;
            var rng = new System.Random(seed);
            foreach (var r in rects)
                for (float cx = r.x; cx < r.z; cx += chunkSize)
                    for (float cz = r.y; cz < r.w; cz += chunkSize)
                        BuildChunk(rng, cx, cz, Mathf.Min(cx + chunkSize, r.z), Mathf.Min(cz + chunkSize, r.w));
        }

        void BuildChunk(System.Random rng, float x0, float z0, float x1, float z1)
        {
            int count = Mathf.RoundToInt((x1 - x0) * (z1 - z0) * density);
            if (count <= 0) return;
            var verts = new List<Vector3>(count * 8);
            var cols = new List<Color32>(count * 8);
            var norms = new List<Vector3>(count * 8);
            var tris = new List<int>(count * 12);
            Vector3 origin = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            for (int i = 0; i < count; i++)
            {
                float px = x0 + (float)rng.NextDouble() * (x1 - x0), pz = z0 + (float)rng.NextDouble() * (z1 - z0);
                Vector3 p = new Vector3(px, GroundHeight.At(px, pz) + groundY, pz) - origin;   // sulle colline
                float h = Mathf.Lerp(heightRange.x, heightRange.y, (float)rng.NextDouble());
                float yaw = (float)rng.NextDouble() * Mathf.PI;
                Color32 top = topColors[rng.Next(topColors.Length)];
                Color32 bottom = new Color32(bottomColor.r, bottomColor.g, bottomColor.b, 0);
                for (int q = 0; q < 2; q++)
                {
                    float a = yaw + q * Mathf.PI * 0.5f;
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (tuftWidth * 0.5f);
                    int s = verts.Count;
                    verts.Add(p - side * 0.5f);
                    verts.Add(p - side + Vector3.up * h);
                    verts.Add(p + side + Vector3.up * h);
                    verts.Add(p + side * 0.5f);
                    cols.Add(bottom); cols.Add(top); cols.Add(top); cols.Add(bottom);
                    for (int k = 0; k < 4; k++) norms.Add(Vector3.up);
                    tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                    tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
                }
            }
            var mesh = new Mesh { name = "Campo" };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var b = mesh.bounds;
            b.Expand(new Vector3(1f, 0.5f, 1f));
            mesh.bounds = b;
            var go = new GameObject("Campo (blocco)");
            go.transform.SetParent(transform, false);
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
