using UnityEngine;

/// <summary>
/// Keeps only the area occupied by the player active after a portal transition.
/// The destination is enabled at the hidden peak of the screen transition, then
/// the previous area is disabled after teleport cleanup has completed.
/// </summary>
public sealed class PortalAreaManager : MonoBehaviour
{
    [SerializeField] private GameObject[] areas;
    [SerializeField] private GameObject initialArea;

    public string ActiveAreaName { get; private set; }

    private void Awake()
    {
        GameObject area = initialArea != null ? initialArea : FindFirstValidArea();
        if (area != null) SetExclusiveArea(area);
    }

    public void PrepareDestination(Transform destination)
    {
        GameObject destinationArea = FindAreaContaining(destination);
        if (destinationArea != null && !destinationArea.activeSelf)
        {
            destinationArea.SetActive(true);
        }
    }

    public void KeepOnlyDestination(Transform destination)
    {
        GameObject destinationArea = FindAreaContaining(destination);
        if (destinationArea != null) SetExclusiveArea(destinationArea);
    }

    private void SetExclusiveArea(GameObject activeArea)
    {
        if (areas == null) return;

        for (int i = 0; i < areas.Length; i++)
        {
            GameObject area = areas[i];
            if (area != null) area.SetActive(area == activeArea);
        }

        ActiveAreaName = activeArea.name;
    }

    private GameObject FindAreaContaining(Transform target)
    {
        if (target == null || areas == null) return null;

        for (int i = 0; i < areas.Length; i++)
        {
            GameObject area = areas[i];
            if (area != null && (target == area.transform || target.IsChildOf(area.transform)))
                return area;
        }

        return null;
    }

    private GameObject FindFirstValidArea()
    {
        if (areas == null) return null;
        for (int i = 0; i < areas.Length; i++)
            if (areas[i] != null) return areas[i];
        return null;
    }
}
