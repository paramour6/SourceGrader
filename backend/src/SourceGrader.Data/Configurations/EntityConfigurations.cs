using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SourceGrader.Core.Entities;

namespace SourceGrader.Data.Configurations;

// Relationships are configured on the dependent (FK) side only.

/// <summary>
/// Fluent API configuration for the User entity.
/// </summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>
    /// Configures column lengths, the role conversion, and unique username and email indexes.
    /// </summary>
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

/// <summary>
/// Fluent API configuration for the Course entity.
/// </summary>
public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    /// <summary>
    /// Configures column lengths, the unique course code, and the instructor relationship.
    /// </summary>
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

/// <summary>
/// Fluent API configuration for the StudentCourse entity.
/// </summary>
public class StudentCourseConfiguration : IEntityTypeConfiguration<StudentCourse>
{
    /// <summary>
    /// Configures a unique enrollment per student and course, and the cascading relationships.
    /// </summary>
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

/// <summary>
/// Fluent API configuration for the RubricCriteria entity.
/// </summary>
public class RubricCriteriaConfiguration : IEntityTypeConfiguration<RubricCriteria>
{
    /// <summary>
    /// Configures the name length and the cascading rubric relationship.
    /// </summary>
    public void Configure(EntityTypeBuilder<RubricCriteria> b)
    {
        b.Property(x => x.Name).HasMaxLength(200);

        b.HasOne(x => x.Rubric)
            .WithMany(r => r.Criteria)
            .HasForeignKey(x => x.RubricId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Fluent API configuration for the Assignment entity.
/// </summary>
public class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    /// <summary>
    /// Configures the name length and the course and optional rubric relationships.
    /// </summary>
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

/// <summary>
/// Fluent API configuration for the Submission entity.
/// </summary>
public class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    /// <summary>
    /// Configures a unique submission per student and assignment, and the restricted relationships.
    /// </summary>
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

/// <summary>
/// Fluent API configuration for the SubmissionFile entity.
/// </summary>
public class SubmissionFileConfiguration : IEntityTypeConfiguration<SubmissionFile>
{
    /// <summary>
    /// Configures column lengths, a unique path per submission, and the cascading submission relationship.
    /// </summary>
    public void Configure(EntityTypeBuilder<SubmissionFile> b)
    {
        b.Property(x => x.Path).HasMaxLength(500);
        b.Property(x => x.BlobName).HasMaxLength(800);
        b.HasIndex(x => new { x.SubmissionId, x.Path }).IsUnique();

        b.HasOne(x => x.Submission)
            .WithMany(s => s.Files)
            .HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Fluent API configuration for the SubmissionFeedback entity.
/// </summary>
public class SubmissionFeedbackConfiguration : IEntityTypeConfiguration<SubmissionFeedback>
{
    /// <summary>
    /// Configures the cascading submission and one-to-one feedback relationships.
    /// </summary>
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

/// <summary>
/// Fluent API configuration for the GradedAssignment entity.
/// </summary>
public class GradedAssignmentConfiguration : IEntityTypeConfiguration<GradedAssignment>
{
    /// <summary>
    /// Configures the one-to-one relationship with the graded submission.
    /// </summary>
    public void Configure(EntityTypeBuilder<GradedAssignment> b)
    {
        b.HasOne(x => x.Submission)
            .WithOne(s => s.GradedAssignment)
            .HasForeignKey<GradedAssignment>(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Fluent API configuration for the GradedCriteria entity.
/// </summary>
public class GradedCriteriaConfiguration : IEntityTypeConfiguration<GradedCriteria>
{
    /// <summary>
    /// Configures the restricted relationship with the rubric criteria.
    /// </summary>
    public void Configure(EntityTypeBuilder<GradedCriteria> b)
    {
        b.HasOne(x => x.RubricCriteria)
            .WithMany()
            .HasForeignKey(x => x.RubricCriteriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Fluent API configuration for the GradedAssignmentCriteria entity.
/// </summary>
public class GradedAssignmentCriteriaConfiguration : IEntityTypeConfiguration<GradedAssignmentCriteria>
{
    /// <summary>
    /// Configures the unique link and the cascading graded criteria and graded assignment relationships.
    /// </summary>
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

/// <summary>
/// Fluent API configuration for the Message entity.
/// </summary>
public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    /// <summary>
    /// Configures the text length, lookup indexes, and the restricted sender and recipient relationships.
    /// </summary>
    public void Configure(EntityTypeBuilder<Message> b)
    {
        b.Property(x => x.Text).HasMaxLength(2500);
        b.HasIndex(x => new { x.SenderId, x.RecipientId, x.Id });
        b.HasIndex(x => new { x.RecipientId, x.SenderId, x.IsRead });

        b.HasOne(x => x.Sender)
            .WithMany()
            .HasForeignKey(x => x.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Recipient)
            .WithMany()
            .HasForeignKey(x => x.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
