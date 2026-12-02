using System;
using UnityEngine;

namespace RadiationSandbox.Core
{
    public sealed class RadiationSimulationKernel
    {
        private readonly ParticleState[] particles;
        private readonly System.Random random;
        private int activeCount;
        private double primaryEmissionAccumulator;
        private int emittedThisFrame;
        private int removedThisFrame;

        public ParticleState[] Buffer => particles;
        public int ActiveCount => activeCount;
        public SourceSettings PrimarySource { get; set; }
        public KernelStats Stats => new KernelStats(activeCount, particles.Length, emittedThisFrame, removedThisFrame);

        public RadiationSimulationKernel(int capacity, int seed = 26027)
        {
            particles = new ParticleState[Mathf.Max(256, capacity)];
            random = new System.Random(seed);
            PrimarySource = SourceSettings.Default;
        }

        public void Reset()
        {
            activeCount = 0;
            primaryEmissionAccumulator = 0;
            emittedThisFrame = 0;
            removedThisFrame = 0;
        }

        public void Step(float deltaTime, IParticleEnvironment environment)
        {
            emittedThisFrame = 0;
            removedThisFrame = 0;

            if (deltaTime <= 0f)
                return;

            EmitPrimary(deltaTime);

            int index = 0;
            while (index < activeCount)
            {
                ParticleState particle = particles[index];
                particle.RemainingLifetime -= deltaTime;
                if (particle.RemainingLifetime <= 0f || particle.Energy <= 0.0001f)
                {
                    RemoveAt(index);
                    continue;
                }

                Vector3 magneticField = environment.SampleMagneticField(particle.Position);
                if (particle.Charge != 0f && magneticField.sqrMagnitude > 0.000001f)
                {
                    Vector3 acceleration = particle.Charge * particle.InverseMass * Vector3.Cross(particle.Velocity, magneticField);
                    particle.Velocity += acceleration * deltaTime;
                }

                float speedMultiplier = Mathf.Clamp(environment.SampleSpeedMultiplier(particle.Position), 0.05f, 1f);
                if (speedMultiplier < 0.999f)
                {
                    float targetSpeed = Mathf.Max(0.15f, PrimarySource.InitialSpeed * speedMultiplier);
                    float newSpeed = Mathf.MoveTowards(particle.Velocity.magnitude, targetSpeed, deltaTime * 6f);
                    particle.Velocity = particle.Velocity.normalized * newSpeed;
                }

                Vector3 displacement = particle.Velocity * deltaTime;
                float travelled = displacement.magnitude;
                bool alive = true;

                if (travelled > 0.00001f && environment.CastParticle(particle.Position, displacement, out ParticleCollision collision))
                {
                    particle.Position = collision.Point;
                    alive = environment.ResolveCollision(ref particle, collision);
                }
                else
                {
                    particle.Position += displacement;
                }

                particle.DistanceFromSource += travelled;
                if (!alive)
                {
                    RemoveAt(index);
                    continue;
                }

                particles[index] = particle;
                index++;
            }
        }

        public int EmitLocal(Vector3 position, float rate, float intensity, float speed, float lifetime, uint generation, float deltaTime)
        {
            int count = Mathf.FloorToInt(rate * deltaTime);
            if (Next01() < rate * deltaTime - count)
                count++;

            int emitted = 0;
            for (int i = 0; i < count && activeCount < particles.Length; i++)
            {
                Vector3 direction = RandomUnitVector();
                AddParticle(position, direction * speed, intensity / Mathf.Max(1f, rate), RandomCharge(0.8f), lifetime * Mathf.Lerp(0.75f, 1.25f, Next01()), generation);
                emitted++;
            }
            emittedThisFrame += emitted;
            return emitted;
        }

        private void EmitPrimary(float deltaTime)
        {
            SourceSettings source = PrimarySource;
            primaryEmissionAccumulator += Math.Max(0, source.EmissionRate) * deltaTime;
            int requested = (int)primaryEmissionAccumulator;
            primaryEmissionAccumulator -= requested;

            for (int i = 0; i < requested && activeCount < particles.Length; i++)
            {
                Vector3 direction = SampleDirection(source);
                float lifetime = Mathf.Lerp(source.MinLifetime, source.MaxLifetime, Next01());
                float energy = source.Intensity / Mathf.Max(1f, source.EmissionRate);
                AddParticle(source.Position, direction * source.InitialSpeed, energy, RandomCharge(source.ChargedFraction), lifetime, 0u);
                emittedThisFrame++;
            }
        }

        private void AddParticle(Vector3 position, Vector3 velocity, float energy, float charge, float lifetime, uint generation)
        {
            if (activeCount >= particles.Length)
                return;

            particles[activeCount++] = new ParticleState
            {
                Position = position,
                Velocity = velocity,
                Energy = Mathf.Max(0.00001f, energy),
                Charge = charge,
                InverseMass = Mathf.Lerp(0.65f, 1.35f, Next01()),
                RemainingLifetime = Mathf.Max(0.1f, lifetime),
                DistanceFromSource = 0.15f,
                Generation = generation
            };
        }

        private Vector3 SampleDirection(in SourceSettings source)
        {
            Vector3 axis = source.Direction.sqrMagnitude < 0.001f ? Vector3.right : source.Direction.normalized;
            switch (source.Shape)
            {
                case EmissionShape.Omnidirectional:
                    return RandomUnitVector();
                case EmissionShape.Beam:
                    return RandomDirectionInCone(axis, Mathf.Max(0.05f, source.BeamDivergence));
                default:
                    return RandomDirectionInCone(axis, Mathf.Clamp(source.ConeAngle, 0.1f, 89f));
            }
        }

        private Vector3 RandomDirectionInCone(Vector3 axis, float halfAngleDegrees)
        {
            float cosMax = Mathf.Cos(halfAngleDegrees * Mathf.Deg2Rad);
            float cosTheta = Mathf.Lerp(cosMax, 1f, Next01());
            float sinTheta = Mathf.Sqrt(Mathf.Max(0f, 1f - cosTheta * cosTheta));
            float phi = Next01() * Mathf.PI * 2f;

            Vector3 tangent = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            Vector3 bitangent = Vector3.Cross(axis, tangent);
            return (axis * cosTheta + tangent * (Mathf.Cos(phi) * sinTheta) + bitangent * (Mathf.Sin(phi) * sinTheta)).normalized;
        }

        private Vector3 RandomUnitVector()
        {
            float y = Next01() * 2f - 1f;
            float phi = Next01() * Mathf.PI * 2f;
            float radius = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            return new Vector3(radius * Mathf.Cos(phi), y, radius * Mathf.Sin(phi));
        }

        private float RandomCharge(float chargedFraction)
        {
            if (Next01() > Mathf.Clamp01(chargedFraction))
                return 0f;
            return Next01() < 0.5f ? -1f : 1f;
        }

        private float Next01() => (float)random.NextDouble();

        private void RemoveAt(int index)
        {
            int last = activeCount - 1;
            particles[index] = particles[last];
            activeCount = last;
            removedThisFrame++;
        }
    }
}
