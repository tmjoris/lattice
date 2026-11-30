import { useEffect, useState } from "react";
import { api, type Competition, type MatchSummary, type PassNetwork, type PlayerMatchStats, type Shot } from "./api";
import { PassNetworkView } from "./components/PassNetworkView";
import { PlayerTable } from "./components/PlayerTable";
import { ShotMapView } from "./components/ShotMapView";

const key = (c: Competition) => `${c.competitionId}-${c.seasonId}`;

/** Links look like #/match/3775574?team=746&min=8, so a view can be shared or bookmarked. */
function readLink(): { matchId: number; teamId: number | null; minPasses: number | null } | null {
  const found = window.location.hash.match(/^#\/match\/(\d+)(?:\?(.*))?$/);
  if (!found) return null;
  const params = new URLSearchParams(found[2] ?? "");
  const team = params.get("team");
  const min = params.get("min");
  return { matchId: Number(found[1]), teamId: team ? Number(team) : null, minPasses: min ? Number(min) : null };
}

export default function App() {
  const [competitions, setCompetitions] = useState<Competition[]>([]);
  const [competition, setCompetition] = useState<Competition | null>(null);
  const [matches, setMatches] = useState<MatchSummary[]>([]);
  const [totalMatches, setTotalMatches] = useState(0);
  const [page, setPage] = useState(1);
  const [match, setMatch] = useState<MatchSummary | null>(null);
  const [teamId, setTeamId] = useState<number | null>(null);
  const [minPasses, setMinPasses] = useState(3);
  const [players, setPlayers] = useState<PlayerMatchStats[]>([]);
  const [shots, setShots] = useState<Shot[]>([]);
  const [network, setNetwork] = useState<PassNetwork | null>(null);
  const [error, setError] = useState<string | null>(null);

  const fail = (e: unknown) => setError(e instanceof Error ? e.message : String(e));

  useEffect(() => {
    api.competitions().then((list) => {
      setCompetitions(list);
      setCompetition(list[0] ?? null);
    }, fail);

    const link = readLink();
    if (link) {
      api.match(link.matchId).then((m) => {
        setMatch(m);
        setTeamId(link.teamId === m.away.id ? m.away.id : m.home.id);
        if (link.minPasses && link.minPasses >= 1 && link.minPasses <= 15) setMinPasses(link.minPasses);
      }, fail);
    }
  }, []);

  // Keep the address bar in step with what's on screen.
  useEffect(() => {
    if (!match || teamId === null) return;
    window.history.replaceState(null, "", `#/match/${match.matchId}?team=${teamId}&min=${minPasses}`);
  }, [match, teamId, minPasses]);

  // Each effect ignores responses that arrive after the user has moved on,
  // so a slow request can't overwrite newer data.
  useEffect(() => {
    if (!competition) return;
    let stale = false;
    api.matches(competition, page).then((result) => {
      if (stale) return;
      setMatches((previous) => (page === 1 ? result.items : [...previous, ...result.items]));
      setTotalMatches(result.totalCount);
    }, fail);
    return () => { stale = true; };
  }, [competition, page]);

  useEffect(() => {
    if (!match) return;
    let stale = false;
    Promise.all([api.players(match.matchId), api.shots(match.matchId)]).then(([p, s]) => {
      if (stale) return;
      setPlayers(p);
      setShots(s);
    }, fail);
    return () => { stale = true; };
  }, [match]);

  useEffect(() => {
    if (!match || teamId === null) return;
    let stale = false;
    api.passNetwork(match.matchId, teamId, minPasses).then((n) => { if (!stale) setNetwork(n); }, fail);
    return () => { stale = true; };
  }, [match, teamId, minPasses]);

  const chooseCompetition = (value: string) => {
    setCompetition(competitions.find((c) => key(c) === value) ?? null);
    setPage(1);
    setMatch(null);
  };

  const chooseMatch = (m: MatchSummary) => {
    setError(null);
    setNetwork(null);
    setMatch(m);
    setTeamId(m.home.id);
  };

  const team = match && (teamId === match.home.id ? match.home : match.away);

  return (
    <div className="layout">
      <aside className="sidebar">
        <h1>Lattice</h1>
        <p className="tagline">Pass networks and shot maps from StatsBomb open data</p>

        <label className="field">
          Competition
          <select value={competition ? key(competition) : ""} onChange={(e) => chooseCompetition(e.target.value)}>
            {competitions.map((c) => (
              <option key={key(c)} value={key(c)}>{c.competitionName} {c.seasonName}</option>
            ))}
          </select>
        </label>

        <ul className="match-list">
          {matches.map((m) => (
            <li key={m.matchId}>
              <button className={m.matchId === match?.matchId ? "selected" : ""} onClick={() => chooseMatch(m)}>
                <span className="date">{m.date}</span>
                <span>{m.home.name} {m.homeScore}–{m.awayScore} {m.away.name}</span>
              </button>
            </li>
          ))}
        </ul>
        {matches.length < totalMatches && (
          <button className="more" onClick={() => setPage((p) => p + 1)}>
            Load more ({totalMatches - matches.length} left)
          </button>
        )}
      </aside>

      <main>
        {error && <p className="error" role="alert">Couldn't load data: {error}</p>}
        {!match && !error && <p className="empty">Pick a match on the left.</p>}

        {match && team && (
          <>
            <header className="match-header">
              <h2>{match.home.name} {match.homeScore}–{match.awayScore} {match.away.name}</h2>
              <span className="date">{match.date}</span>
            </header>

            <div className="controls">
              <div className="toggle" role="group" aria-label="Team">
                {[match.home, match.away].map((t) => (
                  <button key={t.id} className={t.id === teamId ? "selected" : ""} onClick={() => setTeamId(t.id)}>
                    {t.name}
                  </button>
                ))}
              </div>
              <label className="field inline">
                Min. passes per link: <strong>{minPasses}</strong>
                <input type="range" min={1} max={15} value={minPasses}
                       onChange={(e) => setMinPasses(Number(e.target.value))} />
              </label>
            </div>

            <div className="charts">
              <figure>
                {network ? <PassNetworkView network={network} teamName={team.name} /> : <div className="placeholder" />}
                <figcaption>
                  {team.name} pass network: node size is involvement in passing, line width is completed passes between the pair.
                </figcaption>
              </figure>
              <figure>
                <ShotMapView shots={shots} match={match} />
                <figcaption>
                  Shots: {match.home.name} attack right, {match.away.name} attack left. Size is xG, filled is a goal.
                </figcaption>
              </figure>
            </div>

            <h3>{team.name} players</h3>
            <PlayerTable players={players.filter((p) => p.teamId === teamId)} />
          </>
        )}
      </main>
    </div>
  );
}
