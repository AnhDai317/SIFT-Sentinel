using SIFTSentinel.MCP.Models;

namespace SIFTSentinel.Agent.Models;

/// <summary>
/// Records what happened during a single self-correction iteration:
/// which findings were promoted, demoted, or unchanged.
/// </summary>
public class IterationLog
{
    /// <summary>Iteration index (used by AgentOrchestrator).</summary>
    public int IterationNumber { get; set; }

    /// <summary>Alias kept for compatibility — same value as IterationNumber.</summary>
    public int Iteration
    {
        get => IterationNumber;
        set => IterationNumber = value;
    }

    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>Raw prompt sent to Claude for this iteration.</summary>
    public string PromptSent { get; set; } = string.Empty;

    /// <summary>Raw response received from Claude.</summary>
    public string ResponseReceived { get; set; } = string.Empty;

    /// <summary>AI reasoning text from the current iteration.</summary>
    public string ClaudeReasoning { get; set; } = string.Empty;

    /// <summary>Name of the tool requested this iteration (if any).</summary>
    public string? ToolRequested { get; set; }

    /// <summary>Tool execution result (if a tool was called).</summary>
    public McpResponse? ToolResult { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>Number of input tokens consumed (for audit reporting).</summary>
    public int InputTokens { get; set; }

    /// <summary>Number of output tokens consumed.</summary>
    public int OutputTokens { get; set; }

    public List<string> FindingsPromoted { get; set; } = new();

    public List<string> FindingsDemoted { get; set; } = new();
}

