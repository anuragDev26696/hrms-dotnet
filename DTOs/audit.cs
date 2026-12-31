using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Api.DTOs;

public class AuditCreateDto
{
    public int UserId { get; set; }
    [Required]
    public string Action { get; set; } = string.Empty;
    [Required]
    public string EntityName { get; set; } = string.Empty;
    [Required]
    public int EntityId { get; set; }
    public object? OldValues { get; set; } = null;
    public object? NewValues { get; set; } = null;
}

public class AuditResponseDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public object? OldValues { get; set; } = null;
    public object? NewValues { get; set; } = null;
    public DateTime CreatedAt { get; set; }
    // public DateTime UpdatedAt { get; set; }
}

public class AuditSearchDto : SearchRequestDto
{
    public int? UserId { get; set; }
    public List<string>? Actions { get; set; }
    public String? EntityName { get; set; }
    public int? EntityId { get; set; }
}