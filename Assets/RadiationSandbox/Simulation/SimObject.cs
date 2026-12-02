using RadiationSandbox.Core;
using UnityEngine;

namespace RadiationSandbox.Simulation
{
    public sealed class RadiationSourceHandle : SimObject
    {
        private RadiationSimulationWorld world;
        public override string DisplayName => "Центральный излучатель";

        public void Configure(RadiationSimulationWorld simulationWorld)
        {
            world = simulationWorld;
        }

        private void LateUpdate()
        {
            if (world == null || world.Kernel == null)
                return;
            SourceSettings settings = world.GetSource();
            settings.Position = transform.position + transform.right * 0.95f;
            settings.Direction = transform.right;
            world.SetSourceSilently(settings);
        }
    }

    public abstract class SimObject : MonoBehaviour
    {
        public int ObjectId { get; internal set; } = -1;
        public abstract string DisplayName { get; }
        public virtual string PrimaryPropertyName => string.Empty;
        public virtual float PrimaryProperty { get => 0f; set { } }
        public virtual Vector2 PrimaryRange => new Vector2(0f, 1f);
        public virtual string SecondaryPropertyName => string.Empty;
        public virtual float SecondaryProperty { get => 0f; set { } }
        public virtual Vector2 SecondaryRange => new Vector2(0f, 1f);
        public virtual bool HasToggle => false;
        public virtual string ToggleName => string.Empty;
        public virtual bool ToggleValue { get => false; set { } }
        public virtual bool Draggable => true;
        public float SizeMultiplier { get; private set; } = 1f;

        public virtual bool ResolveParticle(ref ParticleState particle, Vector3 point, Vector3 normal, RadiationSimulationWorld world)
        {
            particle.Position = point + particle.Velocity.normalized * 0.03f;
            return true;
        }

        public virtual Vector3 MagneticField(Vector3 worldPosition) => Vector3.zero;
        public virtual float SpeedMultiplier(Vector3 worldPosition) => 1f;

        public virtual void SetSizeMultiplier(float value)
        {
            value = Mathf.Clamp(value, 0.5f, 2f);
            float ratio = value / Mathf.Max(0.001f, SizeMultiplier);
            transform.localScale *= ratio;
            SizeMultiplier = value;
        }
    }

    public sealed class OpaqueBarrier : SimObject
    {
        public override string DisplayName => "Глухая преграда";
        public override string PrimaryPropertyName => "Толщина";
        public override float PrimaryProperty { get => transform.localScale.x; set => transform.localScale = new Vector3(value, transform.localScale.y, transform.localScale.z); }
        public override Vector2 PrimaryRange => new Vector2(0.4f, 2.5f);
        public override bool ResolveParticle(ref ParticleState particle, Vector3 point, Vector3 normal, RadiationSimulationWorld world) => false;
    }

    public sealed class AttenuatingBarrier : SimObject
    {
        [SerializeField] private float density = 2.3f;
        [SerializeField] private float attenuationCoefficient = 0.55f;
        [SerializeField] private float thickness = 0.7f;

        public override string DisplayName => "Настраиваемый экран";
        public override string PrimaryPropertyName => "Плотность";
        public override float PrimaryProperty { get => density; set => density = Mathf.Max(0.05f, value); }
        public override Vector2 PrimaryRange => new Vector2(0.2f, 5f);
        public override string SecondaryPropertyName => "Толщина";
        public override float SecondaryProperty { get => thickness; set { thickness = Mathf.Max(0.1f, value); UpdateThickness(); } }
        public override Vector2 SecondaryRange => new Vector2(0.1f, 2.5f);

        public void Configure(float newDensity, float newThickness, float coefficient = 0.55f)
        {
            density = newDensity;
            thickness = newThickness;
            attenuationCoefficient = coefficient;
            UpdateThickness();
        }

        public override bool ResolveParticle(ref ParticleState particle, Vector3 point, Vector3 normal, RadiationSimulationWorld world)
        {
            float transmission = Mathf.Exp(-attenuationCoefficient * density * thickness);
            particle.Energy *= transmission;
            Vector3 direction = particle.Velocity.normalized;
            particle.Position = point + direction * (thickness * transform.lossyScale.x + 0.06f);
            return particle.Energy > 0.00005f;
        }

        private void UpdateThickness()
        {
            Vector3 scale = transform.localScale;
            scale.x = thickness;
            transform.localScale = scale;
        }
    }

    public sealed class ReflectionMirror : SimObject
    {
        [SerializeField] private float reflectivity = 0.92f;
        public override string DisplayName => "Зеркало отражения";
        public override string PrimaryPropertyName => "Отражение";
        public override float PrimaryProperty { get => reflectivity; set => reflectivity = Mathf.Clamp(value, 0.1f, 1f); }
        public override Vector2 PrimaryRange => new Vector2(0.1f, 1f);

        public override bool ResolveParticle(ref ParticleState particle, Vector3 point, Vector3 normal, RadiationSimulationWorld world)
        {
            particle.Velocity = Vector3.Reflect(particle.Velocity, normal).normalized * particle.Velocity.magnitude;
            particle.Energy *= reflectivity;
            particle.Position = point + normal * 0.045f;
            return particle.Energy > 0.00005f;
        }
    }

    public sealed class MagneticFieldObject : SimObject
    {
        [SerializeField] private float strength = 2.5f;
        [SerializeField] private float radius = 4f;
        [SerializeField] private bool fieldEnabled = true;

        public override string DisplayName => "Электромагнит";
        public override string PrimaryPropertyName => "Сила поля";
        public override float PrimaryProperty { get => strength; set => strength = Mathf.Max(0f, value); }
        public override Vector2 PrimaryRange => new Vector2(0f, 8f);
        public override string SecondaryPropertyName => "Радиус поля";
        public override float SecondaryProperty { get => radius; set => radius = Mathf.Max(0.5f, value); }
        public override Vector2 SecondaryRange => new Vector2(0.5f, 8f);
        public override bool HasToggle => true;
        public override string ToggleName => "Поле включено";
        public override bool ToggleValue { get => fieldEnabled; set => fieldEnabled = value; }

        public void Configure(float newStrength, float newRadius, bool enabled)
        {
            strength = newStrength;
            radius = newRadius;
            fieldEnabled = enabled;
        }

        public override Vector3 MagneticField(Vector3 worldPosition)
        {
            if (!fieldEnabled)
                return Vector3.zero;
            float distance = Vector3.Distance(transform.position, worldPosition);
            if (distance > radius)
                return Vector3.zero;
            float falloff = 1f / (1f + distance * distance * 0.42f);
            return transform.up * (strength * falloff);
        }
    }

    public sealed class SlowZone : SimObject
    {
        [SerializeField] private Vector3 zoneSize = new Vector3(4f, 3f, 4f);
        [SerializeField, Range(0.05f, 1f)] private float speedFactor = 0.35f;

        public override string DisplayName => "Газовый замедлитель";
        public override string PrimaryPropertyName => "Коэффициент скорости";
        public override float PrimaryProperty { get => speedFactor; set => speedFactor = Mathf.Clamp(value, 0.05f, 1f); }
        public override Vector2 PrimaryRange => new Vector2(0.05f, 1f);
        public override string SecondaryPropertyName => "Размер зоны";
        public override float SecondaryProperty { get => zoneSize.x; set { zoneSize = Vector3.one * Mathf.Max(1f, value); UpdateCollider(); } }
        public override Vector2 SecondaryRange => new Vector2(1f, 8f);

        public void Configure(Vector3 size, float factor)
        {
            zoneSize = size;
            speedFactor = factor;
            UpdateCollider();
        }

        public override float SpeedMultiplier(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            Vector3 half = zoneSize * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z ? speedFactor : 1f;
        }

        private void UpdateCollider()
        {
            BoxCollider collider = GetComponent<BoxCollider>();
            if (collider != null)
                collider.size = zoneSize;
        }
    }

    public sealed class DosimeterSphere : SimObject
    {
        [SerializeField] private float accumulatedDose;
        [SerializeField] private float displayMaximum = 4f;
        private Renderer doseRenderer;
        private MaterialPropertyBlock propertyBlock;

        public override string DisplayName => "Сфера-дозиметр";
        public override string PrimaryPropertyName => "Предел шкалы";
        public override float PrimaryProperty { get => displayMaximum; set => displayMaximum = Mathf.Max(0.1f, value); }
        public override Vector2 PrimaryRange => new Vector2(0.5f, 15f);
        public float Dose => accumulatedDose;

        public void Configure(Renderer targetRenderer, float maxDose)
        {
            propertyBlock = new MaterialPropertyBlock();
            doseRenderer = targetRenderer;
            displayMaximum = maxDose;
            UpdateColor();
        }

        public override bool ResolveParticle(ref ParticleState particle, Vector3 point, Vector3 normal, RadiationSimulationWorld world)
        {
            float inverseSquare = 1f / Mathf.Max(0.25f, particle.DistanceFromSource * particle.DistanceFromSource);
            accumulatedDose += particle.Energy * inverseSquare * 850f;
            particle.Position = point + particle.Velocity.normalized * 0.08f;
            UpdateColor();
            return true;
        }

        public void ResetDose()
        {
            accumulatedDose = 0f;
            UpdateColor();
        }

        private void UpdateColor()
        {
            if (doseRenderer == null)
                return;
            float t = Mathf.Clamp01(accumulatedDose / displayMaximum);
            Color color = t < 0.5f
                ? Color.Lerp(new Color(0.05f, 0.85f, 1f), new Color(1f, 0.84f, 0.05f), t * 2f)
                : Color.Lerp(new Color(1f, 0.84f, 0.05f), new Color(1f, 0.08f, 0.03f), (t - 0.5f) * 2f);
            doseRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_Color", color);
            doseRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    public sealed class SecondaryEmitterObject : SimObject
    {
        [SerializeField] private float accumulatedDose;
        [SerializeField] private float criticalDose = 2.2f;
        [SerializeField] private float localEmissionRate = 280f;
        [SerializeField] private bool active;

        public override string DisplayName => "Графитовый вторичный источник";
        public override string PrimaryPropertyName => "Критическая доза";
        public override float PrimaryProperty { get => criticalDose; set => criticalDose = Mathf.Max(0.1f, value); }
        public override Vector2 PrimaryRange => new Vector2(0.2f, 10f);
        public override string SecondaryPropertyName => "Вторичная интенсивность";
        public override float SecondaryProperty { get => localEmissionRate; set => localEmissionRate = Mathf.Max(10f, value); }
        public override Vector2 SecondaryRange => new Vector2(10f, 900f);
        public override bool HasToggle => true;
        public override string ToggleName => active ? "Вторичная эмиссия активна" : "Ожидание критической дозы";
        public override bool ToggleValue { get => active; set => active = value; }
        public bool IsActive => active;
        public float EmissionRate => localEmissionRate;

        public override bool ResolveParticle(ref ParticleState particle, Vector3 point, Vector3 normal, RadiationSimulationWorld world)
        {
            float inverseSquare = 1f / Mathf.Max(0.25f, particle.DistanceFromSource * particle.DistanceFromSource);
            accumulatedDose += particle.Energy * inverseSquare * 1050f;
            if (accumulatedDose >= criticalDose)
                active = true;
            particle.Energy *= 0.55f;
            particle.Position = point + particle.Velocity.normalized * 1.05f;
            return particle.Energy > 0.00005f;
        }

        public void ResetDose()
        {
            accumulatedDose = 0f;
            active = false;
        }
    }
}
