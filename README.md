# 🛡️ SIFTSentinel

**AI-Powered Forensics Engine** — a custom MCP server that lets Claude AI drive SIFT forensic tools through typed interfaces, with real-time streaming to a React dashboard.

## What it does

SIFTSentinel gives Claude AI safe, structured access to Windows forensic tools (MFTECmd, AmcacheParser, PECmd, RECmd) through a custom MCP server. The AI can never call shell commands directly — it only gets typed functions. Every finding is classified as **Confirmed** or **Inferred**, and a self-correction loop re-evaluates all findings before the final report is generated.

## Architecture

```
React Dashboard ──► ASP.NET Core API ──► Agent Orchestrator (Claude AI)
                                                  │
                                         Custom MCP Server
                                         ┌────────┬────────┬────────┐
                                      MFT    Amcache  Prefetch  Registry
                                     (SIFT binaries — isolated execution)

                         Grafana Loki ◄── AuditLogger (every action logged)
```

## Quick Start

### Prerequisites
- Docker Desktop
- .NET 8 SDK
- Node.js 18+
- SIFT Workstation (or equivalent forensic tool binaries)

### Run the full stack

```bash
# 1. Set your API key
export CLAUDE_API_KEY=your_claude_api_key_here

# 2. Start infrastructure (Loki + Grafana + API)
cd infrastructure
docker compose up -d

# 3. Start the React dashboard
cd frontend
npm install
npm run dev
```

### Access points

| Service | URL |
|---------|-----|
| React Dashboard | http://localhost:5173 |
| Swagger / API | http://localhost:5000/swagger |
| Grafana | http://localhost:3000 (admin / sentinel) |
| Loki | http://localhost:3100 |

## Project Structure

```
src/
├── SIFTSentinel.MCP/      # Custom MCP Server (typed tool wrappers)
├── SIFTSentinel.Agent/    # Claude AI Orchestrator + Self-Correction Loop
├── SIFTSentinel.API/      # ASP.NET Core Web API + SignalR Hub
├── SIFTSentinel.Logging/  # Loki/Serilog audit trail
└── SIFTSentinel.Shared/   # Shared models
frontend/                  # React + Vite + Tailwind dashboard
infrastructure/            # Docker Compose + Grafana dashboards
docs/                      # Architecture, accuracy report, submission checklist
```

## Key Design Decisions

- **AI never touches the shell.** All tool calls are typed and sandboxed.
- **Confirmed vs Inferred.** Every finding is explicitly classified to prevent hallucination.
- **Self-Correction Loop.** Claude re-evaluates its own findings independently.
- **Full audit trail.** Every token, tool call, and finding is logged to Loki.

## Development

```bash
# Run API only (hot reload)
dotnet watch run --project src/SIFTSentinel.API

# Run frontend only
cd frontend && npm run dev
```

## License

MIT
