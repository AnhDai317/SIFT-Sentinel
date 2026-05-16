import React, { useEffect, useRef } from 'react';
import type { AuditEvent } from '../types';

interface Props {
  events: AuditEvent[];
}

export const AiReasoningPanel: React.FC<Props> = ({ events }) => {
  const filteredEvents = events.filter(e => 
    ['AiReasoning', 'SelfCorrection', 'HallucinationDetected'].includes(e.eventType)
  );
  
  const endRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    endRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [filteredEvents]);

  const getColor = (type: string) => {
    switch (type) {
      case 'SelfCorrection': return 'text-yellow-400';
      case 'HallucinationDetected': return 'text-red-500';
      case 'AiReasoning': return 'text-blue-400';
      default: return 'text-slate-300';
    }
  };

  const getIcon = (type: string) => {
    switch (type) {
      case 'SelfCorrection': return '⚠️';
      case 'HallucinationDetected': return '🚨';
      case 'AiReasoning': return '🧠';
      default: return '💬';
    }
  };

  return (
    <div className="flex flex-col h-[500px] bg-slate-900 border border-slate-700 rounded-lg overflow-hidden">
      <div className="px-4 py-3 bg-slate-800 border-b border-slate-700 flex items-center gap-2">
        <span className="text-xl">🧠</span>
        <h2 className="font-semibold text-slate-200">AI Reasoning</h2>
      </div>
      <div className="flex-1 overflow-y-auto p-4 space-y-3 font-mono text-sm">
        {filteredEvents.length === 0 ? (
          <div className="text-slate-500 italic">Waiting for AI events...</div>
        ) : (
          filteredEvents.map((event, idx) => (
            <div key={idx} className="flex items-start gap-3 bg-slate-800/50 p-3 rounded border border-slate-700/50">
              <div className="text-lg leading-none mt-0.5">{getIcon(event.eventType)}</div>
              <div className="flex-1">
                <div className="flex items-center gap-2 mb-1">
                  <span className="text-slate-500 text-xs">
                    {new Date(event.timestamp).toLocaleTimeString()}
                  </span>
                  <span className={`text-xs font-bold px-1.5 py-0.5 rounded bg-slate-800 border border-slate-700 ${getColor(event.eventType)}`}>
                    {event.eventType}
                  </span>
                </div>
                <div className="text-slate-300 whitespace-pre-wrap">{event.description}</div>
              </div>
            </div>
          ))
        )}
        <div ref={endRef} />
      </div>
    </div>
  );
};
