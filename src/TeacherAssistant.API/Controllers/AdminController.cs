using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherAssistant.API.Authorization;
using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Admin;
using TeacherAssistant.Application.Interfaces;

namespace TeacherAssistant.API.Controllers;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class AdminController : BaseApiController
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>Platform-wide overview metrics and tenant directory.</summary>
    [HttpGet("overview")]
    public async Task<ActionResult<ApiResponse<AdminOverviewDto>>> GetOverview(
        CancellationToken cancellationToken)
    {
        var result = await _adminService.GetOverviewAsync(cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }

    /// <summary>Activate or suspend a teacher tenant platform.</summary>
    [HttpPut("tenants/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<AdminTenantItemDto>>> ToggleTenantStatus(
        [FromRoute] Guid id,
        [FromBody] ToggleTenantStatusDto request,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.ToggleTenantStatusAsync(id, request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }
}
