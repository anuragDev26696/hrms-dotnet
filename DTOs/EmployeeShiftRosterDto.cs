namespace EmployeeManagement.Api.DTOs.EmployeeShiftAssignment;

public class EmployeeShiftRosterDto
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public int? EmployeeId { get; set; }
    public int? ShiftId { get; set; }
}