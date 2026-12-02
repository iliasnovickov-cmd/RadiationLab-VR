using System;
using UnityEngine;

namespace RadiationSandbox.Core
{
    public enum EmissionShape
    {
        Omnidirectional,
        Cone,
        Beam
    }

    [Serializable]
    public struct SourceSettings
    {
        public Vector3 Position;
        public Vector3 Direction;
        public EmissionShape Shape;
        public float EmissionRate;
        public float Intensity;
        public float InitialSpeed;
        public float ConeAngle;
        public float BeamDivergence;
        public float MinLifetime;
        public float MaxLifetime;
        public float ChargedFraction;

        public static SourceSettings Default => new SourceSettings
        {
            Position = new Vector3(-7f, 2f, 0f),
            Direction = Vector3.right,
            Shape = EmissionShape.Cone,
            EmissionRate = 900f,
            Intensity = 1f,
            InitialSpeed = 8f,
            ConeAngle = 20f,
            BeamDivergence = 1.5f,
            MinLifetime = 4f,
            MaxLifetime = 8f,
            ChargedFraction = 0.75f
        };
    }

    [Serializable]
    public struct ParticleState
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Energy;
        public float Charge;
        public float InverseMass;
        public float RemainingLifetime;
        public float DistanceFromSource;
        public uint Generation;
    }

    public readonly struct ParticleCollision
    {
        public readonly int ObjectId;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;

        public ParticleCollision(int objectId, Vector3 point, Vector3 normal)
        {
            ObjectId = objectId;
            Point = point;
            Normal = normal;
        }
    }

    public interface IParticleEnvironment
    {
        Vector3 SampleMagneticField(Vector3 position);
        float SampleSpeedMultiplier(Vector3 position);
        bool CastParticle(Vector3 origin, Vector3 displacement, out ParticleCollision collision);
        bool ResolveCollision(ref ParticleState particle, in ParticleCollision collision);
    }

    public readonly struct KernelStats
    {
        public readonly int ActiveParticles;
        public readonly int Capacity;
        public readonly int EmittedThisFrame;
        public readonly int RemovedThisFrame;

        public KernelStats(int activeParticles, int capacity, int emitted, int removed)
        {
            ActiveParticles = activeParticles;
            Capacity = capacity;
            EmittedThisFrame = emitted;
            RemovedThisFrame = removed;
        }
    }
}
