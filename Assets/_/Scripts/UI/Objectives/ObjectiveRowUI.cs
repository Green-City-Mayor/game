using GreenCityMayor.Objectives;
using TMPro;
using UnityEngine;

public class ObjectiveRowUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI objectiveNameText;
    [SerializeField] private TextMeshProUGUI objectiveProgressText;

    private RunTimeObjective objective;
    private Color metColor;

    public void Init(RunTimeObjective objective, Color metColor)
    {
        if (objective == null) { return; }
        this.objective = objective;
        this.metColor = metColor;
        objectiveNameText.text = objective.ObjectiveDefinition.ObjectiveName;
        objective.ObjectiveUpdatedEvent += OnObjectiveUpdated;
        OnObjectiveUpdated(objective);
    }
    private void OnDestroy()
    {
        if (objective == null) { return; }
        objective.ObjectiveUpdatedEvent -= OnObjectiveUpdated;
    }

    private void OnObjectiveUpdated(RunTimeObjective objective)
    {
        if (objective == null || objective != this.objective) { return; }
        string progressText = objective.ProgressToText;
        if (objective.IsMet)
        {
            progressText = $"<color=#{ColorUtility.ToHtmlStringRGBA(metColor)}>{progressText}</color>";
        }
        objectiveProgressText.text = progressText;
    }

}
