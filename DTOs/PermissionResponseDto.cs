namespace EmployeeManagement.Api.DTOs;


public class PermissionCreateDto
{
    public string Resource { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class PermissionResponseDto: PermissionCreateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsBasic { get; set; }
    public bool IsSystem { get; set; }
}