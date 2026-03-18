using Microsoft.AspNetCore.Mvc;
using PMS.Application.Sync.DTOs;
using PMS.Application.Sync.Services;
using PMS.Infrastructure.Sync;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class SyncController : ControllerBase
{
    private readonly SyncEngine _syncEngine;

    public SyncController(SyncEngine syncEngine)
    {
        _syncEngine = syncEngine;
    }

    [HttpPost("upload")]
    [ProducesResponseType(typeof(SyncResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Please upload a valid .xlsx file");

        var tempPath = Path.GetTempFileName() + ".xlsx";
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.Create))
                await file.CopyToAsync(stream, ct);

            var provider = new ExcelSyncProvider(tempPath);
            var result = await _syncEngine.RunAsync(provider, ct);

            if (result.Errors.Count > 0)
                return BadRequest(result);

            return Ok(result);
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
                System.IO.File.Delete(tempPath);
        }
    }
}
