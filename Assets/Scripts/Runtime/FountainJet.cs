using UnityEngine;

namespace Versailles
{
    public enum JetKind { Vertical, Arc }

    /// <summary>
    /// One water jet. Low poly look: a faceted water column (vertical jets) plus
    /// a stream of tiny icosahedron droplets (mesh particles). Driven by its Fountain.
    /// </summary>
    public class FountainJet : MonoBehaviour
    {
        public JetKind kind = JetKind.Vertical;
        [Tooltip("Vertical: jet height in metres. Arc: launch speed in m/s.")]
        public float strength = 6f;
        public Transform column;           // optional faceted column (unit height, pivot at base)
        public float columnRadius = 0.12f;
        public Mesh dropMesh;
        public Material dropMaterial;
        public float dropSize = 0.26f;
        public float rate = 60f;

        ParticleSystem ps;
        float level, target, phase;
        const float G = 9.81f;

        public float Level => level;

        void Awake()
        {
            phase = Random.value * 10f;
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            float speed = kind == JetKind.Vertical ? Mathf.Sqrt(2 * G * strength) : strength;
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startSpeed = speed;
            main.startLifetime = kind == JetKind.Vertical ? 2f * speed / G : 1.6f * speed / G;
            main.startSize = new ParticleSystem.MinMaxCurve(dropSize * 0.6f, dropSize * 1.3f);
            main.startRotation3D = false;
            main.startColor = new Color(0.92f, 0.97f, 1f, 1f);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = kind == JetKind.Vertical ? 220 : 120;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = kind == JetKind.Vertical ? 3.5f : 2f;
            shape.radius = kind == JetKind.Vertical ? columnRadius * 0.6f : 0.04f;
            // Particle cones emit along local +Z: point it along the jet direction.
            shape.rotation = kind == JetKind.Vertical ? new Vector3(-90, 0, 0) : Vector3.zero;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.55f));

            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = dropMesh;
            r.sharedMaterial = dropMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            if (column) column.gameObject.SetActive(false);
            ps.Play();
        }

        public void SetOn(bool on) => target = on ? 1f : 0f;

        void Update()
        {
            level = Mathf.MoveTowards(level, target, Time.deltaTime / (target > level ? 2.2f : 1.4f));

            var emission = ps.emission;
            emission.rateOverTime = rate * level;
            var main = ps.main;
            float baseSpeed = kind == JetKind.Vertical ? Mathf.Sqrt(2 * G * strength) : strength;
            main.startSpeedMultiplier = baseSpeed * Mathf.Lerp(0.35f, 1f, level);

            if (column)
            {
                bool visible = level > 0.01f;
                if (column.gameObject.activeSelf != visible) column.gameObject.SetActive(visible);
                if (visible)
                {
                    float wobble = 1f + 0.05f * Mathf.Sin(Time.time * 7f + phase) + 0.03f * Mathf.Sin(Time.time * 13f + phase * 2);
                    float h = strength * Mathf.SmoothStep(0, 1, level) * wobble;
                    float rad = columnRadius * (0.6f + 0.4f * level);
                    column.localScale = new Vector3(rad, h, rad);
                }
            }
        }
    }
}
