# GAPS.md — Project Status & Remaining Roadmap

Updated against the current as-built solution (`TeacherAssistantLms.slnx`: ASP.NET Core 10 + EF Core 10 + SQL Server + React 19 / TypeScript SPA).

---

## 1. Implemented & Resolved Since Initial Review

| # | Item | Implementation Summary | Where Verified |
|---|---|---|---|
| 1 | **Rate Limiting & Brute-Force Protection** | Fixed-window `RateLimiter` (`Login`: 5/min, `JoinCode`: 10/10min, `Public`: 20/10min) + `RateLimitPartitionMiddleware` returning Arabic `429` JSON. | `Program.cs`, `RateLimitingTests.cs` |
| 2 | **Cross-Tenant Branding Ownership Check** | `TenantManagementService` verifies caller ownership; `JwtBearerEvents.OnTokenValidated` enforces `tenantId` isolation. | `TenantIsolationTests.cs`, `LandingPageTests.cs` |
| 3 | **Strong Password Policy** | Minimum 8 characters with uppercase, lowercase, digit, and special character enforced on signup and password reset. | `PasswordPolicyTests.cs` |
| 4 | **Global Error Handling & Production Redaction** | `GlobalExceptionHandlingMiddleware` redacts internal exceptions in Production, maps `BadHttpRequestException` (`400`/`413`) and cancellations (`499`), and `/api/{**slug}` returns `404` JSON instead of SPA HTML. | `Program.cs`, `ApiErrorHandlingTests.cs` |
| 5 | **Lesson Progress, Drip Scheduling & PDFs** | `LessonProgress` entity tracks completions/views; `AvailableAt`, `RequiresPreviousCompletion`, `ModuleTitle`, and PDF attachments implemented end-to-end. | `LessonDripAndProgressTests.cs` |
| 6 | **Quizzes, Auto-Grading, Placement & Deadlines** | Full `Quiz` + `Submission` authoring and student taking UI, instant MCQ auto-grading, `BeforeLesson` readiness gating, and `AvailableFrom` / `DueAt` scheduling. | `QuizzesAndAutoGradingTests.cs`, `QuizPlacementAndDeadlineTests.cs` |
| 7 | **Paid Lecture Checkout (Mock Egyptian Gateways)** | `LessonPurchase` entity + `LessonPaymentSessionDto` supporting `Fawry`, `VodafoneCash`, and `PaymobCard` mock flows unlocking paid lessons. | `LessonMockPaymentTests.cs` |
| 8 | **Subject Price, Grade Level & Same-Grade Discovery** | `Subject.Price` and `Subject.GradeLevel` persisted, mapped in `SubjectService`, and surfaced in `GET /api/v1/subjects/same-grade-available`. | `SubjectService.cs`, `SubjectGradeLevelTests.cs` |
| 9 | **Local Image Media Uploads (`/storage`)** | `MediaController.UploadImage` enforces 5 MB limit, extension/MIME checks, tenant-scoped `/storage/{tenant}/{folder}` persistence, and `InstructorOrAssistant` RBAC. | `MediaUploadTests.cs` |
| 10 | **Assistant RBAC & 360° Student Tracking** | `Assistant` role with 4-bit `AssistantPermissions` flags, cross-group student search, progress inspection, and password reset. | `AssistantsAndStudentTrackingTests.cs` |
| 11 | **Fail-Fast JWT Configuration & Demo Accounts** | Startup throws if `JwtSettings:Secret` is missing/short; tenant-aware demo seeders (`DatabaseSeeder`, `RichDemoDataSeeder`) never run in Production. | `DatabaseSeederTests.cs` |
| 12 | **Platform Admin Panel** | `AdminController` (`GET /api/v1/admin/overview`, `PUT /api/v1/admin/tenants/{id}/status`) and `/dashboard/admin` UI for cross-tenant metrics & suspending/activating tenants. | `AdminAndProfilePasswordResetTests.cs` |
| 13 | **Profile, Change Password & Teacher-Handled Reset Requests** | `GET`/`PUT /api/v1/auth/me`, `POST /api/v1/auth/change-password`, `POST /api/v1/auth/request-password-reset`, `ProfilePage.tsx`, and pending reset notifications in `StudentsTrackingPage`. | `AdminAndProfilePasswordResetTests.cs` |

---

## 2. Remaining Gaps & Future Roadmap

| Rank | Item | What Is Still Missing / Future Work | Effort | Relevant Files |
|---|---|---|---|---|
| 1 | **Live Payment Gateway & OpenAI Adapters** | Lecture checkout uses mock Egyptian gateway confirmations (`confirm-mock`), while legacy `PaymentsController.Checkout`/`HandleWebhook` and `OpenAiAssessmentService.GenerateQuizFromPdfAsync` are stub adapters awaiting live provider keys/signatures. | **L** | `PaymentService.cs`, `OpenAiAssessmentService.cs`, `appsettings.json` |
| 2 | **Attendance, Announcements & Lesson Q&A** | Optional future extensions for hybrid center attendance tracking, broadcast group announcements, and lesson-level student questions. | **L** | Future domain entities & migrations |
