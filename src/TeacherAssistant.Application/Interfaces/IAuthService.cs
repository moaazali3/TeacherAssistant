using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Auth;

namespace TeacherAssistant.Application.Interfaces;

public interface IAuthService
{
    Task<ApiResponse<AuthResponseDto>> RegisterTeacherAsync(RegisterTeacherRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResponse<AuthResponseDto>> RegisterStudentAsync(RegisterStudentRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResponse<AuthResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<string>> LogoutAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<string>> RequestPasswordResetAsync(RequestPasswordResetDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<string>> ChangePasswordAsync(ChangePasswordDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<UserProfileDto>> GetMyProfileAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<UserProfileDto>> UpdateMyProfileAsync(UpdateProfileDto request, CancellationToken cancellationToken = default);
}
