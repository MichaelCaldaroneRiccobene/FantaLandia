using System.Collections.Generic;
using FantaLandia.Horror.Audio;
using FantaLandia.Horror.World;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Farfalle e api sul prato attorno alla camera: le farfalle svolazzano su e giù sbattendo le ali (a scatti,
    /// cambiando direzione spesso), le api volano basse, più veloci e dritte, con le ali che vibrano.
    /// Quando restano troppo lontane rinascono sull'erba vicino alla camera; dentro la chiesa non si vedono.
    /// </summary>
    public class Insects : MonoBehaviour
    {
        public Material[] butterflyMaterials;
        public Material beeWingMaterial, beeBodyMaterial;
        public int butterflies = 16, bees = 9;
        public float radius = 28f;
        public Bounds churchInside = new Bounds(new Vector3(66.5f, 0f, 0f), new Vector3(61f, 30f, 63f));

        class Bug
        {
            public Transform root, left, right;
            public Vector3 target, vel;
            public float retarget, speed, flap, phase, amp;
            public bool bee;
        }

        readonly List<Bug> bugs = new List<Bug>();
        Mesh wing, body;
        bool hidden;

        void Start()
        {
            wing = Quad(new Vector3(0f, 0f, -0.5f), new Vector3(1f, 0f, -0.5f), new Vector3(1f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f));
            body = Box();
            for (int i = 0; i < butterflies; i++) bugs.Add(Make(false, i));
            for (int i = 0; i < bees; i++) bugs.Add(Make(true, i));
            foreach (var b in bugs) Respawn(b, true);
        }

        static Mesh Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var m = new Mesh { name = "Ala" };
            m.SetVertices(new List<Vector3> { a, b, c, d });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.RecalculateBounds();
            return m;
        }

        static Mesh Box()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh m = go.GetComponent<MeshFilter>().sharedMesh;
            Destroy(go);
            return m;
        }

        Bug Make(bool bee, int i)
        {
            var b = new Bug { bee = bee };
            b.root = new GameObject(bee ? "Ape" : "Farfalla").transform;
            b.root.SetParent(transform, false);
            Material wm = bee ? beeWingMaterial : butterflyMaterials[i % butterflyMaterials.Length];
            float span = bee ? 0.022f : Random.Range(0.045f, 0.07f);
            var bodyGo = new GameObject("Corpo");
            bodyGo.transform.SetParent(b.root, false);
            bodyGo.transform.localScale = bee ? new Vector3(0.016f, 0.016f, 0.03f) : new Vector3(0.008f, 0.008f, 0.04f);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = body;
            var br = bodyGo.AddComponent<MeshRenderer>();
            br.sharedMaterial = beeBodyMaterial;
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int s = -1; s <= 1; s += 2)
            {
                var w = new GameObject(s < 0 ? "Ala sinistra" : "Ala destra").transform;
                w.SetParent(b.root, false);
                w.localScale = new Vector3(s * span, 1f, span * (bee ? 0.8f : 1.1f));
                w.gameObject.AddComponent<MeshFilter>().sharedMesh = wing;
                var wr = w.gameObject.AddComponent<MeshRenderer>();
                wr.sharedMaterial = wm;
                wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (s < 0) b.left = w; else b.right = w;
            }
            b.speed = bee ? Random.Range(1.8f, 2.6f) : Random.Range(0.7f, 1.3f);
            b.flap = bee ? Random.Range(70f, 90f) : Random.Range(9f, 13f);
            b.amp = bee ? 35f : 65f;
            b.phase = Random.value * 10f;
            return b;
        }

        static bool OnGrass(Vector3 p, out float groundY)
        {
            groundY = 0f;
            if (!Physics.Raycast(new Vector3(p.x, GroundHeight.At(p.x, p.z) + 1.35f, p.z), Vector3.down, out RaycastHit hit, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false;
            groundY = hit.point.y;
            var s = hit.collider.GetComponentInParent<FootstepSurface>();
            return s != null && s.surface == Surface.Grass;
        }

        void Respawn(Bug b, bool anywhere)
        {
            Camera cam = Camera.main;
            Vector3 c = cam != null ? cam.transform.position : transform.position;
            for (int tries = 0; tries < 8; tries++)
            {
                Vector2 o = Random.insideUnitCircle.normalized * Random.Range(anywhere ? 3f : radius * 0.6f, radius);
                Vector3 p = new Vector3(c.x + o.x, 0f, c.z + o.y);
                if (!OnGrass(p, out float gy)) continue;
                p.y = gy + (b.bee ? Random.Range(0.2f, 0.7f) : Random.Range(0.3f, 1.5f));
                b.root.position = p;
                b.vel = Vector3.zero;
                b.target = p;
                b.retarget = 0f;
                return;
            }
        }

        void Update()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 c = cam.transform.position;
            bool inside = churchInside.Contains(c);
            if (inside != hidden)
            {
                hidden = inside;
                foreach (var b in bugs) b.root.gameObject.SetActive(!hidden);
            }
            if (hidden) return;
            float dt = Time.deltaTime, t = Time.time;
            foreach (var b in bugs)
            {
                Vector3 p = b.root.position;
                if (new Vector2(p.x - c.x, p.z - c.z).magnitude > radius + 8f) { Respawn(b, false); continue; }
                b.retarget -= dt;
                if (b.retarget <= 0f || (b.target - p).sqrMagnitude < 0.04f)
                {
                    b.retarget = b.bee ? Random.Range(0.8f, 2f) : Random.Range(0.6f, 1.8f);
                    Vector2 o = Random.insideUnitCircle * (b.bee ? 3f : 2.2f);
                    Vector3 q = new Vector3(p.x + o.x, 0f, p.z + o.y);
                    if (!OnGrass(q, out float gy)) gy = GroundHeight.At(q.x, q.z);
                    q.y = gy + (b.bee ? Random.Range(0.15f, 0.7f) : Random.Range(0.25f, 1.7f));
                    b.target = q;
                }
                Vector3 want = (b.target - p).normalized * b.speed;
                b.vel = Vector3.Lerp(b.vel, want, dt * (b.bee ? 4f : 2.2f));
                // le farfalle a scatti: su e giù a ogni battito
                Vector3 flutter = b.bee ? new Vector3(0f, Mathf.Sin(t * 9f + b.phase) * 0.1f, 0f)
                                        : new Vector3(0f, Mathf.Sin(t * b.flap + b.phase) * 0.6f, 0f);
                b.root.position = p + (b.vel + flutter) * dt;
                Vector3 flat = new Vector3(b.vel.x, 0f, b.vel.z);
                if (flat.sqrMagnitude > 1e-4f)
                    b.root.rotation = Quaternion.Slerp(b.root.rotation, Quaternion.LookRotation(flat), dt * 6f);
                float a = Mathf.Sin(t * b.flap + b.phase) * b.amp + (b.bee ? 10f : 20f);
                b.left.localRotation = Quaternion.Euler(0f, 0f, -a);
                b.right.localRotation = Quaternion.Euler(0f, 0f, a);
            }
        }
    }
}
