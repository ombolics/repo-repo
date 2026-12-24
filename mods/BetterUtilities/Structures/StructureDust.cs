using BetterUtilities.Decoy;
using UnityEngine;

namespace BetterUtilities.Structures;

/// <summary>
/// A cloud of dust: tumbling grey-brown crumbs that shrink away. Little boxes instead of smoke pictures, because they take the
/// light of the room; a picture would glow in the dark.
/// </summary>
internal static class StructureDust
{
    private const float LongestLife = 1.6f;

    private static Mesh? _crumb;

    /// <param name="centre">Middle of the cloud.</param>
    /// <param name="rotation">How the area lies.</param>
    /// <param name="area">Size of the box the crumbs start in.</param>
    /// <param name="count">How many.</param>
    /// <param name="speed">How fast they fly off.</param>
    public static void Burst(Vector3 centre, Quaternion rotation, Vector3 area, int count, float speed)
    {
        var holder = new GameObject("Structure dust");
        holder.SetActive(false); // a particle system may only be set up while it does not play
        holder.transform.SetPositionAndRotation(centre, rotation);
        var particles = holder.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, LongestLife);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.085f);
        main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        main.gravityModifier = 0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = area;
        shape.randomDirectionAmount = 1f;

        ParticleSystem.LimitVelocityOverLifetimeModule drag = particles.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.limit = 0.25f;
        drag.dampen = 0.12f;

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)));

        var renderer = holder.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = Crumb();
        renderer.sharedMaterial = DecoyModel.PaintOf(DecoyModel.Look.Dust);
        renderer.enableGPUInstancing = false; // the engine's plain shader has no variant for it
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        holder.SetActive(true);
        particles.Play();
        Object.Destroy(holder, LongestLife + 0.5f);
    }

    private static Mesh Crumb()
    {
        if (_crumb == null || !_crumb)
        {
            GameObject donor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _crumb = donor.GetComponent<MeshFilter>().sharedMesh; // the engine's own, lives as long as the game
            donor.SetActive(false);
            Object.Destroy(donor);
        }

        return _crumb;
    }
}
