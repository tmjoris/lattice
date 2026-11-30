"""Parsing tests use trimmed-down copies of real StatsBomb event shapes."""

from lattice_pipeline.parse import parse_events

TEAM = {"id": 746, "name": "Home FC"}
PLAYER = {"id": 10, "name": "Alex Passer"}
RECIPIENT = {"id": 8, "name": "Sam Receiver"}


def pass_event(outcome=None):
    details = {"end_location": [70.0, 30.0], "recipient": RECIPIENT}
    if outcome:
        details["outcome"] = {"id": 9, "name": outcome}
    return {"id": "a", "type": {"id": 30, "name": "Pass"}, "team": TEAM, "player": PLAYER,
            "location": [60.0, 40.0], "minute": 3, "pass": details}


def test_pass_is_completed_only_when_it_has_no_outcome():
    [p] = parse_events([pass_event()]).passes
    assert p.completed
    assert (p.start, p.end, p.recipient_id) == ((60.0, 40.0), (70.0, 30.0), 8)

    for outcome in ("Incomplete", "Out", "Pass Offside", "Unknown"):
        [p] = parse_events([pass_event(outcome)]).passes
        assert not p.completed, outcome


def test_own_goals_are_counted_for_the_team_that_benefits():
    # StatsBomb logs one own goal as two events: "Against" for the unlucky team,
    # "For" for the team that gets the goal. Only "For" should count.
    against = {"id": "o1", "type": {"id": 20, "name": "Own Goal Against"},
               "team": {"id": 2, "name": "Away FC"}, "player": PLAYER, "minute": 52}
    for_event = {"id": "o2", "type": {"id": 25, "name": "Own Goal For"}, "team": TEAM, "minute": 52}

    events = parse_events([against, for_event])

    assert events.own_goals_for == {746: 1}
    assert events.shots == []
