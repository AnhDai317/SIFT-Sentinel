namespace SIFTSentinel.Logging;

/// <summary>
/// Custom Serilog sink that ships structured log events to a Grafana Loki instance.
/// Uses Loki's push API with label-based routing for investigation-level filtering.
/// </summary>
public class LokiSink
{
    // Will implement Serilog.Sinks.ILogEventSink
    // Sends batched log streams to POST {LokiUrl}/loki/api/v1/push
}
