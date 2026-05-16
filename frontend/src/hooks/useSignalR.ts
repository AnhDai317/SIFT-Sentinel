import { useState, useEffect, useCallback } from 'react';
import * as signalR from '@microsoft/signalr';
import type { AuditEvent, Finding } from '../types';

export const useSignalR = () => {
  const [auditEvents, setAuditEvents] = useState<AuditEvent[]>([]);
  const [findings, setFindings] = useState<Finding[]>([]);
  const [isComplete, setIsComplete] = useState<boolean>(false);
  const [isConnected, setIsConnected] = useState<boolean>(false);

  const connect = useCallback(async (investigationId: string) => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/sentinel')
      .withAutomaticReconnect()
      .build();

    connection.on('AuditEvent', (event: AuditEvent) => {
      setAuditEvents(prev => [...prev, event]);
    });

    connection.on('NewFinding', (finding: Finding) => {
      setFindings(prev => [...prev, finding]);
    });

    connection.on('InvestigationComplete', () => {
      setIsComplete(true);
    });

    try {
      await connection.start();
      setIsConnected(true);
      await connection.invoke('JoinInvestigationGroup', investigationId);
    } catch (err) {
      console.error('SignalR Connection Error: ', err);
    }
  }, []);

  return { auditEvents, findings, isComplete, isConnected, connect };
};
