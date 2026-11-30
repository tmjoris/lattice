"""Plain data types the pipeline works with.

StatsBomb events are big nested dicts. We turn the few parts we need into
small frozen dataclasses first, so the metric code never touches raw JSON
and can be tested with hand-built objects.
"""

from dataclasses import dataclass, field

# StatsBomb pitch coordinates: x runs 0-120 towards the opponent goal, y runs 0-80.
Point = tuple[float, float]


@dataclass(frozen=True)
class Pass:
    event_id: str
    team_id: int
    player_id: int
    start: Point
    end: Point
    completed: bool
    recipient_id: int | None


@dataclass(frozen=True)
class Shot:
    event_id: str
    team_id: int
    player_id: int
    minute: int
    location: Point
    xg: float
    outcome: str

    @property
    def is_goal(self) -> bool:
        return self.outcome == "Goal"


@dataclass(frozen=True)
class MatchInfo:
    match_id: int
    competition_id: int
    season_id: int
    match_date: str
    home_team_id: int
    home_team_name: str
    away_team_id: int
    away_team_name: str
    home_score: int
    away_score: int


@dataclass
class MatchEvents:
    passes: list[Pass] = field(default_factory=list)
    shots: list[Shot] = field(default_factory=list)
    players: dict[int, str] = field(default_factory=dict)
    teams: dict[int, str] = field(default_factory=dict)
    # Team id -> goals gifted to that team by an opponent's own goal.
    # Own goals are not shots, so they need counting separately.
    own_goals_for: dict[int, int] = field(default_factory=dict)


@dataclass(frozen=True)
class PlayerStats:
    player_id: int
    team_id: int
    passes_attempted: int = 0
    passes_completed: int = 0
    progressive_passes: int = 0
    shots: int = 0
    goals: int = 0
    xg: float = 0.0


@dataclass(frozen=True)
class PassLink:
    team_id: int
    passer_id: int
    recipient_id: int
    passes: int


@dataclass(frozen=True)
class PlayerPosition:
    team_id: int
    player_id: int
    avg_x: float
    avg_y: float
    touches: int
