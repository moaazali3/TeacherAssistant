using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TeacherAssistant.Application.Common.Interfaces;
using TeacherAssistant.Domain.Common;
using TeacherAssistant.Domain.Entities;

namespace TeacherAssistant.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ITenantService _tenantService;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantService tenantService)
        : base(options)
    {
        _tenantService = tenantService;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<LessonPurchase> LessonPurchases => Set<LessonPurchase>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <inheritdoc />
    /// <remarks>
    /// Hides <see cref="DbContext.Add{TEntity}(TEntity)"/> (which returns an
    /// <c>EntityEntry</c>) with a void signature matching
    /// <see cref="IApplicationDbContext.Add{TEntity}(TEntity)"/>.
    /// </remarks>
    public new void Add<TEntity>(TEntity entity) where TEntity : class
        => Set<TEntity>().Add(entity);

    /// <inheritdoc />
    /// <remarks>
    /// Hides <see cref="DbContext.Remove{TEntity}(TEntity)"/> for the same
    /// reason as <see cref="Add{TEntity}(TEntity)"/>.
    /// </remarks>
    public new void Remove<TEntity>(TEntity entity) where TEntity : class
        => Set<TEntity>().Remove(entity);

    private Guid? CurrentTenantId => _tenantService.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply configurations from assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        ApplyTenantIsolation(modelBuilder);
    }

    public override int SaveChanges()
    {
        ApplyTenantIdToAddedEntities();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyTenantIdToAddedEntities();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Adds a global query filter and an index for every tenant-owned entity.
    /// Deny by default: when no tenant is resolved (platform-level requests),
    /// the filter matches NOTHING, so platform admins cannot accidentally read
    /// across tenants. Platform-admin cross-tenant reads must go through the
    /// explicit <see cref="CrossTenant{TEntity}"/> escape hatch instead.
    /// </summary>
    private void ApplyTenantIsolation(ModelBuilder modelBuilder)
    {
        var method = typeof(ApplicationDbContext)
            .GetMethod(nameof(ConfigureTenantEntity), BindingFlags.Instance | BindingFlags.NonPublic)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.IsOwned() || !typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
                continue;

            method.MakeGenericMethod(entityType.ClrType).Invoke(this, new object[] { modelBuilder });
        }
    }

    private void ConfigureTenantEntity<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantEntity
    {
        modelBuilder.Entity<TEntity>()
            .HasIndex(e => e.TenantId);

        modelBuilder.Entity<TEntity>()
            .HasQueryFilter(e => CurrentTenantId != null && e.TenantId == CurrentTenantId);
    }

    /// <summary>
    /// The ONLY sanctioned cross-tenant escape hatch. Bypasses the global tenant
    /// query filter. For platform-admin reads and seeding only; each call site
    /// must carry a comment justifying why cross-tenant access is needed there.
    /// Do not use it to work around the tenant filter in ordinary request code.
    /// </summary>
    public IQueryable<TEntity> CrossTenant<TEntity>()
        where TEntity : class, ITenantEntity
        => Set<TEntity>().IgnoreQueryFilters();

    /// <summary>
    /// Stamps the current tenant on newly added tenant-owned entities and blocks
    /// accidental cross-tenant inserts.
    /// </summary>
    private void ApplyTenantIdToAddedEntities()
    {
        var currentTenantId = _tenantService.TenantId;
        if (currentTenantId is null) return;

        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State != EntityState.Added) continue;

            if (entry.Entity.TenantId is null)
            {
                entry.Entity.TenantId = currentTenantId;
            }
            else if (entry.Entity.TenantId != currentTenantId)
            {
                throw new InvalidOperationException("Cannot persist an entity that belongs to another tenant.");
            }
        }
    }
}
