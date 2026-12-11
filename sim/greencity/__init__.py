"""Python re-implementation of Green City Mayor's turn logic. See docs/agent/SIMULATOR.md."""
from .data import LevelDef, Project, available_levels, load_level
from .engine import Game
from .level3 import Game3, load_level3

__all__ = ["Game", "Game3", "LevelDef", "Project", "available_levels", "load_level", "load_level3",
           "load_any", "new_game"]


def load_any(name: str) -> LevelDef:
    """load_level for Levels 1-2 and the tutorial; load_level3 for 'Level3' (built from Level 2 + sim/data/l3_*.json)."""
    return load_level3() if name == "Level3" else load_level(name)


def new_game(level: LevelDef, **kw) -> Game:
    return Game3(level, **kw) if level.name == "Level3" else Game(level, **kw)
