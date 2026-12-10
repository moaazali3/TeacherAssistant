```text
----------------------------------------------------
DEPI
Digital Egypt Pioneers Initiative

Track:
Full Stack .NET
----------------------------------------------------
```

# 1. Project Planning & Management — **Tarabeza (Teacher Assistant LMS)**

> **الملخص التنفيذي بالعربية:**
> منصة **طرابيزة (Tarabeza — Teacher Assistant LMS)** هي منصة تعليمية سحابية متعددة المستأجرين (**Multi-Tenant SaaS**) مخصصة للمدرسين المستقلين في مصر والوطن العربي. تتيح لكل مدرس إنشاء منصته المستقلة بهويته البصرية وصفحة هبوطه الخاصة، وتنظيم مواده الدراسية حسب المرحلة، وإدارة مجموعات الطلاب بأكواد انضمام ذكية، ومتابعة الحصص المدفوعة والاختبارات القبلية والبعدية والواجبات بدقة من لوحة تحكم واحدة — مع عزل كامل لبيانات كل منصة داخل قاعدة بيانات **SQL Server** ومعمارية **Clean Architecture (.NET 10)** وواجهة **React + TypeScript**.

---

## 1.1 Project Proposal

### Overview
**Tarabeza (Teacher Assistant LMS)** is a multi-tenant Software-as-a-Service (SaaS) Learning Management System built specifically for independent instructors, tutors, and teaching assistants. Rather than forcing teachers to share a generic marketplace or juggle fragmented tools (YouTube unlisted links, WhatsApp groups, Google Forms, and manual Excel sheets), Tarabeza provisions each teacher with an isolated, white-labeled educational portal (`/t/{slug}` or `{slug}.domain`) backed by a unified **ASP.NET Core 10** Web API and **React 19 + TypeScript** Single Page Application (SPA).

### Objectives
1. **White-Label Multi-Tenancy:** Give every instructor an independent platform with custom branding (`PrimaryColor`, `LogoUrl`, `Bio`), 4 landing page templates, and a live 390px mobile + desktop landing editor.
2. **Structured Curriculum & Drip Access:** Organize subjects by grade level (`GradeLevel`), divide lectures into chapters (`ModuleTitle`) with PDF attachments, support scheduled release (`AvailableAt`), sequential completion (`RequiresPreviousCompletion`), paid lecture unlocks (Mock Fawry / Vodafone Cash / Paymob Card), and mandatory pre-lesson readiness quizzes.
3. **Group-Code Onboarding & RBAC:** Restrict student registration and course visibility strictly to valid active group join codes (`JoinCode`), while enabling instructors to delegate content/student/group/quiz tasks to assistants via bitmask permissions (`AssistantPermissions`).
4. **Automated Assessment & Student Tracking:** Support timed MCQ exams and homework assignments with `AfterLesson` / `BeforeLesson` / `General` placements, open/deadline scheduling (`AvailableFrom`, `DueAt`), instant auto-grading, and 360-degree student progress tracking.
5. **Production-Grade Engineering:** Enforce Clean Architecture (Domain, Application, Infrastructure, API), strict tenant isolation via EF Core Global Query Filters and JWT `tenantId` claims, rate limiting, unified JSON `ApiResponse` error handling, and automated integration tests (**16 integration test classes**).

### Scope
- **In Scope (Delivered):**
  - Multi-tenant host/path/header resolution (`X-Tenant`, subdomain, or `/t/:slug`).
  - Role-Based Access Control (`Admin`, `Instructor`, `Assistant`, `Student`) with JWT authentication.
  - Platform Landing Page + per-teacher customizable Landing Page Builder (`Hero`, `About`, `Stats`, `Subjects`, `Testimonials`, `FAQ`, `Contact`, `Footer`) with local image storage (`/storage/...`).
  - Subject, Lesson, Drip Scheduling, PDF Attachment, Grade-Level filtering, and Student Progress (`LessonProgress`) management.
  - Group management (`JoinCode` generation/regeneration/toggle, student move/remove, 360° student tracking, password reset).
  - Pre/Post-Lesson & General Quizzes/Homeworks with MCQ auto-grading and deadlines.
  - Egyptian payment checkout flow simulation (`Fawry`, `VodafoneCash`, `PaymobCard`) unlocking individual paid lectures (`LessonPurchase`).
  - Live deployment on MonsterASP IIS + SQL Server (`http://tarabeza.runasp.net`) and full integration test coverage. ⚠️ **HTTP-only demo:** served over plain HTTP, so bearer tokens travel in clear text — do not use real credentials on it.
- **Out of Scope (Future Phases):**
  - Live payment gateway production webhooks (Stripe/Paymob live keys), AI PDF-to-Quiz OpenAI key provisioning, native mobile apps, and live WebRTC video hosting (videos remain external links).

---

## 1.2 Project Plan & Timeline (DEPI Schedule Alignment)

| Milestone | DEPI Industry Date | DEPI Target Date | Actual Project Status | Key Deliverables |
| :--- | :--- | :--- | :--- | :--- |
| **1. Project Planning & Management** | 2 Oct 2026 | 16 Oct 2026 | Completed | Proposal, Team Charter, Risk Matrix, KPIs |
| **2. Literature Review** | 9 Oct 2026 | 16 Oct 2026 | Completed | LMS Market Comparison, Gap Analysis |
| **3. Requirements Gathering** | 9 Oct 2026 | 16 Oct 2026 | Completed | Stakeholder Matrix, User Stories, SRS |
| **4. System Analysis & Design** | 9 Oct 2026 | 6 Nov 2026 | Completed | 4-Layer Clean Architecture, 12-Table ERD, UML & DFD |
| **5. Implementation (Source Code & Execution)** | 16 Oct 2026 | 30 Nov 2026 | Completed | .NET 10 API, EF Core (13 Migrations), React SPA, Seeders, Live Deploy |
| **6. Final Presentation, Testing & Reports** | 16 Oct 2026 | 4 Dec 2026 | Completed | 16 Integration Test Classes, Bug Reports, User Manual, DEPI Docs & Infographic |

### Delivery Gantt Overview

```mermaid
flowchart LR
    P1["Planning & Research<br/>(Oct 2 - Oct 16)"] --> P2["Requirements & Design<br/>(Oct 9 - Nov 6)"]
    P2 --> P3["Core Backend & Multi-Tenancy<br/>(Oct 16 - Nov 18)"]
    P3 --> P4["Frontend SPA, Quizzes & Payments<br/>(Nov 18 - Nov 30)"]
    P4 --> P5["QA (16 Integration Test Classes), Bug Fixes & Live Deploy<br/>(Nov 26 - Dec 4)"]
```

### Resource Allocation
- **Compute & Environments:** GitHub (`moaazali3/TeacherAssistant`), local SQL Server / LocalDB + SQLite in-memory test host, MonsterASP.NET IIS shared hosting + remote SQL Server (`db82412.public.databaseasp.net`).
- **Tooling:** Visual Studio / VS Code, .NET 10 SDK, Node.js + Vite 6, xUnit + `WebApplicationFactory`.

---

## 1.3 Task Assignment & Team Roles

**Team Leader:** معاذ علي علي عبده (**Moaaz Ali Ali Abdo**)

| Team Member | Role | Core Responsibilities |
| :--- | :--- | :--- |
| **معاذ علي علي عبده**<br/>(Moaaz Ali Ali Abdo) | **Team Leader & Solutions Architect** | System architecture (4-Layer Clean Architecture), Multi-tenancy (`TenantResolutionMiddleware`, EF Core query filters), JWT Auth & RBAC (`AssistantPermissions`), CI/deployment on MonsterASP & GitHub management |
| **عبدالرحمن أحمد عبدالرحيم أبوزيد**<br/>(Abdulrahman Ahmed Abdelrahim Abuzeid) | **Backend & Database Engineer** | Domain entities, EF Core Fluent configurations & 12 SQL Server migrations, `Subjects`, `Lessons`, Drip scheduling, PDF attachments, `LessonPurchase` & Egyptian mock payments (`Fawry`, `VodafoneCash`, `PaymobCard`), Demo Seeders |
| **عبدالرحمن أحمد عبدالرازق علي**<br/>(Abdulrahman Ahmed Abdelrazek Ali) | **Backend API & Security Engineer** | `Groups` & `JoinCodeRules`, `Quizzes` (`AssessmentPlacement`, deadlines, pre-lesson gating, auto-grading), `Students` tracking, Rate limiting, `GlobalExceptionHandlingMiddleware` & `/api/*` 404 error handling |
| **يوسف أحمد محمد السيد**<br/>(Youssef Ahmed Mohamed El-Sayed) | **Frontend Lead & UI/UX Developer** | React 19 + TypeScript architecture, Teacher Dashboard, Landing Page Builder (4 templates, live 390px mobile iframe preview, image uploads), Subject/Group/Quiz management UI |
| **مازن محمود عبدالحميد محمود**<br/>(Mazen Mahmoud Abdelhamid Mahmoud) | **Frontend & QA Engineer** | Student Portal (Group-code onboarding, Lecture Study Room, Homework/Exam player, Checkout modal), Responsive RTL layout (`TenantLayout`), Integration Test authoring & live UAT verification (16 integration test classes) |

---

## 1.4 Risk Assessment & Mitigation Plan

| ID | Risk Description | Likelihood | Impact | Mitigation & Actual Resolution |
| :--- | :--- | :--- | :--- | :--- |
| **R1** | **Cross-Tenant Data Leakage** (Student or teacher accessing another tenant's subjects/quizzes) | Medium | Critical | Enforced global EF Core query filters on `ITenantEntity`, `OnTokenValidated` tenant claim check in JWT bearer events, and dedicated `TenantIsolationTests.cs`. |
| **R2** | **Brute-Force Attacks on Login or Group Join Codes** | High | High | Implemented ASP.NET Core `RateLimiter` policies (`Login`: 5/min per IP+email, `JoinCode`: 10/10min per IP) with `RateLimitPartitionMiddleware` and `RateLimitingTests.cs`. |
| **R3** | **Unmatched `/api/*` Routes Returning `200 OK` HTML** (SPA fallback masking 404 errors) | Medium | High | Added `app.Map("/api/{**slug}", ...)` before `MapFallbackToFile("index.html")` in `Program.cs`, verified by `ApiErrorHandlingTests.cs`. |
| **R4** | **Frontend Tenant Slug Missing on Platform Control Panel Routes** (`/dashboard/teacher/subjects`) | High | High | Fixed `apiClient` and `useSubjects.ts` (`useActiveTenantSlug`) to fall back to `user.tenantSubdomain` when URL lacks a slug. |
| **R5** | **IIS DLL File Locking & CGNAT FTP Connection Drops During Deployment** | High | Medium | Implemented `app_offline.htm` lifecycle toggle + persistent `ftplib` retry loop (`12` attempts) skipping already-hashed Vite assets. |
| **R6** | **External Payment / AI Provider Keys Unavailable in Student Demo Environment** | Medium | Low | Delivered full Egyptian mock checkout (`Fawry` / `VodafoneCash` / `PaymobCard`) and rich manual/seeded MCQ quiz banks without blocking core LMS flows. |

---

## 1.5 Key Performance Indicators (KPIs)

| KPI Category | Metric | Target | Measured / Verified Result |
| :--- | :--- | :--- | :--- |
| **Automated Quality** | Integration test coverage | — | **16 integration test classes** (`xUnit` + `WebApplicationFactory`) |
| **Security & Isolation** | Cross-tenant isolation enforcement | 0 leaks | Verified by `TenantIsolationTests.cs` & JWT `OnTokenValidated` |
| **Error Contract** | Unified JSON `ApiResponse` on 4xx/5xx | 100% of `/api/*` | Verified by `ApiErrorHandlingTests.cs` (11 tests) |
| **API Responsiveness** | Standard authenticated read latency | < 300 ms | Observed < 150 ms in local integration & live `/api/v1/tenants/current` checks |
| **Responsive UI** | Mobile viewport compatibility | 390px clean RTL | Overhauled all 8 landing sections + live 390px `PreviewIframe` |
| **Live Availability** | Deployed production endpoint health | HTTP 200 | Verified live at `http://tarabeza.runasp.net/t/demo` & `/api/v1/tenants/current` |
