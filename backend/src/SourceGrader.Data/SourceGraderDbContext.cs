using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Configurations;

namespace SourceGrader.Data;

/// <summary>
/// The EF Core database context for SourceGrader.
/// </summary>
public class SourceGraderDbContext(DbContextOptions<SourceGraderDbContext> options) : DbContext(options)
{
    /// <summary>
    /// The users table.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// The courses table.
    /// </summary>
    public DbSet<Course> Courses => Set<Course>();

    /// <summary>
    /// The student course enrollments table.
    /// </summary>
    public DbSet<StudentCourse> StudentCourses => Set<StudentCourse>();

    /// <summary>
    /// The rubrics table.
    /// </summary>
    public DbSet<Rubric> Rubrics => Set<Rubric>();

    /// <summary>
    /// The rubric criteria table.
    /// </summary>
    public DbSet<RubricCriteria> RubricCriterias => Set<RubricCriteria>();

    /// <summary>
    /// The assignments table.
    /// </summary>
    public DbSet<Assignment> Assignments => Set<Assignment>();

    /// <summary>
    /// The submissions table.
    /// </summary>
    public DbSet<Submission> Submissions => Set<Submission>();

    /// <summary>
    /// The uploaded submission files table.
    /// </summary>
    public DbSet<SubmissionFile> SubmissionFiles => Set<SubmissionFile>();

    /// <summary>
    /// The feedback table.
    /// </summary>
    public DbSet<Feedback> Feedbacks => Set<Feedback>();

    /// <summary>
    /// The submission feedback links table.
    /// </summary>
    public DbSet<SubmissionFeedback> SubmissionFeedbacks => Set<SubmissionFeedback>();

    /// <summary>
    /// The graded assignments table.
    /// </summary>
    public DbSet<GradedAssignment> GradedAssignments => Set<GradedAssignment>();

    /// <summary>
    /// The graded criteria table.
    /// </summary>
    public DbSet<GradedCriteria> GradedCriterias => Set<GradedCriteria>();

    /// <summary>
    /// The graded assignment criteria links table.
    /// </summary>
    public DbSet<GradedAssignmentCriteria> GradedAssignmentCriterias => Set<GradedAssignmentCriteria>();

    /// <summary>
    /// The messages table.
    /// </summary>
    public DbSet<Message> Messages => Set<Message>();

    /// <summary>
    /// Applies the entity configurations to the model.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new CourseConfiguration());
        modelBuilder.ApplyConfiguration(new StudentCourseConfiguration());
        modelBuilder.ApplyConfiguration(new RubricCriteriaConfiguration());
        modelBuilder.ApplyConfiguration(new AssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new SubmissionConfiguration());
        modelBuilder.ApplyConfiguration(new MessageConfiguration());
        modelBuilder.ApplyConfiguration(new SubmissionFileConfiguration());
        modelBuilder.ApplyConfiguration(new SubmissionFeedbackConfiguration());
        modelBuilder.ApplyConfiguration(new GradedAssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new GradedCriteriaConfiguration());
        modelBuilder.ApplyConfiguration(new GradedAssignmentCriteriaConfiguration());
    }
}
