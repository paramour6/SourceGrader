using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SourceGrader.Core.Entities;

namespace SourceGrader.Data.Configurations;

// Relationships are configured on the dependent (FK) side only.

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.Property(x => x.FirstName).HasMaxLength(100);
        b.Property(x => x.LastName).HasMaxLength(100);
        b.Property(x => x.Username).HasMaxLength(100);
        b.Property(x => x.EmailAddress).HasMaxLength(256);
        b.Property(x => x.PasswordHash).HasMaxLength(512);
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Department).HasMaxLength(200);
        b.Property(x => x.Major).HasMaxLength(200);
        b.HasIndex(x => x.Username).IsUnique();
        b.HasIndex(x => x.EmailAddress).IsUnique();
    }
}

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> b)
    {
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Code).HasMaxLength(50);
        b.Property(x => x.Department).HasMaxLength(200);
        b.HasIndex(x => x.Code).IsUnique();

        b.HasOne(x => x.Instructor)
            .WithMany(i => i.TaughtCourses)
            .HasForeignKey(x => x.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StudentCourseConfiguration : IEntityTypeConfiguration<StudentCourse>
{
    public void Configure(EntityTypeBuilder<StudentCourse> b)
    {
        b.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();

        b.HasOne(x => x.Student)
            .WithMany(s => s.StudentCourses)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Course)
            .WithMany(c => c.StudentCourses)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RubricCriteriaConfiguration : IEntityTypeConfiguration<RubricCriteria>
{
    public void Configure(EntityTypeBuilder<RubricCriteria> b)
    {
        b.Property(x => x.Name).HasMaxLength(200);

        b.HasOne(x => x.Rubric)
            .WithMany(r => r.Criteria)
            .HasForeignKey(x => x.RubricId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> b)
    {
        b.Property(x => x.Name).HasMaxLength(200);

        b.HasOne(x => x.Course)
            .WithMany(c => c.Assignments)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        // Optional one-to-one: unique FK on Assignment.
        b.HasOne(x => x.Rubric)
            .WithOne(r => r.Assignment)
            .HasForeignKey<Assignment>(x => x.RubricId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> b)
    {
        // One submission per student per assignment; resubmitting overwrites it.
        b.HasIndex(x => new { x.StudentId, x.AssignmentId }).IsUnique();

        b.HasOne(x => x.Student)
            .WithMany(s => s.Submissions)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Assignment)
            .WithMany(a => a.Submissions)
            .HasForeignKey(x => x.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SubmissionFeedbackConfiguration : IEntityTypeConfiguration<SubmissionFeedback>
{
    public void Configure(EntityTypeBuilder<SubmissionFeedback> b)
    {
        b.HasOne(x => x.Submission)
            .WithMany(s => s.SubmissionFeedbacks)
            .HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Each Feedback belongs to exactly one submission.
        b.HasOne(x => x.Feedback)
            .WithOne(f => f.SubmissionFeedback)
            .HasForeignKey<SubmissionFeedback>(x => x.FeedbackId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class GradedAssignmentConfiguration : IEntityTypeConfiguration<GradedAssignment>
{
    public void Configure(EntityTypeBuilder<GradedAssignment> b)
    {
        b.HasOne(x => x.Submission)
            .WithOne(s => s.GradedAssignment)
            .HasForeignKey<GradedAssignment>(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class GradedCriteriaConfiguration : IEntityTypeConfiguration<GradedCriteria>
{
    public void Configure(EntityTypeBuilder<GradedCriteria> b)
    {
        b.HasOne(x => x.RubricCriteria)
            .WithMany()
            .HasForeignKey(x => x.RubricCriteriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class GradedAssignmentCriteriaConfiguration : IEntityTypeConfiguration<GradedAssignmentCriteria>
{
    public void Configure(EntityTypeBuilder<GradedAssignmentCriteria> b)
    {
        b.HasIndex(x => new { x.GradedCriteriaId, x.GradedAssignmentId }).IsUnique();

        // A graded criteria belongs to exactly one graded assignment.
        b.HasOne(x => x.GradedCriteria)
            .WithOne(c => c.GradedAssignmentCriteria)
            .HasForeignKey<GradedAssignmentCriteria>(x => x.GradedCriteriaId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.GradedAssignment)
            .WithMany(g => g.GradedAssignmentCriterias)
            .HasForeignKey(x => x.GradedAssignmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
