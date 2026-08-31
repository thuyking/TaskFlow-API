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
public class TasksController : ControllerBase
{
    private readonly AppDbContext _context;

    public TasksController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost("api/projects/{projectId}/tasks")]
    public async Task<ActionResult<TaskResponseDto>> CreateTask(int projectId, CreateTaskDto dto)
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

        if (!IsOwnerOrMember(project, currentUserId.Value))
        {
            return Forbid();
        }

        if (dto.AssignedUserId.HasValue)
        {
            var assignedUser = await _context.Users.FindAsync(dto.AssignedUserId.Value);
            if (assignedUser is null)
            {
                return BadRequest($"AssignedUserId {dto.AssignedUserId.Value} does not exist.");
            }

            if (project.OwnerId != currentUserId.Value)
            {
                return Forbid();
            }

            if (!IsOwnerOrMember(project, dto.AssignedUserId.Value))
            {
                return BadRequest("Assigned user must be the project owner or a project member.");
            }
        }

        var task = new TaskItem
        {
            Title = dto.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            Priority = dto.Priority,
            DueDate = dto.DueDate,
            ProjectId = projectId,
            AssignedUserId = dto.AssignedUserId
        };

        _context.TaskItems.Add(task);
        await _context.SaveChangesAsync();

        var response = await GetTaskResponseById(task.Id);
        if (response is null)
        {
            throw new InvalidOperationException("Task was created but could not be loaded.");
        }

        return CreatedAtAction(nameof(GetTaskById), new { id = task.Id }, response);
    }

    [HttpGet("api/projects/{projectId}/tasks")]
    public async Task<ActionResult<List<TaskResponseDto>>> GetTasksByProject(int projectId)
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

        if (!IsOwnerOrMember(project, currentUserId.Value))
        {
            return Forbid();
        }

        var tasks = await _context.TaskItems
            .AsNoTracking()
            .Include(task => task.Project)
            .Include(task => task.AssignedUser)
            .Where(task => task.ProjectId == projectId)
            .Select(task => new TaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                DueDate = task.DueDate,
                ProjectId = task.ProjectId,
                ProjectName = task.Project.Name,
                AssignedUserId = task.AssignedUserId,
                AssignedUserName = task.AssignedUser == null ? null : task.AssignedUser.FullName,
                AssignedUserEmail = task.AssignedUser == null ? null : task.AssignedUser.Email,
                CreatedAt = task.CreatedAt,
                UpdatedAt = task.UpdatedAt
            })
            .ToListAsync();

        return Ok(tasks);
    }

    [HttpGet("api/tasks")]
    public async Task<ActionResult<PagedResult<TaskResponseDto>>> GetTasks([FromQuery] TaskQueryDto queryDto)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        if (!string.IsNullOrWhiteSpace(queryDto.Status) && !IsValidStatus(queryDto.Status))
        {
            return BadRequest("Status must be one of: Todo, InProgress, Done.");
        }

        if (!string.IsNullOrWhiteSpace(queryDto.Priority) && !IsValidPriority(queryDto.Priority))
        {
            return BadRequest("Priority must be one of: Low, Medium, High.");
        }

        var page = Math.Max(queryDto.Page ?? 1, 1);
        var pageSize = Math.Min(Math.Max(queryDto.PageSize ?? 10, 1), 100);
        var sortBy = queryDto.SortBy?.Trim().ToLowerInvariant();
        var sortDirection = queryDto.SortDirection?.Trim().ToLowerInvariant();
        var sortDescending = sortDirection == "desc";

        IQueryable<TaskItem> query = _context.TaskItems
            .AsNoTracking()
            .Include(task => task.Project)
            .Include(task => task.AssignedUser)
            .Where(task => task.Project.OwnerId == currentUserId.Value ||
                task.Project.ProjectMembers.Any(projectMember => projectMember.UserId == currentUserId.Value));

        if (!string.IsNullOrWhiteSpace(queryDto.Search))
        {
            var search = queryDto.Search.Trim();
            query = query.Where(task =>
                task.Title.Contains(search) ||
                (task.Description != null && task.Description.Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(queryDto.Status))
        {
            query = query.Where(task => task.Status == queryDto.Status);
        }

        if (!string.IsNullOrWhiteSpace(queryDto.Priority))
        {
            query = query.Where(task => task.Priority == queryDto.Priority);
        }

        if (queryDto.ProjectId.HasValue)
        {
            query = query.Where(task => task.ProjectId == queryDto.ProjectId.Value);
        }

        if (queryDto.AssignedUserId.HasValue)
        {
            query = query.Where(task => task.AssignedUserId == queryDto.AssignedUserId.Value);
        }

        query = sortBy switch
        {
            "duedate" => sortDescending
                ? query.OrderByDescending(task => task.DueDate)
                : query.OrderBy(task => task.DueDate),
            "priority" => sortDescending
                ? query.OrderByDescending(task => task.Priority)
                : query.OrderBy(task => task.Priority),
            "title" => sortDescending
                ? query.OrderByDescending(task => task.Title)
                : query.OrderBy(task => task.Title),
            _ => sortDescending
                ? query.OrderByDescending(task => task.CreatedAt)
                : query.OrderBy(task => task.CreatedAt)
        };

        var totalItems = await query.CountAsync();
        var tasks = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(task => new TaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                DueDate = task.DueDate,
                ProjectId = task.ProjectId,
                ProjectName = task.Project.Name,
                AssignedUserId = task.AssignedUserId,
                AssignedUserName = task.AssignedUser == null ? null : task.AssignedUser.FullName,
                AssignedUserEmail = task.AssignedUser == null ? null : task.AssignedUser.Email,
                CreatedAt = task.CreatedAt,
                UpdatedAt = task.UpdatedAt
            })
            .ToListAsync();

        return Ok(new PagedResult<TaskResponseDto>
        {
            Items = tasks,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        });
    }

    [HttpGet("api/tasks/{id}")]
    public async Task<ActionResult<TaskResponseDto>> GetTaskById(int id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var taskItem = await _context.TaskItems
            .Include(task => task.Project)
                .ThenInclude(project => project.ProjectMembers)
            .FirstOrDefaultAsync(task => task.Id == id);

        if (taskItem is null)
        {
            return NotFound();
        }

        if (!IsOwnerOrMember(taskItem.Project, currentUserId.Value))
        {
            return Forbid();
        }

        var task = await GetTaskResponseById(id);
        if (task is null)
        {
            return NotFound();
        }

        return Ok(task);
    }

    [HttpPut("api/tasks/{id}")]
    public async Task<ActionResult<TaskResponseDto>> UpdateTask(int id, UpdateTaskDto dto)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var task = await _context.TaskItems
            .Include(task => task.Project)
                .ThenInclude(project => project.ProjectMembers)
            .FirstOrDefaultAsync(task => task.Id == id);

        if (task is null)
        {
            return NotFound();
        }

        if (!IsOwnerOrMember(task.Project, currentUserId.Value))
        {
            return Forbid();
        }

        if (dto.AssignedUserId != task.AssignedUserId)
        {
            if (task.Project.OwnerId != currentUserId.Value)
            {
                return Forbid();
            }

            if (dto.AssignedUserId.HasValue)
            {
                var assignedUser = await _context.Users.FindAsync(dto.AssignedUserId.Value);
                if (assignedUser is null)
                {
                    return BadRequest($"AssignedUserId {dto.AssignedUserId.Value} does not exist.");
                }

                if (!IsOwnerOrMember(task.Project, dto.AssignedUserId.Value))
                {
                    return BadRequest("Assigned user must be the project owner or a project member.");
                }
            }
        }

        task.Title = dto.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        task.Status = dto.Status;
        task.Priority = dto.Priority;
        task.DueDate = dto.DueDate;
        task.AssignedUserId = dto.AssignedUserId;
        task.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var response = await GetTaskResponseById(id);
        return Ok(response);
    }

    [HttpDelete("api/tasks/{id}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var task = await _context.TaskItems
            .Include(task => task.Project)
                .ThenInclude(project => project.ProjectMembers)
            .FirstOrDefaultAsync(task => task.Id == id);

        if (task is null)
        {
            return NotFound();
        }

        if (!IsOwnerOrMember(task.Project, currentUserId.Value))
        {
            return Forbid();
        }

        _context.TaskItems.Remove(task);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPatch("api/tasks/{taskId}/assign")]
    public async Task<ActionResult<TaskResponseDto>> AssignTask(int taskId, AssignTaskDto dto)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Unauthorized("Invalid user token.");
        }

        var task = await _context.TaskItems
            .Include(task => task.Project)
                .ThenInclude(project => project.ProjectMembers)
            .FirstOrDefaultAsync(task => task.Id == taskId);

        if (task is null)
        {
            return NotFound("Task not found.");
        }

        if (task.Project.OwnerId != currentUserId.Value)
        {
            return Forbid();
        }

        if (dto.UserId.HasValue)
        {
            var assignedUser = await _context.Users.FindAsync(dto.UserId.Value);
            if (assignedUser is null)
            {
                return BadRequest($"UserId {dto.UserId.Value} does not exist.");
            }

            if (!IsOwnerOrMember(task.Project, dto.UserId.Value))
            {
                return BadRequest("Assigned user must be the project owner or a project member.");
            }
        }

        task.AssignedUserId = dto.UserId;
        task.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var response = await GetTaskResponseById(task.Id);
        return Ok(response);
    }

    private async Task<TaskResponseDto?> GetTaskResponseById(int id)
    {
        return await _context.TaskItems
            .AsNoTracking()
            .Include(task => task.Project)
            .Include(task => task.AssignedUser)
            .Where(task => task.Id == id)
            .Select(task => new TaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                DueDate = task.DueDate,
                ProjectId = task.ProjectId,
                ProjectName = task.Project.Name,
                AssignedUserId = task.AssignedUserId,
                AssignedUserName = task.AssignedUser == null ? null : task.AssignedUser.FullName,
                AssignedUserEmail = task.AssignedUser == null ? null : task.AssignedUser.Email,
                CreatedAt = task.CreatedAt,
                UpdatedAt = task.UpdatedAt
            })
            .FirstOrDefaultAsync();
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

    private static bool IsValidStatus(string status)
    {
        return status is "Todo" or "InProgress" or "Done";
    }

    private static bool IsValidPriority(string priority)
    {
        return priority is "Low" or "Medium" or "High";
    }
}
