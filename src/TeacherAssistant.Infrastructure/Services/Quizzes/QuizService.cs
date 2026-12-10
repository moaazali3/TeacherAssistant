using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TeacherAssistant.Application.Common.Interfaces;
using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Quizzes;
using TeacherAssistant.Application.Interfaces;
using TeacherAssistant.Domain.Entities;
using TeacherAssistant.Domain.Enums;

namespace TeacherAssistant.Infrastructure.Services.Quizzes;

public class QuizService : IQuizService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITenantService _tenantService;

    public QuizService(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        ITenantService tenantService)
    {
        _context = context;
        _currentUserService = currentUserService;
        _tenantService = tenantService;
    }

    public async Task<ServiceResult<PagedResult<QuizSummaryItemDto>>> GetSubjectQuizzesAsync(
        Guid subjectId,
        PaginationParams? pagination = null,
        CancellationToken cancellationToken = default)
    {
        if (!HasTenant)
            return NoTenant<PagedResult<QuizSummaryItemDto>>();

        if (_currentUserService.UserId is not { } userId || !_currentUserService.IsAuthenticated)
            return ServiceResult<PagedResult<QuizSummaryItemDto>>.Forbidden();

        var subject = await _context.Subjects
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == subjectId, cancellationToken);

        if (subject is null)
            return ServiceResult<PagedResult<QuizSummaryItemDto>>.NotFound("Subject not found.");

        var isStaff = CanStaffReadSubject(subject.InstructorId);
        if (!isStaff)
        {
            if (!IsStudent || !subject.IsPublished || !await IsMemberAsync(subjectId, userId, cancellationToken))
                return ServiceResult<PagedResult<QuizSummaryItemDto>>.NotFound("Subject not found.");
        }

        var quizQuery = _context.Quizzes
            .AsNoTracking()
            .Include(q => q.Lesson)
            .Include(q => q.Submissions)
            .Where(q => q.SubjectId == subjectId);

        if (!isStaff)
            quizQuery = quizQuery.Where(q => q.IsPublished);

        pagination ??= new PaginationParams();

        var totalCount = await quizQuery.CountAsync(cancellationToken);

        var quizzes = await quizQuery
            .OrderByDescending(q => q.CreatedAt)
            .ThenBy(q => q.Id)
            .Skip(pagination.Skip)
            .Take(pagination.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var result = quizzes
            .Select(q => MapSummaryItem(q, isStaff ? null : userId))
            .ToList();

        return ServiceResult<PagedResult<QuizSummaryItemDto>>.Ok(
            PagedResult<QuizSummaryItemDto>.Create(result, totalCount, pagination),
            "Quizzes fetched successfully.");
    }

    public async Task<ServiceResult<QuizDetailDto>> GetQuizDetailAsync(
        Guid quizId,
        CancellationToken cancellationToken = default)
    {
        if (!HasTenant)
            return NoTenant<QuizDetailDto>();

        if (_currentUserService.UserId is not { } userId || !_currentUserService.IsAuthenticated)
            return ServiceResult<QuizDetailDto>.Forbidden();

        var quiz = await _context.Quizzes
            .AsNoTracking()
            .Include(q => q.Subject)
            .Include(q => q.Lesson)
            .Include(q => q.Submissions)
            .FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

        if (quiz is null || quiz.Subject is null)
            return ServiceResult<QuizDetailDto>.NotFound("Quiz not found.");

        var isStaff = CanStaffReadSubject(quiz.Subject.InstructorId);
        if (!isStaff)
        {
            if (!IsStudent || !quiz.Subject.IsPublished || !quiz.IsPublished ||
                !await IsMemberAsync(quiz.SubjectId, userId, cancellationToken))
            {
                return ServiceResult<QuizDetailDto>.NotFound("Quiz not found.");
            }
        }

        var studentId = isStaff ? (Guid?)null : userId;
        var summary = MapSummaryItem(quiz, studentId);
        var questions = DeserializeQuestions(quiz.QuestionsData);

        var hideAnswerKey = !isStaff && summary.MySubmission is null;
        if (hideAnswerKey)
        {
            if (quiz.AvailableFrom.HasValue && quiz.AvailableFrom.Value > DateTime.UtcNow)
            {
                return ServiceResult<QuizDetailDto>.Forbidden("لم يحن موعد فتح هذا التقييم بعد.");
            }

            questions = questions.Select(q => new QuizQuestionDto
            {
                Id = q.Id,
                Prompt = q.Prompt,
                Options = q.Options,
                CorrectOptionIndex = null,
                Points = q.Points
            }).ToList();
        }

        var detail = new QuizDetailDto
        {
            Id = summary.Id,
            SubjectId = summary.SubjectId,
            LessonId = summary.LessonId,
            LessonTitle = summary.LessonTitle,
            Title = summary.Title,
            Type = summary.Type,
            Placement = summary.Placement,
            AvailableFrom = summary.AvailableFrom,
            DueAt = summary.DueAt,
            DurationMinutes = summary.DurationMinutes,
            PassingScorePercent = summary.PassingScorePercent,
            IsPublished = summary.IsPublished,
            QuestionsCount = summary.QuestionsCount,
            TotalScore = summary.TotalScore,
            SubmissionsCount = summary.SubmissionsCount,
            CreatedAt = summary.CreatedAt,
            MySubmission = summary.MySubmission,
            MyAttemptStartedAt = summary.MyAttemptStartedAt,
            Questions = questions
        };

        return ServiceResult<QuizDetailDto>.Ok(detail, "Quiz fetched successfully.");
    }

    public async Task<ServiceResult<QuizDetailDto>> CreateQuizAsync(
        Guid subjectId,
        CreateQuizDto request,
        CancellationToken cancellationToken = default)
    {
        if (!CanManageAssessments(out var instructorId))
            return ServiceResult<QuizDetailDto>.Forbidden();

        if (!HasTenant)
            return NoTenant<QuizDetailDto>();

        var subject = await _context.Subjects
            .FirstOrDefaultAsync(s => s.Id == subjectId, cancellationToken);

        if (subject is null)
            return ServiceResult<QuizDetailDto>.NotFound("Subject not found.");

        if (instructorId is not null && subject.InstructorId != instructorId.Value)
            return ServiceResult<QuizDetailDto>.Forbidden("You can only add assessments to your own subjects.");

        if (request.DurationMinutes is < 1 or > 300)
            return ServiceResult<QuizDetailDto>.BadRequest("مدة الامتحان يجب أن تكون بين 1 و 300 دقيقة.");

        if (request.Questions is null || request.Questions.Count == 0)
            return ServiceResult<QuizDetailDto>.BadRequest("يجب إضافة سؤال واحد على الأقل.");

        string? lessonTitle = null;
        if (request.LessonId.HasValue)
        {
            var lesson = await _context.Lessons
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == request.LessonId.Value && l.SubjectId == subjectId, cancellationToken);

            if (lesson is null)
                return ServiceResult<QuizDetailDto>.BadRequest("الدرس المحدد لا ينتمي لهذه المادة.");

            lessonTitle = lesson.Title;
        }

        var normalizedQuestions = new List<QuizQuestionDto>(request.Questions.Count);
        foreach (var q in request.Questions)
        {
            var prompt = q.Prompt?.Trim() ?? string.Empty;
            if (prompt.Length < 2)
                return ServiceResult<QuizDetailDto>.BadRequest("كل سؤال يجب أن يحتوي على نص واضح.");

            var cleanOptions = q.Options?
                .Select(o => o?.Trim() ?? string.Empty)
                .Where(o => !string.IsNullOrEmpty(o))
                .ToList() ?? new List<string>();

            if (cleanOptions.Count < 2)
                return ServiceResult<QuizDetailDto>.BadRequest("كل سؤال يجب أن يحتوي على خيارين على الأقل.");

            if (q.CorrectOptionIndex is null || q.CorrectOptionIndex < 0 || q.CorrectOptionIndex >= cleanOptions.Count)
                return ServiceResult<QuizDetailDto>.BadRequest("يرجى تحديد الإجابة الصحيحة لكل سؤال.");

            var points = q.Points <= 0 ? 1 : q.Points;
            normalizedQuestions.Add(new QuizQuestionDto
            {
                Id = string.IsNullOrWhiteSpace(q.Id) ? Guid.NewGuid().ToString("N")[..8] : q.Id.Trim(),
                Prompt = prompt,
                Options = cleanOptions,
                CorrectOptionIndex = q.CorrectOptionIndex,
                Points = points
            });
        }

        var availableFrom = NormalizeUtc(request.AvailableFrom);
        var dueAt = NormalizeUtc(request.DueAt);
        if (availableFrom.HasValue && dueAt.HasValue && dueAt.Value <= availableFrom.Value)
            return ServiceResult<QuizDetailDto>.BadRequest("الموعد النهائي (الديدلاين) يجب أن يكون بعد موعد الفتح.");

        var placement = request.LessonId is null
            ? AssessmentPlacement.General
            : (request.Placement == AssessmentPlacement.General ? AssessmentPlacement.AfterLesson : request.Placement);

        var totalScore = normalizedQuestions.Sum(q => q.Points);

        var quiz = new Quiz
        {
            SubjectId = subjectId,
            LessonId = request.LessonId,
            Title = request.Title.Trim(),
            Type = request.Type,
            Placement = placement,
            AvailableFrom = availableFrom,
            DueAt = dueAt,
            DurationMinutes = request.DurationMinutes,
            PassingScorePercent = request.PassingScorePercent,
            IsPublished = request.IsPublished,
            QuestionsData = JsonSerializer.Serialize(normalizedQuestions, JsonOptions),
            TotalScore = totalScore
        };

        _context.Add(quiz);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<QuizDetailDto>.Created(new QuizDetailDto
        {
            Id = quiz.Id,
            SubjectId = quiz.SubjectId,
            LessonId = quiz.LessonId,
            LessonTitle = lessonTitle,
            Title = quiz.Title,
            Type = quiz.Type,
            Placement = quiz.Placement,
            AvailableFrom = quiz.AvailableFrom,
            DueAt = quiz.DueAt,
            DurationMinutes = quiz.DurationMinutes,
            PassingScorePercent = quiz.PassingScorePercent,
            IsPublished = quiz.IsPublished,
            QuestionsCount = normalizedQuestions.Count,
            TotalScore = quiz.TotalScore,
            SubmissionsCount = 0,
            CreatedAt = quiz.CreatedAt,
            Questions = normalizedQuestions
        }, "Quiz created successfully.");
    }

    public async Task<ServiceResult<string>> DeleteQuizAsync(
        Guid quizId,
        CancellationToken cancellationToken = default)
    {
        if (!CanManageAssessments(out var instructorId))
            return ServiceResult<string>.Forbidden();

        if (!HasTenant)
            return NoTenant<string>();

        var quiz = await _context.Quizzes
            .Include(q => q.Subject)
            .FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

        if (quiz is null)
            return ServiceResult<string>.NotFound("Quiz not found.");

        if (instructorId is not null && (quiz.Subject is null || quiz.Subject.InstructorId != instructorId.Value))
            return ServiceResult<string>.Forbidden("You can only delete assessments of your own subjects.");

        _context.Remove(quiz);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<string>.Ok(quizId.ToString(), "Quiz deleted successfully.");
    }

    public async Task<ServiceResult<StudentQuizSubmissionSummaryDto>> SubmitQuizAnswersAsync(
        Guid quizId,
        SubmitQuizAnswersDto request,
        CancellationToken cancellationToken = default)
    {
        if (!HasTenant)
            return NoTenant<StudentQuizSubmissionSummaryDto>();

        if (_currentUserService.UserId is not { } studentId || !IsStudent)
            return ServiceResult<StudentQuizSubmissionSummaryDto>.Forbidden("Only students can submit quizzes.");

        var quiz = await _context.Quizzes
            .AsNoTracking()
            .Include(q => q.Subject)
            .FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

        if (quiz is null || quiz.Subject is null || !quiz.Subject.IsPublished || !quiz.IsPublished ||
            !await IsMemberAsync(quiz.SubjectId, studentId, cancellationToken))
        {
            return ServiceResult<StudentQuizSubmissionSummaryDto>.NotFound("Quiz not found.");
        }

        var now = DateTime.UtcNow;
        if (quiz.AvailableFrom.HasValue && quiz.AvailableFrom.Value > now)
        {
            return ServiceResult<StudentQuizSubmissionSummaryDto>.Forbidden(
                "لم يحن موعد فتح هذا التقييم بعد.");
        }

        if (quiz.DueAt.HasValue && quiz.DueAt.Value < now)
        {
            return ServiceResult<StudentQuizSubmissionSummaryDto>.Forbidden(
                "انتهى الموعد النهائي (الديدلاين) لتسليم هذا التقييم.");
        }

        // Latest attempt for this student+quiz. A row with Score == null is an
        // attempt started via StartAttemptAsync but not yet submitted.
        var existing = await _context.Submissions
            .Where(s => s.QuizId == quizId && s.StudentId == studentId)
            .OrderByDescending(s => s.SubmittedAt)
            .ThenByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        Submission? attemptToUpdate = null;
        if (existing is not null)
        {
            if (existing.Score.HasValue)
            {
                // Already submitted. Retry policy (finding #3): pre-lesson
                // (BeforeLesson) quizzes may be retaken until passed — unlimited
                // attempts — because they gate a lesson and a failed attempt must
                // not lock the student out of the lesson forever. Every other
                // quiz keeps the single-attempt rule.
                if (quiz.Placement == AssessmentPlacement.BeforeLesson && !IsPassing(quiz, existing))
                {
                    // Fall through: a new Submission row is inserted below.
                }
                else
                {
                    return ServiceResult<StudentQuizSubmissionSummaryDto>.Conflict(
                        "تم تسليم هذا التقييم بالفعل ولا يمكن إعادة التسليم.");
                }
            }
            else if (IsAttemptExpired(quiz, existing, now))
            {
                // The started attempt ran out of time. It counts as consumed:
                // the student cannot submit it, and cannot start a fresh one —
                // except for a BeforeLesson quiz, where the expired attempt
                // counts as a failed attempt under the retry policy above.
                if (quiz.Placement != AssessmentPlacement.BeforeLesson)
                {
                    return ServiceResult<StudentQuizSubmissionSummaryDto>.Forbidden(
                        "انتهت مدة هذا التقييم ولا يمكن التسليم.");
                }

                return ServiceResult<StudentQuizSubmissionSummaryDto>.Forbidden(
                    "انتهت مدة هذه المحاولة. ابدأ محاولة جديدة لإعادة المحاولة.");
            }
            else
            {
                // In-progress attempt within its duration: grade into this row.
                attemptToUpdate = existing;
            }
        }

        var questions = DeserializeQuestions(quiz.QuestionsData);
        var answers = request.Answers ?? new Dictionary<string, int>();

        decimal earnedScore = 0;
        foreach (var q in questions)
        {
            if (answers.TryGetValue(q.Id, out var chosenIndex) &&
                q.CorrectOptionIndex.HasValue &&
                chosenIndex == q.CorrectOptionIndex.Value)
            {
                earnedScore += q.Points;
            }
        }

        var totalScore = quiz.TotalScore > 0 ? quiz.TotalScore : questions.Sum(q => q.Points);
        var percentage = totalScore > 0 ? Math.Round(earnedScore / totalScore * 100m, 1) : 0m;
        var passed = percentage >= quiz.PassingScorePercent;

        var feedback = passed
            ? $"أحسنت! اجتزت التقييم بنسبة {percentage}%."
            : $"تم التسليم بنسبة {percentage}% (نسبة النجاح المطلوبة {quiz.PassingScorePercent}%).";

        Submission submission;
        if (attemptToUpdate is not null)
        {
            // Complete the started attempt in place — do not insert a second row.
            submission = attemptToUpdate;
            submission.Score = earnedScore;
            submission.AnswersData = JsonSerializer.Serialize(answers, JsonOptions);
            submission.Feedback = feedback;
            submission.SubmittedAt = now;
        }
        else
        {
            // No started attempt (direct submit, or a new BeforeLesson retry):
            // auto-start now so the duration is anchored to this submit.
            submission = new Submission
            {
                QuizId = quizId,
                StudentId = studentId,
                Score = earnedScore,
                AnswersData = JsonSerializer.Serialize(answers, JsonOptions),
                Feedback = feedback,
                StartedAt = now,
                SubmittedAt = now
            };

            _context.Add(submission);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<StudentQuizSubmissionSummaryDto>.Ok(new StudentQuizSubmissionSummaryDto
        {
            SubmissionId = submission.Id,
            Score = earnedScore,
            TotalScore = totalScore,
            Percentage = percentage,
            Passed = passed,
            Feedback = feedback,
            StartedAt = submission.StartedAt,
            SubmittedAt = submission.SubmittedAt,
            Answers = answers
        }, "Quiz submitted and graded successfully.");
    }

    public async Task<bool> HasPassedPreQuizAsync(
        Guid studentId,
        Guid quizId,
        CancellationToken cancellationToken = default)
    {
        var quiz = await _context.Quizzes
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

        if (quiz is null)
            return false;

        var latest = await _context.Submissions
            .AsNoTracking()
            .Where(s => s.QuizId == quizId && s.StudentId == studentId)
            .OrderByDescending(s => s.SubmittedAt)
            .ThenByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        // No submission, a started-but-unsubmitted attempt, or an unscored row:
        // none of these is a pass.
        if (latest is null || !latest.Score.HasValue)
            return false;

        return IsPassing(quiz, latest);
    }

    public async Task<ServiceResult<StartAttemptDto>> StartAttemptAsync(
        Guid quizId,
        CancellationToken cancellationToken = default)
    {
        if (!HasTenant)
            return NoTenant<StartAttemptDto>();

        if (_currentUserService.UserId is not { } studentId || !IsStudent)
            return ServiceResult<StartAttemptDto>.Forbidden("Only students can start quizzes.");

        var quiz = await _context.Quizzes
            .AsNoTracking()
            .Include(q => q.Subject)
            .FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

        if (quiz is null || quiz.Subject is null || !quiz.Subject.IsPublished || !quiz.IsPublished ||
            !await IsMemberAsync(quiz.SubjectId, studentId, cancellationToken))
        {
            return ServiceResult<StartAttemptDto>.NotFound("Quiz not found.");
        }

        var now = DateTime.UtcNow;
        if (quiz.AvailableFrom.HasValue && quiz.AvailableFrom.Value > now)
        {
            return ServiceResult<StartAttemptDto>.Forbidden(
                "لم يحن موعد فتح هذا التقييم بعد.");
        }

        if (quiz.DueAt.HasValue && quiz.DueAt.Value < now)
        {
            return ServiceResult<StartAttemptDto>.Forbidden(
                "انتهى الموعد النهائي (الديدلاين) لتسليم هذا التقييم.");
        }

        var existing = await _context.Submissions
            .Where(s => s.QuizId == quizId && s.StudentId == studentId)
            .OrderByDescending(s => s.SubmittedAt)
            .ThenByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null)
        {
            if (existing.Score.HasValue)
            {
                // Submitted already: new attempt only for a failed BeforeLesson
                // quiz, under the same retry policy as SubmitQuizAnswersAsync.
                if (quiz.Placement != AssessmentPlacement.BeforeLesson || IsPassing(quiz, existing))
                {
                    return ServiceResult<StartAttemptDto>.Conflict(
                        "تم تسليم هذا التقييم بالفعل ولا يمكن بدء محاولة جديدة.");
                }
            }
            else if (IsAttemptExpired(quiz, existing, now))
            {
                // Started attempt expired: it counts as consumed, except a
                // BeforeLesson quiz may start a fresh attempt (retry policy).
                if (quiz.Placement != AssessmentPlacement.BeforeLesson)
                {
                    return ServiceResult<StartAttemptDto>.Conflict(
                        "انتهت مدة هذا التقييم ولا يمكن بدء محاولة جديدة.");
                }
            }
            else
            {
                return ServiceResult<StartAttemptDto>.Conflict(
                    "بدأت محاولة لهذا التقييم بالفعل.");
            }
        }

        var attempt = new Submission
        {
            QuizId = quizId,
            StudentId = studentId,
            Score = null,
            AnswersData = string.Empty,
            Feedback = null,
            StartedAt = now,
            // Placeholder until the student submits; only meaningful after submit.
            SubmittedAt = now
        };

        _context.Add(attempt);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<StartAttemptDto>.Ok(new StartAttemptDto
        {
            SubmissionId = attempt.Id,
            QuizId = quizId,
            StartedAt = attempt.StartedAt!.Value,
            DurationMinutes = quiz.DurationMinutes
        }, "Quiz attempt started successfully.");
    }

    /// <summary>
    /// Percentage for a scored submission, using the same rounding as submit
    /// (Math.Round(score / total * 100, 1)). Null when the score cannot be
    /// expressed as a percentage (no score, or TotalScore &lt;= 0).
    /// </summary>
    private static decimal? ComputePercentage(Quiz quiz, Submission submission)
    {
        if (!submission.Score.HasValue)
            return null;

        var totalScore = quiz.TotalScore > 0
            ? quiz.TotalScore
            : 0m;

        if (totalScore <= 0)
            return null;

        return Math.Round(submission.Score.Value / totalScore * 100m, 1);
    }

    private static bool IsPassing(Quiz quiz, Submission submission)
    {
        var percentage = ComputePercentage(quiz, submission);
        return percentage.HasValue && percentage.Value >= quiz.PassingScorePercent;
    }

    /// <summary>True when a started attempt has run past quiz.DurationMinutes.</summary>
    private static bool IsAttemptExpired(Quiz quiz, Submission attempt, DateTime now)
        => quiz.DurationMinutes.HasValue
            && attempt.StartedAt.HasValue
            && (now - attempt.StartedAt.Value).TotalMinutes > quiz.DurationMinutes.Value;

    private QuizSummaryItemDto MapSummaryItem(Quiz quiz, Guid? studentId)
    {
        var questions = DeserializeQuestions(quiz.QuestionsData);
        StudentQuizSubmissionSummaryDto? mySubDto = null;
        DateTime? myAttemptStartedAt = null;

        if (studentId.HasValue)
        {
            // Latest SUBMITTED attempt (Score set): with BeforeLesson retakes there
            // can be several rows. A started-but-unsubmitted attempt must NOT
            // appear as MySubmission — other screens treat any MySubmission as
            // "done" (result banner, answer key, completion counts) — so the
            // in-progress start is exposed separately as MyAttemptStartedAt.
            var mySub = quiz.Submissions
                .Where(s => s.StudentId == studentId.Value && s.Score.HasValue)
                .OrderByDescending(s => s.SubmittedAt)
                .ThenByDescending(s => s.CreatedAt)
                .FirstOrDefault();
            if (mySub is not null)
            {
                var pct = mySub.Score.HasValue && quiz.TotalScore > 0
                    ? Math.Round(mySub.Score.Value / quiz.TotalScore * 100m, 1)
                    : (decimal?)null;

                mySubDto = new StudentQuizSubmissionSummaryDto
                {
                    SubmissionId = mySub.Id,
                    Score = mySub.Score,
                    TotalScore = quiz.TotalScore,
                    Percentage = pct,
                    Passed = pct.HasValue && pct.Value >= quiz.PassingScorePercent,
                    Feedback = mySub.Feedback,
                    StartedAt = mySub.StartedAt,
                    SubmittedAt = mySub.SubmittedAt,
                    Answers = DeserializeAnswers(mySub.AnswersData)
                };
            }

            // Start of the latest still-running attempt, if any. An expired
            // started attempt is NOT exposed here: the frontend treats a null
            // here as "no live attempt" and calls StartAttemptAsync, which lets
            // a BeforeLesson quiz start a fresh attempt (retry policy).
            myAttemptStartedAt = quiz.Submissions
                .Where(s => s.StudentId == studentId.Value && !s.Score.HasValue)
                .OrderByDescending(s => s.SubmittedAt)
                .ThenByDescending(s => s.CreatedAt)
                .Select(s => new { s.StartedAt, Expired = IsAttemptExpired(quiz, s, DateTime.UtcNow) })
                .FirstOrDefault() is { Expired: false, StartedAt: { } startedAt }
                    ? startedAt
                    : null;
        }

        return new QuizSummaryItemDto
        {
            Id = quiz.Id,
            SubjectId = quiz.SubjectId,
            LessonId = quiz.LessonId,
            LessonTitle = quiz.Lesson?.Title,
            Title = quiz.Title,
            Type = quiz.Type,
            Placement = quiz.Placement,
            AvailableFrom = quiz.AvailableFrom,
            DueAt = quiz.DueAt,
            DurationMinutes = quiz.DurationMinutes,
            PassingScorePercent = quiz.PassingScorePercent,
            IsPublished = quiz.IsPublished,
            QuestionsCount = questions.Count,
            TotalScore = quiz.TotalScore,
            SubmissionsCount = quiz.Submissions.Count,
            CreatedAt = quiz.CreatedAt,
            MySubmission = mySubDto,
            MyAttemptStartedAt = myAttemptStartedAt
        };
    }

    private static List<QuizQuestionDto> DeserializeQuestions(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new List<QuizQuestionDto>();
        try
        {
            return JsonSerializer.Deserialize<List<QuizQuestionDto>>(json, JsonOptions) ?? new List<QuizQuestionDto>();
        }
        catch
        {
            return new List<QuizQuestionDto>();
        }
    }

    private static Dictionary<string, int>? DeserializeAnswers(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, int>>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private bool HasTenant => _tenantService.HasTenant && _tenantService.TenantId is not null;

    private bool IsStudent => string.Equals(
        _currentUserService.Role, nameof(UserRole.Student), StringComparison.Ordinal);

    private Task<bool> IsMemberAsync(Guid subjectId, Guid studentId, CancellationToken cancellationToken)
        => _context.GroupMemberships
            .AnyAsync(m => m.SubjectId == subjectId && m.StudentId == studentId, cancellationToken);

    private bool CanStaffReadSubject(Guid subjectInstructorId)
    {
        if (_currentUserService.UserId is not { } userId || userId == Guid.Empty)
            return false;

        if (string.Equals(_currentUserService.Role, nameof(UserRole.Instructor), StringComparison.Ordinal))
            return subjectInstructorId == userId;

        return string.Equals(_currentUserService.Role, nameof(UserRole.Assistant), StringComparison.Ordinal)
            && (_currentUserService.HasPermission(AssistantPermissions.ViewStudentProgress)
                || _currentUserService.HasPermission(AssistantPermissions.ManageAssessments));
    }

    private bool CanManageAssessments(out Guid? instructorId)
    {
        var userId = _currentUserService.UserId ?? Guid.Empty;
        if (userId != Guid.Empty &&
            string.Equals(_currentUserService.Role, nameof(UserRole.Instructor), StringComparison.Ordinal))
        {
            instructorId = userId;
            return true;
        }

        instructorId = null;
        return userId != Guid.Empty
            && string.Equals(_currentUserService.Role, nameof(UserRole.Assistant), StringComparison.Ordinal)
            && _currentUserService.HasPermission(AssistantPermissions.ManageAssessments);
    }

    private static DateTime? NormalizeUtc(DateTime? dt)
        => dt is null ? null : (dt.Value.Kind == DateTimeKind.Utc ? dt.Value : dt.Value.ToUniversalTime());

    private static ServiceResult<T> NoTenant<T>()
        => ServiceResult<T>.NotFound("No tenant was resolved for this request.");
}
