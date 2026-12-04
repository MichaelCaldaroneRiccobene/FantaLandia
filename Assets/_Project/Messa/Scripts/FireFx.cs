using FantaLandia.Horror.Audio;
using FantaLandia.Horror.UI;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Il fuoco del capitolo 4, fatto di particelle create dal codice: le fiamme che salgono e si accartocciano, il fumo
    /// nero che sale nella nebbia, le scintille, la luce arancione che tremola e il crepitio. Si accende con Spawn (per
    /// terra, o attaccato a una creatura che brucia), il getto del lanciafiamme con MakeJet. Si spegne da solo dopo 'life'
    /// secondi (le fiamme calano piano, il fumo resta un po').
    /// </summary>
    public class FireFx : MonoBehaviour
    {
        /// <summary>I materiali (li dà la regia all'inizio): fiamme additive, fumo trasparente.</summary>
        public static Material FlameMat, SmokeMat;
        static int sounds;                     // quanti fuochi hanno il loro crepitio (non troppi)

        ParticleSystem flames, smoke, sparks;
        Light glow;
        AudioSource crackle;
        float size, baseIntensity, born, life, seed;
        bool dying;

        public static FireFx Spawn(Vector3 at, float size, float life, Transform follow = null)
        {
            var go = new GameObject("Fuoco");
            if (follow != null) { go.transform.SetParent(follow, false); go.transform.localPosition = Vector3.zero; }
            else go.transform.position = at;
            var f = go.AddComponent<FireFx>();
            f.Build(size, life);
            return f;
        }

        void Build(float s, float l)
        {
            size = s; life = l; born = Time.time; seed = Random.value * 100f;
            flames = Emitter("Fiamme", FlameMat, true);
            {
                var main = flames.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f * s, 1.7f * s);
                main.startSize = new ParticleSystem.MinMaxCurve(0.35f * s, 0.85f * s);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = -0.35f;
                main.maxParticles = 400;
                var em = flames.emission; em.rateOverTime = 45f * s;
                var sh = flames.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10f; sh.radius = 0.35f * s;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                var col = flames.colorOverLifetime; col.enabled = true;
                col.color = Grad(new[] { (new Color(1f, 0.95f, 0.75f), 0f), (new Color(1f, 0.62f, 0.18f), 0.25f), (new Color(0.85f, 0.22f, 0.05f), 0.6f), (new Color(0.3f, 0.05f, 0.02f), 1f) },
                                 new[] { (0f, 0f), (0.9f, 0.08f), (0.75f, 0.5f), (0f, 1f) });
                var sz = flames.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.25f)));
                var rot = flames.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                var noise = flames.noise; noise.enabled = true; noise.strength = 0.5f * s; noise.frequency = 1.4f; noise.scrollSpeed = 1.5f;
            }
            smoke = Emitter("Fumo", SmokeMat, false);
            {
                var main = smoke.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * s, 1.6f * s);
                main.startSize = new ParticleSystem.MinMaxCurve(0.8f * s, 1.6f * s);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = -0.08f;
                main.maxParticles = 200;
                var em = smoke.emission; em.rateOverTime = 7f * s;
                var sh = smoke.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.3f * s;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                sh.position = Vector3.up * 0.6f * s;
                var col = smoke.colorOverLifetime; col.enabled = true;
                col.color = Grad(new[] { (new Color(0.12f, 0.1f, 0.09f), 0f), (new Color(0.2f, 0.19f, 0.18f), 1f) }, new[] { (0f, 0f), (0.55f, 0.15f), (0.35f, 0.6f), (0f, 1f) });
                var sz = smoke.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 2.4f)));
                var rot = smoke.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                var vel = smoke.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.3f, 0.9f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);   // il vento
            }
            sparks = Emitter("Scintille", FlameMat, true);
            {
                var main = sparks.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f * s, 3.5f * s);
                main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.4f, 0.1f));
                main.gravityModifier = -0.15f;
                main.maxParticles = 80;
                var em = sparks.emission; em.rateOverTime = 7f * s;
                var sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 30f; sh.radius = 0.3f * s;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                var noise = sparks.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 2f;
                var col = sparks.colorOverLifetime; col.enabled = true;
                col.color = Grad(new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (1f, 0f), (1f, 0.7f), (0f, 1f) });
            }
            glow = new GameObject("Luce del fuoco").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 0.6f * s;
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.2f);
            glow.range = 7f * s + 2f;
            baseIntensity = glow.intensity = 2.2f * s;
            glow.shadows = LightShadows.None;
            if (sounds < 6)
            {
                sounds++;
                crackle = HorrorAudio.CreateLoop(transform, RoadSounds.Fire(), 0.35f * Mathf.Clamp(s, 0.4f, 1.5f) * GameSettings.Effects, true, 25f);
                crackle.time = Random.Range(0f, crackle.clip.length);
                crackle.Play();
            }
        }

        ParticleSystem Emitter(string name, Material mat, bool additive)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingFudge = additive ? -2f : 0f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static Gradient Grad((Color c, float t)[] colors, (float a, float t)[] alphas)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++) ck[i] = new GradientColorKey(colors[i].c, colors[i].t);
            var ak = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i].a, alphas[i].t);
            g.SetKeys(ck, ak);
            return g;
        }

        void Update()
        {
            float age = Time.time - born;
            if (!dying && life > 0f && age > life) Extinguish();
            float fade = dying ? Mathf.Clamp01(1f - (age - life) / 2.5f) : Mathf.Clamp01(age / 0.4f);
            if (glow != null)
            {
                float flick = 0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 9f, seed) + 0.15f * Mathf.PerlinNoise(Time.time * 23f, seed + 7f);
                glow.intensity = baseIntensity * flick * fade;
            }
            if (crackle != null) crackle.volume = 0.35f * Mathf.Clamp(size, 0.4f, 1.5f) * fade * GameSettings.Effects;
        }

        /// <summary>Si spegne: niente più fiamme, il fumo finisce di salire, poi sparisce.</summary>
        public void Extinguish()
        {
            if (dying) return;
            dying = true;
            if (life <= 0f) life = Time.time - born;
            if (flames != null) flames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (sparks != null) sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (smoke != null) { var em = smoke.emission; em.rateOverTime = 2f * size; }
            Destroy(gameObject, 6f);
        }

        void OnDestroy() { if (crackle != null) sounds = Mathf.Max(0, sounds - 1); }

        // ------------------------------------------------------------------ il getto del lanciafiamme

        /// <summary>
        /// Il getto del lanciafiamme, attaccato all'ugello (che guarda +Z): un cono stretto di fiamme veloci che si
        /// allargano, salgono e si arricciano, col fumo nero; la luce arancione davanti. Si accende con Emit(true).
        /// </summary>
        public static FlameJet MakeJet(Transform nozzle) => nozzle.gameObject.AddComponent<FlameJet>();
    }

    public class FlameJet : MonoBehaviour
    {
        ParticleSystem jet, smoke;
        Light glow;
        AudioSource roar;
        bool on;
        float w;

        public bool On => on;

        void Awake()
        {
            jet = Make("Getto di fiamme", FireFx.FlameMat);
            var main = jet.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(13f, 17f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.5f;
            main.maxParticles = 1500;
            var em = jet.emission; em.rateOverTime = 0f;
            var sh = jet.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 5f; sh.radius = 0.03f;
            var col = jet.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.75f, 0.85f, 1f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.45f), 0.12f), new GradientColorKey(new Color(1f, 0.5f, 0.12f), 0.45f), new GradientColorKey(new Color(0.5f, 0.1f, 0.03f), 1f) },
                      new[] { new GradientAlphaKey(0.3f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = jet.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.5f, 6f), new Keyframe(1f, 9f)));
            var drag = jet.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 2.2f; drag.dampen = 0.15f; drag.limit = 30f;
            var noise = jet.noise; noise.enabled = true; noise.strength = 1.1f; noise.frequency = 0.9f; noise.scrollSpeed = 2f;
            var colli = jet.collision; colli.enabled = true; colli.type = ParticleSystemCollisionType.World; colli.mode = ParticleSystemCollisionMode.Collision3D;
            colli.dampen = 0.6f; colli.bounce = 0.1f; colli.lifetimeLoss = 0.1f; colli.quality = ParticleSystemCollisionQuality.Low;
            colli.collidesWith = ~((1 << 2) | (1 << 7));

            smoke = Make("Fumo del getto", FireFx.SmokeMat);
            var sm = smoke.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 8f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            sm.gravityModifier = -0.12f;
            sm.maxParticles = 400;
            var sem = smoke.emission; sem.rateOverTime = 0f;
            var ssh = smoke.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 9f; ssh.radius = 0.05f;
            var scol = smoke.colorOverLifetime; scol.enabled = true;
            var sg = new Gradient();
            sg.SetKeys(new[] { new GradientColorKey(new Color(0.08f, 0.07f, 0.06f), 0f), new GradientColorKey(new Color(0.18f, 0.17f, 0.16f), 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.5f, 0.2f), new GradientAlphaKey(0f, 1f) });
            scol.color = sg;
            var ssz = smoke.sizeOverLifetime; ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 4f)));
            var sdrag = smoke.limitVelocityOverLifetime; sdrag.enabled = true; sdrag.drag = 1.5f; sdrag.limit = 30f;

            glow = new GameObject("Luce del getto").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.3f, 3f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.18f);
            glow.range = 16f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
        }

        ParticleSystem Make(string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>Apre (true) o chiude il getto: il ruggito del gas, le fiamme, la luce.</summary>
        public void Emit(bool fire)
        {
            if (fire == on) return;
            on = fire;
            if (fire && roar == null)
            {
                roar = HorrorAudio.CreateLoop(transform, RoadSounds.Flamethrower(), 0f, true, 45f);
                roar.Play();
            }
        }

        void Update()
        {
            w = Mathf.MoveTowards(w, on ? 1f : 0f, Time.deltaTime * (on ? 6f : 3f));
            var em = jet.emission; em.rateOverTime = 380f * w;
            var sem = smoke.emission; sem.rateOverTime = 35f * w;
            glow.intensity = w * (5f + 2f * Mathf.PerlinNoise(Time.time * 17f, 3f));
            if (roar != null) roar.volume = 0.9f * w * GameSettings.Effects;
        }
    }
}
