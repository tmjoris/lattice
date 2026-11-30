// Types mirror the C# DTOs in api/Lattice.Api/Contracts/Dtos.cs (JSON is camelCase).

export interface Competition {
  competitionId: number;
  seasonId: number;
  competitionName: string;
  seasonName: string;
}

export interface TeamRef {
  id: number;
  name: string;
}

export interface MatchSummary {
  matchId: number;
  competitionId: number;
  seasonId: number;
  date: string;
  home: TeamRef;
  away: TeamRef;
  homeScore: number;
  awayScore: number;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface PlayerMatchStats {
  playerId: number;
  playerName: string;
  teamId: number;
  passesAttempted: number;
  passesCompleted: number;
  passCompletionPct: number | null;
  progressivePasses: number;
  shots: number;
  goals: number;
  xg: number;
}

export interface Shot {
  eventId: string;
  teamId: number;
  playerId: number;
  playerName: string;
  minute: number;
  x: number;
  y: number;
  xg: number;
  outcome: string;
}

export interface PassNetwork {
  matchId: number;
  teamId: number;
  minPasses: number;
  nodes: { playerId: number; playerName: string; x: number; y: number; touches: number }[];
  edges: { passerId: number; recipientId: number; passes: number }[];
}

async function get<T>(path: string): Promise<T> {
  const response = await fetch(path);
  if (!response.ok) {
    // The API returns RFC 7807 problem details; surface the title if there is one.
    const problem = await response.json().catch(() => null);
    throw new Error(problem?.title ?? `${response.status} ${response.statusText}`);
  }
  return response.json() as Promise<T>;
}

export const api = {
  competitions: () => get<Competition[]>("/api/competitions"),
  matches: (c: Competition, page: number) =>
    get<Paged<MatchSummary>>(
      `/api/matches?competitionId=${c.competitionId}&seasonId=${c.seasonId}&page=${page}&pageSize=50`,
    ),
  match: (matchId: number) => get<MatchSummary>(`/api/matches/${matchId}`),
  players: (matchId: number) => get<PlayerMatchStats[]>(`/api/matches/${matchId}/players`),
  shots: (matchId: number) => get<Shot[]>(`/api/matches/${matchId}/shots`),
  passNetwork: (matchId: number, teamId: number, minPasses: number) =>
    get<PassNetwork>(`/api/matches/${matchId}/pass-network?teamId=${teamId}&minPasses=${minPasses}`),
};
