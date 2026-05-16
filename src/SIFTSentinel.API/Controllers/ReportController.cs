using Microsoft.AspNetCore.Mvc;

namespace SIFTSentinel.API.Controllers;

/// <summary>
/// REST endpoint for retrieving completed investigation reports.
/// </summary>
[ApiController]
[Route("report")]
public class ReportController : ControllerBase
{
    /// <summary>GET /report/{id} — returns the final structured report for a completed investigation.</summary>
    [HttpGet("{id:guid}")]
    public Task<IActionResult> GetAsync(Guid id)
    {
        throw new NotImplementedException();
    }
}
