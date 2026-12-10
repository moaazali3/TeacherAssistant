```text
----------------------------------------------------
DEPI
Digital Egypt Pioneers Initiative

Track:
Full Stack .NET
----------------------------------------------------
```

# 4. Testing, Quality Assurance & User Manual

> **الملخص التنفيذي بالعربية:**
> يوثق هذا الملف خطة الاختبارات (`Test Plan`) وسيناريوهات الفحص اليدوي والآلي، و**16 فئة اختبار تكامل آلي (`xUnit` + `WebApplicationFactory`)**، بالإضافة إلى سجل الأخطاء المكتشفة وحلولها (`Bug Reports`)، ودليل الاستخدام الكامل للمعلم والطالب على المنصة الحية `http://tarabeza.runasp.net` وبيانات الحسابات التجريبية الجاهزة.

---

## 4.1 Test Plan & Test Cases Matrix

### Test Strategy
- **Framework:** `xUnit` with `WebApplicationFactory<Program>` (`ApiFactory`) backed by an isolated per-test SQLite in-memory database (enforcing foreign keys and real EF Core global query filters).
- **Rate Limiting:** Disabled globally during functional tests via configuration override and explicitly enabled in `RateLimitingTests.cs`.

### Key Test Case Scenarios

| TC ID | Scenario | Endpoint / Flow | Expected Outcome | Status |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | Teacher tenant signup + branding isolation | `POST /api/v1/auth/register-teacher` | `200 OK`, tenant created, JWT scoped to `tenantId` | Passed |
| **TC-02** | Cross-tenant token rejection | Foreign JWT on `GET /api/v1/subjects/mine` | `401 Unauthorized` JSON (`ApiResponse`) | Passed |
| **TC-03** | Student registration with invalid/inactive `JoinCode` | `POST /api/v1/auth/register-student` | `400 Bad Request` JSON with validation message | Passed |
| **TC-04** | Student same-grade course discovery | `GET /api/v1/subjects/same-grade-available` | Returns unenrolled subjects matching student grade | Passed |
| **TC-05** | Pre-lesson quiz access gate | `GET /api/v1/lessons/{id}` prior to passing `BeforeLesson` quiz | Blocked until pre-quiz submitted with passing score | Passed |
| **TC-06** | Quiz schedule (`AvailableFrom` / `DueAt`) enforcement | `POST /api/v1/quizzes/{id}/submit-answers` outside window | `403 Forbidden` JSON | Passed |
| **TC-07** | Paid lecture mock checkout & unlock | `POST .../initiate` -> `POST .../confirm-mock` | Lesson unlocked (`isPurchased = true`) immediately | Passed |
| **TC-08** | Assistant granular RBAC (`AssistantPermissions`) | Assistant without `ManageContent` editing lessons | `403 Forbidden` JSON | Passed |
| **TC-09** | Rate limit enforcement on brute-force login | > 5 logins/min to `/api/v1/auth/login` | `429 Too Many Requests` Arabic JSON | Passed |
| **TC-10** | Unmatched `/api/*` routes & invalid GUID params | `GET /api/v1/does-not-exist`, `/api/v1/subjects/not-a-guid` | `404 Not Found` JSON (NOT `200 OK` SPA HTML) | Passed |
| **TC-11** | Production unhandled exception & `413` handling | `GlobalExceptionHandlingMiddleware` | `500` redacts secrets in Production; `413` JSON returned | Passed |

---

## 4.2 Automated Integration Test Suite (**16 Integration Test Classes**)

Command:
```bash
dotnet test tests/TeacherAssistant.IntegrationTests/TeacherAssistant.IntegrationTests.csproj --verbosity minimal
```

| Test Suite Class | Coverage Area |
| :--- | :--- |
| `AdminAndProfilePasswordResetTests.cs` | Admin tenant overview & suspend/reactivate guard, student password reset requests, profile update & change password |
| `ApiErrorHandlingTests.cs` | 400 / 401 / 403 / 404 / 413 / 499 / 500 Production redaction |
| `AssistantsAndStudentTrackingTests.cs` | Assistant permission bitmask & 360° student progress + password reset |
| `DatabaseSeederTests.cs` | Seed completeness (6 lessons, 2 paid, 6 quizzes), idempotency, Prod guard |
| `GroupsTests.cs` | Group CRUD, JoinCodes, Move/Remove students, Phone validation |
| `LandingPageTests.cs` | Landing page JSON fetch/update/reset & template validation |
| `LessonDripAndProgressTests.cs` | `AvailableAt` release date & `RequiresPreviousCompletion` tracking |
| `LessonMockPaymentTests.cs` | Fawry/VodafoneCash/Paymob session initiation & confirm-mock unlock |
| `MediaUploadTests.cs` | `/storage` image upload, non-image rejection, student `403` guard |
| `PasswordPolicyTests.cs` | 8+ chars + upper/lower/digit/special enforcement |
| `QuizPlacementAndDeadlineTests.cs` | `BeforeLesson` readiness lock & `AvailableFrom` / `DueAt` enforcement |
| `QuizzesAndAutoGradingTests.cs` | Timed exam creation, answer-key hiding, instant MCQ auto-grading |
| `RateLimitingTests.cs` | Fixed-window throttling on Login, JoinCode, Public routes |
| `SubjectGradeLevelTests.cs` | Grade-level tagging & `same-grade-available` filtering |
| `SubjectsTests.cs` | Subject & Lesson CRUD, publish visibility, URL validation (`Theory`) |
| `TenantIsolationTests.cs` | Global query filters, JWT `tenantId` cross-tenant guards |

---

## 4.3 Bug Reports & Resolutions Log

| Bug ID | Summary | Root Cause | Resolution & Verification |
| :--- | :--- | :--- | :--- |
| **BUG-01** | Double footer rendered on teacher homepages (`/t/:slug`) | `TenantLayout.tsx` always rendered `<footer>` even though `TenantHomePage` rendered `FooterSection` via `LandingRenderer`. | Hid layout footer when `isTenantHome` matches (normalized trailing slash); made inner-page footer link student-aware. Verified with `npm run build`. |
| **BUG-02** | Instructor subjects page empty on `/dashboard/teacher/subjects` | `useSubjects.ts` gated queries with `enabled: !!useTenantSlug()`, returning `null` on platform routes without a URL slug. | Added `useActiveTenantSlug()` falling back to `user?.tenantSubdomain`, matching `apiClient` `X-Tenant` logic. Verified live. |
| **BUG-03** | Unknown `/api/*` routes and bad GUIDs returned `200 OK` HTML | `app.MapFallbackToFile("index.html")` matched unmatched `/api/...` paths. | Added `app.Map("/api/{**slug}", ...)` returning `404 Not Found` JSON before the SPA fallback. Verified by `ApiErrorHandlingTests` & live check. |
| **BUG-04** | Legacy endpoints returned `200 OK` on `Success == false` | `PaymentsController` (`Checkout`, `HandleWebhook`) and `QuizzesController` (`GenerateFromPdf`, `SubmitQuiz`) wrapped failures in `Ok(response)`. | Changed to `response.Success ? Ok(response) : BadRequest(response)`. |
| **BUG-05** | `GlobalExceptionHandlingMiddleware` logged canceled requests as 500 & missed `413` | `OperationCanceledException` and `BadHttpRequestException` fell into generic `catch (Exception)`. | Handled client cancellations (`499`) and `BadHttpRequestException` (`400`/`413`) cleanly with `HasStarted` check. |
| **BUG-06** | Landing Editor tabs collapsed on small heights | Flex column container allowed header tabs to shrink. | Added `shrink-0` to header/tabs and isolated scroll body (`overflow-y-auto`) + added 390px `PreviewIframe`. |
| **BUG-07** | Upstream commit `66d5a83` added unmapped `Subject.Price`, empty root `package-lock.json`, and `Server=localhost` | Incomplete push from dev machine. | Removed empty root `package-lock.json`, restored LocalDB + readable Arabic strings, wired `Subject.Price` into DTOs & `SubjectService.cs` (`0cab02f`). |

---

## 4.4 User Manual & Live Demo Guide

### Live Deployment & API Reference
- **Live Platform URL:** `http://tarabeza.runasp.net/`
  - ⚠️ **HTTP-only demo:** served over plain HTTP, so bearer tokens travel in clear text — do not use real credentials on it.
- **Sample Branded Teacher Sites:**
  - `http://tarabeza.runasp.net/t/demo` (أ. طارق المنشاوي — كيمياء)
  - `http://tarabeza.runasp.net/t/maths` (أ. محمود الشافعي — رياضيات)
  - `http://tarabeza.runasp.net/t/physics` (أ. حسام الدين رأفت — فيزياء)
  - `http://tarabeza.runasp.net/t/arabic` (أ. عبدالرحمن السوهاجي — لغة عربية)
  - `http://tarabeza.runasp.net/t/bio` (أ. سلمى عبدالحميد — أحياء)
- **Full REST Endpoint Contract:** See [API_CONTRACT.md](file:///e:/projects/WEB/New%20folder/API_CONTRACT.md) (or OpenAPI `/openapi/v1.json` + Scalar UI `/scalar/v1` in Development).

### Demo Accounts (Password for All Demo Accounts: `Demo@12345`)

| Platform (`/t/:slug`) | Teacher Email | Student Email | Sample Group Join Codes |
| :--- | :--- | :--- | :--- |
| **demo** (أ. طارق المنشاوي — كيمياء) | `teacher@demo.local` | `student1@demo.local` | `SAT5CHEM`, `MND7CHEM` |
| **maths** (أ. محمود الشافعي — رياضيات) | `teacher@maths.local` | `student1@maths.local` | `SUN8MATH`, `TUE6MATH` |
| **physics** (أ. حسام الدين رأفت — فيزياء) | `teacher@physics.local` | `student1@physics.local` | `FRI10PHY`, `SAT3PHY` |
| **arabic** (أ. عبدالرحمن السوهاجي — عربي) | `teacher@arabic.local` | `student1@arabic.local` | `MON5ARB`, `WED8ARB` |
| **bio** (أ. سلمى عبدالحميد — أحياء) | `teacher@bio.local` | `student1@bio.local` | `MON8BIO`, `WED5BIO` |

### Quick Walkthroughs
1. **For Teachers (`/teacher/login` -> `/dashboard/teacher`):**
   - Customize your portal look & landing page sections via **تخصيص الهوية** and **تعديل صفحة الهبوط** (with 390px mobile preview).
   - Manage subjects in **المواد الدراسية**, organize lessons into chapters, attach PDFs, set lecture prices (e.g., `50` / `75` EGP), and add `BeforeLesson` / `AfterLesson` MCQ quizzes directly from any lesson.
   - Manage group join codes in **المجموعات**, delegate tasks in **المساعدون**, and monitor student completion & scores in **متابعة الطلاب**.
2. **For Students (`/t/{slug}/login` or `/t/{slug}/register`):**
   - Sign in or register with a valid `JoinCode` (automatically opens your active course).
   - Study unlocked lectures via **Video + PDF + Homework + Exam** tabs, complete pre-lesson readiness quizzes when required, and test instant mock payment unlock (`Fawry` / `VodafoneCash` / `PaymobCard`) on paid review lectures.
