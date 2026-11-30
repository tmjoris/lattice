"""Football metrics, as pure functions over the dataclasses in models.py.

Nothing in this module reads files or talks to the database, which is what
makes it easy to test with small hand-made inputs.
"""

import math
from collections import Counter, defaultdict
from collections.abc import Iterable

from .models import MatchEvents, MatchInfo, Pass, PassLink, PlayerPosition, PlayerStats, Point

# Centre of the goal being attacked, in StatsBomb coordinates.
GOAL: Point = (120.0, 40.0)

# Our definition of a progressive pass (definitions vary between providers):
#  - it was completed,
#  - it started outside the passer's own defensive 40% of the pitch (x >= 48),
#  - it ended at least 25% closer to the goal centre than it started.
PROGRESSIVE_MIN_START_X = 48.0
PROGRESSIVE_DISTANCE_RATIO = 0.75


def distance_to_goal(point: Point) -> float:
    return math.dist(point, GOAL)


def is_progressive(p: Pass) -> bool:
    if not p.completed or p.start[0] < PROGRESSIVE_MIN_START_X:
        return False
    return distance_to_goal(p.end) <= PROGRESSIVE_DISTANCE_RATIO * distance_to_goal(p.start)


def player_stats(events: MatchEvents) -> list[PlayerStats]:
    """Per-player totals for one match. Players with no passes or shots are left out."""
    totals: dict[int, dict] = {}

    def row(player_id: int, team_id: int) -> dict:
        return totals.setdefault(
            player_id,
            {"player_id": player_id, "team_id": team_id, "passes_attempted": 0,
             "passes_completed": 0, "progressive_passes": 0, "shots": 0, "goals": 0, "xg": 0.0},
        )

    for p in events.passes:
        r = row(p.player_id, p.team_id)
        r["passes_attempted"] += 1
        r["passes_completed"] += int(p.completed)
        r["progressive_passes"] += int(is_progressive(p))

    for s in events.shots:
        r = row(s.player_id, s.team_id)
        r["shots"] += 1
        r["goals"] += int(s.is_goal)
        r["xg"] += s.xg

    return [PlayerStats(**r) for r in sorted(totals.values(), key=lambda r: r["player_id"])]


def team_goals(events: MatchEvents) -> dict[int, int]:
    """Goals per team from the event data: goals from shots plus own goals in their favour."""
    goals = Counter(s.team_id for s in events.shots if s.is_goal)
    goals.update(events.own_goals_for)
    return dict(goals)


def score_mismatches(match: MatchInfo, events: MatchEvents) -> list[str]:
    """Compare the event data with the official score. An empty list means they agree.

    This is the pipeline's self-check: if events are missing or parsed wrongly,
    the goals we count stop adding up to the real result.
    """
    counted = team_goals(events)
    problems = []
    for team_id, name, official in (
        (match.home_team_id, match.home_team_name, match.home_score),
        (match.away_team_id, match.away_team_name, match.away_score),
    ):
        if counted.get(team_id, 0) != official:
            problems.append(f"{name}: events give {counted.get(team_id, 0)} goals, official score is {official}")
    return problems


def pass_links(passes: Iterable[Pass]) -> list[PassLink]:
    """Count completed passes between each passer and recipient pair."""
    counts: Counter[tuple[int, int, int]] = Counter(
        (p.team_id, p.player_id, p.recipient_id)
        for p in passes
        if p.completed and p.recipient_id is not None
    )
    return [
        PassLink(team_id=team, passer_id=passer, recipient_id=recipient, passes=n)
        for (team, passer, recipient), n in sorted(counts.items())
    ]


def player_positions(passes: Iterable[Pass]) -> list[PlayerPosition]:
    """Average position of each player across the passes they made and received.

    A pass counts once for the passer (at its start) and, if completed, once
    for the recipient (at its end). That is where the pass network draws the
    player's node.
    """
    points: dict[int, list[Point]] = defaultdict(list)
    team_of: dict[int, int] = {}

    for p in passes:
        points[p.player_id].append(p.start)
        team_of[p.player_id] = p.team_id
        if p.completed and p.recipient_id is not None:
            points[p.recipient_id].append(p.end)
            team_of.setdefault(p.recipient_id, p.team_id)

    return [
        PlayerPosition(
            team_id=team_of[player_id],
            player_id=player_id,
            avg_x=sum(x for x, _ in pts) / len(pts),
            avg_y=sum(y for _, y in pts) / len(pts),
            touches=len(pts),
        )
        for player_id, pts in sorted(points.items())
    ]
