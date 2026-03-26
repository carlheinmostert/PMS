using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Organogram;

public record GetOrganogramQuery(Guid? ForEmployeeId, Guid? ForDepartmentId);

public class GetOrganogramQueryHandler
{
    private readonly IRepository<Employee> _employeeRepo;
    private readonly IRepository<Department> _departmentRepo;

    public GetOrganogramQueryHandler(
        IRepository<Employee> employeeRepo,
        IRepository<Department> departmentRepo)
    {
        _employeeRepo = employeeRepo;
        _departmentRepo = departmentRepo;
    }

    public async Task<IReadOnlyList<OrganogramNodeDto>> Handle(
        GetOrganogramQuery query, CancellationToken ct)
    {
        var departments = await _departmentRepo.FindAsync(
            d => true, ct,
            d => d.Head!,
            d => d.Employees,
            d => d.ParentDepartment!);

        var employees = await _employeeRepo.FindAsync(
            e => e.Status == EmployeeStatus.Active, ct,
            e => e.Department!,
            e => e.DirectReports);

        var headIds = departments
            .Where(d => d.HeadId.HasValue)
            .Select(d => d.HeadId!.Value)
            .ToHashSet();

        var nodes = new List<OrganogramNodeDto>();

        // Department nodes (recursive headcount includes sub-departments)
        foreach (var dept in departments)
        {
            var descendantDeptIds = GetDepartmentAndDescendants(dept.Id, departments);
            var recursiveHeadcount = employees.Count(e => e.DepartmentId.HasValue && descendantDeptIds.Contains(e.DepartmentId.Value));

            nodes.Add(new OrganogramNodeDto(
                Id: dept.Id,
                ParentId: dept.ParentDepartmentId,
                Name: dept.Name,
                Title: dept.Head?.FullName,
                DepartmentId: dept.Id,
                DepartmentName: dept.Name,
                DirectReportsCount: 0,
                IsDepartmentHead: false,
                NodeType: "department",
                EmployeeCount: recursiveHeadcount,
                ChildDepartmentCount: departments.Count(d => d.ParentDepartmentId == dept.Id)
            ));
        }

        // Employee nodes
        foreach (var emp in employees)
        {
            nodes.Add(new OrganogramNodeDto(
                Id: emp.Id,
                ParentId: emp.ManagerId,
                Name: emp.FullName,
                Title: emp.Title,
                DepartmentId: emp.DepartmentId,
                DepartmentName: emp.Department?.Name,
                DirectReportsCount: emp.DirectReports.Count,
                IsDepartmentHead: headIds.Contains(emp.Id),
                NodeType: "employee",
                EmployeeCount: null,
                ChildDepartmentCount: null
            ));
        }

        // Scope filtering for DeptHead (department subtree)
        if (query.ForDepartmentId.HasValue)
        {
            var deptIds = GetDepartmentAndDescendants(query.ForDepartmentId.Value, departments);
            var ancestorDeptIds = GetAncestorDepartments(query.ForDepartmentId.Value, departments);
            var allowedDeptIds = deptIds.Union(ancestorDeptIds).ToHashSet();

            nodes = nodes.Where(n =>
                (n.NodeType == "department" && allowedDeptIds.Contains(n.Id)) ||
                (n.NodeType == "employee" && n.DepartmentId.HasValue && deptIds.Contains(n.DepartmentId.Value))
            ).ToList();
        }
        // Scope filtering for regular employees
        else if (query.ForEmployeeId.HasValue)
        {
            var emp = employees.FirstOrDefault(e => e.Id == query.ForEmployeeId.Value);
            if (emp != null && emp.DepartmentId.HasValue)
            {
                var deptIds = GetDepartmentAndDescendants(emp.DepartmentId.Value, departments);
                var ancestorDeptIds = GetAncestorDepartments(emp.DepartmentId.Value, departments);
                var allowedDeptIds = deptIds.Union(ancestorDeptIds).ToHashSet();

                nodes = nodes.Where(n =>
                    (n.NodeType == "department" && allowedDeptIds.Contains(n.Id)) ||
                    (n.NodeType == "employee" && n.DepartmentId.HasValue && deptIds.Contains(n.DepartmentId.Value))
                ).ToList();
            }
        }

        return nodes.AsReadOnly();
    }

    private static HashSet<Guid> GetDepartmentAndDescendants(Guid deptId, IReadOnlyList<Department> allDepts)
    {
        var result = new HashSet<Guid> { deptId };
        var queue = new Queue<Guid>();
        queue.Enqueue(deptId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var child in allDepts.Where(d => d.ParentDepartmentId == current))
            {
                if (result.Add(child.Id))
                    queue.Enqueue(child.Id);
            }
        }
        return result;
    }

    private static HashSet<Guid> GetAncestorDepartments(Guid deptId, IReadOnlyList<Department> allDepts)
    {
        var result = new HashSet<Guid>();
        var current = allDepts.FirstOrDefault(d => d.Id == deptId);
        while (current?.ParentDepartmentId != null)
        {
            result.Add(current.ParentDepartmentId.Value);
            current = allDepts.FirstOrDefault(d => d.Id == current.ParentDepartmentId.Value);
        }
        return result;
    }
}
