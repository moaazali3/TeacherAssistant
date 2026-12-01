# ERD — TeacherAssistantLms

> Generated from the real EF Core configurations (`src/TeacherAssistant.Infrastructure/Persistence/Configurations/*.cs`), Domain entities (`src/TeacherAssistant.Domain/Entities/*.cs`), and the 12 applied migrations through `20261126190830_AddQuizPlacementAndDeadlines`.

```mermaid
erDiagram
    TENANT {
        Guid Id PK
        string Name "nvarchar(150), required"
        string Subdomain "nvarchar(63), required, unique"
        string LogoUrl "nvarchar(500), nullable"
        string PrimaryColor "nvarchar(9), nullable"
        string Bio "nvarchar(1000), nullable"
        string LandingPageJson "nvarchar(max), nullable"
        bool IsActive "bit, default true"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    USER {
        Guid Id PK
        Guid? TenantId FK "nullable, platform admin = null"
        string Name "nvarchar(150), required"
        string Email "nvarchar(256), required"
        string PhoneNumber "nvarchar(20), nullable"
        string ParentPhoneNumber "nvarchar(20), nullable"
        DateOnly? DateOfBirth "date, nullable"
        int? Gender "int, nullable"
        string PasswordHash "nvarchar(max), required"
        int Role "int, 1=Instructor, 2=Student, 3=Admin, 4=Assistant"
        int Permissions "int, AssistantPermissions bitmask"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    SUBJECT {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid InstructorId FK "required"
        string Title "nvarchar(200), required"
        string Description "nvarchar(2000), required"
        string GradeLevel "nvarchar(60), nullable"
        decimal Price "decimal(18,2)"
        string ThumbnailUrl "nvarchar(500), nullable"
        bool IsPublished "bit, default false"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    LESSON {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid SubjectId FK "required"
        string Title "nvarchar(200), required"
        string Description "nvarchar(2000), required"
        int ContentType "int, 1=Video..5=Link"
        string ContentUrl "nvarchar(500), required"
        int SortOrder "int, required"
        bool IsPublished "bit, default false"
        decimal Price "decimal(18,2)"
        string ModuleTitle "nvarchar(200), nullable"
        DateTime? AvailableAt "datetime2, nullable"
        bool RequiresPreviousCompletion "bit, default false"
        string AttachmentUrl "nvarchar(500), nullable"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    LESSON_PROGRESS {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid StudentId FK "required"
        Guid LessonId FK "required"
        bool IsCompleted "bit, default false"
        DateTime? CompletedAt "datetime2, nullable"
        int ViewCount "int, default 0"
        DateTime LastViewedAt "datetime2"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    LESSON_PURCHASE {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid StudentId FK "required"
        Guid LessonId FK "required"
        decimal Amount "decimal(18,2)"
        string PaymentProvider "Fawry, VodafoneCash, PaymobCard"
        string ReferenceCode "nvarchar(100)"
        int Status "int, Pending..Refunded"
        DateTime? PaidAt "datetime2, nullable"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    GROUP {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid SubjectId FK "required"
        string Name "nvarchar(150), required"
        string ScheduleText "nvarchar(500), nullable"
        string JoinCode "nvarchar(8), required"
        bool IsCodeActive "bit, default true"
        bool IsOpen "bit, default true"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    GROUP_MEMBERSHIP {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid GroupId FK "required"
        Guid SubjectId "denormalized, unique with StudentId"
        Guid StudentId FK "required"
        DateTime JoinedAt "datetime2, default UtcNow"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    QUIZ {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid SubjectId FK "required"
        Guid? LessonId FK "nullable"
        string Title "nvarchar(250), required"
        int Type "int, Homework/Exam"
        int Placement "int, AfterLesson/BeforeLesson/General"
        DateTime? AvailableFrom "datetime2, nullable"
        DateTime? DueAt "datetime2, nullable"
        int? DurationMinutes "int, nullable"
        int PassingScorePercent "int, default 50"
        bool IsPublished "bit, default true"
        string QuestionsData "nvarchar(max), JSON"
        decimal TotalScore "decimal(18,2)"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    SUBMISSION {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid QuizId FK "required"
        Guid StudentId FK "required"
        decimal? Score "decimal(18,2), nullable"
        string AnswersData "nvarchar(max), JSON"
        string Feedback "nvarchar(2000), nullable"
        DateTime SubmittedAt "datetime2, default UtcNow"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    ENROLLMENT {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid StudentId FK "required"
        Guid SubjectId FK "required"
        int Status "int, 1=Pending..4=Cancelled"
        DateTime EnrolledAt "datetime2, default UtcNow"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    PAYMENT_TRANSACTION {
        Guid Id PK
        Guid? TenantId "nullable"
        Guid EnrollmentId FK "required"
        decimal Amount "decimal(18,2)"
        int Status "int, 1=Pending..4=Refunded"
        string TransactionRef "nvarchar(200), required"
        string PaymentProvider "nvarchar(50), required"
        DateTime? PaidAt "datetime2, nullable"
        DateTime CreatedAt "datetime2"
        DateTime? UpdatedAt "datetime2, nullable"
    }

    TENANT ||--o{ USER : "TenantId (Restrict)"
    USER ||--o{ SUBJECT : "InstructorId (Restrict)"
    USER ||--o{ GROUP_MEMBERSHIP : "StudentId (Cascade)"
    USER ||--o{ LESSON_PROGRESS : "StudentId (Cascade)"
    USER ||--o{ LESSON_PURCHASE : "StudentId (Cascade)"
    USER ||--o{ ENROLLMENT : "StudentId (Cascade)"
    USER ||--o{ SUBMISSION : "StudentId (Cascade)"
    SUBJECT ||--o{ LESSON : "SubjectId (Cascade)"
    SUBJECT ||--o{ GROUP : "SubjectId (Cascade)"
    SUBJECT ||--o{ ENROLLMENT : "SubjectId (Cascade)"
    SUBJECT ||--o{ QUIZ : "SubjectId (Cascade)"
    GROUP ||--o{ GROUP_MEMBERSHIP : "GroupId (Cascade)"
    LESSON ||--o{ LESSON_PROGRESS : "LessonId (Cascade)"
    LESSON ||--o{ LESSON_PURCHASE : "LessonId (Cascade)"
    LESSON ||--o{ QUIZ : "LessonId (NoAction)"
    QUIZ ||--o{ SUBMISSION : "QuizId (Cascade)"
    ENROLLMENT ||--o{ PAYMENT_TRANSACTION : "EnrollmentId (Cascade)"
```

---

## Table Descriptions (Arabic-Friendly)

| Table | Description (AR) |
|-------|------------------|
| **Tenants** | الجدول الرئيسي للمستأجرين (كل معلم/أكاديمية = مستأجر مستقل برابط فرعي، ألوان، وصفحة هبوط `LandingPageJson`). |
| **Users** | جدول المستخدمين: معلمون، مساعدون بصلاحيات دقيقة (`AssistantPermissions`)، طلاب (مع رقم الهاتف وولي الأمر وتاريخ الميلاد والنوع)، وأدمن المنصة. |
| **Subjects** | المواد الدراسية مع المرحلة الدراسية (`GradeLevel`) والسعر (`Price`) وحالة النشر. |
| **Lessons** | الدروس داخل المادة مرتبة بـ `SortOrder`، مقسمة بأبواب (`ModuleTitle`)، مع دعم المرفقات، تاريخ الإتاحة، القفل التتابعي، والسعر المستقل للحصة. |
| **LessonProgresses** | تتبع مشاهدة الطالب وإتمامه لكل درس (`IsCompleted`, `ViewCount`, `CompletedAt`). |
| **LessonPurchases** | عمليات شراء الحصص المدفوعة (`Fawry`, `VodafoneCash`, `PaymobCard`) وحالة الدفع لفتح الحصة للطالب. |
| **Groups** | مجموعات التدريس داخل المادة مع كود انضمام فريد من 8 أحرف (`JoinCode`) قابل للتفعيل/التعطيل وإعادة التوليد. |
| **GroupMemberships** | يربط طالبًا بمجموعة واحدة في مادة واحدة مع قيد تفرد على `(StudentId, SubjectId)`. |
| **Quizzes** | الاختبارات والواجبات (`Homework` / `Exam`) مع موضع الظهور (`AfterLesson` / `BeforeLesson` / `General`) وموعد الفتح والديدلاين والدرجة. |
| **Submissions** | تسليمات الطلاب للاختبارات مع الإجابات والتصحيح الآلي الفوري (`Score`) والملاحظات. |
| **Enrollments** | تسجيل الطالب على مستوى المادة لعمليات الاشتراك المستقبلية. |
| **PaymentTransactions** | سجلات عمليات الدفع المرتبطة بالاشتراكات (`Enrollments`) لاختبارات البوابات الخارجية المستقبلية. |

---

## Tenant Isolation Notes

- **Every `ITenantEntity`** (`User`, `Subject`, `Lesson`, `LessonProgress`, `LessonPurchase`, `Group`, `GroupMembership`, `Enrollment`, `PaymentTransaction`, `Quiz`, `Submission`) gets:
  - `TenantId` (nullable `Guid`)
  - Auto-index on `TenantId` via `ApplyTenantIsolation`
  - Global query filter: `CurrentTenantId == null || e.TenantId == CurrentTenantId`
- **Tenant** itself is **not** an `ITenantEntity` (root of hierarchy).
- Write guard in `SaveChangesAsync` stamps `TenantId` on new entities and throws on cross-tenant inserts.
- Only `DatabaseSeeder` and `RichDemoDataSeeder` use `.IgnoreQueryFilters()` for cross-tenant demo seed lookups.
