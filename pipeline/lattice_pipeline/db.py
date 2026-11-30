"""Write matches and their metrics to PostgreSQL.

Loading is idempotent: re-loading a match deletes its old metric rows and
inserts fresh ones inside one transaction, so a crash half-way never leaves
a match with partial data and running the pipeline twice is harmless.
"""

from pathlib import Path

import psycopg

from .models import MatchEvents, MatchInfo, PassLink, PlayerPosition, PlayerStats


def apply_schema(conn: psycopg.Connection, schema_path: Path) -> None:
    conn.execute(schema_path.read_text(encoding="utf-8"))
    conn.commit()


def upsert_competition(conn: psycopg.Connection, competition_id: int, season_id: int,
                       competition_name: str, season_name: str) -> None:
    conn.execute(
        """
        INSERT INTO competitions (competition_id, season_id, competition_name, season_name)
        VALUES (%s, %s, %s, %s)
        ON CONFLICT (competition_id, season_id)
        DO UPDATE SET competition_name = EXCLUDED.competition_name,
                      season_name      = EXCLUDED.season_name
        """,
        (competition_id, season_id, competition_name, season_name),
    )
    conn.commit()


def load_match(
    conn: psycopg.Connection,
    match: MatchInfo,
    events: MatchEvents,
    stats: list[PlayerStats],
    links: list[PassLink],
    positions: list[PlayerPosition],
) -> None:
    teams = {**events.teams, match.home_team_id: match.home_team_name,
             match.away_team_id: match.away_team_name}

    with conn.transaction():
        with conn.cursor() as cur:
            cur.executemany(
                """INSERT INTO teams (team_id, team_name) VALUES (%s, %s)
                   ON CONFLICT (team_id) DO UPDATE SET team_name = EXCLUDED.team_name""",
                list(teams.items()),
            )
            cur.executemany(
                """INSERT INTO players (player_id, player_name) VALUES (%s, %s)
                   ON CONFLICT (player_id) DO UPDATE SET player_name = EXCLUDED.player_name""",
                list(events.players.items()),
            )
            cur.execute(
                """
                INSERT INTO matches (match_id, competition_id, season_id, match_date,
                                     home_team_id, away_team_id, home_score, away_score)
                VALUES (%s, %s, %s, %s, %s, %s, %s, %s)
                ON CONFLICT (match_id) DO UPDATE SET
                    match_date = EXCLUDED.match_date,
                    home_score = EXCLUDED.home_score,
                    away_score = EXCLUDED.away_score
                """,
                (match.match_id, match.competition_id, match.season_id, match.match_date,
                 match.home_team_id, match.away_team_id, match.home_score, match.away_score),
            )

            for table in ("player_match_stats", "shots", "pass_links", "player_positions"):
                cur.execute(f"DELETE FROM {table} WHERE match_id = %s", (match.match_id,))

            cur.executemany(
                """INSERT INTO player_match_stats (match_id, player_id, team_id, passes_attempted,
                       passes_completed, progressive_passes, shots, goals, xg)
                   VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s)""",
                [(match.match_id, s.player_id, s.team_id, s.passes_attempted, s.passes_completed,
                  s.progressive_passes, s.shots, s.goals, s.xg) for s in stats],
            )
            cur.executemany(
                """INSERT INTO shots (event_id, match_id, team_id, player_id, minute, x, y, xg, outcome)
                   VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s)""",
                [(s.event_id, match.match_id, s.team_id, s.player_id, s.minute,
                  s.location[0], s.location[1], s.xg, s.outcome) for s in events.shots],
            )
            cur.executemany(
                """INSERT INTO pass_links (match_id, team_id, passer_id, recipient_id, passes)
                   VALUES (%s, %s, %s, %s, %s)""",
                [(match.match_id, l.team_id, l.passer_id, l.recipient_id, l.passes) for l in links],
            )
            cur.executemany(
                """INSERT INTO player_positions (match_id, team_id, player_id, avg_x, avg_y, touches)
                   VALUES (%s, %s, %s, %s, %s, %s)""",
                [(match.match_id, p.team_id, p.player_id, p.avg_x, p.avg_y, p.touches)
                 for p in positions],
            )
