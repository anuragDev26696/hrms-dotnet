namespace EmployeeManagement.Api.DTOs;

public class RoleResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class RolePermissionsUpdateDto
{
    public List<int> PermissionIds { get; set; } = new List<int>();
}

public class UserRolesUpdateDto
{
    public List<int> RoleIds { get; set; } = [];
}