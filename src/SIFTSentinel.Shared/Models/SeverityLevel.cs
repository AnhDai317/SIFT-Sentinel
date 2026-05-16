namespace SIFTSentinel.Shared.Models;

/// <summary>
/// Standardised severity classification used across all findings and alerts.
/// Aligns with common DFIR and CVSS severity scales.
/// </summary>
public enum SeverityLevel
{
    /// <summary>Active compromise or data destruction in progress.</summary>
    Critical = 4,

    /// <summary>Strong indicators of compromise requiring immediate response.</summary>
    High = 3,

    /// <summary>Suspicious behaviour warranting further investigation.</summary>
    Medium = 2,

    /// <summary>Low-risk anomalies or policy violations.</summary>
    Low = 1,    

    /// <summary>Informational only — no immediate action required.</summary>
    Info = 0
}
