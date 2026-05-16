import React, { useState } from 'react';

interface Props {
  onStart: (evidencePath: string) => Promise<void>;
  loading: boolean;
  activeId?: string;
  status?: string;
}

export const StartInvestigation: React.FC<Props> = ({ onStart, loading, activeId, status }) => {
  const [path, setPath] = useState('/cases/disk.E01');

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!path.trim() || loading) return;
    await onStart(path);
  };

  return (
    <div className="bg-slate-800 border border-slate-700 p-4 rounded-lg flex flex-col md:flex-row items-start md:items-center justify-between gap-4">
      <form onSubmit={handleSubmit} className="flex-1 flex flex-col sm:flex-row items-center gap-3 w-full">
        <div className="flex-1 flex flex-col w-full">
          <label className="text-xs text-slate-400 mb-1 font-semibold uppercase tracking-wider">Evidence Target</label>
          <input
            type="text"
            value={path}
            onChange={(e) => setPath(e.target.value)}
            disabled={loading || !!activeId}
            placeholder="e.g. /cases/disk.E01"
            className="w-full bg-slate-900 border border-slate-600 text-slate-200 px-3 py-2 rounded focus:outline-none focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 disabled:opacity-50"
          />
        </div>
        <div className="sm:mt-5 w-full sm:w-auto">
          <button
            type="submit"
            disabled={loading || !!activeId || !path.trim()}
            className="w-full sm:w-auto bg-indigo-600 hover:bg-indigo-500 text-white px-6 py-2 rounded font-medium transition-colors disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center gap-2"
          >
            {loading ? (
              <>
                <svg className="animate-spin h-4 w-4 text-white" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
                  <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
                  <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                </svg>
                Initializing...
              </>
            ) : (
              'Start Investigation'
            )}
          </button>
        </div>
      </form>

      {activeId && (
        <div className="flex items-center gap-4 bg-slate-900/50 p-3 rounded-md border border-slate-700/50 w-full md:w-auto">
          <div>
            <div className="text-xs text-slate-500 uppercase font-semibold">Active ID</div>
            <div className="font-mono text-slate-200 text-sm">{activeId}</div>
          </div>
          <div className="h-8 w-px bg-slate-700 hidden md:block"></div>
          <div>
            <div className="text-xs text-slate-500 uppercase font-semibold">Status</div>
            <div className="flex items-center gap-1.5 mt-0.5">
              <span className={`w-2 h-2 rounded-full ${status === 'Running' ? 'bg-green-500 animate-pulse' : 'bg-indigo-500'}`}></span>
              <span className="text-sm font-medium text-slate-300">{status || 'Running'}</span>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
