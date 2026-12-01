using System.ComponentModel.DataAnnotations;
using TeacherAssistant.Application.Common.Validation;
using TeacherAssistant.Domain.Enums;

namespace TeacherAssistant.Application.DTOs.Auth;

public class RequestPasswordResetDto
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;
}

public class ChangePasswordDto
{
    [Required(ErrorMessage = "كلمة المرور الحالية مطلوبة.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة.")]
    [StrongPassword]
    public string NewPassword { get; set; } = string.Empty;
}

public class UserProfileDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ParentPhoneNumber { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpdateProfileDto
{
    [Required(ErrorMessage = "الاسم مطلوب.")]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(20)]
    [RegularExpression(@"^\+?[0-9]{10,15}$", ErrorMessage = "رقم الهاتف غير صحيح.")]
    public string? PhoneNumber { get; set; }

    [StringLength(20)]
    [RegularExpression(@"^\+?[0-9]{10,15}$", ErrorMessage = "رقم هاتف ولي الأمر غير صحيح.")]
    public string? ParentPhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    [EnumDataType(typeof(Gender), ErrorMessage = "قيمة النوع غير صحيحة.")]
    public Gender? Gender { get; set; }
}
