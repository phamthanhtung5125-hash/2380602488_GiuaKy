using Abp.Zero.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TOEIC.Authorization.Roles;
using TOEIC.Authorization.Users;
using TOEIC.Exams;
using TOEIC.MultiTenancy;

namespace TOEIC.EntityFrameworkCore;

public class TOEICDbContext : AbpZeroDbContext<Tenant, Role, User, TOEICDbContext>
{
    public DbSet<Exam> Exams { get; set; }
    public DbSet<ExamPart> ExamParts { get; set; }
    public DbSet<PassageGroup> PassageGroups { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<QuestionOption> QuestionOptions { get; set; }
    public DbSet<PublishedExamVersion> PublishedExamVersions { get; set; }
    public DbSet<PublishedQuestionOrder> PublishedQuestionOrders { get; set; }
    public DbSet<ExamAttempt> ExamAttempts { get; set; }
    public DbSet<AttemptAnswer> AttemptAnswers { get; set; }

    public TOEICDbContext(DbContextOptions<TOEICDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Exam>(b =>
        {
            b.ToTable("TOEICExams");
            b.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<ExamPart>(b =>
        {
            b.ToTable("TOEICExamParts");
            b.HasOne(x => x.Exam)
                .WithMany(x => x.Parts)
                .HasForeignKey(x => x.ExamId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ExamId, x.PartNumber }).IsUnique();
        });

        modelBuilder.Entity<PassageGroup>(b =>
        {
            b.ToTable("TOEICPassageGroups");
            b.HasOne(x => x.ExamPart)
                .WithMany(x => x.PassageGroups)
                .HasForeignKey(x => x.ExamPartId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ExamPartId, x.GroupOrder });
        });

        modelBuilder.Entity<Question>(b =>
        {
            b.ToTable("TOEICQuestions");
            b.HasOne(x => x.Exam)
                .WithMany()
                .HasForeignKey(x => x.ExamId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.ExamPart)
                .WithMany(x => x.Questions)
                .HasForeignKey(x => x.ExamPartId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.PassageGroup)
                .WithMany(x => x.Questions)
                .HasForeignKey(x => x.PassageGroupId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.ExamId, x.QuestionNumber }).IsUnique();
        });

        modelBuilder.Entity<QuestionOption>(b =>
        {
            b.ToTable("TOEICQuestionOptions");
            b.HasOne(x => x.Question)
                .WithMany(x => x.Options)
                .HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.QuestionId, x.OptionKey }).IsUnique();
        });

        modelBuilder.Entity<PublishedExamVersion>(b =>
        {
            b.ToTable("TOEICPublishedExamVersions");
            b.HasOne(x => x.Exam)
                .WithMany(x => x.PublishedVersions)
                .HasForeignKey(x => x.ExamId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ExamId, x.IsActive });
        });

        modelBuilder.Entity<PublishedQuestionOrder>(b =>
        {
            b.ToTable("TOEICPublishedQuestionOrders");
            b.HasOne(x => x.PublishedExamVersion)
                .WithMany(x => x.QuestionOrders)
                .HasForeignKey(x => x.PublishedExamVersionId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Question)
                .WithMany()
                .HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.PublishedExamVersionId, x.DisplayOrder }).IsUnique();
        });

        modelBuilder.Entity<ExamAttempt>(b =>
        {
            b.ToTable("TOEICExamAttempts");
            b.HasOne(x => x.Exam)
                .WithMany(x => x.Attempts)
                .HasForeignKey(x => x.ExamId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.PublishedExamVersion)
                .WithMany()
                .HasForeignKey(x => x.PublishedExamVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.ExamId, x.Status });
            b.HasIndex(x => new { x.UserId, x.ExamId });
        });

        modelBuilder.Entity<AttemptAnswer>(b =>
        {
            b.ToTable("TOEICAttemptAnswers");
            b.HasOne(x => x.ExamAttempt)
                .WithMany(x => x.Answers)
                .HasForeignKey(x => x.ExamAttemptId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Question)
                .WithMany()
                .HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.SelectedOption)
                .WithMany()
                .HasForeignKey(x => x.SelectedOptionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.ExamAttemptId, x.QuestionId }).IsUnique();
            b.HasIndex(x => new { x.QuestionId, x.IsCorrect });
        });
    }
}
