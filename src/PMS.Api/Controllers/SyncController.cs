using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PMS.Application.Common;
using PMS.Application.Sync;
using PMS.Application.Sync.DTOs;
using PMS.Application.Sync.Services;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Persistence;
using PMS.Infrastructure.Sync;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class SyncController : ControllerBase
{
    private readonly SyncEngine _syncEngine;
    private readonly SyncPreviewService _previewService;
    private readonly BulkEditEngine _bulkEditEngine;
    private readonly BulkEditPreviewService _bulkEditPreviewService;
    private readonly PmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public SyncController(
        SyncEngine syncEngine,
        SyncPreviewService previewService,
        BulkEditEngine bulkEditEngine,
        BulkEditPreviewService bulkEditPreviewService,
        PmsDbContext dbContext,
        ICurrentUserService currentUser)
    {
        _syncEngine = syncEngine;
        _previewService = previewService;
        _bulkEditEngine = bulkEditEngine;
        _bulkEditPreviewService = bulkEditPreviewService;
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(SyncSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
    {
        var activeEmployees = await _dbContext.Employees.CountAsync(ct);
        var departments = await _dbContext.Departments.CountAsync(ct);
        var lastSync = await _dbContext.SageSyncs
            .OrderByDescending(s => s.SyncedAt)
            .Select(s => (DateTime?)s.SyncedAt)
            .FirstOrDefaultAsync(ct);

        return Ok(new SyncSummaryDto
        {
            ActiveEmployees = activeEmployees,
            Departments = departments,
            LastSyncAt = lastSync
        });
    }

    /// <summary>
    /// PMS Bulk Edit export — includes internal Id as key column, human-readable fields,
    /// and editable PMS-owned fields (Role, PhoneNumber, PreferredChannel).
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        var employees = await _dbContext.Employees
            .Include(e => e.Manager)
            .Include(e => e.Department)
            .ToListAsync(ct);

        using var workbook = new XLWorkbook();

        // Employees sheet
        var empSheet = workbook.Worksheets.Add("Employees");

        // Columns: Id (key), then read-only reference fields, then editable fields
        var empHeaders = new[]
        {
            "Id",
            "FirstName", "LastName", "Email", "Title", "JobLevel", "Department", "Manager", "HireDate",
            "Role", "PhoneNumber", "PreferredChannel"
        };

        for (var i = 0; i < empHeaders.Length; i++)
        {
            empSheet.Cell(1, i + 1).Value = empHeaders[i];
            empSheet.Cell(1, i + 1).Style.Font.Bold = true;
        }

        // Mark read-only columns with a light grey background
        for (var i = 2; i <= 9; i++) // FirstName through HireDate (columns 2-9)
            empSheet.Cell(1, i).Style.Fill.BackgroundColor = XLColor.LightGray;

        var empRow = 2;
        foreach (var emp in employees)
        {
            empSheet.Cell(empRow, 1).Value = emp.Id.ToString();
            empSheet.Cell(empRow, 2).Value = emp.FirstName;
            empSheet.Cell(empRow, 3).Value = emp.LastName;
            empSheet.Cell(empRow, 4).Value = emp.Email;
            empSheet.Cell(empRow, 5).Value = emp.Title ?? "";
            empSheet.Cell(empRow, 6).Value = emp.JobLevel ?? "";
            empSheet.Cell(empRow, 7).Value = emp.Department?.Name ?? "";
            empSheet.Cell(empRow, 8).Value = emp.Manager != null ? emp.Manager.FullName : "";
            if (emp.HireDate.HasValue)
                empSheet.Cell(empRow, 9).Value = emp.HireDate.Value;
            empSheet.Cell(empRow, 10).Value = emp.Role.ToString();
            empSheet.Cell(empRow, 11).Value = emp.PhoneNumber ?? "";
            empSheet.Cell(empRow, 12).Value = emp.PreferredChannel.ToString();

            // Grey out read-only cells
            for (var col = 2; col <= 9; col++)
                empSheet.Cell(empRow, col).Style.Fill.BackgroundColor = XLColor.FromArgb(245, 245, 245);

            empRow++;
        }

        empSheet.Columns().AdjustToContents();

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var fileName = $"pms-bulk-edit-{DateTime.UtcNow:yyyy-MM-dd}.xlsx";
        return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    /// <summary>
    /// Detects file type (PMS Bulk Edit vs Sage Import) and returns appropriate preview.
    /// PMS Bulk Edit files have an "Id" column; Sage files have "SageEmployeeId".
    /// </summary>
    [HttpPost("preview")]
    [ProducesResponseType(typeof(SyncPreviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Preview(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Please upload a valid .xlsx file");

        var tempPath = Path.GetTempFileName() + ".xlsx";
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.Create))
                await file.CopyToAsync(stream, ct);

            if (IsBulkEditFile(tempPath))
            {
                var provider = new ExcelBulkEditProvider(tempPath);
                var preview = await _bulkEditPreviewService.PreviewAsync(provider, ct);
                return Ok(preview);
            }
            else
            {
                var provider = new ExcelSyncProvider(tempPath);
                var preview = await _previewService.PreviewAsync(provider, ct);
                return Ok(preview);
            }
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
                System.IO.File.Delete(tempPath);
        }
    }

    /// <summary>
    /// Detects file type and runs appropriate sync.
    /// PMS Bulk Edit: matches by Id, only updates Role/PhoneNumber/PreferredChannel, no deactivation.
    /// Sage Import: matches by SageEmployeeId, full sync with deactivation.
    /// </summary>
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

            SyncResultDto result;

            if (IsBulkEditFile(tempPath))
            {
                var provider = new ExcelBulkEditProvider(tempPath);
                result = await _bulkEditEngine.RunAsync(provider, ct);
            }
            else
            {
                var provider = new ExcelSyncProvider(tempPath);
                result = await _syncEngine.RunAsync(provider, ct);
            }

            // Record sync history
            var syncRecord = new SageSync
            {
                SyncedAt = DateTime.UtcNow,
                Status = result.Errors.Count > 0 ? "Failed" : "Completed",
                EmployeesCreated = result.EmployeesCreated,
                EmployeesUpdated = result.EmployeesUpdated,
                EmployeesDeactivated = result.EmployeesDeactivated,
                EmployeesProcessed = result.EmployeesCreated + result.EmployeesUpdated + result.EmployeesSkipped,
                DepartmentsCreated = result.DepartmentsCreated,
                DepartmentsUpdated = result.DepartmentsUpdated,
                DepartmentsProcessed = result.DepartmentsCreated + result.DepartmentsUpdated,
                Errors = result.Errors.Count > 0 ? JsonSerializer.Serialize(result.Errors) : null,
                TriggeredById = _currentUser.EmployeeId != Guid.Empty ? _currentUser.EmployeeId : null
            };

            _dbContext.SageSyncs.Add(syncRecord);
            await _dbContext.SaveChangesAsync(ct);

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

    [HttpGet("history")]
    [ProducesResponseType(typeof(PagedResult<SyncHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var query = _dbContext.SageSyncs
            .IgnoreQueryFilters()
            .Include(s => s.TriggeredBy)
            .OrderByDescending(s => s.SyncedAt);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SyncHistoryDto
            {
                Id = s.Id,
                SyncedAt = s.SyncedAt,
                Status = s.Status,
                TriggeredByName = s.TriggeredBy != null ? s.TriggeredBy.FirstName + " " + s.TriggeredBy.LastName : null,
                EmployeesCreated = s.EmployeesCreated,
                EmployeesUpdated = s.EmployeesUpdated,
                EmployeesDeactivated = s.EmployeesDeactivated,
                DepartmentsCreated = s.DepartmentsCreated,
                DepartmentsUpdated = s.DepartmentsUpdated
            })
            .ToListAsync(ct);

        return Ok(new PagedResult<SyncHistoryDto>(items, totalCount, page, pageSize));
    }

    /// <summary>
    /// Checks if the uploaded Excel file is a PMS Bulk Edit file (has "Id" column)
    /// vs a Sage Import file (has "SageEmployeeId" column).
    /// </summary>
    private static bool IsBulkEditFile(string filePath)
    {
        using var wb = new XLWorkbook(filePath);
        if (!wb.TryGetWorksheet("Employees", out var sheet))
            return false;

        var headerRow = sheet.Row(1);
        for (var col = 1; col <= headerRow.LastCellUsed()?.Address.ColumnNumber; col++)
        {
            if (headerRow.Cell(col).GetString() == "Id")
                return true;
        }

        return false;
    }
}
