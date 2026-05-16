using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.MCP.Tools;

/// <summary>
/// Wraps PECmd.exe to parse Windows Prefetch files and extract execution evidence.
/// </summary>
public class PrefetchTool : IMcpTool
{
    public string ToolName => "Prefetch";
    public string Description => "Wraps PECmd.exe to parse Windows Prefetch files and extract execution evidence.";

    public Task<ToolResult> ExecuteAsync(string evidencePath, Dictionary<string, string>? options = null)
    {
        throw new NotImplementedException();
    }

    public bool CanHandle(EvidenceType evidenceType) => evidenceType == EvidenceType.LogFile || evidenceType == EvidenceType.DiskImage;
}
