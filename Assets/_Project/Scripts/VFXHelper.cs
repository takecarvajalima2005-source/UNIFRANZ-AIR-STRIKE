using UnityEngine;

namespace Shmup {
    public static class VFXHelper {
        static Shader particleShader;

        static Shader ParticleShader {
            get {
                if (particleShader == null) {
                    particleShader = Shader.Find("Particles/Standard Unlit");
                    if (particleShader == null) particleShader = Shader.Find("Sprites/Default");
                    if (particleShader == null) particleShader = Shader.Find("Unlit/Color");
                }
                return particleShader;
            }
        }

        public static void SpawnExplosion(Vector3 position, Color color, float size = 1f) {
            var go = new GameObject("Explosion");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            // A newly added ParticleSystem starts playing immediately; stop it
            // before changing duration so Unity does not warn.
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.5f;
            main.startLifetime = 0.5f;
            main.startSpeed = 3f;
            main.startSize = 0.2f * size;
            main.startColor = color;
            main.gravityModifier = 0f;
            main.loop = false;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 30) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = ParticleShader;
            if (shader == null) {
                Object.Destroy(go, 0.1f);
                return;
            }
            renderer.material = new Material(shader);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
            Object.Destroy(go, 1f);
        }

        public static void SpawnMuzzleFlash(Vector3 position, Vector3 forward) {
            var go = new GameObject("MuzzleFlash");
            go.transform.position = position;
            go.transform.forward = forward;
            var ps = go.AddComponent<ParticleSystem>();
            // A newly added ParticleSystem starts playing immediately; stop it
            // before changing duration so Unity does not warn.
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.1f;
            main.startLifetime = 0.1f;
            main.startSpeed = 0f;
            main.startSize = 0.3f;
            main.startColor = Color.yellow;
            main.loop = false;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 10) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            shape.radius = 0.05f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = ParticleShader;
            if (shader == null) {
                Object.Destroy(go, 0.1f);
                return;
            }
            renderer.material = new Material(shader);

            ps.Play();
            Object.Destroy(go, 0.2f);
        }
    }
}