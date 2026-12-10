using TeacherAssistant.Domain.Enums;

namespace TeacherAssistant.Application.DTOs.Auth;

public class AuthResponseDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public AssistantPermissions Permissions { get; set; }
    public Guid? TenantId { get; set; }
    public string? TenantSubdomain { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Long-lived refresh token (raw value, shown once). The client stores it
    /// and presents it to POST /api/v1/auth/refresh to obtain a new pair.
    /// Only its SHA-256 hash is stored server-side.
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAt { get; set; }
}
