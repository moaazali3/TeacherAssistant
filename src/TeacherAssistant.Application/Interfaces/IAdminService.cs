using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Admin;

namespace TeacherAssistant.Application.Interfaces;

public interface IAdminService
{
    Task<ServiceResult<AdminOverviewDto>> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<AdminTenantItemDto>> ToggleTenantStatusAsync(
        Guid tenantId,
        ToggleTenantStatusDto request,
        CancellationToken cancellationToken = default);
}
