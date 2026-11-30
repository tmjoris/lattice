"""Metric tests use tiny hand-made inputs where the right answer is obvious."""

import pytest

from lattice_pipeline.metrics import (
    is_progressive,
    pass_links,
    player_positions,
    player_stats,
    score_mismatches,
)
from lattice_pipeline.models import MatchEvents, MatchInfo, Pass, Shot

HOME, AWAY = 1, 2


def make_pass(player, start, end, completed=True, recipient=None, team=HOME):
    return Pass(event_id="p", team_id=team, player_id=player, start=start, end=end,
                completed=completed, recipient_id=recipient)


def make_shot(player, xg, outcome="Saved", team=HOME):
    return Shot(event_id="s", team_id=team, player_id=player, minute=10,
                location=(100.0, 40.0), xg=xg, outcome=outcome)


def test_progressive_pass_rules():
    # 60 from goal -> 45 from goal is exactly 25% closer: counts.
    assert is_progressive(make_pass(10, (60, 40), (75, 40)))
    # 60 -> 45.1 is just short: doesn't.
    assert not is_progressive(make_pass(10, (60, 40), (74.9, 40)))
    # Incomplete passes never count.
    assert not is_progressive(make_pass(10, (60, 40), (110, 40), completed=False))
    # A long ball from the passer's own defensive 40% (x < 48) doesn't count either.
    assert not is_progressive(make_pass(1, (10, 40), (80, 40)))


def test_player_stats_totals():
    events = MatchEvents(
        passes=[make_pass(9, (50, 40), (55, 40)), make_pass(9, (50, 40), (55, 40), completed=False)],
        shots=[make_shot(9, 0.10), make_shot(9, 0.45, outcome="Goal"), make_shot(20, 0.2, team=AWAY)],
        own_goals_for={HOME: 1},
    )
    by_player = {s.player_id: s for s in player_stats(events)}

    striker = by_player[9]
    assert (striker.passes_attempted, striker.passes_completed) == (2, 1)
    assert (striker.shots, striker.goals) == (2, 1)       # the own goal is not the striker's
    assert striker.xg == pytest.approx(0.55)
    assert by_player[20].team_id == AWAY


def test_pass_links_count_only_completed_passes_to_a_teammate():
    passes = [
        make_pass(4, (40, 40), (50, 40), recipient=8),
        make_pass(4, (40, 40), (50, 40), recipient=8),
        make_pass(8, (50, 40), (40, 40), recipient=4),
        make_pass(4, (40, 40), (50, 40), completed=False, recipient=8),
        make_pass(4, (40, 40), (50, 40), recipient=None),
    ]
    links = {(l.passer_id, l.recipient_id): l.passes for l in pass_links(passes)}
    assert links == {(4, 8): 2, (8, 4): 1}


def test_player_positions_average_where_they_passed_and_received():
    passes = [
        make_pass(4, (20, 40), (60, 20), recipient=8),
        make_pass(4, (40, 40), (60, 60), recipient=8),
        make_pass(4, (40, 40), (90, 40), completed=False, recipient=9),  # 9 never received it
    ]
    by_player = {p.player_id: p for p in player_positions(passes)}

    assert (by_player[8].avg_x, by_player[8].avg_y, by_player[8].touches) == (60, 40, 2)
    assert by_player[4].touches == 3
    assert 9 not in by_player


def test_score_check_catches_a_missing_own_goal():
    # A real bug: own goals aren't shots, so early versions came up one goal
    # short in two WSL 2020/21 matches. This check is what found it.
    match = MatchInfo(match_id=1, competition_id=37, season_id=90, match_date="2020-09-06",
                      home_team_id=HOME, home_team_name="Home FC", away_team_id=AWAY,
                      away_team_name="Away FC", home_score=2, away_score=1)
    shots = [make_shot(9, 0.5, "Goal"), make_shot(20, 0.2, "Goal", team=AWAY)]

    [problem] = score_mismatches(match, MatchEvents(shots=shots))
    assert "Home FC" in problem

    assert score_mismatches(match, MatchEvents(shots=shots, own_goals_for={HOME: 1})) == []
