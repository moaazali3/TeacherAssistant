using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Quizzes;

namespace TeacherAssistant.Application.Interfaces;

public interface IQuizService
{
    Task<ServiceResult<PagedResult<QuizSummaryItemDto>>> GetSubjectQuizzesAsync(
        Guid subjectId, PaginationParams? pagination = null, CancellationToken cancellationToken = default);

    Task<ServiceResult<QuizDetailDto>> GetQuizDetailAsync(
        Guid quizId, CancellationToken cancellationToken = default);

    Task<ServiceResult<QuizDetailDto>> CreateQuizAsync(
        Guid subjectId, CreateQuizDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<string>> DeleteQuizAsync(
        Guid quizId, CancellationToken cancellationToken = default);

    Task<ServiceResult<StudentQuizSubmissionSummaryDto>> SubmitQuizAnswersAsync(
        Guid quizId, SubmitQuizAnswersDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// True when the student's LATEST submission for the quiz passed
    /// (score / total * 100 &gt;= quiz.PassingScorePercent). Used by the
    /// pre-lesson quiz gate: a lesson unlocks only when every published
    /// BeforeLesson pre-quiz for it is passed, not merely submitted.
    /// </summary>
    Task<bool> HasPassedPreQuizAsync(
        Guid studentId, Guid quizId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a timed attempt: creates a Submission row with StartedAt = UtcNow
    /// and no score yet, so the quiz duration is enforced server-side on submit.
    /// </summary>
    Task<ServiceResult<StartAttemptDto>> StartAttemptAsync(
        Guid quizId, CancellationToken cancellationToken = default);
}
