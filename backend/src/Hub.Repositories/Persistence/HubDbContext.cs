using Hub.Models.Identity;
using Hub.Models.Coverages;
using Hub.Models.Students;
using Microsoft.EntityFrameworkCore;

namespace Hub.Repositories.Persistence;

public sealed class HubDbContext(DbContextOptions<HubDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> Accounts => Set<UserAccount>();
    public DbSet<UserSession> Sessions => Set<UserSession>();
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();
    public DbSet<Coverage> Coverages => Set<Coverage>();
    public DbSet<CoverageChange> CoverageChanges => Set<CoverageChange>();
    public DbSet<StudentRecord> Students => Set<StudentRecord>();
    public DbSet<StudentSyncRun> StudentSyncRuns => Set<StudentSyncRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var account = modelBuilder.Entity<UserAccount>();
        account.ToTable("APP_USER", table =>
        {
            table.HasCheckConstraint("CK_APP_USER_Role", "[Role] IN (1, 2)");
            table.HasCheckConstraint("CK_APP_USER_Status", "[Status] IN (1, 2, 3, 4)");
        });
        account.HasKey(x => x.Id);
        account.Property(x => x.Email).HasMaxLength(320).UseCollation("Latin1_General_100_CI_AS_SC").IsRequired();
        account.Property(x => x.PasswordHash).HasMaxLength(512);
        account.Property(x => x.CanEditAcrossPortfolios).HasDefaultValue(false);
        account.HasIndex(x => x.Email).IsUnique().HasFilter("[Status] <> 2").HasDatabaseName("UX_APP_USER_Email_Enabled");

        var coverage = modelBuilder.Entity<Coverage>();
        coverage.ToTable("COVERAGE", table =>
        {
            table.HasCheckConstraint("CK_COVERAGE_Dates", "[StartDate] <= [EndDate]");
            table.HasCheckConstraint("CK_COVERAGE_Participants", "[CoveredAccountId] <> [DelegateAccountId]");
            table.HasCheckConstraint("CK_COVERAGE_Revocation", "([RevokedAtUtc] IS NULL AND [RevokedByAccountId] IS NULL) OR ([RevokedAtUtc] IS NOT NULL AND [RevokedByAccountId] IS NOT NULL)");
        });
        coverage.HasKey(x => x.Id);
        coverage.Property(x => x.RowVersion).IsRowVersion();
        coverage.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.CoveredAccountId).OnDelete(DeleteBehavior.Restrict);
        coverage.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.DelegateAccountId).OnDelete(DeleteBehavior.Restrict);
        coverage.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.CreatedByAccountId).OnDelete(DeleteBehavior.Restrict);
        coverage.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.RevokedByAccountId).OnDelete(DeleteBehavior.Restrict);
        coverage.HasIndex(x => new { x.DelegateAccountId, x.CoveredAccountId, x.StartDate, x.EndDate })
            .HasDatabaseName("IX_COVERAGE_Delegate_Portfolio_Dates");
        coverage.HasIndex(x => new { x.CreatedAtUtc, x.Id }).HasDatabaseName("IX_COVERAGE_CreatedAt_Id");

        var coverageChange = modelBuilder.Entity<CoverageChange>();
        coverageChange.ToTable("COVERAGE_CHANGE");
        coverageChange.HasKey(x => x.Id);
        coverageChange.HasOne<Coverage>().WithMany().HasForeignKey(x => x.CoverageId).OnDelete(DeleteBehavior.Restrict);
        coverageChange.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.ActorAccountId).OnDelete(DeleteBehavior.Restrict);
        coverageChange.HasOne<SecurityEvent>().WithMany().HasForeignKey(x => x.SecurityEventId).OnDelete(DeleteBehavior.Restrict);
        coverageChange.HasIndex(x => new { x.CoverageId, x.OccurredAtUtc }).HasDatabaseName("IX_COVERAGE_CHANGE_Coverage_OccurredAt");
        var securityEvent = modelBuilder.Entity<SecurityEvent>();
        securityEvent.ToTable("SECURITY_EVENT");
        securityEvent.HasKey(x => x.Id);
        securityEvent.Property(x => x.TargetType).HasMaxLength(80);
        securityEvent.Property(x => x.TargetId).HasMaxLength(450);
        securityEvent.Property(x => x.Reason).HasMaxLength(512);
        securityEvent.HasIndex(x => x.OccurredAtUtc).HasDatabaseName("IX_SECURITY_EVENT_OccurredAtUtc");
        securityEvent.HasIndex(x => new { x.TargetType, x.TargetId }).HasDatabaseName("IX_SECURITY_EVENT_Target");
        securityEvent.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.ActorAccountId).OnDelete(DeleteBehavior.Restrict);
        securityEvent.HasOne<Coverage>().WithMany().HasForeignKey(x => x.CoverageId).OnDelete(DeleteBehavior.Restrict);

        var session = modelBuilder.Entity<UserSession>();
        session.ToTable("USER_SESSION");
        session.HasKey(x => x.Id);
        session.HasIndex(x => x.UserId);
        session.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        var student = modelBuilder.Entity<StudentRecord>();
        student.ToTable("STUDENT");
        student.HasKey(x => x.Id);
        student.Property(x => x.HubspotDealId).HasMaxLength(450).UseCollation("Latin1_General_100_BIN2").IsRequired();
        student.Property(x => x.HubspotContactId).HasMaxLength(450).UseCollation("Latin1_General_100_BIN2").IsRequired();
        student.HasIndex(x => x.HubspotDealId).IsUnique().HasDatabaseName("UX_STUDENT_HubspotDealId");

        var run = modelBuilder.Entity<StudentSyncRun>();
        run.ToTable("STUDENT_SYNC_RUN");
        run.HasKey(x => x.Id);
        run.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
    }
}
