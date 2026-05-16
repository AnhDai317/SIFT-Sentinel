export interface AuditEvent {
  eventId: string
  investigationId: string
  iteration: number
  eventType: string
  description: string
  toolName?: string
  tokensUsed: number
  durationMs: number
  timestamp: string
  labels: Record<string, string>
}

export interface Finding {
  id: string
  title: string
  description: string
  severity: 'Critical' | 'High' | 'Medium' | 'Low' | 'Info'
  isConfirmed: boolean
  discoveredByTool: string
  discoveredAtIteration: number
  recommendedActions: string[]
}

export interface Investigation {
  id: string
  status: 'Pending' | 'Running' | 'Completed' | 'CompletedWithWarning' | 'Failed'
  evidenceFile: { fileName: string; type: string; sizeBytes: number }
  findings: Finding[]
  currentIteration: number
  startedAt: string
  stats: {
    totalFindings: number
    confirmedFindings: number
    inferredFindings: number
    criticalCount: number
    highCount: number
    totalIterations: number
  }
}
