```text
----------------------------------------------------
DEPI
Digital Egypt Pioneers Initiative

Track:
Full Stack .NET
----------------------------------------------------
```

# 3. System Analysis & Design

> **الملخص التنفيذي بالعربية:**
> يوثق هذا الملف التحليل والتصميم الهندسي لمنصة **طرابيزة (Tarabeza — Teacher Assistant LMS)** بالكامل: المعمارية الرباعية الطبقات (`Clean Architecture`: `Domain` / `Application` / `Infrastructure` / `API`) مع واجهة `React + TypeScript`، ومخطط علاقات الكيانات المحدّث لـ 12 جدولاً (`ERD`)، ومخططات تدفق البيانات (`DFD`) والتسلسل (`Sequence`) والنشاط (`Activity`) والحالات (`State`) والفئات (`Class`)، بالإضافة إلى إرشادات تجربة المستخدم (`UI/UX`) ومخطط النشر الفعلي على **MonsterASP IIS + SQL Server**.

---

## 3.1 Problem Statement & Objectives

### Problem Statement
Independent teachers rely on fragmented general-purpose tools (YouTube unlisted playlists, WhatsApp/Telegram broadcasts, static PDF shares, Google Forms, and manual Excel payment sheets). This causes:
- Unauthorized link sharing outside paid student cohorts.
- Zero centralized progress tracking or pre-lecture readiness enforcement.
- Poor mobile experience and lack of personal brand identity for the teacher.

### System Objectives
1. Provide a strict **multi-tenant SaaS** platform isolating every instructor's data (`TenantId` query filters + JWT `tenantId` claims).
2. Enforce **group-code onboarding** and **layered lecture access** (schedule drip, paid unlock, pre-quiz readiness gate, sequential completion).
3. Deliver a **customizable teacher landing portal** (4 templates, 8 sections, mobile 390px live preview) and an executive **React + ASP.NET Core 10** web experience.

---

## 3.2 Software Architecture (4-Layer Clean Architecture + SPA)

```mermaid
flowchart TD
    Browser["Client Browser (Teacher / Assistant / Student / Admin)"] --> SPA["React 19 + TypeScript + Vite SPA<br/>Tailwind CSS, TanStack Query, React Router"]
    SPA -->|"HTTPS / JSON + Bearer JWT + X-Tenant"| MW["API Middleware Pipeline<br/>GlobalExceptionHandling -> RequestLogging -> RateLimitPartition -> RateLimiter -> TenantResolution -> Auth"]
    MW --> API["TeacherAssistant.API (Presentation)<br/>11 REST Controllers + Scalar/OpenAPI"]
    API --> APP["TeacherAssistant.Application<br/>Interfaces, DTOs, ApiResponse, ServiceResult, Rules"]
    APP --> DOM["TeacherAssistant.Domain<br/>12 Entities, 8 Enums, ITenantEntity, BaseEntity"]
    INF["TeacherAssistant.Infrastructure<br/>EF Core 10 DbContext, Migrations, Auth/Subject/Group/Quiz/Payment/AI Services, Seeders"] --> APP
    INF --> DOM
    INF --> DB[("SQL Server<br/>(MonsterASP / LocalDB)")]
    API --> Storage[("Local Media Storage<br/>/storage/{tenant}/{folder}")]
```

---

## 3.3 Database Design & Data Modeling (As-Built 12 Entities)

### Complete Entity-Relationship Diagram (ERD)

```mermaid
erDiagram
    TENANT {
        Guid Id PK
        string Name "nvarchar(150), required"
        string Subdomain "nvarchar(63), unique"
        string LogoUrl "nvarchar(500), nullable"
        string PrimaryColor "nvarchar(9)"
        string Bio "nvarchar(1000)"
        string LandingPageJson "nvarchar(max)"
        bool IsActive
        DateTime CreatedAt
    }

    USER {
        Guid Id PK
        Guid TenantId FK "nullable for Admin"
        string Name
        string Email "unique per TenantId"
        string PhoneNumber "nullable"
        string ParentPhoneNumber "nullable"
        DateOnly DateOfBirth "nullable"
        int Gender "nullable"
        int Role "1=Instructor, 2=Student, 3=Admin, 4=Assistant"
        int Permissions "AssistantPermissions bitmask"
        string PasswordHash
    }

    SUBJECT {
        Guid Id PK
        Guid TenantId
        Guid InstructorId FK
        string Title
        string Description
        string GradeLevel "nullable"
        decimal Price "decimal(18,2)"
        string ThumbnailUrl "nullable"
        bool IsPublished
    }

    LESSON {
        Guid Id PK
        Guid TenantId
        Guid SubjectId FK
        string Title
        string Description
        int ContentType "Video/Pdf/Article/Link"
        string ContentUrl
        int SortOrder
        bool IsPublished
        decimal Price "decimal(18,2)"
        string ModuleTitle "nullable"
        DateTime AvailableAt "nullable"
        bool RequiresPreviousCompletion
        string AttachmentUrl "nullable"
    }

    LESSON_PROGRESS {
        Guid Id PK
        Guid TenantId
        Guid StudentId FK
        Guid LessonId FK
        bool IsCompleted
        DateTime CompletedAt "nullable"
        int ViewCount
        DateTime LastViewedAt
    }

    LESSON_PURCHASE {
        Guid Id PK
        Guid TenantId
        Guid StudentId FK
        Guid LessonId FK
        decimal Amount "decimal(18,2)"
        string PaymentProvider "Fawry/VodafoneCash/PaymobCard"
        string ReferenceCode
        int Status "Pending/Completed/Failed/Refunded"
        DateTime PaidAt "nullable"
    }

    GROUP {
        Guid Id PK
        Guid TenantId
        Guid SubjectId FK
        string Name
        string ScheduleText "nullable"
        string JoinCode "8 chars, unique per Tenant"
        bool IsCodeActive
        bool IsOpen
    }

    GROUP_MEMBERSHIP {
        Guid Id PK
        Guid TenantId
        Guid GroupId FK
        Guid SubjectId "unique with StudentId"
        Guid StudentId FK
        DateTime JoinedAt
    }

    QUIZ {
        Guid Id PK
        Guid TenantId
        Guid SubjectId FK
        Guid LessonId FK "nullable"
        string Title
        int Type "Homework/Exam"
        int Placement "AfterLesson/BeforeLesson/General"
        DateTime AvailableFrom "nullable"
        DateTime DueAt "nullable"
        int DurationMinutes "nullable"
        int PassingScorePercent
        bool IsPublished
        string QuestionsData "JSON"
        decimal TotalScore
    }

    SUBMISSION {
        Guid Id PK
        Guid TenantId
        Guid QuizId FK
        Guid StudentId FK
        decimal Score "nullable"
        string AnswersData "JSON"
        string Feedback "nullable"
        DateTime SubmittedAt
    }

    ENROLLMENT {
        Guid Id PK
        Guid TenantId
        Guid StudentId FK
        Guid SubjectId FK
        int Status
        DateTime EnrolledAt
    }

    PAYMENT_TRANSACTION {
        Guid Id PK
        Guid TenantId
        Guid EnrollmentId FK
        decimal Amount
        int Status
        string TransactionRef
        string PaymentProvider
        DateTime PaidAt "nullable"
    }

    TENANT ||--o{ USER : "hosts"
    USER ||--o{ SUBJECT : "teaches"
    SUBJECT ||--o{ LESSON : "contains"
    SUBJECT ||--o{ GROUP : "organizes"
    SUBJECT ||--o{ QUIZ : "assesses"
    SUBJECT ||--o{ ENROLLMENT : "tracks"
    GROUP ||--o{ GROUP_MEMBERSHIP : "enrolls"
    USER ||--o{ GROUP_MEMBERSHIP : "joins"
    LESSON ||--o{ LESSON_PROGRESS : "records"
    USER ||--o{ LESSON_PROGRESS : "completes"
    LESSON ||--o{ LESSON_PURCHASE : "unlocks"
    USER ||--o{ LESSON_PURCHASE : "pays"
    LESSON ||--o{ QUIZ : "links"
    QUIZ ||--o{ SUBMISSION : "receives"
    USER ||--o{ SUBMISSION : "submits"
    ENROLLMENT ||--o{ PAYMENT_TRANSACTION : "bills"
```

### Schema Normalization & Applied Migrations (12 EF Core Migrations)
- **3NF & Tenant Isolation:** Every tenant-owned table implements `ITenantEntity` (`TenantId`), receives an automatic index, and is filtered globally in `ApplicationDbContext` (`CurrentTenantId == null || e.TenantId == CurrentTenantId`).
- **Migrations Chronology:**
  1. `20261116115314_InitialCreate`
  2. `20261116124449_Phase2CoursesAndLessons`
  3. `20261117122205_Phase3SubjectGroups`
  4. `20261124152839_AddTenantLandingPageJson`
  5. `20261124230830_AddUserPhoneNumbers`
  6. `20261125131336_AddUserDateOfBirthAndGender`
  7. `20261125132625_AddAssistantRoleAndPermissions`
  8. `20261125135541_AddLessonDripSchedulingAndProgress`
  9. `20261125141824_AddAssessmentTypeDurationAndPassingScore`
  10. `20261125143340_AddLessonPriceAndPurchases`
  11. `20261126140039_AddSubjectGradeLevel`
  12. `20261126190830_AddQuizPlacementAndDeadlines`

---

## 3.4 Data Flow & System Behavior Diagrams

### Context & Level-1 Data Flow Diagram (DFD)

```mermaid
flowchart LR
    Teacher["Teacher / Assistant"] -->|"Branding, Subjects, Lessons, Groups, Quizzes"| API["Tarabeza API"]
    Student["Student"] -->|"JoinCode, Lesson Views, Quiz Answers, Checkout"| API
    API -->|"Tenant, Users, Courses, Quizzes"| DB[("SQL Server")]
    API -->|"Uploaded Images"| Store[("/storage Files")]
    API -->|"JWT, Branded Config, Progress, Auto-Grades"| Student
    API -->|"360 Student Progress, Quiz Analytics"| Teacher
```

### Sequence Diagram — Group-Code Registration, Paid Unlock & Pre-Quiz Flow

```mermaid
sequenceDiagram
    actor Student
    participant SPA as React SPA
    participant API as ASP.NET Core API
    participant DB as SQL Server

    Student->>SPA: Enter Name, Email, Phones, JoinCode
    SPA->>API: POST /api/v1/auth/register-student (X-Tenant)
    API->>DB: Validate active JoinCode + unique email in Tenant
    DB-->>API: Group & Subject matched
    API-->>SPA: 200 OK + JWT (role=Student, tenantId)

    Student->>SPA: Open Paid Lecture (Price > 0)
    SPA->>API: POST /api/v1/payments/lessons/{id}/initiate
    API->>DB: Create Pending LessonPurchase + ReferenceCode
    API-->>SPA: Payment session (Fawry / VodafoneCash / PaymobCard)
    Student->>SPA: Confirm Mock Payment
    SPA->>API: POST /api/v1/payments/purchases/{purchaseId}/confirm-mock
    API->>DB: Mark Status=Completed, PaidAt=UtcNow
    API-->>SPA: 200 OK (Lecture Unlocked)
```

### Activity Diagram — Student Lesson Access & Study Flow

```mermaid
flowchart TD
    Start(["Student opens Subject"]) --> CheckTime{"AvailableAt > Now?"}
    CheckTime -- Yes --> LockedTime["Show Scheduled Release Countdown"]
    CheckTime -- No --> CheckPrice{"Price > 0 & Not Purchased?"}
    CheckPrice -- Yes --> ShowPay["Open Fawry / Vodafone Cash / Paymob Checkout"]
    CheckPrice -- No --> CheckPreQuiz{"Has Unpassed BeforeLesson Quiz?"}
    CheckPreQuiz -- Yes --> TakePreQuiz["Complete & Pass Pre-Lesson Quiz"]
    CheckPreQuiz -- No --> CheckPrev{"RequiresPreviousCompletion & Prev Incomplete?"}
    CheckPrev -- Yes --> PromptPrev["Complete Previous Lesson First"]
    CheckPrev -- No --> Study["Watch Video / Read PDF / Open Homework & Exam Tabs"]
    Study --> MarkDone["Mark Lesson Completed"]
```

### State Diagrams — Lesson Access & Mock Payment Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Locked_Scheduled : AvailableAt in future
    Locked_Scheduled --> Locked_Payment : Release time reached & Price > 0
    Locked_Scheduled --> Locked_PreQuiz : Release time reached & Pre-Quiz required
    Locked_Scheduled --> Unlocked : Free & No prerequisites
    Locked_Payment --> Unlocked : LessonPurchase Completed
    Locked_PreQuiz --> Unlocked : BeforeLesson Quiz Passed
    Unlocked --> Completed : Student marks lesson complete
```

```mermaid
stateDiagram-v2
    [*] --> Pending : InitiateLessonPaymentAsync
    Pending --> Completed : ConfirmMockPurchaseAsync (PaidAt stamped)
    Pending --> Failed : Cancelled / Timeout
    Completed --> Refunded : Admin/Teacher refund
```

### Class Diagram — Core Domain Model

```mermaid
classDiagram
    class Tenant {
        +Guid Id
        +string Name
        +string Subdomain
        +string PrimaryColor
        +string LandingPageJson
        +bool IsActive
    }
    class Subject {
        +Guid Id
        +Guid InstructorId
        +string Title
        +string GradeLevel
        +decimal Price
        +bool IsPublished
    }
    class Lesson {
        +Guid Id
        +string Title
        +ContentType ContentType
        +decimal Price
        +string ModuleTitle
        +DateTime AvailableAt
        +bool RequiresPreviousCompletion
    }
    class Quiz {
        +Guid Id
        +AssessmentType Type
        +AssessmentPlacement Placement
        +DateTime AvailableFrom
        +DateTime DueAt
        +int DurationMinutes
        +int PassingScorePercent
    }
    Tenant "1" --> "*" Subject : isolates
    Subject "1" --> "*" Lesson : contains
    Subject "1" --> "*" Quiz : owns
    Lesson "1" --> "*" Quiz : gates/tests
```

---

## 3.5 UI/UX Guidelines & Prototyping

- **Visual System:** Warm Alabaster Paper theme (`#FAF7F2` base canvas, `#FFFDF9` cards, dynamic per-tenant `--color-primary` & `--color-secondary` CSS variables injected by `LandingRenderer` and `TenantContext`).
- **Typography & RTL:** Native `dir="rtl"` Arabic-first layout using `Readex Pro` (headings) and `IBM Plex Sans Arabic` (body text).
- **Landing Builder:** 4 selectable design templates, 8 toggleable/reorderable sections, live 390px mobile `PreviewIframe` vs. desktop toggle, and local image upload integration.
- **Accessibility & UX States:** Skeleton placeholders during async fetches, clear Arabic validation checklists (`PasswordRequirementsChecklist`), toast alerts for `429` cooldowns and errors, and tab-organized Lecture Study Room (`Overview`, `PDF`, `Homework`, `Exam`).

---

## 3.6 Technology Stack, Component & Deployment Architecture

### Technology Stack
- **Backend:** `.NET 10.0`, `ASP.NET Core Web API`, `Entity Framework Core 10`, `SQL Server`, `Scalar / OpenAPI`.
- **Frontend:** `React 19`, `TypeScript`, `Vite 6`, `Tailwind CSS`, `TanStack React Query`, `React Hook Form` + `Zod`, `Framer Motion`, `Radix UI`, `Lucide Icons`, `dnd-kit`.
- **Testing & DevOps:** `xUnit`, `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`), `SQLite` in-memory test database, `GitHub`, `MonsterASP.NET` IIS + FTP deployment.

### Component & Deployment Diagram

```mermaid
flowchart TD
    Users["Teachers & Students"] -->|"HTTP/HTTPS (tarabeza.runasp.net)"| IIS["MonsterASP IIS Web Server"]
    subgraph AppHost["ASP.NET Core 10 Process (TeacherAssistant.API)"]
        SPAFiles["Static SPA Bundle (wwwroot/index.html + Vite assets)"]
        Controllers["REST API (/api/v1/*) + Middlewares"]
        Uploads["Uploaded Media (/storage/{tenant}/*)"]
    end
    IIS --> SPAFiles
    IIS --> Controllers
    IIS --> Uploads
    Controllers -->|"EF Core + TLS"| SQL[("Remote SQL Server (db82412)")]
```

### Deployment Strategy
1. **Build:** Frontend compiled via `npm run build` (`VITE_API_URL=/api/v1`, `VITE_TENANT_MODE=path`) into `wwwroot`; backend compiled via `dotnet publish -c Release`.
2. **Database:** Schema changes packaged as EF Core migrations (`Database:AutoMigrate=true`) with idempotent `DatabaseSeeder` and `RichDemoDataSeeder`.
3. **Zero-Stale Rollout:** Upload `app_offline.htm` to unload IIS binaries, deploy `TeacherAssistant.*` + `wwwroot`, remove `app_offline.htm`, and verify `/t/demo`, `/api/v1/tenants/current`, and `/api/v1/does-not-exist` (`404` JSON).
