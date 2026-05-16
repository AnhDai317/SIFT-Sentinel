# SIFTSentinel — Architecture

## System Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                         React Dashboard                         │
│  ┌──────────────────┐ ┌─────────────────┐ ┌─────────────────┐  │
│  │  AI Reasoning    │ │  SIFT Output    │ │  Live Log       │  │
│  │  Panel           │ │  Panel          │ │  Panel          │  │
│  └──────────────────┘ └─────────────────┘ └─────────────────┘  │
│         HTTP REST            HTTP REST         SignalR           │
└──────────────┬───────────────────┬────────────────┬────────────┘
               │                   │                │
               ▼                   ▼                ▼
┌──────────────────────────────────────────────────────────────┐
│               SIFTSentinel.API  (ASP.NET Core 8)             │
│  InvestigationController  ReportController  SentinelHub       │
└──────────────┬───────────────────────────────────────────────┘
               │ orchestrates
               ▼
┌─────────────────────────────────────────────────────────────┐
│              SIFTSentinel.Agent  (Claude AI Orchestrator)    │
│  AgentOrchestrator ──► SelfCorrectionLoop                   │
│  Prompts: SystemPrompt / SelfCheckPrompt / ReportPrompt      │
└──────────────┬──────────────────────────────────────────────┘
               │ MCP tool calls (typed, NO shell)
               ▼
┌─────────────────────────────────────────────────────────────┐
│              SIFTSentinel.MCP  (Custom MCP Server)           │
│  McpRequestHandler                                           │
│  ┌──────────────┐ ┌──────────────┐ ┌────────────────────┐  │
│  │MftTimeline   │ │  Amcache     │ │  Prefetch Registry  │  │
│  │Tool          │ │  Tool        │ │  Tool     Tool      │  │
│  └──────┬───────┘ └──────┬───────┘ └──────────┬─────────┘  │
└─────────┼────────────────┼──────────────────── ┼───────────┘
          │                │                      │
          ▼                ▼                      ▼
   MFTECmd.exe    AmcacheParser.exe    PECmd.exe  RECmd.exe
           (SIFT Workstation binaries — isolated execution)

┌──────────────────────────────────────┐
│   SIFTSentinel.Logging               │
│   AuditLogger → LokiSink → Grafana   │
└──────────────────────────────────────┘
```

## Key Design Principles

1. **AI never touches the shell.** All forensic operations go through `IMcpTool` typed interfaces.
2. **Confirmed vs Inferred.** Every finding is explicitly classified to prevent hallucination drift.
3. **Self-Correction Loop.** After the main investigation, Claude re-evaluates its findings independently.
4. **Full Audit Trail.** Every token used, tool called, and finding produced is logged to Loki.

## Data Flow

1. User submits a case name and evidence file paths via the React UI.
2. `InvestigationController` creates an `Investigation` record and starts `AgentOrchestrator`.
3. Orchestrator calls Claude with the `SystemPrompt` and presents available MCP tools.
4. Claude invokes tools through `McpRequestHandler` (never directly).
5. Each tool wraps a SIFT binary, captures stdout/stderr, and returns a normalised `ToolResult`.
6. Claude synthesises findings iteratively up to `MaxIterations`.
7. `SelfCorrectionLoop` runs the `SelfCheckPrompt` to reclassify findings.
8. Final report is generated using `ReportPrompt` and stored.
9. All steps are streamed to React via SignalR and logged to Loki.
