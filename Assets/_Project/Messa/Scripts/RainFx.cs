using UnityEngine;
using UnityEngine.Rendering;

namespace FantaLandia.Messa
{
    /// <summary>
    /// La pioggia attorno alla camera: uno strato vicino fitto (gocce sottili e allungate, piegate dal vento) che a
    /// terra fa gli spruzzi, e uno strato lontano più rado. Dentro i collider "senza pioggia" (gli edifici) le gocce
    /// spariscono. 'heavy' = pioggia battente (capitoli 3 e 4).
    /// </summary>
    public class RainFx : MonoBehaviour
    {
        public Material dropMaterial, splashMaterial;
        public Collider[] noRain = new Collider[0];
        public bool heavy = true;
        public float height = 11f;

        ParticleSystem near;
        Transform follow;

        void Start()
        {
            var cam = Camera.main;
            follow = cam != null ? cam.transform : transform;
            if (dropMaterial == null) return;
            float k = heavy ? 1.9f : 1f;
            near = Layer("Pioggia vicina", 26f, 1600f * k, true);
            Layer("Pioggia lontana", 80f, 2200f * k, false);
        }

        void LateUpdate()
        {
            if (follow != null) transform.position = follow.position + Vector3.up * height;
        }

        ParticleSystem Layer(string name, float size, float rate, bool splashes)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.3f;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.008f, heavy ? 0.02f : 0.016f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.35f, heavy ? 0.8f : 0.6f);
            main.startSizeZ = 0.01f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.75f, 0.85f, 0.16f), new Color(0.8f, 0.84f, 0.92f, 0.32f));
            main.maxParticles = heavy ? 7000 : 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(heavy ? -3f : -1.6f, heavy ? -2f : -1.1f);
            vel.y = new ParticleSystem.MinMaxCurve(-15f, -12f);
            vel.z = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size, 0.1f, size);
            if (noRain != null && noRain.Length > 0)
            {
                var trig = ps.trigger;
                trig.enabled = true;
                foreach (var c in noRain) if (c != null) trig.AddCollider(c);
                trig.enter = ParticleSystemOverlapAction.Kill;
                trig.inside = ParticleSystemOverlapAction.Kill;
                trig.outside = ParticleSystemOverlapAction.Ignore;
                trig.exit = ParticleSystemOverlapAction.Ignore;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 1.2f;
            r.sharedMaterial = dropMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (splashes)
            {
                var col = ps.collision;
                col.enabled = true;
                col.type = ParticleSystemCollisionType.World;
                col.quality = ParticleSystemCollisionQuality.Medium;
                col.lifetimeLoss = 1f;
                col.bounce = 0f;
                var sgo = new GameObject("Spruzzi");
                sgo.transform.SetParent(go.transform, false);
                var sp = sgo.AddComponent<ParticleSystem>();
                sp.Stop();
                var sm = sp.main;
                sm.loop = false;
                sm.playOnAwake = false;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
                sm.startColor = new Color(0.82f, 0.86f, 0.92f, 0.45f);
                sm.gravityModifier = 1.2f;
                sm.simulationSpace = ParticleSystemSimulationSpace.World;
                sm.maxParticles = 4000;
                var sem = sp.emission;
                sem.rateOverTime = 0f;
                sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 2, 4) });
                var ssh = sp.shape;
                ssh.shapeType = ParticleSystemShapeType.Hemisphere;
                ssh.radius = 0.03f;
                ssh.rotation = new Vector3(-90f, 0f, 0f);
                var sr = sgo.GetComponent<ParticleSystemRenderer>();
                sr.sharedMaterial = splashMaterial != null ? splashMaterial : dropMaterial;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                var sub = ps.subEmitters;
                sub.enabled = true;
                sub.AddSubEmitter(sp, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
            }
            ps.Play(true);
            return ps;
        }
    }
}
