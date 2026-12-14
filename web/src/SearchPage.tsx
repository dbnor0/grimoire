import { useEffect, useRef, useState } from 'react';
import { errorText, get, query } from './api';
import { CardDetail } from './CardDetail';
import { ColorPips } from './ColorPips';
import type { Card, CardSearchPage, CardSuggestions, FacetCount, SearchCriteria } from './types';

const COLORS = ['W', 'U', 'B', 'R', 'G'];
const FORMATS = ['', 'standard', 'pioneer', 'modern', 'legacy', 'vintage', 'commander', 'pauper'];
const RARITIES = ['', 'common', 'uncommon', 'rare', 'mythic', 'special', 'bonus'];

const EMPTY: SearchCriteria = { q: '', colors: [], colorMatch: 'including', type: '', format: '', rarity: '', mvMin: '', mvMax: '', sort: '' };

function searchPath(criteria: SearchCriteria, cursor: string | null): string {
  return '/api/cards/search' + query({
    q: criteria.q,
    colors: criteria.colors.join(','),
    colorMatch: criteria.colors.length ? criteria.colorMatch : '',
    type: criteria.type,
    format: criteria.format,
    rarity: criteria.rarity,
    mvMin: criteria.mvMin,
    mvMax: criteria.mvMax,
    sort: criteria.sort,
    pageSize: 40,
    cursor,
  });
}

export function SearchPage() {
  const [criteria, setCriteria] = useState<SearchCriteria>(EMPTY);
  const [text, setText] = useState('');
  const [page, setPage] = useState<CardSearchPage | null>(null);
  const [items, setItems] = useState<Card[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);
  const [refreshKey, setRefreshKey] = useState(0);

  const update = (patch: Partial<SearchCriteria>) => setCriteria(c => ({ ...c, ...patch }));

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    get<CardSearchPage>(searchPath(criteria, null))
      .then(r => { if (!cancelled) { setPage(r.data); setItems(r.data.items); setError(null); } })
      .catch(e => { if (!cancelled) { setError(errorText(e)); setPage(null); setItems([]); } })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [criteria, refreshKey]);

  const loadMore = async () => {
    if (!page?.nextCursor) return;
    setLoading(true);
    try {
      const r = await get<CardSearchPage>(searchPath(criteria, page.nextCursor));
      setPage(r.data);
      setItems(current => [...current, ...r.data.items]);
    } catch (e) {
      setError(errorText(e));
    } finally {
      setLoading(false);
    }
  };

  const toggleColor = (color: string) =>
    update({ colors: criteria.colors.includes(color) ? criteria.colors.filter(c => c !== color) : [...criteria.colors, color] });

  return (
    <div className="search-layout">
      <aside className="filters">
        <Autocomplete
          text={text}
          onText={setText}
          onSubmit={() => update({ q: text.trim() })}
          onPick={id => setSelectedId(id)}
        />

        <label>Colors</label>
        <div className="row">
          {COLORS.map(c => (
            <button key={c} className={criteria.colors.includes(c) ? `pip-btn on c-${c}` : `pip-btn c-${c}`} onClick={() => toggleColor(c)}>{c}</button>
          ))}
        </div>
        <select value={criteria.colorMatch} onChange={e => update({ colorMatch: e.target.value })}>
          <option value="including">including</option>
          <option value="exact">exact</option>
          <option value="atMost">at most</option>
        </select>

        <label>Type</label>
        <input value={criteria.type} placeholder="creature, elf…" onChange={e => update({ type: e.target.value })} />

        <label>Format</label>
        <select value={criteria.format} onChange={e => update({ format: e.target.value })}>
          {FORMATS.map(f => <option key={f} value={f}>{f || 'any'}</option>)}
        </select>

        <label>Rarity</label>
        <select value={criteria.rarity} onChange={e => update({ rarity: e.target.value })}>
          {RARITIES.map(r => <option key={r} value={r}>{r || 'any'}</option>)}
        </select>

        <label>Mana value</label>
        <div className="row">
          <input className="small" value={criteria.mvMin} placeholder="min" onChange={e => update({ mvMin: e.target.value })} />
          <input className="small" value={criteria.mvMax} placeholder="max" onChange={e => update({ mvMax: e.target.value })} />
        </div>

        <label>Sort</label>
        <select value={criteria.sort} onChange={e => update({ sort: e.target.value })}>
          <option value="">default</option>
          <option value="relevance">relevance</option>
          <option value="name">name</option>
          <option value="mv">mana value</option>
          <option value="price">price</option>
        </select>

        <div className="row">
          <button onClick={() => { setCriteria(EMPTY); setText(''); }}>Reset</button>
          <button onClick={() => setCreating(true)}>New card</button>
        </div>

        {page && (
          <>
            <Facet title="Colors" counts={page.facets.colors} onPick={v => update({ colors: [v] })} />
            <Facet title="Types" counts={page.facets.types} onPick={v => update({ type: v })} />
            <Facet title="Rarity" counts={page.facets.rarity} onPick={v => update({ rarity: v })} />
            <Facet title="Mana value" counts={page.facets.manaValue} onPick={v => update({ mvMin: v, mvMax: v })} />
          </>
        )}
      </aside>

      <section className="results">
        <div className="status-line">
          {error && <span className="error">{error}</span>}
          {page && !error && (
            <span>
              {page.total.relation === 'gte' ? '≥ ' : ''}{page.total.value.toLocaleString()} cards · showing {items.length} · ES took {page.tookMs} ms
              {criteria.q && <> · q = “{criteria.q}”</>}
            </span>
          )}
          {loading && <span className="muted"> loading…</span>}
          <button className="link" onClick={() => setRefreshKey(k => k + 1)}>refresh</button>
        </div>

        <div className="grid">
          {items.map(card => (
            <div key={card.id} className={card.id === selectedId ? 'tile selected' : 'tile'} onClick={() => setSelectedId(card.id)}>
              {card.imageUrl ? <img src={card.imageUrl} alt={card.name} loading="lazy" /> : <div className="noimg">{card.name}</div>}
              <div className="tile-caption">
                <span className="tile-name">{card.name}</span>
                <span className="muted">{card.manaCost ?? ''} <ColorPips colors={card.colors} /></span>
              </div>
            </div>
          ))}
        </div>

        {page?.nextCursor && <button className="more" disabled={loading} onClick={loadMore}>Load more</button>}
      </section>

      {(selectedId || creating) && (
        <CardDetail
          key={selectedId ?? 'new'}
          id={creating ? null : selectedId}
          onClose={() => { setSelectedId(null); setCreating(false); }}
          onChanged={id => { setCreating(false); setSelectedId(id); setTimeout(() => setRefreshKey(k => k + 1), 1200); }}
        />
      )}
    </div>
  );
}

function Facet({ title, counts, onPick }: { title: string; counts: FacetCount[]; onPick: (value: string) => void }) {
  if (!counts.length) return null;
  return (
    <div className="facet">
      <label>{title}</label>
      {counts.slice(0, 12).map(f => (
        <button key={f.value} className="facet-row" onClick={() => onPick(f.value)}>
          <span>{f.value}</span><span className="muted">{f.count.toLocaleString()}</span>
        </button>
      ))}
    </div>
  );
}

function Autocomplete({ text, onText, onSubmit, onPick }: {
  text: string; onText: (t: string) => void; onSubmit: () => void; onPick: (id: string) => void;
}) {
  const [suggestions, setSuggestions] = useState<CardSuggestions['items']>([]);
  const [open, setOpen] = useState(false);
  const timer = useRef<number>();

  useEffect(() => {
    window.clearTimeout(timer.current);
    if (!text.trim()) { setSuggestions([]); return; }
    timer.current = window.setTimeout(() => {
      get<CardSuggestions>('/api/cards/autocomplete' + query({ prefix: text, limit: 8 }))
        .then(r => setSuggestions(r.data.items))
        .catch(() => setSuggestions([]));
    }, 150);
  }, [text]);

  return (
    <div className="autocomplete">
      <label>Search</label>
      <input
        value={text}
        placeholder='lightning bolt, "draw a card"…'
        onChange={e => { onText(e.target.value); setOpen(true); }}
        onKeyDown={e => { if (e.key === 'Enter') { setOpen(false); onSubmit(); } }}
        onBlur={() => setTimeout(() => setOpen(false), 150)}
      />
      {open && suggestions.length > 0 && (
        <ul className="suggestions">
          {suggestions.map(s => (
            <li key={s.id} onMouseDown={() => { onPick(s.id); setOpen(false); }}>{s.name}</li>
          ))}
        </ul>
      )}
    </div>
  );
}
