import { useEffect, useRef, useState } from 'react';
import { errorText, get, request } from './api';
import type { ConsistencyReport, ProbeTimeline, SyncStatus } from './types';

const POLL_MS = 1000;
const HISTORY = 180; // samples: 3 minutes at one per second

interface Sample {
  at: number;
  pending: number;
  p95: number;
}

export function SyncPage() {
  const [status, setStatus] = useState<SyncStatus | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [history, setHistory] = useState<Sample[]>([]);
  const [probes, setProbes] = useState<ProbeTimeline[]>([]);
  const [consistency, setConsistency] = useState<ConsistencyReport | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const inFlight = useRef(false);

  useEffect(() => {
    const tick = async () => {
      if (inFlight.current) return;
      inFlight.current = true;
      try {
        const r = await get<SyncStatus>('/api/diagnostics/sync');
        setStatus(r.data);
        setError(null);
        setHistory(h => [...h.slice(-(HISTORY - 1)), { at: Date.now(), pending: r.data.pending, p95: r.data.lagMs.p95 }]);
      } catch (e) {
        setError(errorText(e));
      } finally {
        inFlight.current = false;
      }
    };
    void tick();
    const handle = window.setInterval(tick, POLL_MS);
    return () => window.clearInterval(handle);
  }, []);

  const run = async (label: string, action: () => Promise<void>) => {
    setBusy(label);
    setMessage(null);
    try {
      await action();
    } catch (e) {
      setMessage(errorText(e));
    } finally {
      setBusy(null);
    }
  };

  const setPaused = (paused: boolean) => run(paused ? 'pause' : 'resume', async () => {
    await request('PUT', '/api/diagnostics/sync/paused', { body: paused });
  });
  const probe = () => run('probe', async () => {
    const r = await request<ProbeTimeline>('POST', '/api/diagnostics/probe');
    setProbes(p => [r.data, ...p].slice(0, 8));
  });
  const check = () => run('check', async () => {
    setConsistency((await get<ConsistencyReport>('/api/diagnostics/consistency')).data);
  });
  const repair = () => run('repair', async () => {
    const r = await request<ConsistencyReport>('POST', '/api/diagnostics/consistency/repair');
    setConsistency(r.data);
    setMessage(`Repair queued ${r.data.queued} event(s); check again in a moment.`);
  });
  const reindex = () => run('reindex', async () => {
    const r = await request<{ runId: string }>('POST', '/api/admin/reindex/cards');
    setMessage(`Reindex started (run ${r.data.runId}). Watch pending and the REINDEX log lines; check consistency when done.`);
  });

  return (
    <div className="sync">
      {error && <div className="error">{error}</div>}

      <div className="stats">
        <Stat label="sync" value={status ? (status.paused ? 'PAUSED' : 'running') : '…'} tone={status?.paused ? 'warn' : 'ok'} />
        <Stat label="pending" value={status?.pending ?? '…'} tone={status && status.pending > 0 ? 'warn' : undefined} />
        <Stat label="oldest pending" value={status?.oldestPendingAgeMs != null ? `${status.oldestPendingAgeMs} ms` : '—'} />
        <Stat label="parked" value={status?.parked ?? '…'} tone={status && status.parked > 0 ? 'bad' : undefined} />
        <Stat label="lag p50 / p95 / max (5 min)" value={status ? `${status.lagMs.p50} / ${status.lagMs.p95} / ${status.lagMs.max} ms` : '…'} />
        <Stat label="events in window" value={status?.lagMs.events ?? '…'} />
      </div>

      <div className="row actions">
        {status?.paused
          ? <button disabled={!!busy} onClick={() => setPaused(false)}>Resume sync</button>
          : <button disabled={!!busy} onClick={() => setPaused(true)}>Pause sync</button>}
        <button disabled={!!busy} onClick={probe}>{busy === 'probe' ? 'Probing…' : 'Run probe'}</button>
        <button disabled={!!busy} onClick={check}>{busy === 'check' ? 'Checking…' : 'Check consistency'}</button>
        <button disabled={!!busy} onClick={repair}>Repair</button>
        <button disabled={!!busy} onClick={reindex}>Reindex</button>
      </div>
      {message && <div className="note">{message}</div>}

      <h3>Pending outbox events (last 3 min)</h3>
      <Chart samples={history} />

      {probes.length > 0 && (
        <>
          <h3>Probe timelines</h3>
          <ProbeChart probes={probes} />
        </>
      )}

      {consistency && (
        <>
          <h3>Consistency {consistency.isConsistent ? <span className="ok">clean</span> : <span className="error">drift</span>}</h3>
          <table className="meta wide">
            <tbody>
              <tr><td>MariaDB</td><td>{consistency.dbCount.toLocaleString()}</td></tr>
              <tr><td>Elasticsearch</td><td>{consistency.esCount.toLocaleString()}</td></tr>
              <IdRow label="missing in ES" sample={consistency.missingInEs} />
              <IdRow label="orphaned in ES" sample={consistency.orphanedInEs} />
              <IdRow label="stale in ES" sample={consistency.staleInEs} />
            </tbody>
          </table>
        </>
      )}

      <h3>Recent outbox events</h3>
      <table className="events">
        <thead>
          <tr><th>#</th><th>card</th><th>op</th><th>status</th><th>occurred</th><th>queue</th><th>index</th><th>attempts</th><th>error</th></tr>
        </thead>
        <tbody>
          {status?.recent.map(e => (
            <tr key={e.id} className={e.status}>
              <td>{e.id}</td>
              <td className="mono">{e.cardId.slice(0, 13)}…</td>
              <td>{e.operation}</td>
              <td>{e.status}</td>
              <td>{new Date(e.occurredAt).toLocaleTimeString()}</td>
              <td>{e.pickedAt != null ? `${e.pickedAt - e.occurredAt} ms` : '—'}</td>
              <td>{e.processedAt != null && e.pickedAt != null ? `${e.processedAt - e.pickedAt} ms` : '—'}</td>
              <td>{e.attempts}</td>
              <td className="muted">{e.lastError ?? ''}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function Stat({ label, value, tone }: { label: string; value: string | number; tone?: 'ok' | 'warn' | 'bad' }) {
  return (
    <div className={`stat ${tone ?? ''}`}>
      <div className="stat-value">{value}</div>
      <div className="stat-label">{label}</div>
    </div>
  );
}

function IdRow({ label, sample }: { label: string; sample: { count: number; ids: string[] } }) {
  return (
    <tr>
      <td>{label}</td>
      <td>
        {sample.count}
        {sample.ids.length > 0 && <div className="mono small-text">{sample.ids.slice(0, 5).join(', ')}{sample.count > 5 ? ' …' : ''}</div>}
      </td>
    </tr>
  );
}

/** Pending count over time as a filled line. */
function Chart({ samples }: { samples: Sample[] }) {
  const width = 900;
  const height = 140;
  const max = Math.max(5, ...samples.map(s => s.pending));
  const x = (i: number) => (i / (HISTORY - 1)) * width;
  const y = (v: number) => height - (v / max) * (height - 10);
  const offset = HISTORY - samples.length;
  const points = samples.map((s, i) => `${x(i + offset)},${y(s.pending)}`).join(' ');

  return (
    <svg className="chart" viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none">
      <line x1="0" y1={y(max)} x2={width} y2={y(max)} className="gridline" />
      <text x="4" y={y(max) + 12} className="axis">{max}</text>
      <text x="4" y={height - 4} className="axis">0</text>
      {samples.length > 1 && (
        <>
          <polygon points={`${x(offset)},${height} ${points} ${x(HISTORY - 1)},${height}`} className="area" />
          <polyline points={points} className="line" />
        </>
      )}
    </svg>
  );
}

/** Each probe as stacked segments: commit → queued → indexed, then when GET and search first saw it. */
function ProbeChart({ probes }: { probes: ProbeTimeline[] }) {
  const max = Math.max(...probes.map(p => p.totalMs), 1);
  const pct = (ms: number) => `${(ms / max) * 100}%`;

  return (
    <div className="probes">
      {probes.map((p, i) => {
        const commitEnd = p.commitMs;
        const queuedEnd = commitEnd + (p.queuedMs ?? 0);
        const indexedEnd = queuedEnd + (p.indexedMs ?? 0);
        const getAt = commitEnd + (p.getVisibleMs ?? 0);
        const searchAt = commitEnd + (p.searchVisibleMs ?? 0);
        return (
          <div key={i} className="probe-row">
            <div className="probe-bar">
              <span className="seg commit" style={{ left: 0, width: pct(commitEnd) }} />
              <span className="seg queued" style={{ left: pct(commitEnd), width: pct(queuedEnd - commitEnd) }} />
              <span className="seg indexed" style={{ left: pct(queuedEnd), width: pct(indexedEnd - queuedEnd) }} />
              {p.getVisibleMs != null && <span className="mark get" style={{ left: pct(getAt) }} title="GET by id visible" />}
              {p.searchVisibleMs != null && <span className="mark search" style={{ left: pct(searchAt) }} title="search visible" />}
            </div>
            <div className="probe-text">
              commit {p.commitMs} · queued {p.queuedMs ?? '?'} · indexed {p.indexedMs ?? '?'} · GET +{p.getVisibleMs ?? '?'} · search +{p.searchVisibleMs ?? '?'} · total {p.totalMs} ms
              {p.timedOut && <span className="error"> timed out</span>}
            </div>
          </div>
        );
      })}
      <div className="legend">
        <span className="seg commit" /> commit <span className="seg queued" /> waiting in outbox <span className="seg indexed" /> bulk write
        <span className="mark get" /> GET by id visible <span className="mark search" /> search visible (after refresh)
      </div>
    </div>
  );
}
