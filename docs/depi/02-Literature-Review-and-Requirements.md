```text
----------------------------------------------------
DEPI
Digital Egypt Pioneers Initiative

Track:
Full Stack .NET
----------------------------------------------------
```

# 2. Literature Review & Requirements Gathering

> **الملخص التنفيذي بالعربية:**
> يقدّم هذا المستند دراسة مقارنة بين المنصات التعليمية الشائعة (مثل Google Classroom وMoodle وTeachable) ومنصة **طرابيزة (Tarabeza)**، موضحاً سبب الحاجة إلى منصة SaaS عربية بواجهة RTL تدعم تعدد المدرسين (`Multi-Tenancy`) وأكواد المجموعات والتحصيل المرن للحصص، كما يوثق تحليل أصحاب المصلحة، وقصص المستخدمين (`User Stories`)، والمتطلبات الوظيفية وغير الوظيفية، ومعايير التقييم المقترحة.

---

## 2.1 Literature Review & Competitive Comparison

Independent teachers across Egypt and MENA typically assemble ad-hoc stacks from WhatsApp, Telegram, YouTube unlisted videos, Google Forms, and spreadsheets. Existing LMS tools have key gaps for this market:

| Feature / Criterion | Google Classroom | Moodle | Teachable / Thinkific | **Tarabeza (Teacher Assistant LMS)** |
| :--- | :--- | :--- | :--- | :--- |
| **Native Multi-Tenant SaaS Branding** | No (Google branding) | Self-hosted per instance | Partial (Marketplace / high fee) | **Yes** (`X-Tenant` / subdomain / `/t/:slug`, 4 templates) |
| **Group Join Code Onboarding** | Basic class code | Manual cohorts | No native group codes | **Yes** (8-char `JoinCode`, toggleable, move/remove students) |
| **RTL Arabic-First UX** | Translated | Translated | LTR-first | **Yes** (Native RTL, `IBM Plex Sans Arabic`, Egyptian flows) |
| **Pre-Lesson Gate & Drip Control** | Limited | Complex plugins | Linear drip only | **Yes** (Pre-quiz pass gate + sequential + scheduled + paid) |
| **Egyptian Payment Workflows** | No | Plugins required | International cards (USD) | **Yes** (Fawry, Vodafone Cash, Paymob Card EGP checkout flow) |
| **Granular Assistant Permissions** | Co-teacher only | Complex roles | Fixed roles | **Yes** (4-bit `AssistantPermissions` flags per tenant) |

### Evaluation Criteria & Suggested Improvements

1. **Feedback & Continuous Evaluation:**
   - Resolved early usability gaps during internal reviews: eliminated duplicate layout footers (`TenantLayout`), enabled single-subject student auto-redirect after login, added same-grade course discovery (`same-grade-available`), and enriched lesson study rooms with structured tabs (`Overview`, `PDF`, `Homework`, `Exam`).
2. **Suggested Future Enhancements:**
   - Replace mock Fawry/Paymob adapter (`PaymentService`) with live webhook signature verification and real API keys.
   - Connect `AIAssessmentService` to a live LLM endpoint with stored teacher API quotas for automated PDF-to-MCQ generation.
   - Add parent SMS/WhatsApp weekly attendance & grade digest notifications using the already-captured `ParentPhoneNumber`.
   - Introduce live class attendance QR scanning for hybrid physical + online groups.
3. **Final Grading Criteria Breakdown (aligned to DEPI Guidelines):**
   - **Documentation & System Analysis:** Complete 7-section repository documentation, ERD, UML/DFD, and 16:9 infographic.
   - **Implementation Quality:** Clean 4-layer .NET 10 backend, EF Core migrations, modular React + TypeScript frontend.
   - **Testing & QA:** Automated integration tests (16 integration test classes), unified error handling, live deployment verification.
   - **Final Presentation:** Clear 30-second executive infographic, live end-to-end demo (Teacher + Student + Payment + Quiz flows).

---

## 2.2 Stakeholder Analysis

| Stakeholder | Description | Primary Needs & Expectations |
| :--- | :--- | :--- |
| **Independent Teacher (`Instructor`)** | Subject educator running private online/hybrid classes | Branded platform under their own name, easy lesson/quiz publishing, group join codes, assistant delegation, revenue & student tracking |
| **Teaching Assistant (`Assistant`)** | Staff member hired by a teacher | Scoped access strictly to delegated duties (content, students, groups, or quizzes) without accessing billing or destructive tenant settings |
| **Student (`Student`)** | High school / university learner | Simple group-code enrollment, clear lecture progress tracking, downloadable PDFs, timed quizzes, easy EGP lecture unlock |
| **Parent (Indirect)** | Guardian monitoring student commitment | Validated guardian contact (`ParentPhoneNumber` distinct from student phone) and clear progress tracking visibility |
| **Platform Administrator (`Admin`)** | SaaS operator overseeing Tarabeza | Multi-tenant isolation, health monitoring, automated seeding/migrations, security & rate-limit protection |

---

## 2.3 User Stories & Use Cases

### Instructor & Assistant Stories
- **US-01 (Tenant Onboarding):** As a **Teacher**, I want to register once on the platform domain and immediately receive my branded subdomain/path portal (`/t/my-slug`) with a pre-built landing page.
- **US-02 (Landing Builder):** As a **Teacher**, I want to choose between 4 templates, reorder/toggle 8 sections, upload my portrait/cover images, and preview both desktop and 390px mobile views before publishing.
- **US-03 (Curriculum Organization):** As a **Teacher**, I want to create subjects tagged by grade level (`GradeLevel`), organize lessons into chapters (`ModuleTitle`), attach PDFs, and configure drip release dates (`AvailableAt`), sequential completion locks, or lecture prices (`Price`).
- **US-04 (Group Join Codes):** As a **Teacher**, I want each subject to have multiple scheduled groups with unique join codes (`JoinCode`) that I can deactivate, regenerate, or use to move students between groups.
- **US-05 (Quiz Placement & Deadlines):** As a **Teacher/Assistant**, I want to attach MCQ quizzes/homeworks to a lesson as `BeforeLesson` (mandatory readiness gate), `AfterLesson` (practice/exam), or `General`, with optional time limits (`DurationMinutes`) and open/due windows (`AvailableFrom`, `DueAt`).
- **US-06 (Assistant Delegation):** As a **Teacher**, I want to create assistant accounts with granular bitmask permissions (`ManageContent`, `ManageStudents`, `ManageGroups`, `ManageQuizzes`).

### Student Stories
- **US-07 (Group-Code Entry):** As a **Student**, I want to register on my teacher's platform using a valid `JoinCode` (with validated phone and distinct parent phone) and land directly in my enrolled subject without seeing unrelated grades/subjects.
- **US-08 (Same-Grade Discovery):** As a **Student**, I want to discover other published courses from the same teacher matching my grade level (`GET /api/v1/subjects/same-grade-available`) and join them with another join code.
- **US-09 (Lecture Study Room & Drip Unlocking):** As a **Student**, I want to watch the lecture video, open the attached PDF handout, complete any required pre-quiz or pay for locked premium lectures (`Fawry` / `VodafoneCash` / `PaymobCard`), and mark the lesson complete.
- **US-10 (Instant Auto-Grading):** As a **Student**, I want to submit MCQ answers within the quiz window and immediately see my score, pass/fail status, and correct answers.

---

## 2.4 Functional Requirements

| ID | Category | Requirement |
| :--- | :--- | :--- |
| **FR-01** | **Multi-Tenancy** | Resolve active tenant per request from `X-Tenant` header or host subdomain; return `404` JSON if inactive or unknown on `/api/*`. |
| **FR-02** | **Authentication** | Support `register-teacher`, `register-student` (requiring active `JoinCode`), and `login` with JWT tokens containing `userId`, `role`, `tenantId`, and `permissions`. |
| **FR-03** | **Password Policy** | Enforce minimum 8 characters with uppercase, lowercase, digit, and special character on registration and password resets. |
| **FR-04** | **Landing & Branding** | Persist custom theme (`PrimaryColor`, `LogoUrl`, `Bio`) and serialized `LandingPageJson` (template ID + 8 sections); support local image uploads up to 5 MB (`/api/v1/media/upload-image`). |
| **FR-05** | **Subjects & Lessons** | Full CRUD for subjects and lessons, lesson drag/drop reordering, external video URLs (`Video`, `Pdf`, `Article`, `Link`), PDF attachments, and `GradeLevel` filtering. |
| **FR-06** | **Lesson Access Control** | Enforce 4 ordered locks per student per lesson: scheduled `AvailableAt` -> `Price > 0` purchase check -> passing required `BeforeLesson` quiz -> previous lesson completion (`RequiresPreviousCompletion`). |
| **FR-07** | **Groups & Tracking** | Create/update/delete groups, enforce 1 group membership per student per subject, track student progress across groups/quizzes, and reset student passwords. |
| **FR-08** | **Assessments** | Create/list/delete MCQ homeworks and timed exams with `Placement` (`AfterLesson`, `BeforeLesson`, `General`), `AvailableFrom`, `DueAt`, auto-grading, and single-submission tracking. |
| **FR-09** | **Mock Lesson Checkout** | Allow students to initiate a payment session (`Fawry`, `VodafoneCash`, `PaymobCard`) and confirm mock payment (`POST /api/v1/payments/purchases/{id}/confirm-mock`) to unlock paid lessons immediately. |

---

## 2.5 Non-Functional Requirements

| Category | Requirement & Implementation |
| :--- | :--- |
| **Security & Isolation** | BCrypt/PBKDF2 salted password hashing (`IPasswordHasher`), fail-fast JWT secret validation (>= 32 bytes), EF Core Global Query Filters on `TenantId`, role + permission policies (`AdminOnly`, `InstructorOnly`, `InstructorOrAssistant`, `StudentOnly`), CORS origin whitelist, path-sanitized image uploads (`JPG/PNG/WebP/GIF` <= 5 MB). |
| **Availability & Rate Limiting** | Fixed-window IP/email rate limiting (`Login`: 5 req/min, `JoinCode`: 10 req/10min, `Public`: 20 req/10min) returning HTTP `429` in Arabic JSON before hitting controllers. |
| **Reliability & Error Handling** | Global exception middleware catching unhandled errors (redacted in Production), `BadHttpRequestException` (`400`/`413`), client cancellation (`499`), unified `ApiResponse<T>` validation errors, and `/api/{**slug}` 404 handler. |
| **Maintainability** | 4-Layer Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`), feature-sliced React frontend (`features/auth`, `subjects`, `groups`, `quizzes`, `landing`, `students`, `assistants`, `tenant`), TypeScript strict compilation (`tsc && vite build`). |
| **Usability & Accessibility** | Full Arabic RTL layout, high-contrast Warm Alabaster Paper theme, skeleton loading states, toast notifications, responsive mobile navigation, and desktop/390px mobile preview iframe. |
