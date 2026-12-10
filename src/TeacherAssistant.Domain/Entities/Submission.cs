using TeacherAssistant.Domain.Common;

namespace TeacherAssistant.Domain.Entities;

public class Submission : BaseEntity, ITenantEntity
{
    public Guid? TenantId { get; set; }

    public Guid QuizId { get; set; }
    public Quiz? Quiz { get; set; }

    public Guid StudentId { get; set; }
    public User? Student { get; set; }

    public decimal? Score { get; set; }
    public string AnswersData { get; set; } = string.Empty; // JSON structure for student answers
    public string? Feedback { get; set; }

    /// <summary>
    /// When the student started this attempt (server clock). Null for submissions
    /// created before attempt tracking existed. A row with Score == null is an
    /// attempt that was started but not yet submitted.
    /// </summary>
    public DateTime? StartedAt { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
