using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PMS.Application.Common;
using PMS.Application.Sync.DTOs;
using PMS.Application.Sync.Services;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.Infrastructure.Sync;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class SyncController : ControllerBase
{
    private readonly ImportEngine _importEngine;
    private readonly ImportPreviewService _previewService;
    private readonly PmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<SyncController> _logger;

    public SyncController(
        ImportEngine importEngine,
        ImportPreviewService previewService,
        PmsDbContext dbContext,
        ICurrentUserService currentUser,
        ILogger<SyncController> logger)
    {
        _importEngine = importEngine;
        _previewService = previewService;
        _dbContext = dbContext;
        _currentUser = currentUser;
        _logger = logger;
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
    /// Export current data as a unified import spreadsheet with both Employees and Departments sheets.
    /// Includes Excel tables, data validation dropdowns, conditional formatting, and header comments.
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        if (!_currentUser.IsInRole(Role.HRAdmin))
            return Forbid();

        var employees = await _dbContext.Employees
            .Include(e => e.Manager)
            .Include(e => e.Department)
            .ToListAsync(ct);

        var departments = await _dbContext.Departments
            .Include(d => d.ParentDepartment)
            .Include(d => d.Head)
            .ToListAsync(ct);

        using var workbook = new XLWorkbook();

        // --- Hidden Lookups sheet (for dropdown data sources) ---
        var lookupSheet = workbook.Worksheets.Add("Lookups");

        var sortedEmails = employees
            .Where(e => !string.IsNullOrEmpty(e.Email))
            .Select(e => e.Email)
            .OrderBy(e => e, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sortedDeptNames = departments
            .Select(d => d.Name)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        lookupSheet.Cell(1, 1).Value = "EmployeeEmails";
        for (var i = 0; i < sortedEmails.Count; i++)
            lookupSheet.Cell(i + 2, 1).Value = sortedEmails[i];

        lookupSheet.Cell(1, 2).Value = "DepartmentNames";
        for (var i = 0; i < sortedDeptNames.Count; i++)
            lookupSheet.Cell(i + 2, 2).Value = sortedDeptNames[i];

        // Named ranges for validation (data rows only, not headers)
        if (sortedEmails.Count > 0)
            lookupSheet.Range(2, 1, sortedEmails.Count + 1, 1).AddToNamed("EmployeeEmails");
        if (sortedDeptNames.Count > 0)
            lookupSheet.Range(2, 2, sortedDeptNames.Count + 1, 2).AddToNamed("DepartmentNames");

        lookupSheet.Hide();

        // --- Employees sheet ---
        var empSheet = workbook.Worksheets.Add("Employees");
        var empHeaders = new[]
        {
            "Id", "SageEmployeeId",
            "FirstName", "LastName", "Email", "Title", "JobLevel", "HireDate",
            "DepartmentName", "ManagerEmail",
            "Role", "PhoneNumber", "PreferredChannel", "Status"
        };

        for (var i = 0; i < empHeaders.Length; i++)
            empSheet.Cell(1, i + 1).Value = empHeaders[i];

        var empRow = 2;
        foreach (var emp in employees)
        {
            empSheet.Cell(empRow, 1).Value = emp.Id.ToString();
            empSheet.Cell(empRow, 2).Value = emp.SageEmployeeId ?? "";
            empSheet.Cell(empRow, 3).Value = emp.FirstName;
            empSheet.Cell(empRow, 4).Value = emp.LastName;
            empSheet.Cell(empRow, 5).Value = emp.Email;
            empSheet.Cell(empRow, 6).Value = emp.Title ?? "";
            empSheet.Cell(empRow, 7).Value = emp.JobLevel ?? "";
            if (emp.HireDate.HasValue)
                empSheet.Cell(empRow, 8).Value = emp.HireDate.Value;
            empSheet.Cell(empRow, 9).Value = emp.Department?.Name ?? "";
            empSheet.Cell(empRow, 10).Value = emp.Manager?.Email ?? "";
            empSheet.Cell(empRow, 11).Value = emp.Role.ToString();
            empSheet.Cell(empRow, 12).Value = emp.PhoneNumber ?? "";
            empSheet.Cell(empRow, 13).Value = emp.PreferredChannel.ToString();
            empSheet.Cell(empRow, 14).Value = emp.IsDeleted ? "Inactive" : "Active";
            empRow++;
        }

        // Format as Excel table
        var empLastRow = Math.Max(empRow - 1, 1);
        var empRange = empSheet.Range(1, 1, empLastRow, empHeaders.Length);
        var empTable = empRange.CreateTable("Employees");
        empTable.Theme = XLTableTheme.TableStyleMedium9;

        empSheet.Columns().AdjustToContents();
        empSheet.SheetView.FreezeRows(1);

        // Data validation dropdowns (apply to data rows, leave room for new rows)
        var empValidationLastRow = Math.Max(empLastRow + 100, 500);

        // DepartmentName (col 9) -- from named range
        if (sortedDeptNames.Count > 0)
        {
            var dv = empSheet.Range(2, 9, empValidationLastRow, 9).CreateDataValidation();
            dv.List(workbook.Range("DepartmentNames"));
            dv.ErrorStyle = XLErrorStyle.Warning;
            dv.ErrorTitle = "Unknown Department";
            dv.ErrorMessage = "This department name was not found. Check spelling or add it to the Departments sheet first.";
        }

        // ManagerEmail (col 10) -- from named range
        if (sortedEmails.Count > 0)
        {
            var dv = empSheet.Range(2, 10, empValidationLastRow, 10).CreateDataValidation();
            dv.List(workbook.Range("EmployeeEmails"));
            dv.ErrorStyle = XLErrorStyle.Warning;
            dv.ErrorTitle = "Unknown Email";
            dv.ErrorMessage = "No employee found with this email. Check spelling or add them first.";
        }

        // Role (col 11) -- inline list
        {
            var dv = empSheet.Range(2, 11, empValidationLastRow, 11).CreateDataValidation();
            dv.List("\"Employee,Manager,DepartmentHead,HRAdmin,Executive\"");
            dv.ErrorStyle = XLErrorStyle.Warning;
            dv.ErrorTitle = "Unknown Role";
            dv.ErrorMessage = "Select a role from the list. For multiple roles, comma-separate: Employee, Manager";
        }

        // PreferredChannel (col 13) -- inline list
        {
            var dv = empSheet.Range(2, 13, empValidationLastRow, 13).CreateDataValidation();
            dv.List("\"Web,WhatsApp\"");
            dv.ErrorStyle = XLErrorStyle.Warning;
            dv.ErrorTitle = "Unknown Channel";
            dv.ErrorMessage = "Select Web or WhatsApp.";
        }

        // Status (col 14) -- inline list
        {
            var dv = empSheet.Range(2, 14, empValidationLastRow, 14).CreateDataValidation();
            dv.List("\"Active,Inactive\"");
            dv.ErrorStyle = XLErrorStyle.Warning;
            dv.ErrorTitle = "Unknown Status";
            dv.ErrorMessage = "Select Active or Inactive. Leave blank for no change.";
        }

        // Conditional formatting: highlight Inactive rows in light red
        if (empLastRow > 1)
        {
            empSheet.Range(2, 1, empLastRow, empHeaders.Length)
                .AddConditionalFormat()
                .WhenIsTrue("=$N2=\"Inactive\"")
                .Fill.SetBackgroundColor(XLColor.FromArgb(255, 230, 230));
        }

        // Header comments
        AddHeaderComment(empSheet, 1, "Internal PMS identifier. Do not modify for existing records. Leave blank for new records.");
        AddHeaderComment(empSheet, 2, "Sage HR system reference. Leave blank if not from Sage.");
        AddHeaderComment(empSheet, 3, "Employee first name. Required for new records.");
        AddHeaderComment(empSheet, 4, "Employee last name. Required for new records.");
        AddHeaderComment(empSheet, 5, "Employee email. Required for new records.");
        AddHeaderComment(empSheet, 6, "Job title (e.g., Software Engineer, Plant Operator).");
        AddHeaderComment(empSheet, 7, "Job level/grade.");
        AddHeaderComment(empSheet, 8, "Date of hire.");
        AddHeaderComment(empSheet, 9, "Select from dropdown or type exact department name.");
        AddHeaderComment(empSheet, 10, "Select from dropdown or type the manager's email address.");
        AddHeaderComment(empSheet, 11, "Select from dropdown. For multiple roles, comma-separate: Employee, Manager");
        AddHeaderComment(empSheet, 12, "Phone number for WhatsApp notifications.");
        AddHeaderComment(empSheet, 13, "Select Web or WhatsApp.");
        AddHeaderComment(empSheet, 14, "Active or Inactive. Leave blank for no change.");

        // --- Departments sheet ---
        var deptSheet = workbook.Worksheets.Add("Departments");
        var deptHeaders = new[] { "Id", "SageDepartmentId", "Name", "ParentDepartmentName", "HeadEmail" };

        for (var i = 0; i < deptHeaders.Length; i++)
            deptSheet.Cell(1, i + 1).Value = deptHeaders[i];

        var deptRow = 2;
        foreach (var dept in departments)
        {
            deptSheet.Cell(deptRow, 1).Value = dept.Id.ToString();
            deptSheet.Cell(deptRow, 2).Value = dept.SageDepartmentId ?? "";
            deptSheet.Cell(deptRow, 3).Value = dept.Name;
            deptSheet.Cell(deptRow, 4).Value = dept.ParentDepartment?.Name ?? "";
            deptSheet.Cell(deptRow, 5).Value = dept.Head?.Email ?? "";
            deptRow++;
        }

        // Format as Excel table
        var deptLastRow = Math.Max(deptRow - 1, 1);
        var deptRange = deptSheet.Range(1, 1, deptLastRow, deptHeaders.Length);
        var deptTable = deptRange.CreateTable("Departments");
        deptTable.Theme = XLTableTheme.TableStyleMedium9;

        deptSheet.Columns().AdjustToContents();
        deptSheet.SheetView.FreezeRows(1);

        // Data validation dropdowns
        var deptValidationLastRow = Math.Max(deptLastRow + 50, 100);

        // ParentDepartmentName (col 4) -- from named range
        if (sortedDeptNames.Count > 0)
        {
            var dv = deptSheet.Range(2, 4, deptValidationLastRow, 4).CreateDataValidation();
            dv.List(workbook.Range("DepartmentNames"));
            dv.ErrorStyle = XLErrorStyle.Warning;
            dv.ErrorTitle = "Unknown Department";
            dv.ErrorMessage = "This department name was not found. Check spelling or add it first.";
        }

        // HeadEmail (col 5) -- from named range
        if (sortedEmails.Count > 0)
        {
            var dv = deptSheet.Range(2, 5, deptValidationLastRow, 5).CreateDataValidation();
            dv.List(workbook.Range("EmployeeEmails"));
            dv.ErrorStyle = XLErrorStyle.Warning;
            dv.ErrorTitle = "Unknown Email";
            dv.ErrorMessage = "No employee found with this email. Check spelling or add them to the Employees sheet first.";
        }

        // Header comments
        AddHeaderComment(deptSheet, 1, "Internal PMS identifier. Do not modify for existing records. Leave blank for new records.");
        AddHeaderComment(deptSheet, 2, "Sage HR system reference. Leave blank if not from Sage.");
        AddHeaderComment(deptSheet, 3, "Department name. Required for new records.");
        AddHeaderComment(deptSheet, 4, "Select from dropdown or type the parent department name.");
        AddHeaderComment(deptSheet, 5, "Select from dropdown or type the department head's email.");

        // Ensure Employees sheet is active when file opens
        empSheet.SetTabActive();

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        _logger.LogInformation("Export generated: {EmployeeCount} employees, {DepartmentCount} departments", employees.Count, departments.Count);

        var fileName = $"pms-import-{DateTime.UtcNow:yyyy-MM-dd}.xlsx";
        return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    private static void AddHeaderComment(IXLWorksheet sheet, int col, string comment)
    {
        var cell = sheet.Cell(1, col);
        cell.GetComment().AddText(comment);
    }

    /// <summary>
    /// Preview import changes before applying.
    /// </summary>
    [HttpPost("preview")]
    [ProducesResponseType(typeof(SyncPreviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Preview(IFormFile file, CancellationToken ct)
    {
        if (!_currentUser.IsInRole(Role.HRAdmin))
            return Forbid();

        if (file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Please upload a valid .xlsx file");

        var tempPath = Path.GetTempFileName() + ".xlsx";
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.Create))
                await file.CopyToAsync(stream, ct);

            var provider = new ExcelImportProvider(tempPath);
            var preview = await _previewService.GeneratePreviewAsync(provider, ct);
            return Ok(preview);
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
                System.IO.File.Delete(tempPath);
        }
    }

    /// <summary>
    /// Upload and apply import changes.
    /// </summary>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(SyncResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (!_currentUser.IsInRole(Role.HRAdmin))
            return Forbid();

        if (file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Please upload a valid .xlsx file");

        var tempPath = Path.GetTempFileName() + ".xlsx";
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.Create))
                await file.CopyToAsync(stream, ct);

            _logger.LogInformation("Import started from file {FileName}", file.FileName);

            var provider = new ExcelImportProvider(tempPath);
            var result = await _importEngine.RunAsync(provider, ct);

            _logger.LogInformation("Import completed: {Created} created, {Updated} updated, {Deactivated} deactivated, {Errors} errors",
                result.EmployeesCreated, result.EmployeesUpdated, result.EmployeesDeactivated, result.Errors.Count);

            // Record sync history
            var syncRecord = new SageSync
            {
                SyncedAt = DateTime.UtcNow,
                Status = result.Errors.Count > 0 ? SageSyncStatus.Failed : SageSyncStatus.Completed,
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
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        if (!_currentUser.IsInRole(Role.HRAdmin))
            return Forbid();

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
                Status = s.Status.ToString(),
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
}
