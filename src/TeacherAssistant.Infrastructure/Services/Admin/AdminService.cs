using Microsoft.EntityFrameworkCore;
using TeacherAssistant.Application.Common.Interfaces;
using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Admin;
using TeacherAssistant.Application.Interfaces;
using TeacherAssistant.Domain.Entities;
using TeacherAssistant.Domain.Enums;

namespace TeacherAssistant.Infrastructure.Services.Admin;

public class AdminService : IAdminService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public AdminService(IApplicationDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<ServiceResult<AdminOverviewDto>> GetOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.Role != nameof(UserRole.Admin))
            return ServiceResult<AdminOverviewDto>.Forbidden();

        var tenants = await _context.Tenants
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        // Cross-tenant read (sanctioned): platform-admin overview aggregates instructors
        // across all tenants; Admin role checked above.
        var instructors = await _context.CrossTenant<User>()
            .AsNoTracking()
            .Where(u => u.TenantId != null && u.Role == UserRole.Instructor)
            .Select(u => new { TenantId = u.TenantId!.Value, u.Name, u.Email })
            .ToListAsync(cancellationToken);

        // Cross-tenant read (sanctioned): platform-admin overview aggregates student
        // counts across all tenants; Admin role checked above.
        var studentCounts = await _context.CrossTenant<User>()
            .AsNoTracking()
            .Where(u => u.TenantId != null && u.Role == UserRole.Student)
            .GroupBy(u => u.TenantId!.Value)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

        // Cross-tenant read (sanctioned): platform-admin overview aggregates subject
        // counts across all tenants; Admin role checked above.
        var subjectCounts = await _context.CrossTenant<Subject>()
            .AsNoTracking()
            .Where(s => s.TenantId != null)
            .GroupBy(s => s.TenantId!.Value)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

        // Cross-tenant read (sanctioned): platform-admin overview counts quizzes
        // across all tenants; Admin role checked above.
        var totalQuizzes = await _context.CrossTenant<Quiz>()
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var instructorByTenant = instructors
            .GroupBy(i => i.TenantId)
            .ToDictionary(g => g.Key, g => g.First());

        var tenantItems = tenants.Select(t =>
        {
            instructorByTenant.TryGetValue(t.Id, out var inst);
            return new AdminTenantItemDto
            {
                Id = t.Id,
                Name = t.Name,
                Subdomain = t.Subdomain,
                IsActive = t.IsActive,
                CreatedAt = t.CreatedAt,
                TeacherName = inst?.Name ?? string.Empty,
                TeacherEmail = inst?.Email ?? string.Empty,
                StudentsCount = studentCounts.GetValueOrDefault(t.Id, 0),
                SubjectsCount = subjectCounts.GetValueOrDefault(t.Id, 0)
            };
        }).ToList();

        var overview = new AdminOverviewDto
        {
            TotalTenants = tenantItems.Count,
            ActiveTenants = tenantItems.Count(t => t.IsActive),
            TotalStudents = studentCounts.Values.Sum(),
            TotalSubjects = subjectCounts.Values.Sum(),
            TotalQuizzes = totalQuizzes,
            Tenants = tenantItems
        };

        return ServiceResult<AdminOverviewDto>.Ok(overview, "Admin overview loaded successfully.");
    }

    public async Task<ServiceResult<AdminTenantItemDto>> ToggleTenantStatusAsync(
        Guid tenantId,
        ToggleTenantStatusDto request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.Role != nameof(UserRole.Admin))
            return ServiceResult<AdminTenantItemDto>.Forbidden();

        var tenant = await _context.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return ServiceResult<AdminTenantItemDto>.NotFound("Tenant not found.");

        tenant.IsActive = request.IsActive;
        tenant.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        // Cross-tenant read (sanctioned): platform admin reads one tenant's instructor
        // after toggling that tenant; Admin role checked above.
        var instructor = await _context.CrossTenant<User>()
            .AsNoTracking()
            .Where(u => u.TenantId == tenant.Id && u.Role == UserRole.Instructor)
            .Select(u => new { u.Name, u.Email })
            .FirstOrDefaultAsync(cancellationToken);

        // Cross-tenant read (sanctioned): platform admin counts one tenant's students
        // after toggling that tenant; Admin role checked above.
        var studentsCount = await _context.CrossTenant<User>()
            .AsNoTracking()
            .CountAsync(u => u.TenantId == tenant.Id && u.Role == UserRole.Student, cancellationToken);

        // Cross-tenant read (sanctioned): platform admin counts one tenant's subjects
        // after toggling that tenant; Admin role checked above.
        var subjectsCount = await _context.CrossTenant<Subject>()
            .AsNoTracking()
            .CountAsync(s => s.TenantId == tenant.Id, cancellationToken);

        return ServiceResult<AdminTenantItemDto>.Ok(new AdminTenantItemDto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Subdomain = tenant.Subdomain,
            IsActive = tenant.IsActive,
            CreatedAt = tenant.CreatedAt,
            TeacherName = instructor?.Name ?? string.Empty,
            TeacherEmail = instructor?.Email ?? string.Empty,
            StudentsCount = studentsCount,
            SubjectsCount = subjectsCount
        }, tenant.IsActive ? "تم تفعيل المنصة بنجاح." : "تم إيقاف المنصة مؤقتاً.");
    }
}
