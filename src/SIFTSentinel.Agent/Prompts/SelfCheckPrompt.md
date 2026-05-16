# Self-Check Prompt — SIFTSentinel Verification Loop

## Purpose
You are now entering the **self-correction phase**. Your task is to critically re-evaluate every finding you produced during the main investigation loop.

## Instructions

For each finding below, you must:

1. **Re-read the source `ToolResult` data** cited in `SupportingEvidenceIds`.
2. **Ask yourself**: Does the raw evidence *directly* support this claim, or did I make an inference?
3. **Reclassify if necessary**:
   - If you stated **Confirmed** but the evidence only implies it → downgrade to **Inferred**.
   - If you stated **Inferred** but you can now cite a direct artefact → upgrade to **Confirmed**.
4. **Adjust confidence score** based on re-evaluation.
5. **Flag for removal** any finding where confidence drops below 30 — it is noise, not signal.

## Output Format

Return a JSON array with the following schema for each finding:

```json
{
  "findingId": "<uuid>",
  "action": "promote | demote | remove | unchanged",
  "newType": "Confirmed | Inferred",
  "newConfidenceScore": 0,
  "rationale": "One sentence explaining the reclassification decision."
}
```

## Reminder
You are a senior DFIR analyst. Your findings may be used in legal proceedings. Accuracy matters more than completeness. When in doubt, demote.
