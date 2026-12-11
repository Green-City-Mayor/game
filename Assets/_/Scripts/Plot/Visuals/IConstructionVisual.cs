using Buildings;
using UnityEngine;

public interface IConstructionVisual
{
    void SetTransform(Transform transform);
    void StartProject(BuildingProjectSO project);
    void UpdateProgress(float progress01);
    void ResetAll();
}