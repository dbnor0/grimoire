// Shapes of the API's JSON (camelCase, enums as strings).

export type Legality = 'Legal' | 'NotLegal' | 'Banned' | 'Restricted';

export interface Card {
  id: string;
  source?: 'Scryfall' | 'Manual';
  oracleId?: string | null;
  name: string;
  manaCost?: string | null;
  manaValue?: number | null;
  typeLine: string;
  oracleText?: string | null;
  power?: string | null;
  toughness?: string | null;
  loyalty?: string | null;
  colors?: string[];
  colorIdentity?: string[];
  keywords?: string[];
  legalities?: Record<string, Legality>;
  rarity?: string | null;
  setCode?: string | null;
  releasedAt?: string | null;
  priceUsd?: number | null;
  imageUrl?: string | null;
  edhrecRank?: number | null;
  createdAt?: number;
  updatedAt?: number;
  version?: string;
}

export interface FacetCount {
  value: string;
  count: number;
}

export interface CardSearchPage {
  items: Card[];
  total: { value: number; relation: string };
  facets: { colors: FacetCount[]; types: FacetCount[]; rarity: FacetCount[]; manaValue: FacetCount[] };
  nextCursor: string | null;
  tookMs: number;
}

export interface CardSuggestions {
  items: { id: string; name: string }[];
  tookMs: number;
}

export interface OutboxEvent {
  id: number;
  cardId: string;
  operation: 'Upsert' | 'Delete';
  status: 'Pending' | 'Processed' | 'Parked';
  occurredAt: number;
  pickedAt: number | null;
  processedAt: number | null;
  attempts: number;
  nextAttemptAt: number;
  lastError: string | null;
}

export interface SyncStatus {
  paused: boolean;
  pending: number;
  oldestPendingAgeMs: number | null;
  parked: number;
  lagMs: { events: number; p50: number; p95: number; max: number };
  recent: OutboxEvent[];
}

export interface ProbeTimeline {
  cardId: string;
  commitMs: number;
  queuedMs: number | null;
  indexedMs: number | null;
  getVisibleMs: number | null;
  searchVisibleMs: number | null;
  totalMs: number;
  timedOut: boolean;
}

export interface CardIdSample {
  count: number;
  ids: string[];
}

export interface ConsistencyReport {
  dbCount: number;
  esCount: number;
  missingInEs: CardIdSample;
  orphanedInEs: CardIdSample;
  staleInEs: CardIdSample;
  queued: number;
  isConsistent: boolean;
}

export interface SearchCriteria {
  q: string;
  colors: string[];
  colorMatch: string;
  type: string;
  format: string;
  rarity: string;
  mvMin: string;
  mvMax: string;
  sort: string;
}
