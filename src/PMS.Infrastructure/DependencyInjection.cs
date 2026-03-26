using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PMS.Application.Common;
using PMS.Application.Departments.Commands;
using PMS.Application.Employees.Commands;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.Queries;
using PMS.Application.Organogram;
using PMS.Application.Sync.Services;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Auth;
using PMS.Infrastructure.Jobs;
using PMS.Infrastructure.Persistence;
using PMS.Infrastructure.Persistence.Repositories;
using PMS.Infrastructure.Services;

namespace PMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PmsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<PinAuthService>();
        services.AddScoped<ImportEngine>();
        services.AddScoped<ImportPreviewService>();
        services.AddHttpContextAccessor();

        services.AddScoped<SageSyncJob>();
        services.AddScoped<NotificationDispatchJob>();
        services.AddScoped<GoalDeadlineReminderJob>();
        services.AddScoped<SessionExpiryJob>();

        // Command/query handlers
        services.AddScoped<CreateGoalCommandHandler>();
        services.AddScoped<UpdateGoalCommandHandler>();
        services.AddScoped<UpdateGoalProgressCommandHandler>();
        services.AddScoped<DeleteGoalCommandHandler>();
        services.AddScoped<GetGoalQueryHandler>();
        services.AddScoped<ListGoalsQueryHandler>();
        services.AddScoped<ListTeamGoalsQueryHandler>();

        // Employee/Department handlers
        services.AddScoped<UpdateEmployeeCommandHandler>();
        services.AddScoped<UpdateDepartmentCommandHandler>();

        // Organogram handlers
        services.AddScoped<GetOrganogramQueryHandler>();

        return services;
    }
}
