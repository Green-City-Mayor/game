"""Level 3 "Nerdy Grid": emissions as a flow, a carbon budget as the stock. See docs/design/LEVEL3.md.

Port of Assets/_/Scripts/Level3/EmissionsManager.cs (and GameManager's winAtTurnLimit rule). Uses Level 2's
plots, taxes, population, money and happiness/awareness yields from the existing assets. The Level 3 scene
has no CO2 or OceanHealth resource, so the existing CO2/OceanHealth yields do nothing there (CityResources
ignores unknown resources, and so does Game._add). Per-project effects come from sim/data/l3_profiles.json,
parameters from sim/data/l3_params.json; Assets/Editor/Level3Setup.cs writes both into Unity.

    from greencity.level3 import load_level3, Game3
    g = Game3(load_level3()); g.end_turn(); print(g.sectors())
"""
from __future__ import annotations

import json
from dataclasses import dataclass, fields, replace

from .data import DATA_DIR, LevelDef, Objective, load_level
from .engine import Game

MULTIPLICATIVE = ("car_mult", "bld_demand", "elec_demand", "ind", "transit_int_mult", "runoff", "tourism_mult")


@dataclass(frozen=True)
class Params:
    max_turns: int = 40
    start_money: float = 25e6
    start_population: float = 25000.0
    start_awareness: float = 15.0
    start_marine_health: float = 50.0
    budget: float = 10000.0             # kt
    lose_population_below: float = 20000.0
    max_population: float = 600000.0    # capacity penalty on happiness (Level 2 uses 1e6)
    income_per_turn: float = 45.0       # RevenueManager.PERSONAL_INCOME_PER_TURN (Level 2 uses 15)
    car_int: float = 2.0
    base_transit: float = 0.10
    base_active: float = 0.10
    bld_int: float = 1.0
    elec_int: float = 1.0
    ind_int: float = 0.8
    embodied_per_million: float = 2.0
    ocean_runoff_per_k: float = 0.02
    ocean_base_recovery: float = 1.0
    grade_a: float = 0.40               # final per-capita <= this x start -> grade A
    grade_b: float = 0.55


def load_params() -> Params:
    raw = json.loads((DATA_DIR / "l3_params.json").read_text(encoding="utf-8"))
    names = {f.name for f in fields(Params)}
    return Params(**{k: v for k, v in raw.items() if k in names})


def load_profiles() -> dict:
    raw = json.loads((DATA_DIR / "l3_profiles.json").read_text(encoding="utf-8"))
    return {k: v for k, v in raw.items() if not k.startswith("_")}


def load_level3(params: Params | None = None) -> LevelDef:
    """Level 2's scene with Level 3 resources, objectives, turn limit, and the union of all projects."""
    params = params or load_params()
    l1, l2 = load_level("Level1"), load_level("Level2-Costal")
    offers = {b: list(v) for b, v in l2.default_policies.items()}
    for b, v in l1.default_policies.items():
        offers.setdefault(b, [])
        for n in v:
            if n not in offers[b]:
                offers[b].append(n)
    res = {k: v for k, v in l2.resources.items() if k not in ("CO2", "OceanHealth")}
    res.update(Money=params.start_money, Population=params.start_population, Awareness=params.start_awareness,
               MarineHealth=params.start_marine_health, CarbonBudget=params.budget, Emissions=0.0,
               EmissionsPerCapita=0.0)
    win = [Objective("L3_KeepPopulation", "ResourceObjective", "Population", "GreaterThanOrEqual", params.start_population)]
    lose = [
        Objective("L3_Bankrupt", "ResourceObjective", "Money", "LessThan", 0.0),
        Objective("L3_BudgetExhausted", "ResourceObjective", "CarbonBudget", "LessThanOrEqual", 0.0),
        Objective("L3_OceanCollapsed", "ResourceObjective", "MarineHealth", "LessThanOrEqual", 0.0),
        Objective("L3_ResidentsLeft", "ResourceObjective", "Population", "LessThan", params.lose_population_below),
    ]
    lvl = replace(l2, name="Level3", max_turns=params.max_turns, resources=res, default_policies=offers,
                  win=win, lose=lose, max_population=params.max_population, income_per_turn=params.income_per_turn)
    lvl.params = params  # type: ignore[attr-defined]
    return lvl


WHY = {
    "L3_Bankrupt": "bankrupt",
    "L3_BudgetExhausted": "carbon budget exhausted",
    "L3_OceanCollapsed": "ocean collapsed",
    "L3_ResidentsLeft": "residents left (recalled)",
}


class Game3(Game):
    def __init__(self, level: LevelDef, **kw):
        self.p: Params = getattr(level, "params", None) or load_params()
        self.prof = load_profiles()
        self.embodied_pending = 0.0
        self.why = ""
        self.last = None
        super().__init__(level, **kw)
        # EmissionsManager.Start (one frame after load)
        self.last = self.sectors()
        self.start_percap = self.last["per_capita"]
        self._set("Emissions", self.last["emissions"])
        self._set("EmissionsPerCapita", self.last["per_capita"])
        self.history[-1] = {"phase": "start", "turn": self.turn,
                            "resources": {k: r.value() for k, r in self.res.items()}, "sectors": self.last}

    def _set(self, resource: str, value: float):
        r = self.res[resource]
        r.base += value - r.value()

    def start(self, plot_id: str, project_name: str) -> bool:
        """PlotController.ProjectStarted -> EmissionsManager.OnProjectStarted (embodied carbon)."""
        ok = super().start(plot_id, project_name)
        if ok:
            p = self.projects[project_name]
            if p.kind == "building":
                emb = self.prof.get(p.name, {}).get("embodied", self.p.embodied_per_million * p.cost / 1e6)
                self.embodied_pending += emb
                if emb:
                    self._say(f"  embodied carbon {emb:.0f} kt")
        return ok

    # ------------------------------------------------------------------ the model (EmissionsManager.Compute)
    def _effects(self) -> dict:
        a = dict(transit=[], active=0.0, ev=0.0, car_mult=1.0, bld_demand=1.0, electrify=0.0,
                 clean_cap=0.0, clean_frac=0.0, elec_demand=1.0, ind=1.0, transit_int_mult=1.0,
                 ocean_recovery=0.0, runoff=1.0, tourism=0.0, tourism_mult=1.0)
        for pl in self.plots:
            for i in pl.completed:
                pr = self.prof.get(i.proj.name)
                if not pr:
                    continue
                for k, v in pr.items():
                    if k == "transit":
                        a["transit"].append((v, pr.get("k", 100000)))
                    elif k in ("k", "embodied"):
                        continue
                    elif k in MULTIPLICATIVE:
                        a[k] *= v
                    else:
                        a[k] += v
        return a

    def sectors(self) -> dict:
        p, a = self.p, self._effects()
        pop = max(1.0, self.value("Population"))
        transit = min(0.75, p.base_transit + sum(cap * pop / (pop + k) for cap, k in a["transit"]))
        transit = max(0.0, transit)
        active = min(0.30, p.base_active + a["active"])
        car = max(0.0, 1.0 - transit - active)
        ev = min(1.0, a["ev"])
        el = min(1.0, a["electrify"])
        demand_people = pop * (a["elec_demand"] + 0.6 * el + 0.5 * ev * car)
        clean_share = min(1.0, a["clean_cap"] / demand_people + a["clean_frac"])
        grid = 0.05 + 0.95 * (1.0 - clean_share)
        car_int = p.car_int * a["car_mult"] * ((1 - ev) + ev * 0.35 * grid)
        transit_int = (0.15 + 0.25 * grid) * a["transit_int_mult"]
        transport = car * car_int + transit * transit_int
        buildings = p.bld_int * a["bld_demand"] * ((1 - el) + el * 0.6 * grid)
        electricity = p.elec_int * a["elec_demand"] * grid
        industry = p.ind_int * a["ind"]
        percap = transport + buildings + electricity + industry
        harm = pop / 1000 * p.ocean_runoff_per_k * a["runoff"] + a["tourism"] * a["tourism_mult"]
        recovery = p.ocean_base_recovery + a["ocean_recovery"]
        return dict(per_capita=percap, transport=transport, buildings=buildings, electricity=electricity,
                    industry=industry, grid=grid, clean_share=clean_share, transit_share=transit,
                    active_share=active, car_share=car, ev_share=ev,
                    emissions=pop / 1000 * percap + self.embodied_pending,
                    ocean_harm=harm, ocean_recovery=recovery)

    # ------------------------------------------------------------------ turn hooks
    def _before_turn_start(self):
        """EmissionsManager.OnBeforeOutcomeCheck"""
        s = self.sectors()
        self.last = s
        self.embodied_pending = 0.0
        self._set("Emissions", s["emissions"])
        self._set("EmissionsPerCapita", s["per_capita"])
        self._add("CarbonBudget", -s["emissions"])
        oc = self.value("MarineHealth")
        self._set("MarineHealth", min(100.0, max(0.0, oc + s["ocean_recovery"] - s["ocean_harm"])))

    def _decide_outcome(self) -> str | None:
        """GameManager.BeforeTurnStart with winAtTurnLimit = true."""
        for o in self.level.lose:
            if self._obj_met[o.name]:
                self.why = WHY.get(o.name, o.name)
                return "lose"
        if self.turn >= self.level.max_turns:
            if self.level.win and all(self._obj_met[o.name] for o in self.level.win):
                self.why = f"lived within the budget, grade {self.grade()}"
                return "win"
            self.why = "city shrank"
            return "lose"
        return None

    def _record(self, phase: str):
        super()._record(phase)
        if self.last is not None:
            self.history[-1]["sectors"] = self.last

    # ------------------------------------------------------------------ grading / search
    def ratio(self) -> float:
        return self.last["per_capita"] / self.start_percap

    def grade(self) -> str:
        """EmissionsManager.Grade"""
        r = self.ratio()
        return "A" if r <= self.p.grade_a else "B" if r <= self.p.grade_b else "C"

    def score3(self) -> float:
        """Lower is better. Win = 40 + 10 x (final per-capita / start); loss >= 1000."""
        if self.outcome == "win":
            return self.level.max_turns + 10 * self.ratio()
        budget_frac = self.value("CarbonBudget") / self.p.budget
        return (1000 + 100 * self.ratio() + (200 if budget_frac <= 0 else 0) + (500 if self.money < 0 else 0)
                - self.turn * 2)
