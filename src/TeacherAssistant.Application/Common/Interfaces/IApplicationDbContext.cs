using TeacherAssistant.Domain.Common;
using TeacherAssistant.Domain.Entities;

namespace TeacherAssistant.Application.Common.Interfaces;

/// <summary>
/// The persistence abstraction used by application services. It exposes
/// queryable sets only (no EF Core types), so the Application layer does
/// not depend on Entity Framework Core. Writes go through
/// <see cref="Add{TEntity}"/> / <see cref="Remove{TEntity}"/>.
/// </summary>
public interface IApplicationDbContext
{
    IQueryable<Tenant> Tenants { get; }
    IQueryable<User> Users { get; }
    IQueryable<Subject> Subjects { get; }
    IQueryable<Lesson> Lessons { get; }
    IQueryable<LessonProgress> LessonProgresses { get; }
    IQueryable<Group> Groups { get; }
    IQueryable<GroupMembership> GroupMemberships { get; }
    IQueryable<Enrollment> Enrollments { get; }
    IQueryable<PaymentTransaction> PaymentTransactions { get; }
    IQueryable<LessonPurchase> LessonPurchases { get; }
    IQueryable<Quiz> Quizzes { get; }
    IQueryable<Submission> Submissions { get; }
    IQueryable<RefreshToken> RefreshTokens { get; }

    /// <summary>Stages an entity for insert on the next <see cref="SaveChangesAsync"/>.</summary>
    void Add<TEntity>(TEntity entity) where TEntity : class;

    /// <summary>Stages an entity for deletion on the next <see cref="SaveChangesAsync"/>.</summary>
    void Remove<TEntity>(TEntity entity) where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The ONLY sanctioned cross-tenant escape hatch. Bypasses the global tenant
    /// query filter. For platform-admin reads and seeding only; each call site
    /// must carry a comment justifying why cross-tenant access is needed there.
    /// Do not use it to work around the tenant filter in ordinary request code.
    /// </summary>
    IQueryable<TEntity> CrossTenant<TEntity>() where TEntity : class, ITenantEntity;
}
