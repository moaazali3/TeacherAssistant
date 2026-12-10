using System.ComponentModel.DataAnnotations;

namespace TeacherAssistant.Application.DTOs.Auth;

public class RefreshTokenRequestDto
{
    [Required, StringLength(512, MinimumLength = 1)]
    public string RefreshToken { get; set; } = string.Empty;
}
