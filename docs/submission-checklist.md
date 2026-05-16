# Submission Checklist — SIFTSentinel

## Hackathon Required Items

- [ ] 1. **Custom MCP Server** — `SIFTSentinel.MCP` project with typed tool wrappers (no shell exposure).
- [ ] 2. **AI Integration** — Claude AI via Anthropic API in `SIFTSentinel.Agent`.
- [ ] 3. **Self-Correction Mechanism** — `SelfCorrectionLoop` with `SelfCheckPrompt`.
- [ ] 4. **Structured Output** — All tool results returned as normalised `ToolResult` JSON.
- [ ] 5. **Observability** — Grafana Loki audit trail for all AI actions and token usage.
- [ ] 6. **Frontend Dashboard** — React 3-panel dashboard with real-time SignalR log stream.
- [ ] 7. **Accuracy Report** — `docs/accuracy-report.md` with methodology and metrics.
- [ ] 8. **One-command deployment** — `docker compose up` from `/infrastructure` directory.

## Pre-Submission Steps

- [ ] Fill in `ClaudeApiKey` in `appsettings.json` (or set via env var).
- [ ] Verify SIFT tools are accessible at `SiftToolsBasePath`.
- [ ] Run `docker compose up` and confirm all services healthy.
- [ ] Run `npm run dev` in `/frontend` and verify 3-panel dashboard loads.
- [ ] Execute a test investigation and verify findings appear in Grafana.
- [ ] Review accuracy report with test results populated.
- [ ] Ensure all `NotImplementedException` stubs are replaced with working logic.
- [ ] Write and pass unit tests for `SelfCorrectionLoop` reclassification logic.
