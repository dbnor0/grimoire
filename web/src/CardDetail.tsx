import { useEffect, useState } from 'react';
import { errorText, get, request } from './api';
import { ColorPips } from './ColorPips';
import type { Card, Legality } from './types';

const LEGALITIES: Legality[] = ['Legal', 'NotLegal', 'Banned', 'Restricted'];

// The fields create and update accept (PUT is a full replace of these).
const WRITABLE: (keyof Card)[] = [
  'name', 'manaCost', 'manaValue', 'typeLine', 'oracleText', 'power', 'toughness', 'loyalty',
  'colors', 'colorIdentity', 'keywords', 'legalities', 'rarity', 'setCode', 'releasedAt', 'priceUsd', 'imageUrl',
];

const NEW_CARD = {
  name: 'Test Golem',
  typeLine: 'Artifact Creature — Golem',
  manaCost: '{3}',
  manaValue: 3,
  power: '3',
  toughness: '3',
  rarity: 'rare',
  legalities: { modern: 'Legal', legacy: 'Legal' },
};

function writable(card: Card): Partial<Card> {
  const result: Partial<Card> = {};
  for (const key of WRITABLE) (result as Record<string, unknown>)[key] = card[key];
  return result;
}

/** Reads the card from MariaDB (the source of truth), with its ETag. Edits use If-Match. */
export function CardDetail({ id, onClose, onChanged }: {
  id: string | null; onClose: () => void; onChanged: (id: string | null) => void;
}) {
  const [card, setCard] = useState<Card | null>(null);
  const [etag, setEtag] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [draft, setDraft] = useState<string | null>(id ? null : JSON.stringify(NEW_CARD, null, 2));
  const [format, setFormat] = useState('modern');

  const load = async (cardId: string) => {
    try {
      const r = await get<Card>(`/api/cards/${cardId}`);
      setCard(r.data);
      setEtag(r.etag);
      setError(null);
    } catch (e) {
      setError(errorText(e));
      setCard(null);
    }
  };

  useEffect(() => { if (id) void load(id); }, [id]);

  const save = async (body: Partial<Card>) => {
    try {
      if (card) {
        const r = await request<Card>('PUT', `/api/cards/${card.id}`, { body, ifMatch: etag });
        setCard(r.data);
        setEtag(r.etag);
        setMessage(`Saved · ${r.serverTiming ?? ''}`);
        onChanged(r.data.id);
      } else {
        const r = await request<Card>('POST', '/api/cards', { body });
        setMessage('Created');
        onChanged(r.data.id);
      }
      setDraft(null);
      setError(null);
    } catch (e) {
      setError(errorText(e));
    }
  };

  const remove = async () => {
    if (!card || !confirm(`Delete ${card.name}?`)) return;
    try {
      await request('DELETE', `/api/cards/${card.id}`, { ifMatch: etag });
      onChanged(null);
      onClose();
    } catch (e) {
      setError(errorText(e));
    }
  };

  const setLegality = (fmt: string, status: Legality) => {
    if (!card) return;
    const body = writable(card);
    body.legalities = { ...(card.legalities ?? {}), [fmt.trim().toLowerCase()]: status };
    void save(body);
  };

  const saveDraft = () => {
    try {
      void save(JSON.parse(draft ?? '{}'));
    } catch (e) {
      setError(`Invalid JSON: ${errorText(e)}`);
    }
  };

  return (
    <aside className="detail">
      <div className="detail-head">
        <strong>{card?.name ?? (id ? 'Loading…' : 'New card')}</strong>
        <button className="link" onClick={onClose}>close</button>
      </div>

      {error && <div className="error">{error}</div>}
      {message && <div className="ok">{message}</div>}

      {card && draft === null && (
        <>
          {card.imageUrl && <img className="detail-img" src={card.imageUrl} alt={card.name} />}
          <div>{card.manaCost} <ColorPips colors={card.colors} /></div>
          <div className="muted">{card.typeLine}</div>
          {card.oracleText && <p className="oracle">{card.oracleText}</p>}
          {(card.power || card.toughness) && <div>{card.power}/{card.toughness}</div>}
          {card.loyalty && <div>Loyalty {card.loyalty}</div>}

          <table className="meta">
            <tbody>
              <tr><td>source</td><td>{card.source}</td></tr>
              <tr><td>set · rarity</td><td>{card.setCode} · {card.rarity}</td></tr>
              <tr><td>price</td><td>{card.priceUsd != null ? `$${card.priceUsd}` : '—'}</td></tr>
              <tr><td>id</td><td className="mono">{card.id}</td></tr>
              <tr><td>ETag</td><td className="mono">{etag}</td></tr>
              <tr><td>updatedAt</td><td className="mono">{card.updatedAt} ({card.updatedAt ? new Date(card.updatedAt).toLocaleTimeString() : ''})</td></tr>
            </tbody>
          </table>

          <label>Legalities</label>
          <table className="meta">
            <tbody>
              {Object.entries(card.legalities ?? {}).sort().map(([fmt, status]) => (
                <tr key={fmt}>
                  <td>{fmt}</td>
                  <td>
                    <select className={`legality ${status}`} value={status} onChange={e => setLegality(fmt, e.target.value as Legality)}>
                      {LEGALITIES.map(l => <option key={l} value={l}>{l}</option>)}
                    </select>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <div className="row">
            <input className="small" value={format} onChange={e => setFormat(e.target.value)} />
            <button onClick={() => setLegality(format, 'Banned')}>Ban in format</button>
            <button onClick={() => setLegality(format, 'Legal')}>Make legal</button>
          </div>

          <div className="row">
            <button onClick={() => setDraft(JSON.stringify(writable(card), null, 2))}>Edit JSON</button>
            <button onClick={() => void load(card.id)}>Reload</button>
            <button className="danger" disabled={card.source !== 'Manual'} title={card.source !== 'Manual' ? 'Imported cards cannot be deleted (409)' : ''} onClick={remove}>Delete</button>
          </div>
          <p className="muted small-text">Saving uses If-Match with the ETag above; a stale one returns 412. Editing an imported card makes it Manual.</p>
        </>
      )}

      {draft !== null && (
        <>
          <textarea className="json" value={draft} onChange={e => setDraft(e.target.value)} spellCheck={false} />
          <div className="row">
            <button onClick={saveDraft}>{card ? 'Save (PUT)' : 'Create (POST)'}</button>
            <button onClick={() => (card ? setDraft(null) : onClose())}>Cancel</button>
          </div>
        </>
      )}
    </aside>
  );
}
