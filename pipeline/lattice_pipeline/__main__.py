"""Command line entry point.

    python -m lattice_pipeline competitions
    python -m lattice_pipeline load --competition 37 --season 90 --limit 10
"""

import argparse
import os
import sys
from pathlib import Path

from . import metrics
from .parse import parse_events, parse_match
from .source import OpenDataSource

DEFAULT_DSN = "postgresql://lattice:lattice@localhost:5432/lattice"
DEFAULT_SCHEMA = Path(__file__).resolve().parents[2] / "db" / "schema.sql"
DEFAULT_CACHE = Path(__file__).resolve().parents[1] / ".cache"


def list_competitions(source: OpenDataSource) -> None:
    for c in sorted(source.competitions(), key=lambda c: (c["competition_name"], c["season_name"])):
        print(f'{c["competition_id"]:>4} {c["season_id"]:>4}  {c["competition_name"]} {c["season_name"]}')


def load(source: OpenDataSource, dsn: str, schema: Path, competition_id: int,
         season_id: int, limit: int | None) -> None:
    import psycopg  # imported here so "competitions" works without a database driver

    from . import db

    competition = next(
        (c for c in source.competitions()
         if c["competition_id"] == competition_id and c["season_id"] == season_id),
        None,
    )
    if competition is None:
        sys.exit(f"No competition {competition_id} / season {season_id}. "
                 "Run 'python -m lattice_pipeline competitions' to see the options.")

    raw_matches = sorted(source.matches(competition_id, season_id), key=lambda m: m["match_date"])
    if limit:
        raw_matches = raw_matches[:limit]

    mismatched = 0
    with psycopg.connect(dsn) as conn:
        db.apply_schema(conn, schema)
        db.upsert_competition(conn, competition_id, season_id,
                              competition["competition_name"], competition["season_name"])

        for i, raw in enumerate(raw_matches, start=1):
            match = parse_match(raw)
            events = parse_events(source.events(match.match_id))
            db.load_match(
                conn,
                match,
                events,
                stats=metrics.player_stats(events),
                links=metrics.pass_links(events.passes),
                positions=metrics.player_positions(events.passes),
            )
            print(f"[{i}/{len(raw_matches)}] {match.match_date} "
                  f"{match.home_team_name} {match.home_score}-{match.away_score} {match.away_team_name}")
            problems = metrics.score_mismatches(match, events)
            for problem in problems:
                print(f"    WARNING {problem}")
            mismatched += bool(problems)

    if mismatched:
        # Non-zero exit so CI fails if parsing ever stops agreeing with real results.
        sys.exit(f"{mismatched} match(es) did not reconcile with the official score.")
    else:
        print(f"All {len(raw_matches)} matches reconcile with the official score.")


def main(argv: list[str] | None = None) -> None:
    parser = argparse.ArgumentParser(prog="lattice_pipeline")
    parser.add_argument("--cache", type=Path, default=Path(os.environ.get("LATTICE_CACHE", DEFAULT_CACHE)))
    commands = parser.add_subparsers(dest="command", required=True)

    commands.add_parser("competitions", help="list competitions and seasons in the open data")

    load_cmd = commands.add_parser("load", help="load one season into PostgreSQL")
    load_cmd.add_argument("--competition", type=int, required=True)
    load_cmd.add_argument("--season", type=int, required=True)
    load_cmd.add_argument("--limit", type=int, help="only load the first N matches")
    load_cmd.add_argument("--dsn", default=os.environ.get("LATTICE_DSN", DEFAULT_DSN))
    load_cmd.add_argument("--schema", type=Path,
                          default=Path(os.environ.get("LATTICE_SCHEMA", DEFAULT_SCHEMA)))

    args = parser.parse_args(argv)
    source = OpenDataSource(args.cache)

    if args.command == "competitions":
        list_competitions(source)
    else:
        load(source, args.dsn, args.schema, args.competition, args.season, args.limit)


if __name__ == "__main__":
    main()
