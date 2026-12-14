"""Loads the JSON exported from Unity (sim/data/, written by Assets/Editor/SimExport.cs).

Nothing here hard-codes game numbers: costs, yields, starting values, tax sliders, turn limits and
objectives all come from the export. Re-export after changing assets in Unity:
    scripts/export-sim-data.ps1
"""
from __future__ import annotations

import json
from dataclasses import dataclass, field
from pathlib import Path

DATA_DIR = Path(__file__).resolve().parent.parent / "data"

TAX_TYPES = ("Resident", "Business")

# ObjectiveDefinition subclass -> resource it watches (see Assets/_/Scripts/Objectives/ObjectivesManager.cs)
OBJECTIVE_RESOURCE = {
    "MoneyObjective": "Money",
    "CO2Objective": "CO2",
    "PopulationObjective": "Population",
    "OceanHealthObjective": "OceanHealth",
    "ResHappinessObjective": "ResidentialHappiness",
    "BusHappinessObjective": "BusinessHappiness",
    "AwarenessObjective": "Awareness",
}


def _sdict(serialized: dict) -> dict:
    """AYellowpaper SerializedDictionary -> python dict (keys are enum names or asset refs)."""
    out = {}
    for e in serialized.get("_serializedList", []):
        key = e["Key"]["name"] if isinstance(e["Key"], dict) else e["Key"]
        out[key] = e["Value"]
    return out


def _name(ref):
    return ref["name"] if isinstance(ref, dict) else None


@dataclass(frozen=True)
class Project:
    """A BuildingProjectSO or PolicyProjectSO. `name` is the asset name (unique id)."""
    name: str
    display: str
    kind: str  # "building" | "policy"
    turns: int
    cost: int
    cost_per_turn: int
    yields: tuple  # ((resource, amount), ...) in asset order; includes zero entries like Unity
    building: str | None = None  # policies: the building asset they belong to
    description: str = ""

    @property
    def yields_dict(self) -> dict:
        return dict(self.yields)


@dataclass(frozen=True)
class Objective:
    name: str
    kind: str        # ObjectiveDefinition subclass name
    resource: str
    comparison: str  # EqualTo | GreaterThan | LessThan | GreaterThanOrEqual | LessThanOrEqual
    target: float


@dataclass(frozen=True)
class EventDef:
    name: str
    is_building_event: bool
    resource_change: tuple            # ((resource, amount), ...)
    revenue_modifier: tuple           # ((tax type, value, time), ...)
    global_progress: tuple            # (value, time)
    constant_probability: float
    weights: tuple                    # (co2, awareness, resHap, busHap)
    target_buildings: tuple = ()
    max_buildings: int = 1
    progress_modifier: tuple = (1.0, 0)
    disable_duration: int = 0
    remove_active: bool = False
    remove_completed: bool = False


@dataclass(frozen=True)
class PlotDef:
    id: str          # hierarchy path of the PlotController GameObject, same as Unity
    building: str    # starting building asset name
    empty: str       # what teardown turns it into


@dataclass
class LevelDef:
    name: str
    start_turn: int
    max_turns: int
    resources: dict                  # resource -> starting value (only these exist in the level)
    tax_sliders: dict                # tax type -> slider start value (this is what sets the tax)
    tax_slider_max: float
    tax_happiness_coeff: float
    income_per_turn: float
    max_population: float
    min_population: float
    base_progress: float
    cached_awareness: float
    revenue_temp: dict               # tax type -> [value, time]
    teardown_cost: int
    non_destructible: frozenset
    default_policies: dict           # building -> [project names] (what the plot UI offers)
    plots: list
    win: list
    lose: list
    events: list                     # event names in CityEventManager.events
    event_threshold: float
    event_cooldown: int
    projects: dict = field(repr=False, default_factory=dict)       # all projects by name
    event_defs: dict = field(repr=False, default_factory=dict)


def load_assets(data_dir: Path = DATA_DIR):
    raw = json.loads((data_dir / "assets.json").read_text(encoding="utf-8"))["assets"]
    projects, objectives, configs, events = {}, {}, {}, {}
    for a in raw:
        f = a["fields"]
        if a["baseType"] == "CityProjectSO":
            projects[a["name"]] = Project(
                name=a["name"],
                display=f["displayName"],
                kind="building" if a["type"] == "BuildingProjectSO" else "policy",
                turns=int(f["turns"]),
                cost=int(f["cost"]),
                cost_per_turn=int(f["costPerTurn"]),
                yields=tuple((k, float(v)) for k, v in _sdict(f["yields"]).items()),
                building=_name(f.get("buildingProject")),
                description=f.get("description", ""),
            )
        elif a["baseType"] == "ObjectiveDefinition":
            objectives[a["name"]] = Objective(
                name=a["name"], kind=a["type"],
                resource=f["resource"] if a["type"] == "ResourceObjective" else OBJECTIVE_RESOURCE.get(a["type"], a["type"]),
                comparison=f.get("comparisonType", "GreaterThanOrEqual"),
                target=float(f.get("targetValue", f.get("requiredCount", 0))),
            )
        elif a["baseType"] == "ObjectivesConfig":
            configs[a["name"]] = ([_name(x) for x in f["winObjectives"] if x], [_name(x) for x in f["loseObjectives"] if x])
        elif a["baseType"] == "CityEventSO":
            w = f["eventWeights"]
            gp = f["globalProgressModifer"]
            pm = f.get("progressModifier") or {"value": 1, "time": 0}
            events[a["name"]] = EventDef(
                name=a["name"],
                is_building_event=a["type"] == "BuildingEventSO",
                resource_change=tuple((k, float(v)) for k, v in _sdict(f["resourceChange"]).items()),
                revenue_modifier=tuple((k, float(v["value"]), int(v["time"])) for k, v in _sdict(f["revenueModifier"]).items()),
                global_progress=(float(gp["value"]), int(gp["time"])),
                constant_probability=float(w["constantOverride"]),
                weights=(float(w["co2"]), float(w["awareness"]), float(w["resHap"]), float(w["busHap"])),
                target_buildings=tuple(_name(x) for x in f.get("targetBuildings", []) if x),
                max_buildings=int(f.get("maxBuildings", 1)),
                progress_modifier=(float(pm["value"]), int(pm["time"])),
                disable_duration=int(f.get("disableDurration", 0)),
                remove_active=bool(f.get("removeActivePolicy", False)),
                remove_completed=bool(f.get("removeCompletedPolicy", False)),
            )
    return projects, objectives, configs, events


def available_levels(data_dir: Path = DATA_DIR) -> list[str]:
    return sorted(p.stem for p in (data_dir / "levels").glob("*.json"))


def load_level(name: str, data_dir: Path = DATA_DIR) -> LevelDef:
    projects, objectives, configs, events = load_assets(data_dir)
    level = json.loads((data_dir / "levels" / f"{name}.json").read_text(encoding="utf-8"))
    comps = level["components"]

    def one(type_name):
        found = [c["fields"] for c in comps if c["type"] == type_name]
        if not found:
            raise KeyError(f"{name}: no {type_name} component")
        return found[0]

    gm, cr, thm = one("GameManager"), one("CityResources"), one("TaxHappinessManager")
    rev, pop, tpm = one("RevenueManager"), one("PopulationManager"), one("TurnProgressManager")
    cpm, cbm, om = one("CityProjectManager"), one("CityBuildingsManager"), one("ObjectivesManager")
    cem, ces, tmui = one("CityEventManager"), one("CityEventSelector"), one("TaxManagerUI")

    # Tax start values come from the UI sliders (TaxManagerUI.Start pushes slider values into TaxManager).
    slider_by_object = {c["gameObject"]: c["fields"] for c in comps if c["type"] == "Slider"}
    tax_sliders, slider_max = {}, 1.0
    for tax, ref in _sdict(tmui["taxSliders"]).items():
        prefix = ref["gameObject"] + "/"
        slider = next(v for k, v in slider_by_object.items() if k.startswith(prefix))
        tax_sliders[tax] = round(float(slider["m_Value"]) * 10) / 10  # TaxSliderUI rounds to 0.1
        slider_max = float(slider["m_MaxValue"])

    win_names, lose_names = configs[_name(om["objectivesConfig"])]
    plots = [
        PlotDef(id=c["gameObject"], building=_name(c["fields"]["currentBuilding"]), empty=_name(c["fields"]["emptyPlotProject"]))
        for c in comps if c["type"] == "PlotController" and c["activeInHierarchy"]
    ]

    return LevelDef(
        name=name,
        start_turn=int(gm["currentTurn"]),
        max_turns=int(gm["maxTurns"]),
        resources={k: float(v) for k, v in _sdict(cr["defaultValue"]).items()},
        tax_sliders=tax_sliders,
        tax_slider_max=slider_max,
        tax_happiness_coeff=float(thm["TAX_HAPPINESS_COEFF"]),
        income_per_turn=float(rev["PERSONAL_INCOME_PER_TURN"]),
        max_population=float(pop["maxPopulation"]),
        min_population=float(pop["minPopulation"]),
        base_progress=float(tpm["baseProgressionRate"]),
        cached_awareness=float(tpm["cachedAwareness"]),
        revenue_temp={k: [float(v["value"]), int(v["time"])] for k, v in _sdict(rev["tempModifiers"]).items()},
        teardown_cost=int(cbm["teardownCost"]),
        non_destructible=frozenset(_name(x) for x in cpm["<NonDestructableBuildings>k__BackingField"] if x),
        default_policies={k: [_name(x) for x in v if x] for k, v in _sdict(cpm["defaultPolicies"]).items()},
        plots=plots,
        win=[objectives[n] for n in win_names],
        lose=[objectives[n] for n in lose_names],
        events=[_name(e) for e in cem["events"] if e],
        event_threshold=float(ces["eventThreshold"]),
        event_cooldown=int(ces["eventCoolDown"]),
        projects=projects,
        event_defs=events,
    )
