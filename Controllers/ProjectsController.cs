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
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProjectsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponseDto>> CreateProject(CreateProjectDto dto)
    {
        var ownerId = GetCurrentUserId();
        if (ownerId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var ownerExists = await _context.Users.FindAsync(ownerId.Value);
        if (ownerExists is null)
        {
            return Unauthorized("User in token does not exist.");
        }

        var project = new Project
        {
            Name = dto.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            OwnerId = ownerId.Value
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var response = await GetProjectResponseById(project.Id);
        if (response is null)
        {
            throw new InvalidOperationException("Project was created but could not be loaded.");
        }

        return CreatedAtAction(nameof(GetProjectById), new { id = project.Id }, response);
    }

    [HttpGet]
    public async Task<ActionResult<List<ProjectResponseDto>>> GetProjects()
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var projects = await _context.Projects
            .AsNoTracking()
            .Include(project => project.Owner)
            .Include(project => project.ProjectMembers)
                .ThenInclude(projectMember => projectMember.User)
            .Include(project => project.Tasks)
                .ThenInclude(task => task.AssignedUser)
            .Where(project => project.OwnerId == currentUserId.Value ||
                project.ProjectMembers.Any(projectMember => projectMember.UserId == currentUserId.Value))
            .Select(project => new ProjectResponseDto
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                OwnerId = project.OwnerId,
                OwnerName = project.Owner.FullName,
                OwnerEmail = project.Owner.Email,
                CreatedAt = project.CreatedAt,
                Members = project.ProjectMembers.Select(projectMember => new ProjectMemberResponseDto
                {
                    UserId = projectMember.UserId,
                    FullName = projectMember.User.FullName,
                    Email = projectMember.User.Email,
                    JoinedAt = projectMember.JoinedAt
                }).ToList(),
                Tasks = project.Tasks.Select(task => new ProjectTaskResponseDto
                {
                    Id = task.Id,
                    Title = task.Title,
                    Description = task.Description,
                    Status = task.Status,
                    Priority = task.Priority,
                    DueDate = task.DueDate,
                    AssignedUserId = task.AssignedUserId,
                    AssignedUserName = task.AssignedUser == null ? null : task.AssignedUser.FullName,
                    AssignedUserEmail = task.AssignedUser == null ? null : task.AssignedUser.Email,
                    CreatedAt = task.CreatedAt,
                    UpdatedAt = task.UpdatedAt
                }).ToList()
            })
            .ToListAsync();

        return Ok(projects);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProjectResponseDto>> GetProjectById(int id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var project = await GetProjectWithDetails(id);
        if (project is null)
        {
            return NotFound();
        }

        if (!IsOwnerOrMember(project, currentUserId.Value))
        {
            return Forbid();
        }

        return Ok(MapProjectResponse(project));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ProjectResponseDto>> UpdateProject(int id, UpdateProjectDto dto)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project is null)
        {
            return NotFound();
        }

        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        if (project.OwnerId != currentUserId.Value)
        {
            return Forbid();
        }

        project.Name = dto.Name.Trim();
        project.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        await _context.SaveChangesAsync();

        var response = await GetProjectResponseById(id);
        return Ok(response);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project is null)
        {
            return NotFound();
        }

        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        if (project.OwnerId != currentUserId.Value)
        {
            return Forbid();
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<ProjectResponseDto?> GetProjectResponseById(int id)
    {
        var project = await GetProjectWithDetails(id);
        return project is null ? null : MapProjectResponse(project);
    }

    private async Task<Project?> GetProjectWithDetails(int id)
    {
        return await _context.Projects
            .AsNoTracking()
            .Include(project => project.Owner)
            .Include(project => project.ProjectMembers)
                .ThenInclude(projectMember => projectMember.User)
            .Include(project => project.Tasks)
                .ThenInclude(task => task.AssignedUser)
            .Where(project => project.Id == id)
            .FirstOrDefaultAsync();
    }

    private static ProjectResponseDto MapProjectResponse(Project project)
    {
        return new ProjectResponseDto
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            OwnerId = project.OwnerId,
            OwnerName = project.Owner.FullName,
            OwnerEmail = project.Owner.Email,
            CreatedAt = project.CreatedAt,
            Members = project.ProjectMembers.Select(projectMember => new ProjectMemberResponseDto
            {
                UserId = projectMember.UserId,
                FullName = projectMember.User.FullName,
                Email = projectMember.User.Email,
                JoinedAt = projectMember.JoinedAt
            }).ToList(),
            Tasks = project.Tasks.Select(task => new ProjectTaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                DueDate = task.DueDate,
                AssignedUserId = task.AssignedUserId,
                AssignedUserName = task.AssignedUser == null ? null : task.AssignedUser.FullName,
                AssignedUserEmail = task.AssignedUser == null ? null : task.AssignedUser.Email,
                CreatedAt = task.CreatedAt,
                UpdatedAt = task.UpdatedAt
            }).ToList()
        };
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    private static bool IsOwnerOrMember(Project project, int userId)
    {
        return project.OwnerId == userId || project.ProjectMembers.Any(projectMember => projectMember.UserId == userId);
    }
}
