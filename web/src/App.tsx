import { useState } from 'react';
import { SearchPage } from './SearchPage';
import { SyncPage } from './SyncPage';

type Tab = 'search' | 'sync';

export function App() {
  const [tab, setTab] = useState<Tab>('search');

  return (
    <div className="app">
      <header className="topbar">
        <strong>Grimoire</strong>
        <nav>
          <button className={tab === 'search' ? 'tab active' : 'tab'} onClick={() => setTab('search')}>Cards</button>
          <button className={tab === 'sync' ? 'tab active' : 'tab'} onClick={() => setTab('sync')}>Sync</button>
        </nav>
      </header>
      {/* Both stay mounted: the sync page keeps sampling its chart while you search. */}
      <main style={{ display: tab === 'search' ? 'block' : 'none' }}><SearchPage /></main>
      <main style={{ display: tab === 'sync' ? 'block' : 'none' }}><SyncPage /></main>
    </div>
  );
}
