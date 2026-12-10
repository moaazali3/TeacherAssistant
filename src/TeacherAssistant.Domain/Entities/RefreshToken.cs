using TeacherAssistant.Domain.Common;

namespace TeacherAssistant.Domain.Entities;

/// <summary>
/// A long-lived credential that lets a client obtain a new short-lived access
/// token without re-entering credentials. Only the SHA-256 hash of the raw
/// token is stored — the raw token is shown to the client once at issue time
/// and is never persisted. Rotation: each refresh revokes the presented token
/// and records the hash of its replacement, so a replayed (already rotated)
/// token is detectable as suspected theft.
/// </summary>
public class RefreshToken : BaseEntity, ITenantEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    // Null for platform-level users (e.g. Admin); set for every tenant user,
    // mirroring User.TenantId.
    public Guid? TenantId { get; set; }

    /// <summary>SHA-256 hex (64 chars) of the raw token. Never store the raw token.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    /// <summary>Set when the token is revoked (logout or rotation). Null while active.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Hash of the replacement token when this token was rotated. Set only on
    /// rotation; a revoked token carrying this value was already used once, so
    /// presenting it again signals reuse/theft.
    /// </summary>
    public string? ReplacedByTokenHash { get; set; }
}
