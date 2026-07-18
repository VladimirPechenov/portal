using System.Collections;
using UnityEngine;

public class WorldReconstructionManager : MonoBehaviour
{
    private static readonly int CenterId = Shader.PropertyToID("_ReconstructionCenter");
    private static readonly int ProgressId = Shader.PropertyToID("_WorldReconstructionProgress");
    private static readonly int RadiusId = Shader.PropertyToID("_WorldReconstructionRadius");
    private static readonly int FrontWidthId = Shader.PropertyToID("_WorldReconstructionFrontWidth");
    private static readonly int GridColorId = Shader.PropertyToID("_WorldReconstructionGridColor");
    private static readonly int GlowColorId = Shader.PropertyToID("_WorldReconstructionGlowColor");
    private static readonly int GridScaleId = Shader.PropertyToID("_WorldReconstructionGridScale");
    private static readonly int NoiseStrengthId = Shader.PropertyToID("_WorldReconstructionNoiseStrength");

    [SerializeField] private float duration = 1.6f;
    [SerializeField] private float startDelay = 0.12f;
    [SerializeField] private float maxRadius = 55f;
    [SerializeField] private float waveFrontWidth = 4.5f;
    [SerializeField] private float gridScale = 7f;
    [SerializeField] private float noiseStrength = 0.35f;
    [SerializeField] private Color gridColor = new Color(0f, 1f, 0.55f, 1f);
    [SerializeField] private Color glowColor = new Color(0.2f, 0.9f, 1f, 1f);
    [SerializeField] private ParticleSystem reconstructionParticles;
    [SerializeField] private int particleBurstCount = 140;

    private Coroutine reconstructionRoutine;

    public bool IsReconstructing
    {
        get { return reconstructionRoutine != null; }
    }

    private void Awake()
    {
        // В обычном состоянии мир полностью собран и выглядит как стандартное окружение.
        ApplyGlobals(Vector3.zero, 1f, maxRadius);
    }

    public IEnumerator PlayReconstruction(Vector3 center)
    {
        if (reconstructionRoutine != null)
        {
            StopCoroutine(reconstructionRoutine);
        }

        reconstructionRoutine = StartCoroutine(ReconstructionRoutine(center));
        yield return reconstructionRoutine;
    }

    public void StartReconstruction(Vector3 center)
    {
        if (reconstructionRoutine != null)
        {
            StopCoroutine(reconstructionRoutine);
        }

        reconstructionRoutine = StartCoroutine(ReconstructionRoutine(center));
    }

    public IEnumerator WaitForCompletion()
    {
        while (reconstructionRoutine != null)
        {
            yield return null;
        }
    }

    private IEnumerator ReconstructionRoutine(Vector3 center)
    {
        float safeDuration = Mathf.Max(0.01f, duration);
        float safeRadius = Mathf.Max(0.01f, maxRadius);

        ApplyGlobals(center, 0f, 0f);
        PlayParticles(center);

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        float elapsed = 0f;
        while (elapsed < safeDuration)
        {
            float linearProgress = elapsed / safeDuration;
            float easedProgress = Mathf.SmoothStep(0f, 1f, linearProgress);
            float radius = safeRadius * easedProgress;

            ApplyGlobals(center, linearProgress, radius);

            elapsed += Time.deltaTime;
            yield return null;
        }

        ApplyGlobals(center, 1f, safeRadius);
        StopParticles();
        reconstructionRoutine = null;
    }

    private void ApplyGlobals(Vector3 center, float progress, float radius)
    {
        Shader.SetGlobalVector(CenterId, new Vector4(center.x, center.y, center.z, 1f));
        Shader.SetGlobalFloat(ProgressId, Mathf.Clamp01(progress));
        Shader.SetGlobalFloat(RadiusId, radius);
        Shader.SetGlobalFloat(FrontWidthId, Mathf.Max(0.01f, waveFrontWidth));
        Shader.SetGlobalColor(GridColorId, gridColor);
        Shader.SetGlobalColor(GlowColorId, glowColor);
        Shader.SetGlobalFloat(GridScaleId, Mathf.Max(0.01f, gridScale));
        Shader.SetGlobalFloat(NoiseStrengthId, Mathf.Clamp01(noiseStrength));
    }

    private void PlayParticles(Vector3 center)
    {
        if (reconstructionParticles == null)
        {
            return;
        }

        reconstructionParticles.transform.position = center;
        reconstructionParticles.Clear();
        reconstructionParticles.Play();
        reconstructionParticles.Emit(Mathf.Max(0, particleBurstCount));
    }

    private void StopParticles()
    {
        if (reconstructionParticles == null)
        {
            return;
        }

        reconstructionParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }
}
