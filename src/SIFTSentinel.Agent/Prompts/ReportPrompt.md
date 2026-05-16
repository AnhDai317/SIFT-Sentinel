# Report Generation Prompt — SIFTSentinel

## Purpose
Generate the final structured investigation report based on the completed and self-corrected findings.

## Instructions

Produce a comprehensive DFIR report with the following sections:

### 1. Executive Summary (3–5 sentences)
High-level narrative suitable for non-technical stakeholders. State what happened, when, and the impact.

### 2. Timeline of Events
Chronological table of key events derived from confirmed findings only:

| Timestamp (UTC) | Event | Artefact Source | Severity |
|-----------------|-------|-----------------|----------|
| ...             | ...   | ...             | ...      |

### 3. Findings Detail

For each finding:
- **Title**
- **Type**: Confirmed / Inferred
- **Severity**: Critical / High / Medium / Low / Info
- **Confidence**: 0–100
- **Evidence**: Reference to `ToolResult.ResultId`
- **Description**: Detailed technical narrative
- **Recommended Action**

### 4. Indicators of Compromise (IOCs)
List all IOCs discovered: file hashes, registry keys, file paths, process names, timestamps.

### 5. Analyst Notes
Any caveats, evidence gaps, or recommended follow-up investigations.

### 6. Methodology
Brief description of tools used and investigation steps taken.

## Output Format
Return valid JSON matching the `InvestigationReport` schema. Do not return markdown prose — only structured JSON.
