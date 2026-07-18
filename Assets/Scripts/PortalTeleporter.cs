using System.Collections.Generic;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PortalTeleporter : MonoBehaviour
{
    [SerializeField] private Transform targetPoint;
    [SerializeField] private Transform holdPoint;
    [SerializeField] private float cooldownSeconds = 1f;
    [SerializeField] private float pullToPortalDuration = 0.18f;
    [SerializeField] private PortalVisualEffect visualEffect;
    [SerializeField] private PortalTransitionEffect transitionEffect;
    [SerializeField] private WorldReconstructionManager reconstructionManager;
    [SerializeField] private PortalAreaManager areaManager;

    private static readonly Dictionary<int, float> NextAllowedTeleportTimeByPlayer = new Dictionary<int, float>();
    private static readonly HashSet<int> PlayersInTeleportSequence = new HashSet<int>();

    private void Reset()
    {
        Collider portalCollider = GetComponent<Collider>();
        portalCollider.isTrigger = true;

        if (visualEffect == null)
        {
            visualEffect = GetComponent<PortalVisualEffect>();
        }
    }

    private void Awake()
    {
        // Портал должен быть триггером, иначе OnTriggerEnter не будет работать как точка перехода.
        Collider portalCollider = GetComponent<Collider>();
        portalCollider.isTrigger = true;

        if (areaManager == null)
        {
            areaManager = FindFirstObjectByType<PortalAreaManager>();
        }
    }

    private void OnEnable()
    {
        if (areaManager == null)
        {
            areaManager = FindFirstObjectByType<PortalAreaManager>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        GameObject playerObject = GetPlayerObject(other);
        if (playerObject == null || !playerObject.CompareTag("Player"))
        {
            return;
        }

        if (targetPoint == null)
        {
            Debug.LogWarning($"У портала '{name}' не назначена точка выхода.", this);
            return;
        }

        int playerId = playerObject.GetInstanceID();
        if (IsOnCooldown(playerId))
        {
            return;
        }

        NextAllowedTeleportTimeByPlayer[playerId] = Time.time + Mathf.Max(0f, cooldownSeconds);
        PlayersInTeleportSequence.Add(playerId);
        StartCoroutine(TeleportSequence(other, playerObject, playerId));
    }

    private IEnumerator TeleportSequence(Collider playerCollider, GameObject playerObject, int playerId)
    {
        SimplePlayerController playerController = playerObject.GetComponent<SimplePlayerController>();
        if (playerController != null)
        {
            playerController.EnableControl(false);
        }

        Rigidbody playerRigidbody = playerCollider.attachedRigidbody;
        StopRigidbody(playerRigidbody);

        if (visualEffect != null)
        {
            StartCoroutine(visualEffect.PlayActivation());
        }

        yield return PullPlayerToPortal(playerObject.transform, playerRigidbody);

        bool teleported = false;
        bool reconstructionStarted = false;
        if (transitionEffect != null)
        {
            yield return transitionEffect.PlayTransition(() =>
            {
                if (playerCollider != null)
                {
                    if (areaManager != null) areaManager.PrepareDestination(targetPoint);
                    TeleportPlayer(playerCollider);
                    teleported = true;
                    reconstructionStarted = StartWorldReconstruction();
                }
            });
        }
        else if (playerCollider != null)
        {
            if (areaManager != null) areaManager.PrepareDestination(targetPoint);
            TeleportPlayer(playerCollider);
            teleported = true;
            if (reconstructionManager != null)
            {
                yield return reconstructionManager.PlayReconstruction(targetPoint.position);
                reconstructionStarted = true;
            }
        }

        if (reconstructionStarted && reconstructionManager != null)
        {
            yield return reconstructionManager.WaitForCompletion();
        }

        if (visualEffect != null)
        {
            visualEffect.FadeOutActivation();
        }

        if (playerController != null)
        {
            playerController.EnableControl(true);
        }

        if (teleported)
        {
            NextAllowedTeleportTimeByPlayer[playerId] = Time.time + Mathf.Max(0f, cooldownSeconds);
        }

        PlayersInTeleportSequence.Remove(playerId);

        // Final state switch happens last because this component belongs to the source area.
        // Deactivating it earlier would stop the coroutine before cleanup and control restoration.
        if (teleported && areaManager != null)
        {
            if (visualEffect != null)
            {
                visualEffect.ResetVisualState();
            }

            areaManager.KeepOnlyDestination(targetPoint);
        }
    }

    private bool IsOnCooldown(int playerId)
    {
        return PlayersInTeleportSequence.Contains(playerId)
            || NextAllowedTeleportTimeByPlayer.TryGetValue(playerId, out float nextAllowedTime) && Time.time < nextAllowedTime;
    }

    private GameObject GetPlayerObject(Collider other)
    {
        if (other.attachedRigidbody != null)
        {
            return other.attachedRigidbody.gameObject;
        }

        return other.gameObject;
    }

    private IEnumerator PullPlayerToPortal(Transform playerTransform, Rigidbody playerRigidbody)
    {
        if (holdPoint == null || playerTransform == null)
        {
            yield break;
        }

        Vector3 startPosition = playerTransform.position;
        Quaternion startRotation = playerTransform.rotation;
        float duration = Mathf.Max(0.01f, pullToPortalDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            Vector3 nextPosition = Vector3.Lerp(startPosition, holdPoint.position, t);
            Quaternion nextRotation = Quaternion.Slerp(startRotation, holdPoint.rotation, t);

            if (playerRigidbody != null)
            {
                playerRigidbody.MovePosition(nextPosition);
                playerRigidbody.MoveRotation(nextRotation);
                StopRigidbody(playerRigidbody);
            }
            else
            {
                playerTransform.SetPositionAndRotation(nextPosition, nextRotation);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (playerRigidbody != null)
        {
            playerRigidbody.position = holdPoint.position;
            playerRigidbody.rotation = holdPoint.rotation;
            StopRigidbody(playerRigidbody);
        }
        else
        {
            playerTransform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation);
        }
    }

    private bool StartWorldReconstruction()
    {
        if (reconstructionManager == null)
        {
            return false;
        }

        reconstructionManager.StartReconstruction(targetPoint.position);
        return true;
    }

    private void TeleportPlayer(Collider playerCollider)
    {
        Transform playerTransform = playerCollider.transform;
        CharacterController characterController = playerCollider.GetComponent<CharacterController>();
        Rigidbody playerRigidbody = playerCollider.attachedRigidbody;

        // CharacterController временно отключается, чтобы Unity не вернула игрока назад из-за коллизий.
        bool characterControllerWasEnabled = characterController != null && characterController.enabled;
        if (characterControllerWasEnabled)
        {
            characterController.enabled = false;
        }

        if (playerRigidbody != null)
        {
            playerRigidbody.position = targetPoint.position;
            playerRigidbody.rotation = targetPoint.rotation;
            StopRigidbody(playerRigidbody);
        }
        else
        {
            playerTransform.SetPositionAndRotation(targetPoint.position, targetPoint.rotation);
        }

        if (characterControllerWasEnabled)
        {
            characterController.enabled = true;
        }
    }

    private void StopRigidbody(Rigidbody playerRigidbody)
    {
        if (playerRigidbody == null)
        {
            return;
        }

#if UNITY_6000_0_OR_NEWER
        playerRigidbody.linearVelocity = Vector3.zero;
#else
        playerRigidbody.velocity = Vector3.zero;
#endif
        playerRigidbody.angularVelocity = Vector3.zero;
    }
}
