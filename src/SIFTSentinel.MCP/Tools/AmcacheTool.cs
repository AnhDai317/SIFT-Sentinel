using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.MCP.Tools;

/// <summary>
/// Wraps AmcacheParser.exe to extract application execution artefacts from Amcache.hve.
/// </summary>
public class AmcacheTool : IMcpTool
{
    public string ToolName => "Amcache";
    public string Description => "Wraps AmcacheParser.exe to extract application execution artefacts from Amcache.hve.";

    public Task<ToolResult> ExecuteAsync(string evidencePath, Dictionary<string, string>? options = null)
    {
        throw new NotImplementedException();
    }

    public bool CanHandle(EvidenceType evidenceType) => evidenceType == EvidenceType.LogFile || evidenceType == EvidenceType.DiskImage;
}
