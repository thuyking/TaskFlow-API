using TaskFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace TaskFlow.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);

            entity.Property(user => user.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(user => user.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.HasIndex(user => user.Email)
                .IsUnique();

            entity.Property(user => user.PasswordHash)
                .IsRequired();

            entity.Property(user => user.Role)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("User");

            entity.Property(user => user.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(project => project.Id);

            entity.Property(project => project.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(project => project.Description)
                .HasMaxLength(1000);

            entity.Property(project => project.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(project => project.Owner)
                .WithMany(user => user.OwnedProjects)
                .HasForeignKey(project => project.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProjectMember>(entity =>
        {
            entity.HasKey(projectMember => projectMember.Id);

            entity.HasIndex(projectMember => new
            {
                projectMember.ProjectId,
                projectMember.UserId
            })
                .IsUnique();

            entity.Property(projectMember => projectMember.JoinedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(projectMember => projectMember.Project)
                .WithMany(project => project.ProjectMembers)
                .HasForeignKey(projectMember => projectMember.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(projectMember => projectMember.User)
                .WithMany(user => user.ProjectMembers)
                .HasForeignKey(projectMember => projectMember.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(taskItem => taskItem.Id);

            entity.Property(taskItem => taskItem.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(taskItem => taskItem.Description)
                .HasMaxLength(1000);

            entity.Property(taskItem => taskItem.Status)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("Todo");

            entity.Property(taskItem => taskItem.Priority)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("Medium");

            entity.Property(taskItem => taskItem.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(taskItem => taskItem.Project)
                .WithMany(project => project.Tasks)
                .HasForeignKey(taskItem => taskItem.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(taskItem => taskItem.AssignedUser)
                .WithMany(user => user.AssignedTasks)
                .HasForeignKey(taskItem => taskItem.AssignedUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
