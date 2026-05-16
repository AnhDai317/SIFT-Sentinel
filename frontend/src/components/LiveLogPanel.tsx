import React, { useEffect, useRef } from 'react';
import type { AuditEvent } from '../types';

interface Props {
  events: AuditEvent[];
}

export const LiveLogPanel: React.FC<Props> = ({ events }) => {
  const endRef = useRef<HTMLDivElement>(null);
  const displayEvents = events.slice(-200);

  useEffect(() => {
    endRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [displayEvents]);

  const getLogColor = (type: string) => {
    if (type === 'ToolCalled') return 'text-cyan-400';
    if (type === 'FindingConfirmed') return 'text-green-400';
    if (type === 'HallucinationDetected') return 'text-red-500';
    if (type === 'SelfCorrection') return 'text-yellow-400';
    if (type === 'AiReasoning') return 'text-blue-400';
    return 'text-slate-300';
  };

  return (
    <div className="flex flex-col h-[500px] bg-[#0a0a0a] border border-slate-700 rounded-lg overflow-hidden">
      <div className="px-4 py-3 bg-slate-800 border-b border-slate-700 flex items-center gap-2">
        <span className="text-xl">⚡</span>
        <h2 className="font-semibold text-slate-200">Live Stream Logs</h2>
      </div>
      <div className="flex-1 overflow-y-auto p-4 font-mono text-xs leading-relaxed">
        {displayEvents.length === 0 ? (
          <div className="text-slate-600 italic">Waiting for logs...</div>
        ) : (
          displayEvents.map((event, idx) => (
            <div key={idx} className="mb-1 break-words">
              <span className="text-slate-500">[{new Date(event.timestamp).toLocaleTimeString()}]</span>
              <span className={`mx-2 font-bold ${getLogColor(event.eventType)}`}>
                [{event.eventType}]
              </span>
              <span className="text-slate-300">{event.description}</span>
              {event.toolName && (
                <span className="ml-2 text-cyan-600/70">({event.toolName})</span>
              )}
            </div>
          ))
        )}
        <div ref={endRef} />
      </div>
    </div>
  );
};
