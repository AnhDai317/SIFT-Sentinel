import React, { useState, useEffect } from 'react';
import { StartInvestigation } from './components/StartInvestigation';
import { AiReasoningPanel } from './components/AiReasoningPanel';
import { SiftOutputPanel } from './components/SiftOutputPanel';
import { LiveLogPanel } from './components/LiveLogPanel';
import { useSignalR } from './hooks/useSignalR';
import { useApi } from './hooks/useApi';

function App() {
  const [activeId, setActiveId] = useState<string | undefined>();
  const [status, setStatus] = useState<string>('');
  
  const { startInvestigation, loading } = useApi();
  const { auditEvents, findings, isComplete, isConnected, connect } = useSignalR();

  useEffect(() => {
    if (isComplete) {
      setStatus('Completed');
    }
  }, [isComplete]);

  const handleStart = async (path: string) => {
    try {
      // In a real scenario, uncomment below:
      // const res = await startInvestigation(path);
      // setActiveId(res.id);
      
      // Using a dummy ID to demonstrate SignalR connection mapping
      const newId = 'inv-' + Math.random().toString(36).substring(2, 9);
      setActiveId(newId);
      setStatus('Running');
      await connect(newId);
    } catch (err) {
      console.error(err);
    }
  };

  const confirmedFindings = findings.filter(f => f.isConfirmed).length;
  const inferredFindings = findings.length - confirmedFindings;

  return (
    <div className="min-h-screen bg-[#0f172a] text-slate-200 p-4 md:p-6 flex flex-col font-sans">
      <header className="flex items-center justify-between mb-6">
        <div className="flex items-center gap-3">
          <h1 className="text-2xl md:text-3xl font-bold tracking-tight text-white flex items-center gap-2">
            SIFT Sentinel <span className="text-3xl">🛡️</span>
          </h1>
          <div className="hidden sm:block px-2 py-0.5 rounded text-xs font-semibold bg-indigo-500/20 text-indigo-400 border border-indigo-500/30">
            AI Forensics Engine
          </div>
        </div>
        
        <div className="flex items-center gap-2 bg-slate-800 px-3 py-1.5 rounded-full border border-slate-700">
          <div className={`w-2.5 h-2.5 rounded-full ${isConnected ? 'bg-green-500 shadow-[0_0_8px_rgba(34,197,94,0.6)]' : 'bg-red-500'}`}></div>
          <span className="text-sm font-medium text-slate-300">
            {isConnected ? 'SignalR Connected' : 'Disconnected'}
          </span>
        </div>
      </header>

      <main className="flex-1 flex flex-col gap-6 max-w-full">
        <section>
          <StartInvestigation 
            onStart={handleStart} 
            loading={loading} 
            activeId={activeId}
            status={status}
          />
        </section>

        {activeId && (
          <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
            <div className="bg-slate-800 p-4 rounded-lg border border-slate-700 flex flex-col">
              <span className="text-slate-400 text-xs font-bold uppercase tracking-wider mb-1">Total Findings</span>
              <span className="text-3xl font-light text-white">{findings.length}</span>
            </div>
            <div className="bg-slate-800 p-4 rounded-lg border border-slate-700 flex flex-col">
              <span className="text-slate-400 text-xs font-bold uppercase tracking-wider mb-1">Confirmed</span>
              <span className="text-3xl font-light text-green-400">{confirmedFindings}</span>
            </div>
            <div className="bg-slate-800 p-4 rounded-lg border border-slate-700 flex flex-col">
              <span className="text-slate-400 text-xs font-bold uppercase tracking-wider mb-1">Inferred</span>
              <span className="text-3xl font-light text-blue-400">{inferredFindings}</span>
            </div>
            <div className="bg-slate-800 p-4 rounded-lg border border-slate-700 flex flex-col">
              <span className="text-slate-400 text-xs font-bold uppercase tracking-wider mb-1">AI Events</span>
              <span className="text-3xl font-light text-purple-400">{auditEvents.length}</span>
            </div>
          </div>
        )}

        <section className="flex-1 grid grid-cols-1 xl:grid-cols-3 gap-6">
          <AiReasoningPanel events={auditEvents} />
          <SiftOutputPanel findings={findings} />
          <LiveLogPanel events={auditEvents} />
        </section>
      </main>
    </div>
  );
}

export default App;
