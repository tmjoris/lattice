-- Lattice database schema.
-- The Python pipeline is the only writer. The C# API only reads.
-- This file is the single source of truth for table shapes: Postgres runs it
-- on first start (docker-entrypoint-initdb.d) and the pipeline re-applies it
-- before loading, so every statement must be safe to run twice.

CREATE TABLE IF NOT EXISTS competitions (
    competition_id   INTEGER NOT NULL,
    season_id        INTEGER NOT NULL,
    competition_name TEXT    NOT NULL,
    season_name      TEXT    NOT NULL,
    PRIMARY KEY (competition_id, season_id)
);

CREATE TABLE IF NOT EXISTS teams (
    team_id   INTEGER PRIMARY KEY,
    team_name TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS players (
    player_id   INTEGER PRIMARY KEY,
    player_name TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS matches (
    match_id       INTEGER PRIMARY KEY,
    competition_id INTEGER NOT NULL,
    season_id      INTEGER NOT NULL,
    match_date     DATE    NOT NULL,
    home_team_id   INTEGER NOT NULL REFERENCES teams (team_id),
    away_team_id   INTEGER NOT NULL REFERENCES teams (team_id),
    home_score     INTEGER NOT NULL,
    away_score     INTEGER NOT NULL,
    FOREIGN KEY (competition_id, season_id) REFERENCES competitions (competition_id, season_id)
);

CREATE INDEX IF NOT EXISTS ix_matches_competition_season ON matches (competition_id, season_id);

-- One row per player per match: the per-player numbers the API serves.
CREATE TABLE IF NOT EXISTS player_match_stats (
    match_id           INTEGER NOT NULL REFERENCES matches (match_id) ON DELETE CASCADE,
    player_id          INTEGER NOT NULL REFERENCES players (player_id),
    team_id            INTEGER NOT NULL REFERENCES teams (team_id),
    passes_attempted   INTEGER NOT NULL,
    passes_completed   INTEGER NOT NULL,
    progressive_passes INTEGER NOT NULL,
    shots              INTEGER NOT NULL,
    goals              INTEGER NOT NULL,
    xg                 DOUBLE PRECISION NOT NULL,
    PRIMARY KEY (match_id, player_id)
);

-- Every shot, for the shot map. StatsBomb pitch: 120 x 80, attacking left to right.
CREATE TABLE IF NOT EXISTS shots (
    event_id  UUID PRIMARY KEY,
    match_id  INTEGER NOT NULL REFERENCES matches (match_id) ON DELETE CASCADE,
    team_id   INTEGER NOT NULL REFERENCES teams (team_id),
    player_id INTEGER NOT NULL REFERENCES players (player_id),
    minute    INTEGER NOT NULL,
    x         DOUBLE PRECISION NOT NULL,
    y         DOUBLE PRECISION NOT NULL,
    xg        DOUBLE PRECISION NOT NULL,
    outcome   TEXT    NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_shots_match ON shots (match_id);

-- Pass network edges: completed passes from one player to another.
CREATE TABLE IF NOT EXISTS pass_links (
    match_id     INTEGER NOT NULL REFERENCES matches (match_id) ON DELETE CASCADE,
    team_id      INTEGER NOT NULL REFERENCES teams (team_id),
    passer_id    INTEGER NOT NULL REFERENCES players (player_id),
    recipient_id INTEGER NOT NULL REFERENCES players (player_id),
    passes       INTEGER NOT NULL,
    PRIMARY KEY (match_id, passer_id, recipient_id)
);

-- Pass network nodes: where each player was on average when passing or receiving.
CREATE TABLE IF NOT EXISTS player_positions (
    match_id  INTEGER NOT NULL REFERENCES matches (match_id) ON DELETE CASCADE,
    team_id   INTEGER NOT NULL REFERENCES teams (team_id),
    player_id INTEGER NOT NULL REFERENCES players (player_id),
    avg_x     DOUBLE PRECISION NOT NULL,
    avg_y     DOUBLE PRECISION NOT NULL,
    touches   INTEGER NOT NULL,
    PRIMARY KEY (match_id, player_id)
);
