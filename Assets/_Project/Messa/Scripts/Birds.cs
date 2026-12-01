using FantaLandia.Horror.Audio;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Uno stormo di uccelli a blocchi che volteggia sopra i campi (ali che sbattono e planano) e ogni tanto cinguetta.
    /// Gli uccelli li crea da sé all'avvio: corpo e due ali, figli di questo oggetto.
    /// </summary>
    public class Birds : MonoBehaviour
    {
        public int count = 7;
        public float radius = 14f;
        public float height = 9f;
        public float speed = 5f;
        public Material material;
        [Tooltip("Ogni quanti secondi (in media) un uccello cinguetta")]
        public float chirpEvery = 2.5f;

        class Bird { public Transform body, wingL, wingR; public float phase, offset, r, h, flap; }
        Bird[] birds;
        float nextChirp;

        void Start()
        {
            birds = new Bird[count];
            for (int i = 0; i < count; i++)
            {
                var b = new Bird
                {
                    phase = Random.value * Mathf.PI * 2f, offset = Random.Range(-0.4f, 0.4f),
                    r = radius * Random.Range(0.6f, 1.2f), h = height + Random.Range(-2f, 3f), flap = Random.value * 10f,
                };
                b.body = Part("Uccello", transform, Vector3.zero, new Vector3(0.12f, 0.1f, 0.3f));
                b.wingL = Part("Ala", b.body, new Vector3(-0.22f, 0f, 0f), new Vector3(0.38f, 0.02f, 0.16f));
                b.wingR = Part("Ala", b.body, new Vector3(0.22f, 0f, 0f), new Vector3(0.38f, 0.02f, 0.16f));
                birds[i] = b;
            }
            nextChirp = Time.time + Random.Range(0.5f, chirpEvery);
        }

        Transform Part(string name, Transform parent, Vector3 local, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            // l'ala ruota attorno all'attacco con il corpo: il cubo sta dentro un perno
            var pivot = new GameObject(name + " (perno)").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = parent == transform ? local : new Vector3(Mathf.Sign(local.x) * 0.05f, 0f, 0f);
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = parent == transform ? Vector3.zero : new Vector3(local.x - Mathf.Sign(local.x) * 0.05f, 0f, 0f);
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (material != null) mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return pivot;
        }

        void Update()
        {
            float t = Time.time;
            foreach (var b in birds)
            {
                float a = b.phase + t * speed / b.r;
                Vector3 p = transform.position + new Vector3(Mathf.Cos(a) * b.r, b.h + Mathf.Sin(t * 0.7f + b.phase) * 1.2f, Mathf.Sin(a) * b.r * (1f + b.offset));
                Vector3 dir = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a) * (1f + b.offset));
                b.body.position = p;
                b.body.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, 18f); // inclinato in curva
                // sbatte le ali a raffiche, poi plana
                b.flap += Time.deltaTime * 14f;
                float glide = Mathf.PerlinNoise(t * 0.4f, b.phase) > 0.55f ? 0.15f : 1f;
                float ang = Mathf.Sin(b.flap) * 45f * glide;
                b.wingL.localRotation = Quaternion.Euler(0f, 0f, ang);
                b.wingR.localRotation = Quaternion.Euler(0f, 0f, -ang);
            }
            if (Time.time > nextChirp && birds.Length > 0 && !Chapter1Director.PlayerInChurch) // in chiesa non si sentono
            {
                nextChirp = Time.time + Random.Range(chirpEvery * 0.4f, chirpEvery * 1.6f);
                var b = birds[Random.Range(0, birds.Length)];
                HorrorAudio.PlayAt(ChurchAudio.Chirp(Random.Range(0, 6)), b.body.position, 0.35f, Random.Range(0.9f, 1.15f), 45f);
            }
        }
    }
}
