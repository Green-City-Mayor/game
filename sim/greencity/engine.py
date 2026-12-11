"""Turn logic, ported line-by-line from Assets/_/Scripts. Each method names its C# source.

Kept faithful on purpose, including quirks (see docs/agent/SIMULATOR.md "Mechanics"). If you change
game logic in C#, change it here too and re-run scripts/check-parity.ps1.
"""
from __future__ import annotations

import math
import random
from dataclasses import dataclass, field

from .data import TAX_TYPES, LevelDef, Project

# TurnEndEvent listener order. GameEvent.Raise calls listeners in reverse registration order, and the
# registration order changes between runs of the real game (measured by the parity test). It only
# shifts happiness effects by a fraction of a turn. "population_first" = PopulationManager grows the
# city before plots advance their projects. Pass `turn_end_sequence` to replay an exact measured order.
TURN_END_ORDERS = ("population_first", "plots_first")


def _approx(a: float, b: float) -> bool:
    """Mathf.Approximately."""
    return abs(b - a) < max(1e-6 * max(abs(a), abs(b)), 1.1754944e-38 * 8)


def _compare(kind: str, value: float, target: float) -> bool:
    """Objectives/ObjectiveComparison.cs"""
    if kind == "EqualTo":
        return _approx(value, target)
    if kind == "GreaterThan":
        return value > target
    if kind == "LessThan":
        return value < target
    if kind == "GreaterThanOrEqual":
        return value > target or _approx(value, target)
    if kind == "LessThanOrEqual":
        return value < target or _approx(value, target)
    return False


class Resource:
    """Resources/ResourceManager.cs. The global multiplier is never changed by game code, so it's 1."""
    __slots__ = ("base", "mods", "mod_mult")

    def __init__(self, base: float):
        self.base = base
        self.mods: dict[str, float] = {}
        self.mod_mult: dict[str, float] = {}

    def value(self) -> float:
        total = self.base
        for k, v in self.mods.items():
            total += v * self.mod_mult.get(k, 1.0)
        return total


class Instance:
    """CityProject/Instances/CityProjectInstance.cs and PolicyProjectInstance.cs"""
    __slots__ = ("proj", "time", "acc")

    def __init__(self, proj: Project):
        self.proj = proj
        self.time = 0.0
        # PolicyProjectInstance tracks yields applied so far; buildings apply everything on completion.
        self.acc = {k: 0.0 for k, _ in proj.yields} if proj.kind == "policy" else None

    @property
    def is_policy(self) -> bool:
        return self.acc is not None

    def completed(self) -> bool:
        return self.time >= self.proj.turns

    def completion_rate(self) -> float:
        return min(1.0, max(0.0, self.time / self.proj.turns)) if self.proj.turns else 1.0

    def turns_remaining(self, rate: float) -> int:
        return max(0, math.ceil((self.proj.turns - self.time) / rate))


@dataclass
class Plot:
    """Plot/PlotController.cs + Plot/ProjectController/CityProjectController.cs"""
    id: str
    current: Project
    empty: Project
    completed: list = field(default_factory=list)
    active: Instance | None = None
    disable: int = 0
    pmod: list = field(default_factory=lambda: [1.0, 0])  # TempModifier [value, time]

    @property
    def short(self) -> str:
        parts = self.id.split("/")
        return parts[-2] if parts[-1] == "PlotManager" else parts[-1]


class Game:
    """One play-through of a level.

    Player actions: set_tax, start, cancel, teardown. Then end_turn(). `outcome` becomes "win"/"lose".
    """

    def __init__(self, level: LevelDef, *, events: bool = False, seed: int | None = None,
                 turn_end_order: str = "population_first", turn_end_sequence: list | None = None,
                 log: bool = False):
        assert turn_end_order in TURN_END_ORDERS
        self.level = level
        self.projects = level.projects
        self.turn_end_order = turn_end_order
        self.events_enabled = events
        self.rng = random.Random(seed)
        self.log_enabled = log
        self.log: list[str] = []
        self.outcome: str | None = None
        self.history: list[dict] = []

        # CityResources.Start
        self.res = {k: Resource(v) for k, v in level.resources.items()}
        # TaxManager.Awake: Tax(base 1, modifier 1); TaxManagerUI.Start sets modifier = slider value
        self.tax_base = {t: 1.0 for t in TAX_TYPES}
        self.tax_mod = {t: level.tax_sliders.get(t, 1.0) for t in TAX_TYPES}
        self.turn = level.start_turn
        self.rev_temp = {t: list(level.revenue_temp.get(t, [1.0, 0])) for t in TAX_TYPES}
        self.prog_temp = [1.0, 0]
        self.cached_awareness = level.cached_awareness

        # PlotController.Awake: base building "completed" before resources exist -> its yields are lost.
        self.plots: list[Plot] = []
        for p in level.plots:
            plot = Plot(id=p.id, current=self.projects[p.building], empty=self.projects[p.empty])
            inst = Instance(plot.current)
            inst.time = plot.current.turns
            plot.completed.append(inst)
            self.plots.append(plot)
        self.plot_by_id = {p.id: p for p in self.plots}
        # Exact listener order (GameObject paths as recorded in a parity trace); None step = PopulationManager.
        self.turn_end_sequence = None
        if turn_end_sequence:
            seq = []
            for path in turn_end_sequence:
                if path in self.plot_by_id:
                    seq.append(self.plot_by_id[path])
                elif path.split("/")[-1] == "PopulationManager":
                    seq.append(None)
            if None in seq and len(seq) == len(self.plots) + 1:
                self.turn_end_sequence = seq

        # TaxHappinessManager.Start
        for t in TAX_TYPES:
            self._apply_tax_happiness(t)
            key, res = self._tax_modifier_key(t)
            if res in self.res:
                self.res[res].mod_mult[key] = 1.0
        # PopulationManager.Start
        self._update_capacity_penalty()

        # ObjectivesManager: runtime progress starts at 0 and only updates when the value "changes"
        self._obj_progress = {o.name: 0.0 for o in level.win + level.lose}
        self._obj_met = {o.name: False for o in level.win + level.lose}
        self._refresh_objectives()

        # CityEventSelector.Init: every event starts on cooldown
        self.event_pool: list[list] = []  # [event, probability]
        self.event_cooldown = {e: level.event_cooldown for e in level.events}
        self._record("start")

    # ------------------------------------------------------------------ helpers
    def value(self, resource: str) -> float:
        r = self.res.get(resource)
        return r.value() if r else 0.0

    @property
    def money(self) -> float:
        return self.value("Money")

    def _add(self, resource: str, amount: float):
        """CityResources.UpdateResource (ignored for resources the level doesn't have)."""
        r = self.res.get(resource)
        if r is not None:
            r.base += amount

    def _say(self, msg: str):
        if self.log_enabled:
            self.log.append(f"T{self.turn}: {msg}")

    def tax_value(self, t: str) -> float:
        return self.tax_base[t] * self.tax_mod[t]

    @staticmethod
    def _tax_modifier_key(t: str):
        return ("Resident Tax", "ResidentialHappiness") if t == "Resident" else ("Business Tax", "BusinessHappiness")

    def _apply_tax_happiness(self, t: str):
        """TaxHappinessManager.CalculateTaxHappiness: -coeff * taxValue"""
        key, res = self._tax_modifier_key(t)
        if res in self.res:
            self.res[res].mods[key] = -self.level.tax_happiness_coeff * self.tax_value(t)

    def progression_rate(self) -> float:
        """TurnProgressManager.ProgressionRate"""
        return (self.level.base_progress + self.cached_awareness / 100) * self.prog_temp[0]

    def plot_rate(self, plot: Plot) -> float:
        """PlotController.GetProgressRate"""
        return self.progression_rate() * (plot.pmod[0] if plot.pmod[1] > 0 else 1.0)

    # ------------------------------------------------------------------ queries for players/UI
    def offered(self, plot: Plot) -> list[Project]:
        """PlotController.Projects + PolicyListManager filter (unique buildings)."""
        done = {i.proj.name for i in plot.completed}
        out = []
        for name in self.level.default_policies.get(plot.current.name, []):
            p = self.projects[name]
            if name in done:
                continue
            if p.kind == "building" and not self.can_build_building(p):
                continue
            out.append(p)
        return out

    def can_build_building(self, p: Project) -> bool:
        """CityBuildingsManager.CanBuildBuilding: each building at most once in the city."""
        for pl in self.plots:
            if pl.current.name == p.name:
                return False
            if pl.active is not None and pl.active.proj.name == p.name:
                return False
        return True

    def can_start(self, plot: Plot, p: Project) -> bool:
        """PolicyListManager.OnPolicySelect interactable rule."""
        return (plot.active is None and plot.disable == 0 and self.money - p.cost >= 0
                and any(o.name == p.name for o in self.offered(plot)))

    def net_revenue(self) -> float:
        """RevenueManager.CalculateNetRevenue (tax income minus per-turn costs)."""
        total = self.calc_revenue()
        for pl in self.plots:
            if pl.active is not None:
                total -= pl.active.proj.cost_per_turn
            for i in pl.completed:
                total -= i.proj.cost_per_turn
        return total

    # ------------------------------------------------------------------ player actions
    def set_tax(self, t: str, value: float):
        """TaxManagerUI -> TaxManager.UpdateTaxModifier -> TaxHappinessManager.OnTaxValueChanged"""
        value = round(value * 10) / 10
        value = min(max(value, 0.0), self.level.tax_slider_max)
        self.tax_mod[t] = value
        self._apply_tax_happiness(t)
        self._say(f"tax {t} = {value:.1f}")

    def start(self, plot_id: str, project_name: str) -> bool:
        """PolicyListManager.OnPolicySetActive -> PlotController.StartProject"""
        plot = self.plot_by_id[plot_id]
        p = self.projects.get(project_name)
        if p is None or not self.can_start(plot, p):
            return False
        plot.active = Instance(p)
        self._add("Money", -p.cost)
        self._say(f"start {p.name} on {plot.short} (cost {p.cost:,})")
        return True

    def cancel(self, plot_id: str) -> bool:
        """PlotController.CancelProject: refund only if no turn has passed."""
        plot = self.plot_by_id[plot_id]
        if plot.active is None:
            return False
        a = plot.active
        if a.time == 0 and a.proj.cost != 0:
            self._add("Money", a.proj.cost)
        self._cancel_instance(a)
        plot.active = None
        return True

    def teardown(self, plot_id: str) -> bool:
        """PolicyListManager.TearDownBuilding -> PlotController.TearDown"""
        plot = self.plot_by_id[plot_id]
        if plot.current.name in self.level.non_destructible or self.money < self.level.teardown_cost:
            return False
        self._add("Money", -self.level.teardown_cost)
        self._build(plot, plot.empty)
        self._say(f"teardown {plot.short}")
        return True

    # ------------------------------------------------------------------ project instance logic
    def _pay_turn_cost(self, i: Instance):
        if i.proj.cost_per_turn == 0:
            return
        if i.is_policy or i.completed():  # buildings only pay once completed; policies always
            self._add("Money", -i.proj.cost_per_turn)

    def _tick(self, i: Instance, delta: float):
        i.time += delta
        if i.is_policy:
            y = i.proj.yields_dict
            if i.completed():
                for k, v in i.acc.items():
                    self._add(k, -v)
                    self._add(k, y[k])
                i.acc.clear()
            else:
                rate = i.completion_rate()
                for k, total in i.proj.yields:
                    new = total * rate
                    self._add(k, new - i.acc[k])
                    i.acc[k] = new
        elif i.completed():
            self._complete_building_instance(i)

    def _complete_building_instance(self, i: Instance):
        i.time = i.proj.turns
        for k, v in i.proj.yields:
            self._add(k, v)

    def _cancel_instance(self, i: Instance):
        if i.completed():
            for k, v in i.proj.yields:
                self._add(k, -v)
            if not i.is_policy:
                i.time = 0.0
        elif i.is_policy:
            for k, v in i.acc.items():
                self._add(k, -v)
            i.acc.clear()

    def _reset_all(self, plot: Plot):
        """CityProjectController.ResetAll"""
        if plot.active is not None:
            self._cancel_instance(plot.active)
            plot.active = None
        for i in plot.completed:
            self._cancel_instance(i)
        plot.completed.clear()

    def _build(self, plot: Plot, b: Project):
        """PlotController.BuildProject -> CityProjectController.Init"""
        plot.current = b
        self._reset_all(plot)
        inst = Instance(b)
        self._complete_building_instance(inst)
        plot.completed.append(inst)

    def _execute_plot(self, plot: Plot):
        """PlotController.ExcuteTurn + CityProjectController.Execute"""
        if plot.disable > 0:
            plot.disable -= 1
            if plot.disable != 0:
                return
        if plot.pmod[1] > 0:
            plot.pmod[1] -= 1
            if plot.pmod[1] <= 0:
                plot.pmod[0] = 1.0
        rate = self.plot_rate(plot)
        for i in plot.completed:
            self._pay_turn_cost(i)
        a = plot.active
        if a is None:
            return
        self._pay_turn_cost(a)
        self._tick(a, rate)
        if a.completed():
            plot.completed.append(a)
            plot.active = None
            self._say(f"completed {a.proj.name} on {plot.short}")
            if a.proj.kind == "building":
                self._build(plot, a.proj)

    # ------------------------------------------------------------------ managers
    def calc_revenue(self) -> float:
        """RevenueManager.CalculateRevenue"""
        pop = self.value("Population")
        inc = self.level.income_per_turn
        res = pop * inc * self.tax_value("Resident") * self.rev_temp["Resident"][0]
        bus = pop * inc * self.tax_value("Business") * self.rev_temp["Business"][0]
        return float(math.floor((res + bus) / 2))

    def population_growth(self) -> float:
        """PopulationManager.CalculatePopulationGrowth"""
        pop = self.value("Population")
        return (pop * self.value("BusinessHappiness") / 100 + pop * self.value("ResidentialHappiness") / 100) / 2

    def _update_capacity_penalty(self):
        """PopulationManager.UpdateHappinessMultiplier"""
        if "Population" not in self.res:
            return
        cap = self.value("Population") / self.level.max_population
        for res in ("ResidentialHappiness", "BusinessHappiness"):
            if res in self.res:
                consumed = round(cap * self.res[res].base * 10) / 10
                self.res[res].mods["Population"] = -consumed

    def _population_turn_end(self):
        """PopulationManager.OnTurnEnd"""
        growth = self.population_growth()
        pop = self.value("Population")
        if pop + growth < self.level.min_population:
            growth = self.level.min_population - pop
        self._add("Population", growth)
        self._update_capacity_penalty()

    def _refresh_objectives(self):
        for o in self.level.win + self.level.lose:
            v = self.value(o.resource)
            if not _approx(self._obj_progress[o.name], v):
                self._obj_progress[o.name] = v
                self._obj_met[o.name] = _compare(o.comparison, v, o.target)

    def objectives_met(self, which: str = "win") -> dict:
        self._refresh_objectives()
        objs = self.level.win if which == "win" else self.level.lose
        return {o.name: self._obj_met[o.name] for o in objs}

    # ------------------------------------------------------------------ turn
    def end_turn(self) -> str | None:
        """TurnTransitionHandler.TurnLogic: BeforeTurnEnd -> TurnEnd -> BeforeTurnStart"""
        if self.outcome:
            return self.outcome
        # BeforeTurnEnd: RevenueManager, TurnProgressManager
        self._add("Money", self.calc_revenue())
        for t in TAX_TYPES:
            m = self.rev_temp[t]
            m[1] -= 1
            if m[1] <= 0:
                m[0], m[1] = 1.0, 0
        if self.prog_temp[1] > 0:
            self.prog_temp[1] -= 1
            if self.prog_temp[1] <= 0:
                self.prog_temp[0] = 1.0
        # TurnEnd: PopulationManager.OnTurnEnd and every PlotController.ExcuteTurn
        if self.turn_end_sequence is not None:
            for step in self.turn_end_sequence:
                if step is None:
                    self._population_turn_end()
                else:
                    self._execute_plot(step)
        elif self.turn_end_order == "population_first":
            self._population_turn_end()
            for p in self.plots:
                self._execute_plot(p)
        else:
            for p in self.plots:
                self._execute_plot(p)
            self._population_turn_end()
        # BeforeTurnStart: GameManager
        self._before_turn_start()
        self._refresh_objectives()
        self.outcome = self._decide_outcome()
        if self.outcome:
            self._say(f"GAME OVER: {self.outcome}")
            self._record("end")
            return self.outcome
        self.turn += 1
        if self.events_enabled and self.level.events:
            self._trigger_event()
        self.cached_awareness = self.value("Awareness")  # TurnStartEvent -> TurnProgressManager.OnNewTurnStart
        self._record("afterEndTurn")
        return None

    def _before_turn_start(self):
        """GameManager.BeforeOutcomeCheck subscribers (Level 3's EmissionsManager). Nothing in Levels 1-2."""

    def _decide_outcome(self) -> str | None:
        """GameManager.BeforeTurnStart (winAtTurnLimit = false): the turn-limit loss is checked first."""
        if self.turn >= self.level.max_turns:
            return "lose"
        if any(self._obj_met[o.name] for o in self.level.lose):
            return "lose"
        if self.level.win and all(self._obj_met[o.name] for o in self.level.win):
            return "win"
        return None

    def _record(self, phase: str):
        self.history.append({
            "phase": phase, "turn": self.turn,
            "resources": {k: r.value() for k, r in self.res.items()},
        })

    # ------------------------------------------------------------------ random city events
    def _trigger_event(self):
        """CityEventManager.TriggerEvent + CityEventSelector + CityEventExecutor (best-effort port)."""
        defs = self.level.event_defs
        for name in list(self.event_cooldown):
            self.event_cooldown[name] -= 1
            if self.event_cooldown[name] <= 0:
                e = defs[name]
                self.event_pool.append([name, e.constant_probability if e.constant_probability > 0 else 0.0])
                del self.event_cooldown[name]
        values = [
            self._norm(self.value("CO2"), 0, 100), self._norm(self.value("Awareness"), 0, 100),
            self._norm(self.value("ResidentialHappiness"), -10, 15), self._norm(self.value("BusinessHappiness"), -10, 15),
        ]
        for entry in self.event_pool:
            e = defs[entry[0]]
            if e.constant_probability > 0:
                continue
            count = sum(1 for w in e.weights if w != 0)
            if count == 0:
                entry[1] = 0.0
                continue
            raw = sum(w * v for w, v in zip(e.weights, values) if w != 0)
            entry[1] = round((raw + count) / (count * 2) * 100) / 100
        if not self.event_pool or self.rng.random() > self.level.event_threshold:
            return
        total = sum(p for _, p in self.event_pool)
        target = self.rng.uniform(0, total)
        chosen = self.event_pool[0][0]
        for name, p in sorted(self.event_pool, key=lambda x: -x[1]):
            if p > target:
                chosen = name
                break
            target -= p
        self.event_pool = [x for x in self.event_pool if x[0] != chosen]
        self.event_cooldown[chosen] = self.level.event_cooldown
        self._execute_event(defs[chosen])

    @staticmethod
    def _norm(v, lo, hi):
        return min(1.0, max(-1.0, -1 + 2 * (v - lo) / (hi - lo)))

    def _execute_event(self, e):
        self._say(f"EVENT {e.name}")
        for k, v in e.resource_change:
            if v == 0:
                continue
            if k == "Money":
                amount = self.money
                if amount - v < 0:  # CityEventExecutor's (sign-inverted) "avoid bankrupting" clamp
                    v = amount
            self._add(k, v)
        for t, v, time in e.revenue_modifier:
            if time > 0:
                self.rev_temp[t] = [v, time]
        if e.global_progress[1] > 0:
            self.prog_temp = list(e.global_progress)
        if not e.is_building_event:
            return
        valid = [p for p in self.plots if self._event_targets(e, p)]
        if not valid:
            return
        upper = min(len(valid), e.max_buildings + 1)
        k = self.rng.randrange(1, upper) if upper > 1 else 1
        for plot in self.rng.sample(valid, k):
            if e.remove_active and plot.active is not None:
                self.cancel(plot.id)
            if e.remove_completed and plot.completed:
                victim = self.rng.choice(plot.completed)
                self._cancel_instance(victim)
                plot.completed.remove(victim)
            if e.disable_duration > 0 and plot.disable == 0:
                plot.disable = e.disable_duration
                plot.pmod[1] = 0
            pv, pt = e.progress_modifier
            if pt > 0 and pv != 1.0 and (plot.pmod[0] if plot.pmod[1] > 0 else 1.0) == 1.0:
                plot.pmod = [pv, pt]

    @staticmethod
    def _event_targets(e, plot: Plot) -> bool:
        if e.target_buildings and plot.current.name not in e.target_buildings:
            return False
        if e.remove_completed and plot.completed:
            return True
        if e.remove_active and plot.active is not None:
            return True
        if e.disable_duration > 0 and plot.disable == 0:
            return True
        pv, pt = e.progress_modifier
        return pt > 0 and pv != 1.0 and (plot.pmod[0] if plot.pmod[1] > 0 else 1.0) == 1.0
