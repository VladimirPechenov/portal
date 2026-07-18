using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PortalTransitionEffect : MonoBehaviour
{
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int FlashId = Shader.PropertyToID("_Flash");
    private static readonly int SwirlId = Shader.PropertyToID("_Swirl");

    [SerializeField] private Camera targetCamera;
    [SerializeField] private CanvasGroup overlayGroup;
    [SerializeField] private Image overlayImage;
    [SerializeField] private Material overlayMaterial;
    [SerializeField] private float collapseDuration = 0.35f;
    [SerializeField] private float releaseDuration = 0.45f;
    [SerializeField] private float peakHoldDuration = 0.08f;
    [SerializeField] private float fovKick = 18f;
    [SerializeField] private float shakeStrength = 0.08f;
    [SerializeField] private float overlayMaxAlpha = 1f;
    [SerializeField] private float overlayMaxScale = 1.18f;

    private Material overlayMaterialInstance;
    private Vector3 cameraInitialLocalPosition;
    private float cameraInitialFov;

    private void Awake()
    {
        if (targetCamera != null)
        {
            cameraInitialLocalPosition = targetCamera.transform.localPosition;
            cameraInitialFov = targetCamera.fieldOfView;
        }

        if (overlayImage != null && overlayMaterial != null)
        {
            overlayMaterialInstance = Instantiate(overlayMaterial);
            overlayImage.material = overlayMaterialInstance;
        }

        SetOverlay(0f, 0f, 0f);
    }

    public IEnumerator PlayTransition(Action onPeak)
    {
        if (targetCamera == null || overlayGroup == null || overlayImage == null)
        {
            onPeak?.Invoke();
            yield break;
        }

        if (cameraInitialFov <= 0f)
        {
            cameraInitialFov = targetCamera.fieldOfView;
            cameraInitialLocalPosition = targetCamera.transform.localPosition;
        }

        overlayGroup.gameObject.SetActive(true);

        float collapseTime = Mathf.Max(0.01f, collapseDuration);
        float elapsed = 0f;
        while (elapsed < collapseTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / collapseTime);
            ApplyCameraDistortion(t);
            SetOverlay(t, Mathf.Sin(t * Mathf.PI), t * 1.5f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        ApplyCameraDistortion(1f);
        SetOverlay(1f, 1f, 1.5f);
        onPeak?.Invoke();

        if (peakHoldDuration > 0f)
        {
            yield return new WaitForSeconds(peakHoldDuration);
        }

        float releaseTime = Mathf.Max(0.01f, releaseDuration);
        elapsed = 0f;
        while (elapsed < releaseTime)
        {
            float t = Mathf.SmoothStep(1f, 0f, elapsed / releaseTime);
            ApplyCameraDistortion(t);
            SetOverlay(t, t, 1.5f + (1f - t) * 0.8f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        ApplyCameraDistortion(0f);
        SetOverlay(0f, 0f, 0f);
        overlayGroup.gameObject.SetActive(false);
    }

    private void ApplyCameraDistortion(float strength)
    {
        if (targetCamera == null)
        {
            return;
        }

        float shakeX = (Mathf.PerlinNoise(Time.time * 31f, 0.17f) - 0.5f) * shakeStrength * strength;
        float shakeY = (Mathf.PerlinNoise(0.37f, Time.time * 29f) - 0.5f) * shakeStrength * strength;
        targetCamera.transform.localPosition = cameraInitialLocalPosition + new Vector3(shakeX, shakeY, 0f);

        // Перенос происходит на пике эффекта, поэтому FOV тоже усиливается к пику.
        float fovStrength = 1f - Mathf.Pow(1f - Mathf.Clamp01(strength), 3f);
        targetCamera.fieldOfView = cameraInitialFov + fovKick * fovStrength;
    }

    private void SetOverlay(float progress, float flash, float swirl)
    {
        if (overlayGroup != null)
        {
            overlayGroup.alpha = Mathf.Clamp01(progress) * overlayMaxAlpha;
        }

        if (overlayImage != null)
        {
            float scale = Mathf.Lerp(1f, overlayMaxScale, Mathf.Clamp01(progress));
            overlayImage.rectTransform.localScale = Vector3.one * scale;
        }

        if (overlayMaterialInstance != null)
        {
            overlayMaterialInstance.SetFloat(ProgressId, Mathf.Clamp01(progress));
            overlayMaterialInstance.SetFloat(FlashId, Mathf.Clamp01(flash));
            overlayMaterialInstance.SetFloat(SwirlId, swirl);
        }
    }
}
