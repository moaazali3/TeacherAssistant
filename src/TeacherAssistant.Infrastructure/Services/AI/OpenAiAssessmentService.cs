using Microsoft.Extensions.Options;
using TeacherAssistant.Application.Common.Interfaces;
using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Quizzes;
using TeacherAssistant.Application.Interfaces;
using TeacherAssistant.Infrastructure.Settings;

namespace TeacherAssistant.Infrastructure.Services.AI;

public class OpenAiAssessmentService : IAIAssessmentService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly OpenAiSettings _openAiSettings;

    public OpenAiAssessmentService(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        IOptions<OpenAiSettings> openAiOptions)
    {
        _context = context;
        _currentUserService = currentUserService;
        _openAiSettings = openAiOptions.Value;
    }

    public async Task<ApiResponse<QuizDto>> GenerateQuizFromPdfAsync(GenerateQuizRequestDto request, CancellationToken cancellationToken = default)
    {
        // TODO (Graduation Project Team):
        // 1. Extract text from the uploaded PDF stream (using PdfPig / iText / UglyToad.PdfPig)
        // 2. Call OpenAI API / LLM Parsing Service with prompt asking for JSON quiz questions & choices
        // 3. Parse JSON response from LLM
        // 4. Persist generated Quiz entity into _context.Quizzes
        // 5. Return QuizDto
        await Task.CompletedTask;
        return ApiResponse<QuizDto>.SuccessResponse(new QuizDto
        {
            Id = Guid.NewGuid(),
            SubjectId = request.SubjectId,
            LessonId = request.LessonId,
            Title = request.Title,
            QuestionsData = "[{\"question\":\"What is the main concept of Clean Architecture?\",\"options\":[\"Separation of concerns\",\"Tight coupling\",\"Direct DB in UI\",\"None\"],\"answer\":0}]",
            TotalScore = 10,
            CreatedAt = DateTime.UtcNow
        }, "AI Quiz generation stub executed.");
    }

    // NOTE (finding #4): the legacy SubmitQuizAsync stub (hardcoded 10/10, never
    // graded or saved anything) was removed together with the
    // POST /api/v1/quizzes/{id}/submit route. Real submissions go through
    // QuizService.SubmitQuizAnswersAsync (POST .../submit-answers).
}
