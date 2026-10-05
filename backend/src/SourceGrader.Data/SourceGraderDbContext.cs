using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Configurations;

namespace SourceGrader.Data;

public class SourceGraderDbContext(DbContextOptions<SourceGraderDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<StudentCourse> StudentCourses => Set<StudentCourse>();
    public DbSet<Rubric> Rubrics => Set<Rubric>();
    public DbSet<RubricCriteria> RubricCriterias => Set<RubricCriteria>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<SubmissionFeedback> SubmissionFeedbacks => Set<SubmissionFeedback>();
    public DbSet<GradedAssignment> GradedAssignments => Set<GradedAssignment>();
    public DbSet<GradedCriteria> GradedCriterias => Set<GradedCriteria>();
    public DbSet<GradedAssignmentCriteria> GradedAssignmentCriterias => Set<GradedAssignmentCriteria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new CourseConfiguration());
        modelBuilder.ApplyConfiguration(new StudentCourseConfiguration());
        modelBuilder.ApplyConfiguration(new RubricCriteriaConfiguration());
        modelBuilder.ApplyConfiguration(new AssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new SubmissionConfiguration());
        modelBuilder.ApplyConfiguration(new SubmissionFeedbackConfiguration());
        modelBuilder.ApplyConfiguration(new GradedAssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new GradedCriteriaConfiguration());
        modelBuilder.ApplyConfiguration(new GradedAssignmentCriteriaConfiguration());
    }
}
