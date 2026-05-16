using System.Text;
using System.Text.Json;
using SIFTSentinel.Agent.Models;
using SIFTSentinel.Logging;
using SIFTSentinel.Logging.Models;

namespace SIFTSentinel.Agent;

/// <summary>
/// AI tu kiem tra lai finding cua chinh minh — tiebreaker criterion.
/// Dung Groq API (OpenAI-compatible format).
/// </summary>
public class SelfCorrectionLoop
{
    private readonly HttpClient _httpClient;
    private readonly AuditLogger _auditLogger;
    private readonly string _apiKey;

    private static readonly string SelfCheckPrompt =
        File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Prompts", "SelfCheckPrompt.md"));

    public SelfCorrectionLoop(HttpClient httpClient, AuditLogger auditLogger, string apiKey)
    {
        _httpClient = httpClient;
        _auditLogger = auditLogger;
        _apiKey = apiKey;
    }

    public async Task<ValidationResult> ValidateFindingAsync(
        Finding finding, Investigation investigation, int currentIteration)
    {
        // Iteration dau tien — khong co gi de so sanh
        if (currentIteration == 0) return ValidationResult.Valid();

        var existingFindings = investigation.Findings
            .Select(f => $"[{f.Severity}] {f.Title}: {f.Description} (Confirmed: {f.IsConfirmed})")
            .ToList();

        var checkPrompt = BuildSelfCheckPrompt(finding, existingFindings);

        // Groq OpenAI format
        var requestBody = new
        {
            model = "llama-3.3-70b-versatile",
            max_tokens = 256,
            temperature = 0.0,  // Zero temperature cho validation — can ket qua deterministic
            messages = new[]
            {
                new { role = "system", content = SelfCheckPrompt },
                new { role = "user",   content = checkPrompt }
            }
        };

        var request = new HttpRequestMessage(HttpMethod.Post,
            "https://api.groq.com/openai/v1/chat/completions");
        request.Headers.Add("Authorization", $"Bearer {_apiKey}");
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            // Neu API loi → accept finding (conservative)
            Console.Error.WriteLine($"[SelfCheck] Groq error: {response.StatusCode}");
            return ValidationResult.Valid();
        }

        using var doc = JsonDocument.Parse(json);
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        if (content.StartsWith("VALID", StringComparison.OrdinalIgnoreCase))
            return ValidationResult.Valid();

        if (content.StartsWith("INVALID", StringComparison.OrdinalIgnoreCase))
        {
            var reason = content.Replace("INVALID", "").Trim(' ', ':', '\n');
            await _auditLogger.LogSelfCorrectionAsync(
                investigation.Id, currentIteration,
                $"Finding '{finding.Title}' rejected: {reason}");
            return ValidationResult.Invalid(reason);
        }

        return ValidationResult.Valid();
    }

    private static string BuildSelfCheckPrompt(Finding newFinding, List<string> existingFindings)
    {
        var existing = existingFindings.Any()
            ? string.Join("\n", existingFindings)
            : "No previous findings yet.";

        return $"""
        Previous findings:
        {existing}

        New finding to validate:
        Title: {newFinding.Title}
        Description: {newFinding.Description}
        Severity: {newFinding.Severity}
        Confirmed: {newFinding.IsConfirmed}

        Does this new finding contradict, duplicate, or make no logical sense given the evidence?

        Respond with ONLY:
        VALID
        or
        INVALID: [specific reason]
        """;
    }
}

public class ValidationResult
{
    public bool IsValid { get; private set; }
    public string? RejectionReason { get; private set; }
    public static ValidationResult Valid() => new() { IsValid = true };
    public static ValidationResult Invalid(string reason) => new() { IsValid = false, RejectionReason = reason };
}