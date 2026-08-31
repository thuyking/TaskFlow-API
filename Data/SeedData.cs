using Microsoft.EntityFrameworkCore;
using TaskFlow.Models;

namespace TaskFlow.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await context.Database.MigrateAsync();

        if (await context.Users.AnyAsync())
        {
            return;
        }

        var admin = new User
        {
            FullName = "TaskFlow Admin",
            Email = "admin@taskflow.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            Role = "Admin"
        };

        var member = new User
        {
            FullName = "Demo Member",
            Email = "member@taskflow.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Member123!"),
            Role = "User"
        };

        var outsider = new User
        {
            FullName = "Outside User",
            Email = "outsider@taskflow.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("User123!"),
            Role = "User"
        };

        context.Users.AddRange(admin, member, outsider);
        await context.SaveChangesAsync();

        var apiProject = new Project
        {
            Name = "TaskFlow API",
            Description = "Backend API for project and task management.",
            OwnerId = admin.Id
        };

        var portfolioProject = new Project
        {
            Name = "Portfolio Polish",
            Description = "Final cleanup tasks for the portfolio version.",
            OwnerId = admin.Id
        };

        context.Projects.AddRange(apiProject, portfolioProject);
        await context.SaveChangesAsync();

        context.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = apiProject.Id,
            UserId = member.Id
        });

        context.TaskItems.AddRange(
            new TaskItem
            {
                Title = "Implement JWT authentication",
                Description = "Register, login, and protect private endpoints.",
                Status = "Done",
                Priority = "High",
                ProjectId = apiProject.Id,
                AssignedUserId = admin.Id,
                DueDate = DateTime.UtcNow.AddDays(-2)
            },
            new TaskItem
            {
                Title = "Add dynamic task query",
                Description = "Support filtering, sorting, and pagination.",
                Status = "InProgress",
                Priority = "High",
                ProjectId = apiProject.Id,
                AssignedUserId = member.Id,
                DueDate = DateTime.UtcNow.AddDays(3)
            },
            new TaskItem
            {
                Title = "Write README",
                Description = "Document setup, endpoints, and architecture notes.",
                Status = "Todo",
                Priority = "Medium",
                ProjectId = portfolioProject.Id,
                AssignedUserId = admin.Id,
                DueDate = DateTime.UtcNow.AddDays(1)
            },
            new TaskItem
            {
                Title = "Review authorization rules",
                Description = "Make sure users cannot access projects they do not belong to.",
                Status = "Todo",
                Priority = "High",
                ProjectId = portfolioProject.Id,
                DueDate = DateTime.UtcNow.AddDays(-1)
            });

        await context.SaveChangesAsync();
    }
}
