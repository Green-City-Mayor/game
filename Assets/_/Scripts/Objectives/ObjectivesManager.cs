using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;
using static UnityEngine.Rendering.DebugUI;

namespace GreenCityMayor.Objectives
{
    public class ObjectivesManager : MonoBehaviour
    {
        [SerializeField] private ObjectivesConfig objectivesConfig;

        [Header("Dependencies")]
        CityResources cityResources;
        RevenueManager revenueManager;
        PopulationManager populationManager;
        CityBuildingsManager cityBuildingsManager;

        private List<RunTimeObjective> runtimeWinObjectives = new();
        private List<RunTimeObjective> runtimeLoseObjectives = new();
        private bool hasTerminalOutcome;

        public IReadOnlyList<RunTimeObjective> WinObjectives => runtimeWinObjectives;
        public IReadOnlyList<RunTimeObjective> LoseObjectives => runtimeLoseObjectives;
        public Action<RunTimeObjective> WinObjectiveAdded;
        public Action<RunTimeObjective> LoseObjectiveAdded;
        private void Awake()
        {
            cityResources = FindFirstObjectByType<CityResources>();
            revenueManager = FindFirstObjectByType<RevenueManager>();
            populationManager = FindFirstObjectByType<PopulationManager>();
            cityBuildingsManager = FindFirstObjectByType<CityBuildingsManager>();
            Assert.IsNotNull(cityResources);
            Assert.IsNotNull(revenueManager);
            Assert.IsNotNull(populationManager);
            Assert.IsNotNull(cityBuildingsManager);

        }

        private void OnDisable()
        {
            Stop();
        }

        public void Init()
        {
            if (objectivesConfig.winObjectives != null)
            {
                foreach (ObjectiveDefinition objective in objectivesConfig.winObjectives)
                {
                    if (objective == null)
                    {
                        continue;
                    }

                    runtimeWinObjectives.Add(RuntimeObjectiveFactory.CreateRuntimeObjective(objective));
                    WinObjectiveAdded?.Invoke(runtimeWinObjectives.Last());
                }
            }

            if (objectivesConfig.loseObjectives != null)
            {
                foreach (ObjectiveDefinition objective in objectivesConfig.loseObjectives)
                {
                    if (objective == null)
                    {
                        continue;
                    }

                    runtimeLoseObjectives.Add(RuntimeObjectiveFactory.CreateRuntimeObjective(objective));
                    LoseObjectiveAdded?.Invoke(runtimeLoseObjectives.Last());

                }
            }
            foreach (KeyValuePair<ResourceType, ResourceManager> kvp in cityResources.Resources)
            {
                OnResourceUpdated(kvp.Key, kvp.Value.GetValue());
            }
            cityResources.resourceValueUpdateEvent += OnResourceUpdated;
            foreach (var plot in cityBuildingsManager.Plots)
            {
                plot.PlotUpdatedEvent += OnPlotUpdated;
            }
        }
        public void Stop()
        {
            cityResources.resourceValueUpdateEvent -= OnResourceUpdated;
            foreach (var plot in cityBuildingsManager.Plots)
            {
                plot.PlotUpdatedEvent -= OnPlotUpdated;
            }
            runtimeLoseObjectives.Clear();
            runtimeWinObjectives.Clear();
        }
        private void OnPlotUpdated(PlotController plotController)
        {
            ApplyToAllObjectives(obj =>
            {
                if (obj.ObjectiveDefinition is RevenueObjective
                            && obj is RunTimeComparisionObjective revenueComparisionObjective)
                {
                    revenueComparisionObjective.SetProgress(revenueManager.CalculateNetRevenue());
                }
            });
        }
        private void OnResourceUpdated(ResourceType type, float value)
        {
            ApplyToAllObjectives(obj =>
            {
                if (obj.ObjectiveDefinition is ResourceObjective resourceObjective && resourceObjective.Resource == type
                    && obj is RunTimeComparisionObjective comparisionObjective)
                {
                    comparisionObjective.SetProgress(value);
                }
            });
            switch (type)
            {
                case ResourceType.Money:
                    ApplyToAllObjectives(obj =>
                    {
                        if (obj.ObjectiveDefinition is MoneyObjective
                            && obj is RunTimeComparisionObjective moneyComparisionObjective)
                        {
                            moneyComparisionObjective.SetProgress(value);
                        }
                    });
                    break;
                case ResourceType.CO2:
                    ApplyToAllObjectives(obj =>
                    {
                        if (obj.ObjectiveDefinition is CO2Objective
                            && obj is RunTimeComparisionObjective co2ComparisionObjective)
                        {
                            co2ComparisionObjective.SetProgress(value);
                        }
                    });
                    break;
                case ResourceType.Population:
                    ApplyToAllObjectives(obj =>
                    {
                        if (obj.ObjectiveDefinition is PopulationObjective
                            && obj is RunTimeComparisionObjective popComparisionObjective)
                        {
                            popComparisionObjective.SetProgress(value);
                        }
                    });
                    break;
                case ResourceType.Awareness:
                    ApplyToAllObjectives(obj =>
                    {
                        if (obj.ObjectiveDefinition is AwarenessObjective
                            && obj is RunTimeCountObjective countObjective)
                        {
                            countObjective.SetProgress((int)value);
                        }
                    });
                    break;
                case ResourceType.ResidentialHappiness:
                    ApplyToAllObjectives(obj =>
                    {
                        if (obj.ObjectiveDefinition is ResHappinessObjective
                            && obj is RunTimeComparisionObjective comparisionObjective)
                        {
                            comparisionObjective.SetProgress((int)value);
                        }
                        else if (obj.ObjectiveDefinition is PopulationGrowthObjective
                            && obj is RunTimeComparisionObjective growthComparisionObjective)
                        {
                            growthComparisionObjective.SetProgress((int)value);
                        }
                    });
                    break;
                case ResourceType.BusinessHappiness:
                    ApplyToAllObjectives(obj =>
                    {
                        if (obj.ObjectiveDefinition is BusHappinessObjective
                            && obj is RunTimeComparisionObjective comparisionObjective)
                        {
                            comparisionObjective.SetProgress((int)value);
                        }
                        else if (obj.ObjectiveDefinition is PopulationGrowthObjective
                            && obj is RunTimeComparisionObjective growthComparisionObjective)
                        {
                            growthComparisionObjective.SetProgress((int)value);
                        }
                    });
                    break;
                case ResourceType.OceanHealth:
                    ApplyToAllObjectives(obj =>
                    {
                        if (obj.ObjectiveDefinition is OceanHealthObjective
                            && obj is RunTimeComparisionObjective comparisionObjective)
                        {
                            comparisionObjective.SetProgress((int)value);
                        }
                    });
                    break;
            }
        }
        private void ApplyToAllObjectives(Action<RunTimeObjective> action)
        {
            foreach (RunTimeObjective objective in runtimeWinObjectives)
            {
                action(objective);
            }

            foreach (RunTimeObjective objective in runtimeLoseObjectives)
            {
                action(objective);
            }
        }
        public bool EvaluateHasWon()
        {
            if (hasTerminalOutcome)
            {
                return false;
            }

            if (runtimeWinObjectives.Count == 0)
            {
                return false;
            }

            foreach (RunTimeObjective objective in runtimeWinObjectives)
            {
                if (!objective.IsMet)
                {
                    return false;
                }
            }

            hasTerminalOutcome = true;
            return true;
        }
        public bool EvaluateHasLost()
        {
            if (hasTerminalOutcome)
            {
                return false;
            }


            foreach (RunTimeObjective objective in runtimeLoseObjectives)
            {
                if (!objective.IsMet)
                {
                    continue;
                }

                hasTerminalOutcome = true;
                return true;
            }
            return false;
        }
    }
}