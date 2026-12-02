using System;
using System.Collections.Generic;
using RadiationSandbox.Core;
using UnityEngine;

namespace RadiationSandbox.Simulation
{
    public sealed class RadiationSimulationWorld : MonoBehaviour, IParticleEnvironment
    {
        [SerializeField] private int particleCapacity = 18000;
        private readonly List<SimObject> objects = new List<SimObject>();
        private readonly List<MagneticFieldObject> magnets = new List<MagneticFieldObject>();
        private readonly List<SlowZone> slowZones = new List<SlowZone>();
        private readonly List<SecondaryEmitterObject> secondaryEmitters = new List<SecondaryEmitterObject>();
        private readonly Dictionary<int, SimObject> objectsById = new Dictionary<int, SimObject>();
        private readonly Dictionary<Collider, SimObject> objectsByCollider = new Dictionary<Collider, SimObject>();
        private RadiationSimulationKernel kernel;
        private int nextObjectId = 1;

        public RadiationSimulationKernel Kernel => kernel;
        public IReadOnlyList<SimObject> Objects => objects;
        public bool Paused { get; set; }
        public float SimulationSpeed { get; set; } = 1f;
        public Transform SceneRoot { get; private set; }
        public string CurrentPreset { get; internal set; }
        public event Action SimulationChanged;

        private void Awake()
        {
            kernel = new RadiationSimulationKernel(particleCapacity);
            CreateSceneRoot();
        }

        private void Update()
        {
            if (Paused)
                return;

            float remaining = Mathf.Min(Time.unscaledDeltaTime * SimulationSpeed, 0.08f);
            const float maxStep = 1f / 90f;
            while (remaining > 0f)
            {
                float step = Mathf.Min(maxStep, remaining);
                kernel.Step(step, this);
                for (int i = 0; i < secondaryEmitters.Count; i++)
                {
                    SecondaryEmitterObject emitter = secondaryEmitters[i];
                    if (emitter != null && emitter.IsActive)
                        kernel.EmitLocal(emitter.transform.position, emitter.EmissionRate, 0.7f, 5.2f, 4.5f, 1u, step);
                }
                remaining -= step;
            }
        }

        public void Register(SimObject simObject, Collider collider)
        {
            simObject.ObjectId = nextObjectId++;
            objects.Add(simObject);
            objectsById[simObject.ObjectId] = simObject;
            if (collider != null)
                objectsByCollider[collider] = simObject;
            if (simObject is MagneticFieldObject magnet)
                magnets.Add(magnet);
            if (simObject is SlowZone zone)
                slowZones.Add(zone);
            if (simObject is SecondaryEmitterObject emitter)
                secondaryEmitters.Add(emitter);
        }

        public void Unregister(SimObject simObject)
        {
            if (simObject == null)
                return;
            objects.Remove(simObject);
            magnets.Remove(simObject as MagneticFieldObject);
            slowZones.Remove(simObject as SlowZone);
            secondaryEmitters.Remove(simObject as SecondaryEmitterObject);
            objectsById.Remove(simObject.ObjectId);
            Collider[] colliders = simObject.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                objectsByCollider.Remove(colliders[i]);
        }

        public void ClearAndReset()
        {
            kernel.Reset();
            objects.Clear(); magnets.Clear(); slowZones.Clear(); secondaryEmitters.Clear();
            objectsById.Clear(); objectsByCollider.Clear(); nextObjectId = 1;
            if (SceneRoot != null)
                Destroy(SceneRoot.gameObject);
            CreateSceneRoot();
            SimulationChanged?.Invoke();
        }

        public void NotifyChanged() => SimulationChanged?.Invoke();

        public Vector3 SampleMagneticField(Vector3 position)
        {
            Vector3 result = Vector3.zero;
            for (int i = 0; i < magnets.Count; i++)
                if (magnets[i] != null)
                    result += magnets[i].MagneticField(position);
            return result;
        }

        public float SampleSpeedMultiplier(Vector3 position)
        {
            float multiplier = 1f;
            for (int i = 0; i < slowZones.Count; i++)
                if (slowZones[i] != null)
                    multiplier = Mathf.Min(multiplier, slowZones[i].SpeedMultiplier(position));
            return multiplier;
        }

        public bool CastParticle(Vector3 origin, Vector3 displacement, out ParticleCollision collision)
        {
            float distance = displacement.magnitude;
            if (Physics.Raycast(origin, displacement / distance, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore) && objectsByCollider.TryGetValue(hit.collider, out SimObject simObject))
            {
                collision = new ParticleCollision(simObject.ObjectId, hit.point, hit.normal);
                return true;
            }
            collision = default;
            return false;
        }

        public bool ResolveCollision(ref ParticleState particle, in ParticleCollision collision)
        {
            return objectsById.TryGetValue(collision.ObjectId, out SimObject simObject)
                ? simObject.ResolveParticle(ref particle, collision.Point, collision.Normal, this)
                : true;
        }

        public SourceSettings GetSource() => kernel.PrimarySource;
        public void SetSource(SourceSettings settings)
        {
            settings.Direction = settings.Direction.sqrMagnitude < 0.001f ? Vector3.right : settings.Direction.normalized;
            kernel.PrimarySource = settings;
            SimulationChanged?.Invoke();
        }

        public void SetSourceSilently(SourceSettings settings)
        {
            settings.Direction = settings.Direction.sqrMagnitude < 0.001f ? Vector3.right : settings.Direction.normalized;
            kernel.PrimarySource = settings;
        }

        private void CreateSceneRoot()
        {
            GameObject root = new GameObject("Preset Scene Root");
            root.transform.SetParent(transform, false);
            SceneRoot = root.transform;
        }
    }
}
