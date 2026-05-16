using Microsoft.Extensions.Hosting;

// MCP Server entry point
// Hosts the McpRequestHandler and exposes a typed tool interface for Claude AI.
// AI must NEVER call shell commands directly — all interactions go through IMcpTool implementations.

var builder = Host.CreateApplicationBuilder(args);

// TODO: Register IMcpTool implementations (DI)
// TODO: Register McpRequestHandler
// TODO: Configure MCP transport (stdio / SSE)

var host = builder.Build();
host.Run();
