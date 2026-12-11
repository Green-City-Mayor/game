using Buildings;
using UnityEngine;

public class ConstructionVisual : MonoBehaviour, IConstructionVisual
{
    [SerializeField] private Transform visualAnchor;
    [SerializeField] private GameObject defaultConstructionVisual;

    private GameObject currentVisual;
    private BuildingProjectSO currentProject;
    private int currentPhaseIndex = -1;

    public void SetTransform(Transform transform) => visualAnchor = transform;
    public void StartProject(BuildingProjectSO project)
    {
        currentProject = project;
        currentPhaseIndex = -1;
        ClearVisual();
        if (currentProject.ConstructionPhases != null || currentProject.ConstructionPhases.Count == 0)
        {
            defaultConstructionVisual.SetActive(true);
        }
    }

    public void UpdateProgress(float progress01)
    {
        if (currentProject == null)
            return;

        int phaseIndex = GetPhaseIndex(progress01);

        if (phaseIndex == currentPhaseIndex)
            return;

        currentPhaseIndex = phaseIndex;
        SwapVisualForPhase(phaseIndex);
    }

    public void ResetAll()
    {
        if (currentProject.ConstructionPhases != null || currentProject.ConstructionPhases.Count == 0)
        {
            defaultConstructionVisual.SetActive(false);
        }
        else
        {
            ClearVisual();
        }        
    }

    private int GetPhaseIndex(float progress)
    {
        for (int i = currentProject.ConstructionPhases.Count - 1; i >= 0; i--)
        {
            if (progress >= currentProject.ConstructionPhases[i].startProgress)
                return i;
        }
        return -1;
    }

    private void SwapVisualForPhase(int index)
    {
        if (index < 0)
            return;

        ClearVisual();

        currentVisual = Instantiate(
            currentProject.ConstructionPhases[index].prefab,
            visualAnchor
        );
    }

    private void ClearVisual()
    {
        if (currentProject.ConstructionPhases != null || currentProject.ConstructionPhases.Count == 0)
        {
            defaultConstructionVisual.SetActive(false);
            return;
        }
        if (currentVisual != null)
        {
            Destroy(currentVisual);
            currentVisual = null;
        }
    }
}
