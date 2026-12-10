using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TeacherAssistant.Application.Common;
using TeacherAssistant.Application.Common.Interfaces;
using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Auth;
using TeacherAssistant.Application.Interfaces;
using TeacherAssistant.Domain.Entities;
using TeacherAssistant.Domain.Enums;

namespace TeacherAssistant.Infrastructure.Services.Auth;

public class AuthService : IAuthService
{
    private const int RefreshTokenLifetimeDays = 7;

    private readonly IApplicationDbContext _context;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantService _tenantService;
    private readonly ICurrentUserService _currentUserService;

    public AuthService(
        IApplicationDbContext context,
        IJwtTokenGenerator jwtTokenGenerator,
        IPasswordHasher passwordHasher,
        ITenantService tenantService,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _jwtTokenGenerator = jwtTokenGenerator;
        _passwordHasher = passwordHasher;
        _tenantService = tenantService;
        _currentUserService = currentUserService;
    }

    public async Task<ApiResponse<AuthResponseDto>> RegisterTeacherAsync(
        RegisterTeacherRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (_tenantService.HasTenant)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "Teacher registration is only available on the platform domain.");
        }

        var subdomain = SubdomainRules.Normalize(request.Subdomain);
        if (SubdomainRules.IsReserved(subdomain))
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("This subdomain is reserved.");
        }

        if (!SubdomainRules.IsValidFormat(subdomain))
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "Subdomains must be 3-63 characters using lowercase letters, digits and inner hyphens.");
        }

        if (await _context.Tenants.AnyAsync(t => t.Subdomain == subdomain, cancellationToken))
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("This subdomain is already taken.");
        }

        var email = NormalizeEmail(request.Email);

        // Platform and staff accounts (Admins, Instructors, Assistants) log in on the
        // main domain without an X-Tenant header, so their emails must be globally unique.
        // Cross-tenant read (sanctioned): teacher registration runs on the platform
        // domain with no tenant resolved, and staff emails must be globally unique.
        var emailUsedByStaff = await _context.CrossTenant<User>()
            .AnyAsync(u => u.Email == email && (u.TenantId == null || u.Role != UserRole.Student), cancellationToken);
        if (emailUsedByStaff)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("An account with this email already exists.");
        }

        var tenant = new Tenant
        {
            Name = string.IsNullOrWhiteSpace(request.TenantName) ? request.Name.Trim() : request.TenantName.Trim(),
            Subdomain = subdomain,
            LogoUrl = NullIfWhiteSpace(request.LogoUrl),
            PrimaryColor = NullIfWhiteSpace(request.PrimaryColor),
            Bio = NullIfWhiteSpace(request.Bio)
        };

        var instructor = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            Role = UserRole.Instructor,
            TenantId = tenant.Id
        };
        instructor.PasswordHash = _passwordHasher.HashPassword(instructor, request.Password);

        // Both entities are written by a single SaveChanges call, which EF wraps in a transaction.
        _context.Add(tenant);
        _context.Add(instructor);
        await _context.SaveChangesAsync(cancellationToken);

        return ApiResponse<AuthResponseDto>.SuccessResponse(
            await BuildAuthResponseAsync(instructor, tenant.Subdomain, cancellationToken),
            "Teacher account created successfully.");
    }

    public async Task<ApiResponse<AuthResponseDto>> RegisterStudentAsync(
        RegisterStudentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantService.HasTenant || _tenantService.TenantId is null)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "Student registration requires a tenant subdomain.");
        }

        var email = NormalizeEmail(request.Email);
        var phoneNumber = request.PhoneNumber.Trim();
        var parentPhoneNumber = request.ParentPhoneNumber.Trim();

        if (string.Equals(phoneNumber, parentPhoneNumber, StringComparison.Ordinal))
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "رقم هاتف ولي الأمر يجب أن يكون مختلفاً عن رقم الطالب.");
        }

        var minBirthDate = new DateOnly(1950, 1, 1);
        var maxBirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-6));
        if (request.DateOfBirth is null || request.DateOfBirth < minBirthDate || request.DateOfBirth > maxBirthDate)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("تاريخ الميلاد غير صالح.");
        }

        // The global tenant filter keeps this check inside the current platform.
        if (await _context.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "An account with this email already exists in this platform.");
        }

        // Students cannot self-register freely: the teacher's group code places them in a group.
        var code = JoinCodeRules.Normalize(request.JoinCode);
        var group = await _context.Groups
            .Include(g => g.Subject)
            .FirstOrDefaultAsync(g => g.JoinCode == code, cancellationToken);

        if (group is null || group.Subject is null)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "Invalid join code. Ask your teacher for the correct group code.");
        }

        if (!group.IsCodeActive)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "This join code is no longer active. Ask your teacher for a new code.");
        }

        if (!group.IsOpen)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse(
                "This group is not accepting new students.");
        }

        var student = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            PhoneNumber = phoneNumber,
            ParentPhoneNumber = parentPhoneNumber,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            Role = UserRole.Student,
            TenantId = _tenantService.TenantId
        };
        student.PasswordHash = _passwordHasher.HashPassword(student, request.Password);

        var membership = new GroupMembership
        {
            GroupId = group.Id,
            SubjectId = group.SubjectId,
            StudentId = student.Id,
            TenantId = _tenantService.TenantId
        };

        // Both rows are written by one SaveChanges call, which EF wraps in a transaction.
        _context.Add(student);
        _context.Add(membership);
        await _context.SaveChangesAsync(cancellationToken);

        return ApiResponse<AuthResponseDto>.SuccessResponse(
            await BuildAuthResponseAsync(student, _tenantService.Subdomain, cancellationToken),
            "Student account created successfully.");
    }

    public async Task<ApiResponse<AuthResponseDto>> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var currentTenantId = _tenantService.TenantId;

        // Platform login (currentTenantId is null) permits platform Admins (TenantId == null),
        // Instructors, and Assistants (who manage their teacher's platform from the control panel).
        // Tenant login (currentTenantId is not null) restricts login to users of that tenant.
        // Cross-tenant read (sanctioned) for the platform branch: it runs with no tenant
        // resolved, so the deny-by-default tenant filter would hide every row, including
        // the platform admin's own (TenantId == null). The tenant branch uses the
        // ordinary filtered query, so a student can never log in on another tenant.
        var user = currentTenantId is null
            ? await _context.CrossTenant<User>().FirstOrDefaultAsync(
                u => (u.TenantId == null || u.Role == UserRole.Instructor || u.Role == UserRole.Assistant)
                    && u.Email == email, cancellationToken)
            : await _context.Users.FirstOrDefaultAsync(
                u => u.TenantId == currentTenantId && u.Email == email, cancellationToken);

        if (user is null || !_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("Invalid email or password.");
        }

        var tenantSubdomain = _tenantService.Subdomain;
        if (tenantSubdomain is null && user.TenantId is not null)
        {
            tenantSubdomain = await _context.Tenants
                .Where(t => t.Id == user.TenantId)
                .Select(t => t.Subdomain)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return ApiResponse<AuthResponseDto>.SuccessResponse(
            await BuildAuthResponseAsync(user, tenantSubdomain, cancellationToken),
            "Login successful.");
    }

    public async Task<ApiResponse<AuthResponseDto>> RefreshTokenAsync(
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("A refresh token is required.");
        }

        var tokenHash = ComputeSha256Hex(request.RefreshToken.Trim());

        // Cross-tenant read (sanctioned): the token hash itself is the credential,
        // and the request can arrive on a different host than issuance (platform
        // domain vs tenant subdomain). Platform users' tokens also carry
        // TenantId == null, which the deny-by-default tenant filter would hide.
        var stored = await _context.CrossTenant<RefreshToken>()
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (stored is null)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("Invalid refresh token.");
        }

        if (stored.RevokedAt is not null)
        {
            if (stored.ReplacedByTokenHash is not null)
            {
                // This token was already rotated once and is being presented
                // again: suspected theft — revoke the whole token family.
                await RevokeAllUserTokensAsync(stored.UserId, cancellationToken);
                return ApiResponse<AuthResponseDto>.FailureResponse(
                    "Refresh token reuse detected. All sessions have been revoked; please log in again.");
            }

            return ApiResponse<AuthResponseDto>.FailureResponse("Refresh token has been revoked.");
        }

        if (stored.ExpiresAt <= DateTime.UtcNow)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("Refresh token has expired.");
        }

        // Cross-tenant read (sanctioned): same reason as the token lookup above —
        // the token owner may be a platform user with no tenant resolved here.
        var user = await _context.CrossTenant<User>()
            .FirstOrDefaultAsync(u => u.Id == stored.UserId, cancellationToken);

        if (user is null)
        {
            return ApiResponse<AuthResponseDto>.FailureResponse("Invalid refresh token.");
        }

        // Rotate: revoke the presented token, recording its replacement, and
        // issue a fresh pair.
        var (rawToken, newEntity) = CreateRefreshToken(user);
        stored.RevokedAt = DateTime.UtcNow;
        stored.ReplacedByTokenHash = newEntity.TokenHash;
        stored.UpdatedAt = DateTime.UtcNow;
        _context.Add(newEntity);
        await _context.SaveChangesAsync(cancellationToken);

        var tenantSubdomain = _tenantService.Subdomain;
        if (tenantSubdomain is null && user.TenantId is not null)
        {
            tenantSubdomain = await _context.Tenants
                .Where(t => t.Id == user.TenantId)
                .Select(t => t.Subdomain)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var accessToken = _jwtTokenGenerator.GenerateToken(user);
        return ApiResponse<AuthResponseDto>.SuccessResponse(
            MapAuthResponse(user, accessToken, rawToken, newEntity.ExpiresAt, tenantSubdomain),
            "Token refreshed successfully.");
    }

    public async Task<ServiceResult<string>> LogoutAsync(
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = ComputeSha256Hex(request.RefreshToken.Trim());
            // Cross-tenant read (sanctioned): same reason as in RefreshTokenAsync.
            var stored = await _context.CrossTenant<RefreshToken>()
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

            if (stored is not null && stored.RevokedAt is null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                stored.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        // Always succeed (even for an unknown token) so logout never leaks
        // whether a token existed.
        return ServiceResult<string>.Ok(string.Empty, "Logged out successfully.");
    }

    public async Task<ServiceResult<string>> RequestPasswordResetAsync(
        RequestPasswordResetDto request,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantService.HasTenant || _tenantService.TenantId is null)
        {
            return ServiceResult<string>.BadRequest("يرجى إرسال الطلب من داخل منصة المعلم.");
        }

        var email = NormalizeEmail(request.Email);
        var student = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email && u.Role == UserRole.Student, cancellationToken);

        if (student is not null)
        {
            student.PasswordResetRequestedAt = DateTime.UtcNow;
            student.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult<string>.Ok(
            email,
            "إذا كان البريد مسجلاً، فقد تم إرسال طلب إعادة تعيين كلمة المرور إلى المعلم للمراجعة.");
    }

    public async Task<ServiceResult<string>> ChangePasswordAsync(
        ChangePasswordDto request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsAuthenticated || _currentUserService.UserId is null)
            return ServiceResult<string>.Unauthorized();

        // Cross-tenant read (sanctioned): lookup by the authenticated user's own id.
        // Platform admins/instructors log in with no tenant resolved, so the
        // deny-by-default tenant filter would hide their own row.
        var user = await _context.CrossTenant<User>()
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.UserId.Value, cancellationToken);

        if (user is null)
            return ServiceResult<string>.NotFound("الحساب غير موجود.");

        if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
            return ServiceResult<string>.BadRequest("كلمة المرور الحالية غير صحيحة.");

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.PasswordResetRequestedAt = null;
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<string>.Ok(user.Id.ToString(), "تم تغيير كلمة المرور بنجاح.");
    }

    public async Task<ServiceResult<UserProfileDto>> GetMyProfileAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsAuthenticated || _currentUserService.UserId is null)
            return ServiceResult<UserProfileDto>.Unauthorized();

        // Cross-tenant read (sanctioned): lookup by the authenticated user's own id.
        // Platform admins/instructors log in with no tenant resolved, so the
        // deny-by-default tenant filter would hide their own row.
        var user = await _context.CrossTenant<User>()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.UserId.Value, cancellationToken);

        if (user is null)
            return ServiceResult<UserProfileDto>.NotFound("الحساب غير موجود.");

        return ServiceResult<UserProfileDto>.Ok(MapProfile(user), "تم تحميل بيانات الملف الشخصي.");
    }

    public async Task<ServiceResult<UserProfileDto>> UpdateMyProfileAsync(
        UpdateProfileDto request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsAuthenticated || _currentUserService.UserId is null)
            return ServiceResult<UserProfileDto>.Unauthorized();

        // Cross-tenant read (sanctioned): lookup by the authenticated user's own id.
        // Platform admins/instructors log in with no tenant resolved, so the
        // deny-by-default tenant filter would hide their own row.
        var user = await _context.CrossTenant<User>()
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.UserId.Value, cancellationToken);

        if (user is null)
            return ServiceResult<UserProfileDto>.NotFound("الحساب غير موجود.");

        var phone = NullIfWhiteSpace(request.PhoneNumber);
        var parentPhone = NullIfWhiteSpace(request.ParentPhoneNumber);

        if (phone is not null && parentPhone is not null &&
            string.Equals(phone, parentPhone, StringComparison.Ordinal))
        {
            return ServiceResult<UserProfileDto>.BadRequest("رقم هاتف ولي الأمر يجب أن يكون مختلفاً عن رقم الطالب.");
        }

        if (request.DateOfBirth is not null)
        {
            var minBirthDate = new DateOnly(1950, 1, 1);
            var maxBirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-6));
            if (request.DateOfBirth < minBirthDate || request.DateOfBirth > maxBirthDate)
            {
                return ServiceResult<UserProfileDto>.BadRequest("تاريخ الميلاد غير صالح.");
            }
        }

        user.Name = request.Name.Trim();
        user.PhoneNumber = phone;
        if (user.Role == UserRole.Student)
        {
            user.ParentPhoneNumber = parentPhone;
        }
        user.DateOfBirth = request.DateOfBirth;
        user.Gender = request.Gender;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<UserProfileDto>.Ok(MapProfile(user), "تم تحديث الملف الشخصي بنجاح.");
    }

    private static UserProfileDto MapProfile(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Role = user.Role,
        PhoneNumber = user.PhoneNumber,
        ParentPhoneNumber = user.ParentPhoneNumber,
        DateOfBirth = user.DateOfBirth,
        Gender = user.Gender,
        CreatedAt = user.CreatedAt
    };

    private async Task<AuthResponseDto> BuildAuthResponseAsync(
        User user,
        string? tenantSubdomain,
        CancellationToken cancellationToken)
    {
        var accessToken = _jwtTokenGenerator.GenerateToken(user);
        var (rawRefreshToken, refreshTokenEntity) = CreateRefreshToken(user);

        _context.Add(refreshTokenEntity);
        await _context.SaveChangesAsync(cancellationToken);

        return MapAuthResponse(user, accessToken, rawRefreshToken, refreshTokenEntity.ExpiresAt, tenantSubdomain);
    }

    private static AuthResponseDto MapAuthResponse(
        User user,
        JwtTokenResult accessToken,
        string refreshToken,
        DateTime refreshTokenExpiresAt,
        string? tenantSubdomain)
    {
        return new AuthResponseDto
        {
            UserId = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role,
            Permissions = user.Role == UserRole.Instructor ? AssistantPermissions.All : user.Permissions,
            TenantId = user.TenantId,
            TenantSubdomain = tenantSubdomain,
            Token = accessToken.Token,
            ExpiresAt = accessToken.ExpiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshTokenExpiresAt
        };
    }

    /// <summary>
    /// Generates a fresh refresh token (32 random bytes, base64url) and the
    /// entity to persist. Only the SHA-256 hash is stored; the raw token is
    /// returned to the caller and shown to the client once.
    /// </summary>
    private static (string RawToken, RefreshToken Entity) CreateRefreshToken(User user)
    {
        var rawToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var now = DateTime.UtcNow;

        var entity = new RefreshToken
        {
            UserId = user.Id,
            TenantId = user.TenantId,
            TokenHash = ComputeSha256Hex(rawToken),
            ExpiresAt = now.AddDays(RefreshTokenLifetimeDays),
            CreatedAt = now
        };

        return (rawToken, entity);
    }

    private static string ComputeSha256Hex(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private async Task RevokeAllUserTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        // Cross-tenant read (sanctioned): revoking the family must reach tokens
        // issued on any host, including platform-domain tokens (TenantId null).
        var active = await _context.CrossTenant<RefreshToken>()
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in active)
        {
            token.RevokedAt = now;
            token.UpdatedAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string? NullIfWhiteSpace(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
