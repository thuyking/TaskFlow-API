using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using TaskFlow.Dtos;
using TaskFlow.Models;

namespace TaskFlow.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardResponseDto>> GetDashboard()
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var totalProjects = await _context.Projects
            .Where(project => project.OwnerId == currentUserId.Value ||
                project.ProjectMembers.Any(projectMember => projectMember.UserId == currentUserId.Value))
            .CountAsync();

        IQueryable<TaskItem> tasksQuery = _context.TaskItems
            .Where(task => task.Project.OwnerId == currentUserId.Value ||
                task.Project.ProjectMembers.Any(projectMember => projectMember.UserId == currentUserId.Value));

        var now = DateTime.UtcNow;

        var response = new DashboardResponseDto
        {
            TotalProjects = totalProjects,
            TotalTasks = await tasksQuery.CountAsync(),
            TodoTasks = await tasksQuery.CountAsync(task => task.Status == "Todo"),
            InProgressTasks = await tasksQuery.CountAsync(task => task.Status == "InProgress"),
            DoneTasks = await tasksQuery.CountAsync(task => task.Status == "Done"),
            OverdueTasks = await tasksQuery.CountAsync(task => task.DueDate < now && task.Status != "Done"),
            HighPriorityTasks = await tasksQuery.CountAsync(task => task.Priority == "High")
        };

        return Ok(response);
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
