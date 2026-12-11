using GreenCityMayor.Objectives;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

public partial class ObjectivesManagerUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform ObjectiveRowUIPrefab;
    [SerializeField] private Transform ObjectivesPanel;
    [SerializeField] private Transform WinObjectivePanel;
    [SerializeField] private Transform LoseObjectivesPanel;

    [Header("Customization")]
    [SerializeField] private Color winConMetColor;
    [SerializeField] private Color loseConMetColor;

    private ObjectivesManager objectivesManager;
    private List<ObjectiveRowUI> winObjectives = new();
    private List<ObjectiveRowUI> loseObjectives = new();
    private void Awake()
    {
        objectivesManager = FindFirstObjectByType<ObjectivesManager>();
        Assert.IsNotNull(objectivesManager);
    }
    private void OnEnable()
    {
        objectivesManager.WinObjectiveAdded += OnWinObjectiveAdded;
        objectivesManager.LoseObjectiveAdded += OnLoseObjectiveAdded;
        foreach (var obj in objectivesManager.WinObjectives)
        {
            OnWinObjectiveAdded(obj);
        }

        foreach (var obj in objectivesManager.LoseObjectives)
        {
            OnLoseObjectiveAdded(obj);
        }
    }
    private void OnDisable()
    {
        objectivesManager.WinObjectiveAdded -= OnWinObjectiveAdded;
        objectivesManager.LoseObjectiveAdded -= OnLoseObjectiveAdded;
    }
    private void OnWinObjectiveAdded(RunTimeObjective objective)
    {
        Transform go = Instantiate(ObjectiveRowUIPrefab, WinObjectivePanel);
        go.SetAsLastSibling();
        if (go.TryGetComponent(out ObjectiveRowUI rowUI))
        {
            winObjectives.Add(rowUI);
            rowUI.Init(objective, winConMetColor);
        }
        else
        {
            Debug.LogError($"{ObjectiveRowUIPrefab.name}  is missing {nameof(ObjectiveRowUI)} component");
            Destroy(go.gameObject);
        }
    }

    private void OnLoseObjectiveAdded(RunTimeObjective objective)
    {
        Transform go = Instantiate(ObjectiveRowUIPrefab, LoseObjectivesPanel);
        go.SetAsLastSibling();
        if (go.TryGetComponent(out ObjectiveRowUI rowUI))
        {
            loseObjectives.Add(rowUI);
            rowUI.Init(objective, loseConMetColor);
        }
        else
        {
            Debug.LogError($"{ObjectiveRowUIPrefab.name}  is missing {nameof(ObjectiveRowUI)} component");
            Destroy(go.gameObject);
        }
    }

    public void ToggleVisablity()
    {
        ObjectivesPanel.gameObject.SetActive(!ObjectivesPanel.gameObject.activeSelf);
    }
}
