using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Gli effetti a particelle del capitolo 1, creati all'avvio:
    /// - sbuffi a richiesta (Dust: polvere morbida; Bits: frammenti che cadono e rimbalzano), un solo sistema per tipo;
    /// - polline e semini nell'aria attorno alla camera, fuori dalla chiesa;
    /// - nuvolette di moscerini vicino agli alberi e ai cespugli;
    /// - il fumo delle sigarette dei fumatori.
    /// </summary>
    public class MessaFx : MonoBehaviour
    {
        public Material softMaterial, bitMaterial, cigaretteMaterial, emberMaterial;
        [Tooltip("Dentro la chiesa niente polline")]
        public Bounds churchInside = new Bounds(new Vector3(66.5f, 0f, 0f), new Vector3(61f, 30f, 63f));
        public Transform[] smokers;
        public Vector3[] gnatSpots;

        static MessaFx inst;
        ParticleSystem dust, bits, pollen;

        void Awake()
        {
            inst = this;
            dust = MakeBurst("Sbuffi di polvere", softMaterial, 0.05f, 2.5f, false);
            bits = MakeBurst("Frammenti", bitMaterial, 1f, 0.6f, true);
            pollen = MakePollen();
            if (gnatSpots != null) foreach (var p in gnatSpots) MakeGnats(p);
            if (smokers != null) foreach (var s in smokers) if (s != null) MakeSmoke(s);
        }

        static Gradient Fade(float hold)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, hold), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        ParticleSystem NewSystem(string name, Material m, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var shape = ps.shape;
            shape.enabled = false;
            return ps;
        }

        ParticleSystem MakeBurst(string name, Material m, float gravity, float drag, bool collide)
        {
            var ps = NewSystem(name, m, transform);
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            main.gravityModifier = gravity;
            var em = ps.emission;
            em.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Fade(collide ? 0.75f : 0.25f));
            var size = ps.sizeOverLifetime;
            size.enabled = !collide;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f)); // la polvere si allarga
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.drag = drag;
            lim.limit = 50f;
            if (collide)
            {
                var c = ps.collision;
                c.enabled = true;
                c.type = ParticleSystemCollisionType.World;
                c.mode = ParticleSystemCollisionMode.Collision3D;
                c.quality = ParticleSystemCollisionQuality.Medium;
                c.bounce = 0.25f;
                c.dampen = 0.5f;
                c.lifetimeLoss = 0f;
                c.collidesWith = ~(1 << 2);
            }
            var rot = ps.rotationOverLifetime;
            rot.enabled = collide;
            rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            ps.Play();
            return ps;
        }

        /// <summary>Uno sbuffo di polvere morbida (si allarga e svanisce).</summary>
        public static void Dust(Vector3 pos, Color color, int count, float speed = 0.6f, float size = 0.25f, float life = 1.4f)
        {
            if (inst == null || inst.dust == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = pos + Random.insideUnitSphere * 0.08f;
                Vector3 v = Random.insideUnitSphere * speed;
                v.y = Mathf.Abs(v.y) * 0.6f + speed * 0.25f;
                ep.velocity = v;
                ep.startColor = new Color(color.r, color.g, color.b, color.a * Random.Range(0.5f, 1f));
                ep.startSize = size * Random.Range(0.6f, 1.3f);
                ep.startLifetime = life * Random.Range(0.7f, 1.3f);
                ep.rotation = Random.Range(0f, 360f);
                inst.dust.Emit(ep, 1);
            }
        }

        /// <summary>Frammenti (fili d'erba, sassolini) lanciati in su: ricadono e rimbalzano a terra.</summary>
        public static void Bits(Vector3 pos, Color a, Color b, int count, float up = 1.4f, float spread = 0.6f, float size = 0.035f, float life = 1.1f, Vector3 push = default)
        {
            if (inst == null || inst.bits == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = pos + new Vector3(Random.Range(-0.08f, 0.08f), 0.02f, Random.Range(-0.08f, 0.08f));
                Vector2 h = Random.insideUnitCircle * spread;
                ep.velocity = new Vector3(h.x, up * Random.Range(0.6f, 1.2f), h.y) + push;
                ep.startColor = Color.Lerp(a, b, Random.value);
                ep.startSize = size * Random.Range(0.6f, 1.4f);
                ep.startLifetime = life * Random.Range(0.7f, 1.4f);
                ep.rotation = Random.Range(0f, 360f);
                inst.bits.Emit(ep, 1);
            }
        }

        ParticleSystem MakePollen()
        {
            var ps = NewSystem("Polline nell'aria", softMaterial, transform);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.04f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 0.92f, 0.8f), new Color(1f, 0.95f, 0.7f, 0.6f));
            main.maxParticles = 400;
            main.gravityModifier = -0.002f;
            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 22f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 9f, 44f);
            shape.position = new Vector3(0f, 2.5f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);   // la brezza
            vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.15f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            ps.Play();
            return ps;
        }

        void MakeGnats(Vector3 at)
        {
            var ps = NewSystem("Moscerini", softMaterial, transform);
            ps.transform.position = at;
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
            main.startColor = new Color(0.08f, 0.07f, 0.06f, 1f);
            main.maxParticles = 60;
            var em = ps.emission;
            em.rateOverTime = 26f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.45f;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 1.6f;
            noise.frequency = 1.8f;
            noise.scrollSpeed = 1.2f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Fade(0.8f));
            ps.Play();
        }

        /// <summary>
        /// La sigaretta in mano al fumatore (bianca con la brace accesa) e il filo di fumo che sale dalla punta;
        /// il fumatore ogni tanto se la porta alla bocca (Gestures.smoker).
        /// </summary>
        void MakeSmoke(Transform smoker)
        {
            var rig = smoker.GetComponentInChildren<FantaLandia.Characters.Body.BodyRig>();
            Transform hand = rig != null ? rig.Joint(FantaLandia.Characters.Body.BodyPart.HandR) : null;
            if (hand == null) return;
            var g = smoker.GetComponentInChildren<Gestures>();
            if (g != null) g.smoker = true;

            var cig = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cig.name = "Sigaretta";
            Destroy(cig.GetComponent<Collider>());
            cig.transform.position = hand.position + smoker.forward * 0.05f - Vector3.up * 0.06f;
            cig.transform.rotation = Quaternion.LookRotation(smoker.forward);
            cig.transform.localScale = new Vector3(0.011f, 0.011f, 0.075f);
            cig.transform.SetParent(hand, true);
            var mr = cig.GetComponent<MeshRenderer>();
            mr.sharedMaterial = cigaretteMaterial != null ? cigaretteMaterial : mr.sharedMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ember = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ember.name = "Brace";
            Destroy(ember.GetComponent<Collider>());
            ember.transform.SetParent(cig.transform, false);
            ember.transform.localPosition = new Vector3(0f, 0f, 0.55f);
            ember.transform.localScale = new Vector3(1.1f, 1.1f, 0.12f);
            if (emberMaterial != null) ember.GetComponent<MeshRenderer>().sharedMaterial = emberMaterial;

            var ps = NewSystem("Fumo della sigaretta", softMaterial, ember.transform);
            ps.transform.localPosition = Vector3.zero;
            ps.transform.rotation = Quaternion.identity;
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.87f, 0.9f, 0.28f), new Color(0.78f, 0.79f, 0.83f, 0.18f));
            main.maxParticles = 60;
            var em = ps.emission;
            em.rateOverTime = 10f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.y = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);   // sale piano
            vel.x = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // le tre curve devono essere dello stesso tipo
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 6f));
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 1.5f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Fade(0.2f));
            ps.Play();
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null || pollen == null) return;
            pollen.transform.position = cam.transform.position;
            var em = pollen.emission;
            em.enabled = !churchInside.Contains(cam.transform.position);
        }
    }
}
