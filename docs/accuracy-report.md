# Accuracy Report — SIFTSentinel

## Overview
This document describes the mechanisms in SIFTSentinel that ensure the accuracy and reliability of AI-generated forensic findings.

## Accuracy Mechanisms

### 1. Typed MCP Tool Interface
All AI interactions with forensic data go through strongly-typed `IMcpTool` implementations. The AI cannot fabricate tool output because it cannot invoke shell commands — only the defined tool functions return data.

### 2. Confirmed vs Inferred Classification
Every finding is explicitly classified:
- **Confirmed**: Backed by a specific `ToolResult.ResultId` referencing raw artefact data.
- **Inferred**: AI deduction from combining confirmed findings. Always clearly labelled.

This separation prevents hallucination from presenting speculation as fact.

### 3. Self-Correction Loop
After the main investigation loop, `SelfCorrectionLoop` runs `SelfCheckPrompt` which instructs Claude to:
- Re-read supporting evidence for each finding independently.
- Reclassify if the evidence does not directly support the finding.
- Remove findings with confidence < 30.

### 4. Confidence Scoring
Each finding receives a 0–100 confidence score:
| Range | Meaning |
|-------|---------|
| 90–100 | Multiple independent artefacts corroborate |
| 70–89 | Strong single-source evidence |
| 50–69 | Circumstantial, requires corroboration |
| 0–49 | Speculative, flagged for review |

### 5. Full Audit Trail
Every tool call, token usage, and finding state change is logged to Grafana Loki, enabling post-hoc review of the AI's reasoning process.

## Benchmarking Plan
_(To be completed during implementation)_
- Ground truth dataset: known-bad Windows images with documented IOCs.
- Metric: % of known IOCs correctly identified as Confirmed findings.
- Baseline: manual DFIR analyst review of same artefacts.
- Target accuracy: ≥ 85% True Positive Rate with ≤ 10% False Positive Rate.
