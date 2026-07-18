using System.Collections;
using UnityEngine;

public class PortalVisualEffect : MonoBehaviour
{
    private static readonly int ActivationProgressId = Shader.PropertyToID("_ActivationProgress");
    private static readonly int MainColorId = Shader.PropertyToID("_MainColor");
    private static readonly int SecondaryColorId = Shader.PropertyToID("_SecondaryColor");
    private static readonly int EmissionIntensityId = Shader.PropertyToID("_EmissionIntensity");
    private static readonly int SpeedId = Shader.PropertyToID("_Speed");
    private static readonly int PulseStrengthId = Shader.PropertyToID("_PulseStrength");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

    [SerializeField] private Renderer[] portalRenderers;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private ParticleSystem[] energyParticles;
    [SerializeField] private Color mainColor = new Color(0f, 0.85f, 1f, 1f);
    [SerializeField] private Color secondaryColor = new Color(1f, 0.2f, 0.95f, 1f);
    [SerializeField] private float idleEmissionIntensity = 3f;
    [SerializeField] private float activeEmissionMultiplier = 2.2f;
    [SerializeField] private float idleAnimationSpeed = 1.8f;
    [SerializeField] private float activeSpeedMultiplier = 2.4f;
    [SerializeField] private float idlePulseStrength = 0.35f;
    [SerializeField] private float activePulseStrength = 1.2f;
    [SerializeField] private float opacity = 0.85f;
    [SerializeField] private float activationDuration = 0.35f;
    [SerializeField] private float fadeOutDuration = 0.45f;
    [SerializeField] private float idlePulseAmount = 0.04f;
    [SerializeField] private float idlePulseSpeed = 2.2f;
    [SerializeField] private float activeScalePulseAmount = 0.08f;
    [SerializeField] private float idleParticleRate = 22f;
    [SerializeField] private float activeParticleRate = 90f;
    [SerializeField] private float idleParticleSimulationSpeed = 1f;
    [SerializeField] private float activeParticleSimulationSpeed = 2.2f;
    [SerializeField] private int activationBurstCount = 18;

    private MaterialPropertyBlock propertyBlock;
    private Coroutine fadeRoutine;
    private Vector3 initialVisualScale;
    private float activationProgress;

    public float ActivationDuration
    {
        get { return Mathf.Max(0.01f, activationDuration); }
    }

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (portalRenderers == null || portalRenderers.Length == 0)
        {
            portalRenderers = GetComponentsInChildren<Renderer>();
        }

        if (visualRoot == null && portalRenderers != null && portalRenderers.Length > 0)
        {
            visualRoot = portalRenderers[0].transform;
        }

        if (energyParticles == null || energyParticles.Length == 0)
        {
            energyParticles = GetComponentsInChildren<ParticleSystem>();
        }

        if (visualRoot != null)
        {
            initialVisualScale = visualRoot.localScale;
        }

        ApplyProperties(0f);
    }

    private void Update()
    {
        // Лёгкая пульсация делает портал заметным даже до активации.
        if (visualRoot == null)
        {
            return;
        }

        float scalePulseAmount = Mathf.Lerp(idlePulseAmount, activeScalePulseAmount, activationProgress);
        float pulse = 1f + Mathf.Sin(Time.time * idlePulseSpeed) * scalePulseAmount;
        visualRoot.localScale = initialVisualScale * pulse;
    }

    public IEnumerator PlayActivation()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        EmitActivationBurst();

        float duration = ActivationDuration;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            activationProgress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            ApplyProperties(activationProgress);
            elapsed += Time.deltaTime;
            yield return null;
        }

        activationProgress = 1f;
        ApplyProperties(activationProgress);
    }

    public void FadeOutActivation()
    {
        if (!isActiveAndEnabled)
        {
            ApplyProperties(0f);
            return;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator FadeOutRoutine()
    {
        float duration = Mathf.Max(0.01f, fadeOutDuration);
        float startProgress = activationProgress;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            activationProgress = Mathf.SmoothStep(startProgress, 0f, t);
            ApplyProperties(activationProgress);
            elapsed += Time.deltaTime;
            yield return null;
        }

        activationProgress = 0f;
        ApplyProperties(0f);
        fadeRoutine = null;
    }

    private void ApplyProperties(float progress)
    {
        if (propertyBlock == null)
        {
            propertyBlock = new MaterialPropertyBlock();
        }

        if (portalRenderers == null)
        {
            return;
        }

        float boostedProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
        Color currentMainColor = Color.Lerp(mainColor, secondaryColor, boostedProgress * 0.25f);
        Color currentSecondaryColor = Color.Lerp(secondaryColor, Color.white, boostedProgress * 0.35f);
        float emission = idleEmissionIntensity * Mathf.Lerp(1f, activeEmissionMultiplier, boostedProgress);
        float speed = idleAnimationSpeed * Mathf.Lerp(1f, activeSpeedMultiplier, boostedProgress);
        float pulseStrength = Mathf.Lerp(idlePulseStrength, activePulseStrength, boostedProgress);

        for (int i = 0; i < portalRenderers.Length; i++)
        {
            Renderer portalRenderer = portalRenderers[i];
            if (portalRenderer == null)
            {
                continue;
            }

            // MaterialPropertyBlock меняет параметры только у этого экземпляра портала.
            portalRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(ActivationProgressId, progress);
            propertyBlock.SetColor(MainColorId, currentMainColor);
            propertyBlock.SetColor(SecondaryColorId, currentSecondaryColor);
            propertyBlock.SetFloat(EmissionIntensityId, emission);
            propertyBlock.SetFloat(SpeedId, speed);
            propertyBlock.SetFloat(PulseStrengthId, pulseStrength);
            propertyBlock.SetFloat(OpacityId, opacity);
            portalRenderer.SetPropertyBlock(propertyBlock);
        }

        ApplyParticleBoost(boostedProgress);
    }

    private void ApplyParticleBoost(float progress)
    {
        if (energyParticles == null)
        {
            return;
        }

        float particleRate = Mathf.Lerp(idleParticleRate, activeParticleRate, progress);
        float simulationSpeed = Mathf.Lerp(idleParticleSimulationSpeed, activeParticleSimulationSpeed, progress);

        for (int i = 0; i < energyParticles.Length; i++)
        {
            ParticleSystem particles = energyParticles[i];
            if (particles == null)
            {
                continue;
            }

            // Модули ParticleSystem - структуры, поэтому меняем их только здесь, а не ищем каждый кадр.
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = particleRate;

            ParticleSystem.MainModule main = particles.main;
            main.simulationSpeed = simulationSpeed;
        }
    }

    private void EmitActivationBurst()
    {
        if (energyParticles == null || activationBurstCount <= 0)
        {
            return;
        }

        for (int i = 0; i < energyParticles.Length; i++)
        {
            ParticleSystem particles = energyParticles[i];
            if (particles == null)
            {
                continue;
            }

            // Короткий импульс делает момент запуска телепортации читаемым.
            particles.Emit(activationBurstCount);
        }
    }
}
