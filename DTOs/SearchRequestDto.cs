using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Api.DTOs;

public class SearchRequestDto
{
    public string? Keyword { get; set; }
    [Range(1, int.MaxValue)]
    public int? PageSize { get; set; }
    [Range(1, int.MaxValue)]
    public int? PageNumber { get; set; }
    public string? OrderBy { get; set; }
    public string? OrderDirection { get; set; }
    public bool? IsActive { get; set; }
}


public class PagedResponseDto<T>
{
    public List<T> Items { get; set; } = new();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
}