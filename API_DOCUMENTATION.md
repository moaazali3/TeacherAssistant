# TeacherAssistant API Documentation

**API version:** `v1`\
**Base path:** `/api/v1`\
**Backend:** ASP.NET Core Web API (.NET 10)

This document describes the API controllers and DTOs currently present
in the project. Endpoint behavior and status codes are documented only
where they are explicit in the controller source.

## 1. General conventions

### Request headers

  -----------------------------------------------------------------------
  Header                              Purpose
  ----------------------------------- -----------------------------------
  `Authorization: Bearer <token>`     JWT authentication for protected
                                      endpoints.

  `Content-Type: application/json`    JSON request bodies.

  `X-Tenant: <subdomain>`             Tenant selection when a tenant
                                      subdomain is not used. Tenant
                                      resolution also supports the tenant
                                      subdomain in the request host.
  -----------------------------------------------------------------------

For multipart endpoints, use `Content-Type: multipart/form-data` and
allow the client to set the boundary.

### Response envelope

Controller actions generally return `ApiResponse<T>` (or a
`ServiceResult<T>` whose `Response` is returned). The exact envelope
property names are defined by the project's `ApiResponse` model; this
document does not assume undocumented fields.

### Authorization labels

  -----------------------------------------------------------------------
  Label                               Meaning
  ----------------------------------- -----------------------------------
  Public                              No authentication required
                                      (`AllowAnonymous`).

  Authenticated                       Any authenticated user.

  Instructor                          Instructor-only policy.

  Student                             Student-only policy.

  Instructor or Assistant             Instructor or an assistant
                                      satisfying the endpoint's
                                      policy/permissions.

  Admin                               Platform administrator policy.
  -----------------------------------------------------------------------

A valid JWT is required for protected endpoints. Tenant-scoped endpoints
operate against the tenant resolved from the request.

### Common data types

-   `Guid`: UUID.
-   `DateTime`: date and time value.
-   `DateOnly`: date without a time component.
-   `decimal`: monetary or score value.
-   Nullable fields are marked `?`.
-   Enum values are serialized according to the API's configured JSON
    enum behavior; check the runtime configuration before assuming
    string or numeric representation.

------------------------------------------------------------------------

## 2. Authentication

### `POST /api/v1/auth/register-teacher`

**Access:** Public\
**Rate limit:** Public policy\
**Body:** `RegisterTeacherRequestDto`\
**Success response:** `AuthResponseDto` (`200 OK`); controller returns
`400 Bad Request` on failure.

Creates a tenant and its Instructor account. Registration is restricted
to the platform domain.

  -----------------------------------------------------------------------
  Field                   Type                    Rules / description
  ----------------------- ----------------------- -----------------------
  `name`                  string                  Required, 2--150
                                                  characters.

  `email`                 string                  Required, valid email,
                                                  max 256 characters.

  `password`              string                  Required; must satisfy
                                                  the project's
                                                  `StrongPassword`
                                                  validation.

  `subdomain`             string                  Required, 3--63
                                                  characters; intended to
                                                  be lowercase.

  `tenantName`            string?                 Optional, 2--150
                                                  characters. Falls back
                                                  to teacher name when
                                                  omitted.

  `logoUrl`               string?                 Optional URL, max 500
                                                  characters.

  `primaryColor`          string?                 Optional hex color:
                                                  `#RGB` or `#RRGGBB`.

  `bio`                   string?                 Optional, max 1000
                                                  characters.
  -----------------------------------------------------------------------

### `POST /api/v1/auth/register-student`

**Access:** Public\
**Rate limit:** JoinCode policy\
**Body:** `RegisterStudentRequestDto`\
**Success response:** `AuthResponseDto` (`200 OK`); controller returns
`400 Bad Request` on failure.

Creates a student inside the resolved tenant. Requires `X-Tenant` or a
tenant subdomain and a teacher-provided group join code.

  -----------------------------------------------------------------------
  Field                   Type                    Rules / description
  ----------------------- ----------------------- -----------------------
  `name`                  string                  Required, 2--150
                                                  characters.

  `email`                 string                  Required, valid email,
                                                  max 256 characters.

  `password`              string                  Required;
                                                  strong-password
                                                  validation.

  `phoneNumber`           string                  Required; 10--15
                                                  digits, optional
                                                  leading `+`.

  `parentPhoneNumber`     string                  Required; 10--15
                                                  digits, optional
                                                  leading `+`.

  `dateOfBirth`           DateOnly?               Required by validation.

  `gender`                Gender?                 Required; must be a
                                                  valid `Gender` enum
                                                  value.

  `joinCode`              string                  Required; exactly 8
                                                  characters.
  -----------------------------------------------------------------------

### `POST /api/v1/auth/login`

**Access:** Public\
**Rate limit:** Login policy\
**Body:** `LoginRequestDto`\
**Success response:** `AuthResponseDto` (`200 OK`); controller returns
`401 Unauthorized` on failure.

  Field        Type     Rules
  ------------ -------- --------------------------------------------
  `email`      string   Required, valid email, max 256 characters.
  `password`   string   Required, 1--100 characters.

### `POST /api/v1/auth/request-password-reset`

**Access:** Public\
**Rate limit:** Login policy\
**Body:** `RequestPasswordResetDto`\
**Response:** `ApiResponse<string>`; HTTP status is taken from the
service result.

  Field     Type     Rules
  --------- -------- --------------------------------------------
  `email`   string   Required, valid email, max 256 characters.

Records a password-reset request for a student so the tenant instructor
can reset the password.

### `POST /api/v1/auth/change-password`

**Access:** Authenticated\
**Body:** `ChangePasswordDto`\
**Response:** `ApiResponse<string>`; HTTP status is taken from the
service result.

  Field               Type     Rules
  ------------------- -------- ---------------------------------------
  `currentPassword`   string   Required.
  `newPassword`       string   Required; strong-password validation.

### `GET /api/v1/auth/me`

**Access:** Authenticated\
**Response:** `UserProfileDto`

Returns the current user's profile.

### `PUT /api/v1/auth/me`

**Access:** Authenticated\
**Body:** `UpdateProfileDto`\
**Response:** `UserProfileDto`

  -----------------------------------------------------------------------
  Field                   Type                    Rules
  ----------------------- ----------------------- -----------------------
  `name`                  string                  Required, 2--150
                                                  characters.

  `phoneNumber`           string?                 Optional; if supplied,
                                                  10--15 digits with
                                                  optional leading `+`.

  `parentPhoneNumber`     string?                 Optional; same phone
                                                  format.

  `dateOfBirth`           DateOnly?               Optional.

  `gender`                Gender?                 Optional; valid enum
                                                  value.
  -----------------------------------------------------------------------

### `POST /api/v1/auth/refresh`

**Access:** Public (allow-anonymous; `Login` rate-limit policy)\
**Body:** `{ "refreshToken": string }`\
**Success response:** `AuthResponseDto` (`200 OK`)

Exchanges a valid refresh token for a new short-lived access token
(15 minutes) plus a rotated refresh token (7 days). The presented token
is revoked and its replacement hash recorded. Presenting an already
rotated token is treated as suspected theft: all of that user's refresh
tokens are revoked. An expired or revoked token returns an error and the
client must log in again.

### `POST /api/v1/auth/logout`

**Access:** Public (allow-anonymous; `Login` rate-limit policy)\
**Body:** `{ "refreshToken": string }`\
**Success response:** `200 OK`

Revokes the presented refresh token server-side. Always returns success,
even for an unknown token, so logout never leaks token existence. The
client clears its local session regardless of the outcome.

### Authentication DTOs

**`AuthResponseDto`** - `userId: Guid` - `name: string` -
`email: string` - `role: UserRole` -
`permissions: AssistantPermissions` - `tenantId: Guid?` -
`tenantSubdomain: string?` - `token: string` - `expiresAt: DateTime` -
`refreshToken: string?` (raw token, shown once at issue/refresh time) -
`refreshTokenExpiresAt: DateTime?`

**`UserProfileDto`** - `id: Guid`, `name: string`, `email: string`,
`role: UserRole` - `phoneNumber: string?`,
`parentPhoneNumber: string?` - `dateOfBirth: DateOnly?`,
`gender: Gender?` - `createdAt: DateTime`

------------------------------------------------------------------------

## 3. Platform administration

### `GET /api/v1/admin/overview`

**Access:** Admin\
**Response:** `AdminOverviewDto`

Returns platform-wide metrics and the tenant directory.

`AdminOverviewDto` fields: `totalTenants`, `activeTenants`,
`totalStudents`, `totalSubjects`, `totalQuizzes` (integers), and
`tenants: AdminTenantItemDto[]`.

`AdminTenantItemDto` fields: `id`, `name`, `subdomain`, `isActive`,
`createdAt`, `teacherName`, `teacherEmail`, `studentsCount`,
`subjectsCount`.

### `PUT /api/v1/admin/tenants/{id}/status`

**Access:** Admin\
**Body:** `ToggleTenantStatusDto`\
**Response:** `AdminTenantItemDto`

``` json
{ "isActive": false }
```

------------------------------------------------------------------------

## 4. Assistants

All assistant endpoints require the Instructor policy.

### `GET /api/v1/assistants`

**Response:** `AssistantDto[]`

### `POST /api/v1/assistants`

**Body:** `CreateAssistantDto`\
**Response:** `AssistantDto`

  ------------------------------------------------------------------------
  Field                   Type                    Rules
  ----------------------- ----------------------- ------------------------
  `name`                  string                  Required, 2--150
                                                  characters.

  `email`                 string                  Required, valid email,
                                                  max 256 characters.

  `password`              string                  Required;
                                                  strong-password
                                                  validation.

  `phoneNumber`           string?                 Optional; max 20
                                                  characters and phone
                                                  pattern if supplied.

  `permissions`           AssistantPermissions    Defaults to
                                                  `ViewStudentProgress`.
  ------------------------------------------------------------------------

### `PUT /api/v1/assistants/{id}/permissions`

**Body:** `UpdateAssistantPermissionsDto`\
**Response:** `AssistantDto`

Body: `{ "permissions": "<AssistantPermissions value>" }`.

### `DELETE /api/v1/assistants/{id}`

**Response:** `ApiResponse<string>`.

`AssistantDto` fields: `id`, `name`, `email`, `phoneNumber`,
`permissions`, `createdAt`.

------------------------------------------------------------------------

## 5. Subjects and lessons

### Subject endpoints

  -----------------------------------------------------------------------------------------------------------------------
  Method         Endpoint                                  Access           Request               Response
  -------------- ----------------------------------------- ---------------- --------------------- -----------------------
  GET            `/api/v1/subjects/mine`                   Instructor or    ---                   `SubjectSummaryDto[]`
                                                           Assistant                              

  GET            `/api/v1/subjects`                        Public           ---                   `SubjectSummaryDto[]`

  GET            `/api/v1/subjects/same-grade-available`   Student          ---                   `SubjectSummaryDto[]`

  GET            `/api/v1/subjects/{id}`                   Public, with     ---                   `SubjectDetailDto`
                                                           tenant/student                         
                                                           membership rules                       

  POST           `/api/v1/subjects`                        Instructor or    `CreateSubjectDto`    `SubjectSummaryDto`
                                                           Assistant                              

  PUT            `/api/v1/subjects/{id}`                   Instructor or    `UpdateSubjectDto`    `SubjectDetailDto`
                                                           Assistant                              

  DELETE         `/api/v1/subjects/{id}`                   Instructor or    ---                   `string`
                                                           Assistant                              

  POST           `/api/v1/subjects/{id}/lessons`           Instructor or    `CreateLessonDto`     `LessonDto`
                                                           Assistant                              

  PUT            `/api/v1/subjects/{id}/lessons/reorder`   Instructor or    `ReorderLessonsDto`   `LessonSummaryDto[]`
                                                           Assistant                              
  -----------------------------------------------------------------------------------------------------------------------

Behavior notes: - The public subject list returns published subjects;
students see subjects they have joined. - Subject details include
published lessons for public/student access. Instructors can see
drafts. - `SubjectDetailDto` uses lesson summaries and intentionally
does not expose `ContentUrl`.

### `CreateSubjectDto` and `UpdateSubjectDto`

Both contain: - `title: string` --- required, 2--200 characters. -
`description: string` --- max 2000 characters. - `gradeLevel: string?`
--- max 60 characters. - `thumbnailUrl: string?` --- optional HTTP URL,
max 500 characters. - `isPublished: bool`. - `price: decimal` --- range
0--100000.

### `CreateLessonDto` and `UpdateLessonDto`

Both contain: - `title: string` --- required, 2--200 characters. -
`description: string` --- max 2000 characters. -
`contentType: ContentType` --- enum; defaults to `Video`. -
`contentUrl: string` --- required HTTP URL, max 500 characters. -
`isPublished: bool`. - `price: decimal` --- range 0--100000. -
`moduleTitle: string?` --- max 150 characters. -
`availableAt: DateTime?`. - `requiresPreviousCompletion: bool`. -
`attachmentUrl: string?` --- optional HTTP URL, max 500 characters.

### `ReorderLessonsDto`

``` json
{ "lessonIds": ["<guid-1>", "<guid-2>"] }
```

`lessonIds` is required and represents the complete desired order of
lesson IDs for the subject.

### Subject and lesson response models

**`SubjectSummaryDto`:** `id`, `title`, `description`, `gradeLevel`,
`thumbnailUrl`, `isPublished`, `lessonsCount`, `price`, `createdAt`.

**`SubjectDetailDto`:** `id`, `instructorId`, `instructorName`, `title`,
`description`, `gradeLevel`, `thumbnailUrl`, `isPublished`, `price`,
`createdAt`, `updatedAt`, `lessons: LessonSummaryDto[]`.

**`LessonDto`:** `id`, `subjectId`, `subjectTitle`, `title`,
`description`, `contentType`, `contentUrl`, `sortOrder`, `isPublished`,
`price`, `isPurchased`, `moduleTitle`, `availableAt`,
`requiresPreviousCompletion`, `attachmentUrl`, `isCompleted`,
`viewCount`.

**`LessonSummaryDto`:** `id`, `title`, `description`, `contentType`,
`sortOrder`, `isPublished`, `price`, `isPurchased`, `moduleTitle`,
`availableAt`, `requiresPreviousCompletion`, `attachmentUrl`,
`isLocked`, `lockReason`, `isCompleted`, `viewCount`.

### Lesson endpoints

  ----------------------------------------------------------------------------------------------------------
  Method         Endpoint                          Access                 Request             Response
  -------------- --------------------------------- ---------------------- ------------------- --------------
  GET            `/api/v1/lessons/{id}`            Authenticated;         ---                 `LessonDto`
                                                   ownership/membership                       
                                                   and publication rules                      
                                                   apply                                      

  PUT            `/api/v1/lessons/{id}`            Instructor or          `UpdateLessonDto`   `LessonDto`
                                                   Assistant                                  

  DELETE         `/api/v1/lessons/{id}`            Instructor or          ---                 `string`
                                                   Assistant                                  

  POST           `/api/v1/lessons/{id}/complete`   Student                ---                 `LessonDto`
  ----------------------------------------------------------------------------------------------------------

------------------------------------------------------------------------

## 6. Groups and enrollment

  -----------------------------------------------------------------------------------------------------------------------
  Method         Endpoint                                          Access         Request            Response
  -------------- ------------------------------------------------- -------------- ------------------ --------------------
  GET            `/api/v1/subjects/{subjectId}/groups`             Instructor or  ---                `GroupDto[]`
                                                                   Assistant                         

  POST           `/api/v1/subjects/{subjectId}/groups`             Instructor or  `CreateGroupDto`   `GroupDto`
                                                                   Assistant                         

  PUT            `/api/v1/groups/{id}`                             Instructor or  `UpdateGroupDto`   `GroupDto`
                                                                   Assistant                         

  DELETE         `/api/v1/groups/{id}`                             Instructor or  ---                `string`
                                                                   Assistant                         

  POST           `/api/v1/groups/{id}/regenerate-code`             Instructor or  ---                `GroupDto`
                                                                   Assistant                         

  POST           `/api/v1/groups/{id}/toggle-code`                 Instructor or  ---                `GroupDto`
                                                                   Assistant                         

  GET            `/api/v1/groups/{id}/students`                    Instructor or  ---                `GroupMemberDto[]`
                                                                   Assistant                         

  PUT            `/api/v1/groups/{id}/students/{studentId}/move`   Instructor or  `MoveStudentDto`   `GroupMemberDto`
                                                                   Assistant                         

  DELETE         `/api/v1/groups/{id}/students/{studentId}`        Instructor or  ---                `string`
                                                                   Assistant                         

  POST           `/api/v1/groups/join`                             Student        `JoinGroupDto`     `MyGroupDto`

  GET            `/api/v1/groups/mine`                             Student        ---                `MyGroupDto[]`
  -----------------------------------------------------------------------------------------------------------------------

`POST /api/v1/groups/join` is rate-limited by the JoinCode policy.

### Group request DTOs

**`CreateGroupDto` / `UpdateGroupDto`** - `name: string` --- required,
2--150 characters. - `scheduleText: string?` --- max 500 characters. -
`isOpen: bool` --- defaults to `true`.

**`JoinGroupDto`:** `code: string`, required and exactly 8 characters.

**`MoveStudentDto`:** `targetGroupId: Guid`, required.

### Group response DTOs

-   `GroupDto`: `id`, `subjectId`, `subjectTitle`, `name`,
    `scheduleText`, `joinCode`, `isCodeActive`, `isOpen`,
    `studentsCount`, `createdAt`.
-   `GroupMemberDto`: `groupId`, `groupName`, `studentId`, `name`,
    `email`, `phoneNumber`, `parentPhoneNumber`, `dateOfBirth`,
    `gender`, `joinedAt`.
-   `MyGroupDto`: `groupId`, `groupName`, `scheduleText`, `subjectId`,
    `subjectTitle`, `subjectGradeLevel`, `instructorName`, `joinedAt`.

------------------------------------------------------------------------

## 7. Student tracking

All student tracking endpoints require Instructor or Assistant access.

  --------------------------------------------------------------------------------------------------------------
  Method            Endpoint                                 Query/body                  Response
  ----------------- ---------------------------------------- --------------------------- -----------------------
  GET               `/api/v1/students`                       Optional query parameter    `StudentSummaryDto[]`
                                                             `search`                    

  GET               `/api/v1/students/{id}/progress`         ---                         `StudentProgressDto`

  POST              `/api/v1/students/{id}/reset-password`   `ResetStudentPasswordDto`   `string`
  --------------------------------------------------------------------------------------------------------------

`ResetStudentPasswordDto`: - `newPassword: string` --- required;
strong-password validation.

`StudentSummaryDto` includes identity/contact details,
`groups: string[]`, completed/total quiz counts, average score
percentage, last submission time, password-reset request time, and
creation time.

`StudentProgressDto` includes student identity/contact details,
available/completed/pending quiz counts, available/completed lesson
counts, average score percentage, last submission time, group summaries,
completed submissions, and pending quizzes.

Nested progress models: - `StudentGroupSummaryDto`: `groupId`,
`groupName`, `subjectTitle`, `joinedAt`. - `StudentSubmissionItemDto`:
`quizId`, `quizTitle`, `subjectTitle`, `score`, `totalScore`,
`percentage`, `feedback`, `submittedAt`. - `PendingQuizItemDto`:
`quizId`, `quizTitle`, `subjectTitle`, `totalScore`.

------------------------------------------------------------------------

## 8. Quizzes and assessments

  ------------------------------------------------------------------------------------------------------------------------------------
  Method         Endpoint                                 Access          Request                  Response
  -------------- ---------------------------------------- --------------- ------------------------ -----------------------------------
  GET            `/api/v1/subjects/{subjectId}/quizzes`   Authenticated   ---                      `QuizSummaryItemDto[]`

  POST           `/api/v1/subjects/{subjectId}/quizzes`   Instructor or   `CreateQuizDto`          `QuizDetailDto`
                                                          Assistant                                

  GET            `/api/v1/quizzes/{id}`                   Authenticated   ---                      `QuizDetailDto`

  DELETE         `/api/v1/quizzes/{id}`                   Instructor or   ---                      `string`
                                                          Assistant                                

  POST           `/api/v1/quizzes/{id}/submit-answers`    Student         `SubmitQuizAnswersDto`   `StudentQuizSubmissionSummaryDto`

  POST           `/api/v1/quizzes/{id}/start-attempt`      Student         ---                      `StartAttemptDto`

  POST           `/api/v1/quizzes/generate-from-pdf`      Instructor      multipart form           `QuizDto`
  ------------------------------------------------------------------------------------------------------------------------------------

Behavior notes: - Staff can see all quizzes for a subject; students see
published quizzes and their own submission information. - For student
access, answer keys are hidden before submission. - PDF generation
accepts PDF files only, maximum size 10 MB. The file extension must be
`.pdf` and content type `application/pdf`. - For PDF generation, a blank
title defaults to the PDF filename without extension; a question count
less than or equal to zero defaults to 5; difficulty defaults to
`Medium` when null.

### `CreateQuizDto`

-   `title: string` --- required, 2--250 characters.
-   `lessonId: Guid?`.
-   `type: AssessmentType` --- defaults to `Homework`.
-   `placement: AssessmentPlacement` --- defaults to `AfterLesson`.
-   `availableFrom: DateTime?`.
-   `dueAt: DateTime?`.
-   `durationMinutes: int?`.
-   `passingScorePercent: int` --- range 0--100; defaults to 50.
-   `isPublished: bool` --- defaults to `true`.
-   `questions: QuizQuestionDto[]` --- required.

`QuizQuestionDto`: - `id: string`. - `prompt: string` --- required,
2--1000 characters. - `options: string[]` --- required. -
`correctOptionIndex: int?` --- zero-based correct option index; hidden
from students before submission. - `points: decimal` --- defaults to 1.

### `SubmitQuizAnswersDto`

``` json
{
  "answers": {
    "question-id": 0
  }
}
```

`answers` is a required dictionary mapping question IDs to selected
option indexes.

### `StartAttemptDto`

-   `submissionId: Guid` --- the attempt row created for this start.
-   `quizId: Guid`.
-   `startedAt: DateTime` --- server time the attempt clock started.
-   `durationMinutes: int?` --- the quiz time limit in minutes.

A student starts an attempt with `POST /api/v1/quizzes/{id}/start-attempt`
before answering; the server rejects `submit-answers` after
`durationMinutes` have elapsed since `startedAt`. Pre-lesson quizzes may
be re-attempted until passed; other quizzes allow a single attempt.

### `generate-from-pdf` multipart fields

  -----------------------------------------------------------------------
  Field                   Type                    Description
  ----------------------- ----------------------- -----------------------
  `subjectId`             Guid                    Subject identifier.

  `lessonId`              Guid?                   Optional lesson
                                                  identifier.

  `title`                 string                  Quiz title; may be
                                                  blank to use the PDF
                                                  filename.

  `numberOfQuestions`     int                     Defaults to 5 when zero
                                                  or negative.

  `difficultyLevel`       string                  Difficulty such as
                                                  `Easy`, `Medium`, or
                                                  `Hard`.

  `pdfFile`               file                    Required PDF; max 10
                                                  MB.
  -----------------------------------------------------------------------

### Quiz response models

-   `QuizSummaryItemDto`: `id`, `subjectId`, `lessonId`, `lessonTitle`,
    `title`, `type`, `placement`, `availableFrom`, `dueAt`,
    `durationMinutes`, `passingScorePercent`, `isPublished`,
    `questionsCount`, `totalScore`, `submissionsCount`, `createdAt`,
    `mySubmission`, `myAttemptStartedAt`.
-   `QuizDetailDto`: all `QuizSummaryItemDto` fields plus
    `questions: QuizQuestionDto[]`.
-   `StudentQuizSubmissionSummaryDto`: `submissionId`, `score`,
    `totalScore`, `percentage`, `passed`, `feedback`, `submittedAt`,
    `startedAt`, `answers`.
-   `QuizDto`: `id`, `subjectId`, `lessonId`, `title`, `questionsData`,
    `totalScore`, `createdAt`.

------------------------------------------------------------------------

## 9. Media upload

### `POST /api/v1/media/upload-image`

**Access:** Instructor or Assistant, with `ManageContent` permission\
**Content type:** `multipart/form-data`\
**Form fields:** `file` (required image file), `folder` (optional
string)\
**Response:** `UploadedImageDto`

Controller constraints: - Maximum file size: 5 MB. - Allowed extensions:
`.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`. - Tenant subdomain is required
by the controller. - The uploaded file is stored in the backend's local
`storage` area and a public `/storage/...` URL is returned.

`UploadedImageDto` fields: `url`, `fileName`, `sizeBytes`,
`contentType`.

### `POST /api/v1/media/upload-pdf`

**Access:** Instructor or Assistant, with `ManageContent` permission\
**Content type:** `multipart/form-data`\
**Form fields:** `file` (required PDF file)\
**Response:** `UploadedImageDto` (same shape as the image upload)

Controller constraints: - Maximum file size: 10 MB. - Only `.pdf`
files with content type `application/pdf` are accepted, and the file
must start with the `%PDF` magic bytes. - Tenant subdomain is required
by the controller. - The uploaded file is stored under
`storage/{tenant}/documents` and a public `/storage/...` URL is
returned; teachers paste that URL into a lesson's `AttachmentUrl`.

------------------------------------------------------------------------

## 10. Payments

  --------------------------------------------------------------------------------------------------------------------------------------------------
  Method         Endpoint                                                 Access          Request                      Response
  -------------- -------------------------------------------------------- --------------- ---------------------------- -----------------------------
  POST           `/api/v1/payments/lessons/{lessonId}/initiate`           Student         `InitiateLessonPaymentDto`   `LessonPaymentSessionDto`

  POST           `/api/v1/payments/purchases/{purchaseId}/confirm-mock`   Student         ---                          `LessonPaymentSessionDto`

  GET            `/api/v1/payments/my-purchases`                          Student         ---                          `LessonPaymentSessionDto[]`

  POST           `/api/v1/payments/checkout`                              Authenticated   `CheckoutRequestDto`         `CheckoutResponseDto`

  POST           `/api/v1/payments/webhook`                               Public          `PaymentWebhookDto`          `bool`
  --------------------------------------------------------------------------------------------------------------------------------------------------

### `InitiateLessonPaymentDto`

-   `provider: string` --- required, max 50; documented providers are
    `Fawry`, `VodafoneCash`, and `PaymobCard`. Defaults to `Fawry`.
-   `walletPhone: string?` --- optional, max 20.

### `CheckoutRequestDto`

-   `subjectId: Guid`.
-   `paymentProvider: string` --- defaults to `Stripe`; DTO comment
    lists `Stripe`, `Fawry`, `Paymob`.
-   `successUrl: string`.
-   `cancelUrl: string`.

### `PaymentWebhookDto`

-   `provider: string`.
-   `eventType: string`.
-   `transactionReference: string`.
-   `amount: decimal`.
-   `status: string`.
-   `rawPayload: string`.

### Payment response DTOs

`LessonPaymentSessionDto`: `purchaseId`, `lessonId`, `lessonTitle`,
`amount`, `provider`, `referenceCode`, `status`, `expiresAt`,
`instructions`, `paidAt`, `isMockMode`.

`CheckoutResponseDto`: `checkoutUrl`, `sessionId`, `enrollmentId`.

The lesson-payment controller comments describe these lesson payment
sessions as mock-mode flows. The checkout/webhook endpoints are separate
actions and should not be assumed to share the same mock behavior.

------------------------------------------------------------------------

## 11. Tenant branding and landing pages

  --------------------------------------------------------------------------------------------------------------------------------
  Method         Endpoint                                  Access         Request/query               Response
  -------------- ----------------------------------------- -------------- --------------------------- ----------------------------
  GET            `/api/v1/tenants/check-subdomain`         Public         Optional query `name`       `SubdomainAvailabilityDto`

  GET            `/api/v1/tenants/current`                 Public         ---                         `TenantBrandingDto`

  PUT            `/api/v1/tenants/current`                 Instructor     `UpdateTenantBrandingDto`   `TenantBrandingDto`

  GET            `/api/v1/tenants/current/landing`         Public         ---                         `LandingPageDto`

  PUT            `/api/v1/tenants/current/landing`         Instructor     `LandingPageDto`            `LandingPageDto`

  POST           `/api/v1/tenants/current/landing/reset`   Instructor     ---                         `LandingPageDto`
  --------------------------------------------------------------------------------------------------------------------------------

The `current` endpoints operate on the tenant resolved from the request.

### `SubdomainAvailabilityDto`

-   `subdomain: string`
-   `available: bool`
-   `reason: string?`

### `UpdateTenantBrandingDto`

-   `name: string?` --- max 150 characters; if supplied, 2--150
    characters.
-   `logoUrl: string?` --- optional HTTP URL, max 500 characters.
-   `primaryColor: string?` --- optional `#RGB` or `#RRGGBB`.
-   `bio: string?` --- max 1000 characters.

DTO documentation states that null values leave a field unchanged, while
an empty string clears optional fields.

### `TenantBrandingDto`

`id`, `name`, `subdomain`, `logoUrl`, `primaryColor`, `bio`.

### `LandingPageDto`

-   `version: int` --- defaults to 1.
-   `theme: LandingThemeDto`.
-   `sections: LandingSectionDto[]`.

`LandingThemeDto` fields: - `primaryColor` (default `#0F766E`) -
`secondaryColor` (default `#0D9488`) - `backgroundColor` (default
`#FFFFFF`) - `textColor` (default `#0F172A`) - `fontFamily` (default
`Cairo`) - `borderRadius` (default `xl`) - `buttonStyle` (default
`solid`) - `heroImageUrl: string?`

`LandingSectionDto` fields: `id`, `type`, `enabled` (defaults to
`true`), `variant`, `content: JsonNode?`.

------------------------------------------------------------------------

## 12. Status codes and validation notes

The exact status code for service-backed endpoints is determined by the
returned service result unless the controller explicitly maps it.
Explicit mappings visible in the controllers include:

-   Teacher registration: `200` on success, `400` on failure.
-   Student registration: `200` on success, `400` on failure.
-   Login: `200` on success, `401` on failure.
-   PDF quiz generation: `200` on success, `400` on failure;
    invalid/missing PDF and oversized/unsupported PDF are rejected with
    `400`.
-   Quiz submit action: `200` on success, `400` on failure.
-   Checkout and webhook: `200` on success, `400` on failure.
-   Tenant current branding and landing GET: `200` on success, `404`
    when not found.

DTO validation attributes (such as `[Required]`, `[StringLength]`,
`[Range]`, `[EmailAddress]`, `[Url]`, and custom validators) define
additional request validation. The exact validation error response shape
is not specified here.

## 13. Notes and implementation boundaries

1.  Route parameters shown as `{id}` or `{subjectId}` are GUIDs in the
    controller route constraints.
2.  Do not send `ContentUrl` expecting it in `SubjectDetailDto`; the
    detail DTO intentionally contains lesson summaries without that
    field.
3.  Student quiz responses hide correct-answer information before
    submission, as described in the DTO/controller comments.
4.  File upload endpoints use multipart form data, not JSON.
5.  Payment provider names differ between the lesson payment
    DTO/controller comments and the checkout DTO comment. Use the values
    accepted by the specific endpoint/service implementation.
6.  This document covers the controllers and DTO definitions inspected
    for this project. It does not replace runtime verification or an
    OpenAPI/Scalar specification.
