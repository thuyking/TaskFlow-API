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
[Route("api/projects/{projectId}/members")]
public class ProjectMembersController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProjectMembersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProjectMemberResponseDto>>> GetMembers(int projectId)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var project = await _context.Projects
            .Include(project => project.ProjectMembers)
                .ThenInclude(projectMember => projectMember.User)
            .FirstOrDefaultAsync(project => project.Id == projectId);

        if (project is null)
        {
            return NotFound("Project not found.");
        }

        if (!IsOwnerOrMember(project, currentUserId.Value))
        {
            return Forbid();
        }

        var members = project.ProjectMembers
            .Select(projectMember => new ProjectMemberResponseDto
            {
                UserId = projectMember.UserId,
                FullName = projectMember.User.FullName,
                Email = projectMember.User.Email,
                JoinedAt = projectMember.JoinedAt
            })
            .ToList();

        return Ok(members);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectMemberResponseDto>> AddMember(int projectId, AddProjectMemberDto dto)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var project = await _context.Projects
            .Include(project => project.ProjectMembers)
            .FirstOrDefaultAsync(project => project.Id == projectId);

        if (project is null)
        {
            return NotFound("Project not found.");
        }

        if (project.OwnerId != currentUserId.Value)
        {
            return Forbid();
        }

        var user = await _context.Users.FindAsync(dto.UserId);
        if (user is null)
        {
            return BadRequest($"UserId {dto.UserId} does not exist.");
        }

        if (project.OwnerId == dto.UserId || project.ProjectMembers.Any(projectMember => projectMember.UserId == dto.UserId))
        {
            return Conflict("User is already a project owner or member.");
        }

        var member = new ProjectMember
        {
            ProjectId = projectId,
            UserId = dto.UserId
        };

        _context.ProjectMembers.Add(member);
        await _context.SaveChangesAsync();

        var response = new ProjectMemberResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            JoinedAt = member.JoinedAt
        };

        return CreatedAtAction(nameof(GetMembers), new { projectId }, response);
    }

    [HttpDelete("{userId:int}")]
    public async Task<IActionResult> RemoveMember(int projectId, int userId)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var project = await _context.Projects.FindAsync(projectId);
        if (project is null)
        {
            return NotFound("Project not found.");
        }

        if (project.OwnerId != currentUserId.Value)
        {
            return Forbid();
        }

        var member = await _context.ProjectMembers
            .FirstOrDefaultAsync(projectMember => projectMember.ProjectId == projectId && projectMember.UserId == userId);

        if (member is null)
        {
            return NotFound("Project member not found.");
        }

        await _context.TaskItems
            .Where(task => task.ProjectId == projectId && task.AssignedUserId == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(task => task.AssignedUserId, (int?)null)
                .SetProperty(task => task.UpdatedAt, DateTime.UtcNow));

        _context.ProjectMembers.Remove(member);
        await _context.SaveChangesAsync();

        return NoContent();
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
