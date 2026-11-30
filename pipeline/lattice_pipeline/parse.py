"""Turn raw StatsBomb JSON into the dataclasses in models.py."""

from typing import Any

from .models import MatchEvents, MatchInfo, Pass, Shot

PASS = "Pass"
SHOT = "Shot"
OWN_GOAL_FOR = "Own Goal For"


def _point(value: Any) -> tuple[float, float] | None:
    if not isinstance(value, list) or len(value) < 2:
        return None
    return float(value[0]), float(value[1])


def parse_match(raw: dict[str, Any]) -> MatchInfo:
    """One entry from data/matches/{competition}/{season}.json."""
    return MatchInfo(
        match_id=raw["match_id"],
        competition_id=raw["competition"]["competition_id"],
        season_id=raw["season"]["season_id"],
        match_date=raw["match_date"],
        home_team_id=raw["home_team"]["home_team_id"],
        home_team_name=raw["home_team"]["home_team_name"],
        away_team_id=raw["away_team"]["away_team_id"],
        away_team_name=raw["away_team"]["away_team_name"],
        home_score=raw["home_score"],
        away_score=raw["away_score"],
    )


def parse_events(raw_events: list[dict[str, Any]]) -> MatchEvents:
    """Keep passes and shots; remember every player and team name we see.

    A StatsBomb pass with no "outcome" key is a completed pass. Any outcome
    (Incomplete, Out, Pass Offside, Unknown, Injury Clearance) means it failed.
    """
    result = MatchEvents()

    for event in raw_events:
        team = event.get("team")
        player = event.get("player")
        if team:
            result.teams[team["id"]] = team["name"]
        if player:
            result.players[player["id"]] = player["name"]

        event_type = event.get("type", {}).get("name")
        if event_type == OWN_GOAL_FOR and team:
            result.own_goals_for[team["id"]] = result.own_goals_for.get(team["id"], 0) + 1
            continue

        location = _point(event.get("location"))
        if not team or not player or location is None:
            continue

        if event_type == PASS:
            details = event.get("pass", {})
            end = _point(details.get("end_location"))
            if end is None:
                continue
            recipient = details.get("recipient")
            if recipient:
                result.players[recipient["id"]] = recipient["name"]
            result.passes.append(
                Pass(
                    event_id=event["id"],
                    team_id=team["id"],
                    player_id=player["id"],
                    start=location,
                    end=end,
                    completed="outcome" not in details,
                    recipient_id=recipient["id"] if recipient else None,
                )
            )

        elif event_type == SHOT:
            details = event.get("shot", {})
            result.shots.append(
                Shot(
                    event_id=event["id"],
                    team_id=team["id"],
                    player_id=player["id"],
                    minute=int(event.get("minute", 0)),
                    location=location,
                    xg=float(details.get("statsbomb_xg", 0.0)),
                    outcome=details.get("outcome", {}).get("name", "Unknown"),
                )
            )

    return result
