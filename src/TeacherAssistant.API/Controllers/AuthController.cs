using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TeacherAssistant.API.Configuration;
using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Auth;
using TeacherAssistant.Application.Interfaces;

namespace TeacherAssistant.API.Controllers;

public class AuthController : BaseApiController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Creates a tenant and its Instructor account. Platform domain only.</summary>
    [HttpPost("register-teacher")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RegisterTeacher(
        [FromBody] RegisterTeacherRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.RegisterTeacherAsync(request, cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    /// <summary>Creates a Student inside the resolved tenant. Requires an X-Tenant header or tenant subdomain.</summary>
    [HttpPost("register-student")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.JoinCode)]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RegisterStudent(
        [FromBody] RegisterStudentRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.RegisterStudentAsync(request, cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    /// <summary>Logs in against the resolved tenant (platform admins log in on the main domain).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(request, cancellationToken);
        return response.Success ? Ok(response) : Unauthorized(response);
    }

    /// <summary>
    /// Exchanges a valid refresh token for a new access + refresh token pair.
    /// The presented token is rotated (revoked, its replacement recorded);
    /// presenting an already-rotated token is treated as reuse/theft and
    /// revokes every refresh token of that user.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RefreshToken(
        [FromBody] RefreshTokenRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.RefreshTokenAsync(request, cancellationToken);
        return response.Success ? Ok(response) : Unauthorized(response);
    }

    /// <summary>Revokes the presented refresh token. Always succeeds, even for an unknown token.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<ApiResponse<string>>> Logout(
        [FromBody] RefreshTokenRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LogoutAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }

    /// <summary>Records a student password-reset request so the tenant instructor can reset it.</summary>
    [HttpPost("request-password-reset")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<ApiResponse<string>>> RequestPasswordReset(
        [FromBody] RequestPasswordResetDto request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RequestPasswordResetAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }

    /// <summary>Allows an authenticated user to change their own password.</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<string>>> ChangePassword(
        [FromBody] ChangePasswordDto request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ChangePasswordAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }

    /// <summary>Returns the currently authenticated user's profile.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetMe(
        CancellationToken cancellationToken)
    {
        var result = await _authService.GetMyProfileAsync(cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }

    /// <summary>Updates the currently authenticated user's profile.</summary>
    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> UpdateMe(
        [FromBody] UpdateProfileDto request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.UpdateMyProfileAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }
}
