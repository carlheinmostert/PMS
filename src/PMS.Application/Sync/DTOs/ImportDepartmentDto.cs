namespace PMS.Application.Sync.DTOs;

public record ImportDepartmentDto(
    string? SageDepartmentId,
    Guid? Id,
    string? Name,
    string? ParentDepartmentName,
    string? HeadEmail
);
