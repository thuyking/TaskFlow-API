using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Dtos;

public class CreateTaskDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(50)]
    [RegularExpression("^(Low|Medium|High)$", ErrorMessage = "Priority must be one of: Low, Medium, High.")]
    public string Priority { get; set; } = "Medium";

    public DateTime? DueDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "AssignedUserId must be greater than 0.")]
    public int? AssignedUserId { get; set; }
}

public class UpdateTaskDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(50)]
    [RegularExpression("^(Todo|InProgress|Done)$", ErrorMessage = "Status must be one of: Todo, InProgress, Done.")]
    public string Status { get; set; } = "Todo";

    [Required]
    [MaxLength(50)]
    [RegularExpression("^(Low|Medium|High)$", ErrorMessage = "Priority must be one of: Low, Medium, High.")]
    public string Priority { get; set; } = "Medium";

    public DateTime? DueDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "AssignedUserId must be greater than 0.")]
    public int? AssignedUserId { get; set; }
}

public class TaskResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int? AssignedUserId { get; set; }
    public string? AssignedUserName { get; set; }
    public string? AssignedUserEmail { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class TaskQueryDto
{
    public string? Search { get; set; }

    [RegularExpression("^(Todo|InProgress|Done)$", ErrorMessage = "Status must be one of: Todo, InProgress, Done.")]
    public string? Status { get; set; }

    [RegularExpression("^(Low|Medium|High)$", ErrorMessage = "Priority must be one of: Low, Medium, High.")]
    public string? Priority { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "ProjectId must be greater than 0.")]
    public int? ProjectId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "AssignedUserId must be greater than 0.")]
    public int? AssignedUserId { get; set; }

    [RegularExpression("^(createdAt|dueDate|priority|title)$", ErrorMessage = "SortBy must be one of: createdAt, dueDate, priority, title.")]
    public string? SortBy { get; set; }

    [RegularExpression("^(asc|desc)$", ErrorMessage = "SortDirection must be one of: asc, desc.")]
    public string? SortDirection { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than or equal to 1.")]
    public int? Page { get; set; }

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int? PageSize { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
}

public class AssignTaskDto
{
    [Range(1, int.MaxValue, ErrorMessage = "UserId must be greater than 0.")]
    public int? UserId { get; set; }
}
