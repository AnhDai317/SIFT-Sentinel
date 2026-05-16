using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.MCP.Tools;

/// <summary>
/// Wraps RECmd.exe to query Windows Registry hives for forensic artefacts.
/// </summary>
public class RegistryTool : IMcpTool
{
    public string ToolName => "Registry";
    public string Description => "Wraps RECmd.exe to query Windows Registry hives for forensic artefacts.";

    public Task<ToolResult> ExecuteAsync(string evidencePath, Dictionary<string, string>? options = null)
    {
        throw new NotImplementedException();
    }

    public bool CanHandle(EvidenceType evidenceType) => evidenceType == EvidenceType.LogFile || evidenceType == EvidenceType.DiskImage;
}
