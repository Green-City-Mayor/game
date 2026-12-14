using System;
using System.Collections.Generic;
using System.Text;
using Buildings;
using CityProject;
using UnityEngine;

namespace GreenCityMayor.Level3
{
    // Level 3 "Nerdy Grid": emissions are a flow (per resident, by sector), the carbon budget is the stock.
    // Only exists in the Level3 scene. The Python twin is sim/greencity/level3.py (Game3); keep them identical
    // and check with scripts/check-parity.ps1. Design: docs/design/LEVEL3.md.
    //
    // Each turn, at GameManager.BeforeOutcomeCheck (after buildings/population updated, before win/lose):
    //   Emissions (kt)       = population / 1000 x per-capita + embodied carbon of buildings started this turn
    //   CarbonBudget        -= Emissions
    //   MarineHealth         = clamp(MarineHealth + recovery - harm, 0, 100)
    [DefaultExecutionOrder(100)] // Start after CityResources.Start has created the resources
    public class EmissionsManager : MonoBehaviour
    {
        public class Sectors
        {
            public double perCapita, transport, buildings, electricity, industry;
            public double grid, cleanShare, transitShare, activeShare, carShare, evShare;
            public double emissions, oceanHarm, oceanRecovery;
            public double population, electrified, runoffHarm, tourismHarm, protection;

            public double Kt(double perResident) => population / 1000 * perResident;
        }

        public static EmissionsManager Instance { get; private set; }

        [SerializeField] private Level3ProfileTable profiles;

        [Header("Model (written by Level3Setup from sim/data/l3_params.json)")]
        [SerializeField] private float carIntensity = 2f;
        [SerializeField] private float baseTransit = 0.10f;
        [SerializeField] private float baseActive = 0.10f;
        [SerializeField] private float buildingIntensity = 1f;
        [SerializeField] private float electricityIntensity = 1f;
        [SerializeField] private float industryIntensity = 0.8f;
        [SerializeField] private float embodiedPerMillion = 2f;
        [SerializeField] private float oceanRunoffPerThousand = 0.02f;
        [SerializeField] private float oceanBaseRecovery = 1f;

        [Header("Rules shown to the player (objectives hold the real thresholds)")]
        [SerializeField] private float startBudget = 10000f;
        [SerializeField] private float targetPopulation = 25000f;
        [SerializeField] private float losePopulationBelow = 20000f;
        [SerializeField] private float gradeA = 0.40f;
        [SerializeField] private float gradeB = 0.55f;

        public Sectors Current { get; private set; }
        public double StartPerCapita { get; private set; }
        public float PendingEmbodied { get; private set; }
        public float LastEmbodied { get; private set; }
        public float StartBudget => startBudget;
        public float TargetPopulation => targetPopulation;
        public float LosePopulationBelow => losePopulationBelow;
        public float GradeA => gradeA;
        public float GradeB => gradeB;
        public bool? Won { get; private set; }

        public event Action Updated;
        public event Action<bool> Finished;

        private CityBuildingsManager buildings;

        private void Awake()
        {
            Instance = this;
            buildings = FindFirstObjectByType<CityBuildingsManager>();
        }

        private void OnEnable()
        {
            GameManager.BeforeOutcomeCheck += OnBeforeOutcomeCheck;
            GameManager.GameEnded += OnGameEnded;
            PlotController.ProjectStarted += OnProjectStarted;
        }

        private void OnDisable()
        {
            GameManager.BeforeOutcomeCheck -= OnBeforeOutcomeCheck;
            GameManager.GameEnded -= OnGameEnded;
            PlotController.ProjectStarted -= OnProjectStarted;
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            Current = Compute();
            StartPerCapita = Current.perCapita;
            Set(ResourceType.Emissions, Current.emissions);
            Set(ResourceType.EmissionsPerCapita, Current.perCapita);
            Updated?.Invoke();
        }

        private void OnProjectStarted(PlotController plot, CityProjectSO project)
        {
            if (project is not BuildingProjectSO) return;
            PendingEmbodied += Embodied(project);
            Updated?.Invoke();
        }

        private void OnBeforeOutcomeCheck()
        {
            var s = Compute();
            Current = s;
            LastEmbodied = PendingEmbodied;
            PendingEmbodied = 0;
            Set(ResourceType.Emissions, s.emissions);
            Set(ResourceType.EmissionsPerCapita, s.perCapita);
            CityResources.Instance.UpdateResource(ResourceType.CarbonBudget, -(float)s.emissions);
            double ocean = CityResources.Instance.GetResourceValue(ResourceType.MarineHealth);
            Set(ResourceType.MarineHealth, Math.Min(100.0, Math.Max(0.0, ocean + s.oceanRecovery - s.oceanHarm)));
            Updated?.Invoke();
        }

        private void OnGameEnded(bool won)
        {
            Won = won;
            Finished?.Invoke(won);
        }

        private static void Set(ResourceType type, double value)
        {
            CityResources.Instance.UpdateResource(type, (float)(value - CityResources.Instance.GetResourceValue(type)));
        }

        public float Embodied(CityProjectSO project)
        {
            var e = profiles.Get(project.name);
            return e != null && e.hasEmbodied ? e.embodied : embodiedPerMillion * project.Cost / 1e6f;
        }

        public Sectors Compute()
        {
            double pop = Math.Max(1.0, CityResources.Instance.GetResourceValue(ResourceType.Population));
            double transitSum = 0, active = 0, ev = 0, electrify = 0, cleanCap = 0, cleanFrac = 0, oceanRecovery = 0, tourism = 0;
            double carMult = 1, bldDemand = 1, elecDemand = 1, ind = 1, transitIntMult = 1, runoff = 1, tourismMult = 1;
            foreach (PlotController plot in buildings.Plots)
            {
                foreach (CityProjectSO project in plot.ProjectController.CompletedProjects)
                {
                    var e = profiles.Get(project.name);
                    if (e == null) continue;
                    transitSum += e.transit * pop / (pop + e.k);
                    active += e.active;
                    ev += e.ev;
                    electrify += e.electrify;
                    cleanCap += e.cleanCap;
                    cleanFrac += e.cleanFrac;
                    oceanRecovery += e.oceanRecovery;
                    tourism += e.tourism;
                    carMult *= e.carMult;
                    bldDemand *= e.bldDemand;
                    elecDemand *= e.elecDemand;
                    ind *= e.ind;
                    transitIntMult *= e.transitIntMult;
                    runoff *= e.runoff;
                    tourismMult *= e.tourismMult;
                }
            }

            var s = new Sectors();
            s.transitShare = Math.Max(0.0, Math.Min(0.75, baseTransit + transitSum));
            s.activeShare = Math.Min(0.30, baseActive + active);
            s.carShare = Math.Max(0.0, 1.0 - s.transitShare - s.activeShare);
            s.evShare = Math.Min(1.0, ev);
            double el = Math.Min(1.0, electrify);
            double demandPeople = pop * (elecDemand + 0.6 * el + 0.5 * s.evShare * s.carShare);
            s.cleanShare = Math.Min(1.0, cleanCap / demandPeople + cleanFrac);
            s.grid = 0.05 + 0.95 * (1.0 - s.cleanShare);
            double carInt = carIntensity * carMult * ((1 - s.evShare) + s.evShare * 0.35 * s.grid);
            double transitInt = (0.15 + 0.25 * s.grid) * transitIntMult;
            s.transport = s.carShare * carInt + s.transitShare * transitInt;
            s.buildings = buildingIntensity * bldDemand * ((1 - el) + el * 0.6 * s.grid);
            s.electricity = electricityIntensity * elecDemand * s.grid;
            s.industry = industryIntensity * ind;
            s.perCapita = s.transport + s.buildings + s.electricity + s.industry;
            s.population = pop;
            s.electrified = el;
            s.runoffHarm = pop / 1000 * oceanRunoffPerThousand * runoff;
            s.tourismHarm = tourism * tourismMult;
            s.oceanHarm = s.runoffHarm + s.tourismHarm;
            s.protection = oceanRecovery;
            s.oceanRecovery = oceanBaseRecovery + oceanRecovery;
            s.emissions = pop / 1000 * s.perCapita + PendingEmbodied;
            return s;
        }

        public double Ratio => StartPerCapita > 0 ? Current.perCapita / StartPerCapita : 1;

        public string Grade => Ratio <= gradeA ? "A" : Ratio <= gradeB ? "B" : "C";

        // Same order as the Level 3 lose objectives.
        public string LoseReason()
        {
            var r = CityResources.Instance;
            if (r.GetResourceValue(ResourceType.Money) < 0) return "The city went bankrupt.";
            if (r.GetResourceValue(ResourceType.CarbonBudget) <= 0) return "The carbon budget ran out.";
            if (r.GetResourceValue(ResourceType.MarineHealth) <= 0) return "The ocean collapsed.";
            if (r.GetResourceValue(ResourceType.Population) < losePopulationBelow) return "Residents left and the council recalled you.";
            return $"The city shrank below {targetPopulation:N0} residents.";
        }

        // "25,000 residents x 4.44 t = 111 kt + construction 90 kt" for the turn just counted.
        public string EquationText()
        {
            var s = Current;
            return $"{s.population:N0} residents x {s.perCapita:0.00} t = {s.Kt(s.perCapita):N0} kt" +
                   (LastEmbodied > 0 ? $" + construction {LastEmbodied:N0} kt" : "");
        }

        // Hover text for the top-bar slots (ResourceTooltipTrigger); null = use the normal tooltip.
        public string TooltipFor(ResourceType type)
        {
            var s = Current;
            if (s == null) return null;
            if (type == ResourceType.EmissionsPerCapita || type == ResourceType.Emissions || type == ResourceType.CarbonBudget)
            {
                var sb = new StringBuilder();
                sb.Append("<b>Emissions this turn</b>\n");
                sb.Append(EquationText()).Append('\n');
                sb.Append($"= {s.emissions:N0} kt off the carbon budget ({CityResources.Instance.GetResourceValue(ResourceType.CarbonBudget):N0} kt left)\n");
                if (PendingEmbodied > 0) sb.Append($"Next turn adds construction: {PendingEmbodied:N0} kt\n");
                sb.Append("\n<b>Per resident, by sector</b>\n");
                sb.Append($"Transport {s.transport:0.00} t = {s.Kt(s.transport):N0} kt\n");
                sb.Append($"   trips: car {s.carShare:P0} (electric {s.evShare:P0}), transit {s.transitShare:P0}, walk/bike {s.activeShare:P0}\n");
                sb.Append($"Buildings {s.buildings:0.00} t = {s.Kt(s.buildings):N0} kt\n");
                sb.Append($"   heating {s.electrified:P0} electric\n");
                sb.Append($"Electricity {s.electricity:0.00} t = {s.Kt(s.electricity):N0} kt\n");
                sb.Append($"   grid {s.cleanShare:P0} clean\n");
                sb.Append($"Industry {s.industry:0.00} t = {s.Kt(s.industry):N0} kt\n");
                sb.Append($"Total {s.perCapita:0.00} t per resident (start {StartPerCapita:0.00}, grade now {Grade})");
                return sb.ToString();
            }
            if (type == ResourceType.MarineHealth)
            {
                double net = s.oceanRecovery - s.oceanHarm;
                return $"<b>Ocean health</b> {CityResources.Instance.GetResourceValue(ResourceType.MarineHealth):0} / 100\n" +
                       $"+{s.oceanRecovery:0.0} recovery per turn (natural {oceanBaseRecovery:0.0} + protection {s.protection:0.0})\n" +
                       $"-{s.oceanHarm:0.0} harm per turn (runoff from {s.population:N0} residents {s.runoffHarm:0.0}, tourism {s.tourismHarm:0.0})\n" +
                       $"= {(net >= 0 ? "+" : "")}{net:0.0} per turn. At 0 the ocean collapses and you lose.";
            }
            return null;
        }

        // Extra lines for the policy/building info panel.
        public string Describe(CityProjectSO project)
        {
            var parts = new List<string>();
            var e = profiles.Get(project.name);
            if (e != null)
            {
                if (e.transit > 0) parts.Add($"transit up to +{e.transit:P0} of trips (fills as the city grows)");
                if (e.transit < 0) parts.Add($"transit {e.transit:P0} of trips");
                if (e.active != 0) parts.Add($"walking/cycling +{e.active:P0} of trips");
                if (e.ev != 0) parts.Add($"+{e.ev:P0} of cars electric (charged from the grid)");
                if (e.electrify != 0) parts.Add($"{e.electrify:P0} of heating electric (runs on the grid)");
                if (e.cleanCap != 0) parts.Add($"clean power for {e.cleanCap:N0} residents");
                if (e.cleanFrac != 0) parts.Add($"+{e.cleanFrac:P0} clean electricity");
                AddMult(parts, "car emissions", e.carMult);
                AddMult(parts, "building energy", e.bldDemand);
                AddMult(parts, "electricity demand", e.elecDemand);
                AddMult(parts, "industry emissions", e.ind);
                AddMult(parts, "transit emissions", e.transitIntMult);
                AddMult(parts, "runoff", e.runoff);
                AddMult(parts, "tourism harm", e.tourismMult);
                if (e.oceanRecovery != 0) parts.Add($"ocean recovery +{e.oceanRecovery:0.#}/turn");
                if (e.tourism != 0) parts.Add($"tourism harms the ocean {e.tourism:0.#}/turn");
            }
            if (project is BuildingProjectSO)
            {
                float emb = Embodied(project);
                if (emb > 0) parts.Add($"construction emits {emb:0} kt once");
            }
            if (parts.Count == 0) return "";
            var sb = new StringBuilder("<b>Carbon:</b> ");
            sb.Append(string.Join("; ", parts)).Append('\n');
            return sb.ToString();
        }

        private static void AddMult(List<string> parts, string what, float mult)
        {
            if (Mathf.Approximately(mult, 1f)) return;
            parts.Add($"{what} {(mult < 1 ? "-" : "+")}{Mathf.Abs(1 - mult):P0}");
        }
    }
}
