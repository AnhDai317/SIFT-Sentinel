import React from 'react';
import type { Finding } from '../types';

interface Props {
  findings: Finding[];
}

const severityOrder: Record<string, number> = { Critical: 0, High: 1, Medium: 2, Low: 3, Info: 4 };

export const SiftOutputPanel: React.FC<Props> = ({ findings }) => {
  const sortedFindings = [...findings].sort((a, b) => 
    (severityOrder[a.severity] ?? 5) - (severityOrder[b.severity] ?? 5)
  );

  const getSeverityBadge = (severity: string) => {
    switch (severity) {
      case 'Critical': return 'bg-red-500/20 text-red-400 border-red-500/30';
      case 'High': return 'bg-orange-500/20 text-orange-400 border-orange-500/30';
      case 'Medium': return 'bg-yellow-500/20 text-yellow-400 border-yellow-500/30';
      case 'Low': return 'bg-blue-500/20 text-blue-400 border-blue-500/30';
      case 'Info': return 'bg-slate-500/20 text-slate-400 border-slate-500/30';
      default: return 'bg-slate-500/20 text-slate-400 border-slate-500/30';
    }
  };

  return (
    <div className="flex flex-col h-[500px] bg-slate-900 border border-slate-700 rounded-lg overflow-hidden">
      <div className="px-4 py-3 bg-slate-800 border-b border-slate-700 flex items-center gap-2">
        <span className="text-xl">🎯</span>
        <h2 className="font-semibold text-slate-200">SIFT Findings</h2>
        <span className="ml-auto bg-slate-700 text-slate-300 text-xs px-2 py-1 rounded-full font-bold">
          {findings.length}
        </span>
      </div>
      <div className="flex-1 overflow-y-auto p-4 space-y-3">
        {sortedFindings.length === 0 ? (
          <div className="text-slate-500 italic text-sm text-center mt-4">No findings detected yet.</div>
        ) : (
          sortedFindings.map((finding, idx) => (
            <div key={idx} className="bg-slate-800/80 p-3 rounded border border-slate-700 hover:border-slate-600 transition-colors">
              <div className="flex justify-between items-start mb-2">
                <h3 className="font-semibold text-slate-200 text-sm flex-1 mr-2">{finding.title}</h3>
                <span className={`text-xs px-2 py-0.5 rounded border ${getSeverityBadge(finding.severity)}`}>
                  {finding.severity}
                </span>
              </div>
              <p className="text-slate-400 text-xs mb-3 leading-relaxed">{finding.description}</p>
              <div className="flex items-center gap-2 text-xs">
                {finding.isConfirmed ? (
                  <span className="text-green-400 bg-green-400/10 px-1.5 py-0.5 rounded border border-green-400/20 flex items-center gap-1">
                    <span className="w-1.5 h-1.5 rounded-full bg-green-400"></span> Confirmed
                  </span>
                ) : (
                  <span className="text-blue-400 bg-blue-400/10 px-1.5 py-0.5 rounded border border-blue-400/20 flex items-center gap-1">
                    <span className="w-1.5 h-1.5 rounded-full bg-blue-400"></span> Inferred
                  </span>
                )}
                <span className="text-slate-500">via</span>
                <span className="text-slate-300 font-mono bg-slate-900 px-1.5 py-0.5 rounded border border-slate-700">
                  {finding.discoveredByTool}
                </span>
              </div>
            </div>
          ))
        )}
      </div>
    </div>
  );
};
