using System.Security.Claims;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.Leave.LeavePolicy;
using EmployeeManagement.Api.Interfaces.Leave;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services.Leave;

public class LeavePolicyService : ILeavePolicyService
{
    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IBusinessTimeService _businessTime;

    public LeavePolicyService(
        AppDbContext context,
        IHttpContextAccessor httpContextAccessor,
        IBusinessTimeService businessTime)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _businessTime = businessTime;
    }

    private int? GetCurrentUserId()
    {
        var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userId, out var id) ? id : null;
    }

    public async Task<ApiResponse<List<LeavePolicyResponseDto>>> GetAllAsync(int? year = null)
    {
        var query = _context.LeavePolicies
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .AsQueryable();

        if (year.HasValue)
            query = query.Where(x => x.Year == year.Value);

        var policies = await query
            .OrderByDescending(x => x.Year)
            .ThenBy(x => x.LeaveType.Name)
            .Select(x => MapToResponse(x))
            .ToListAsync();

        return ApiResponse<List<LeavePolicyResponseDto>>.Success(policies, "Leave policies retrieved successfully.");
    }

    public async Task<ApiResponse<LeavePolicyResponseDto>> GetByIdAsync(int id)
    {
        var policy = await _context.LeavePolicies
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (policy is null)
            return ApiResponse<LeavePolicyResponseDto>.Error("Leave policy not found.", statusCode: 404);

        return ApiResponse<LeavePolicyResponseDto>.Success(
            MapToResponse(policy),
            "Leave policy retrieved successfully.");
    }

    public async Task<ApiResponse<LeavePolicyResponseDto>> CreateAsync(LeavePolicyCreateDto dto)
    {
        var currentYear = _businessTime.Today.Year;

        if (dto.Year < currentYear)
            return ApiResponse<LeavePolicyResponseDto>.Error(
                "You cannot create a policy for a past year.",
                statusCode: 400);

        var validationError = ValidateCarryForward(
            dto.AnnualAllocation,
            dto.AllowCarryForward,
            dto.MaxCarryForwardDays,
            dto.CreditFrequency,
            dto.CreditTiming);

        if (validationError is not null)
            return ApiResponse<LeavePolicyResponseDto>.Error(validationError, statusCode: 400);

        var leaveType = await _context.LeaveTypes
            .FirstOrDefaultAsync(x =>
                x.Id == dto.LeaveTypeId &&
                x.IsActive &&
                !x.IsDeleted);

        if (leaveType is null)
            return ApiResponse<LeavePolicyResponseDto>.Error("Active leave type not found.", statusCode: 404);

        var duplicateExists = await _context.LeavePolicies
            .AnyAsync(x =>
                x.LeaveTypeId == dto.LeaveTypeId &&
                x.Year == dto.Year);

        if (duplicateExists)
            return ApiResponse<LeavePolicyResponseDto>.Error(
                "A policy already exists for this leave type and year.",
                statusCode: 409);

        var policy = new LeavePolicy
        {
            LeaveTypeId = dto.LeaveTypeId,
            Year = dto.Year,
            AnnualAllocation = dto.AnnualAllocation,
            AllowCarryForward = dto.AllowCarryForward,
            CreditFrequency = dto.CreditFrequency,
            CreditTiming = dto.CreditTiming,
            MaxCarryForwardDays = dto.MaxCarryForwardDays,
            IsActive = true,
            CreatedAt = _businessTime.UtcNow
        };

        _context.LeavePolicies.Add(policy);
        await _context.SaveChangesAsync();

        policy.LeaveType = leaveType;

        return ApiResponse<LeavePolicyResponseDto>.Success(
            MapToResponse(policy),
            "Leave policy created successfully.",
            201);
    }

    public async Task<ApiResponse<LeavePolicyResponseDto>> UpdateAsync(int id, LeavePolicyUpdateDto dto)
    {
        var policy = await _context.LeavePolicies.Include(x => x.LeaveType).FirstOrDefaultAsync(x => x.Id == id);
        if (policy is null)
            return ApiResponse<LeavePolicyResponseDto>.Error("Leave policy not found.", statusCode: 404);

        if (policy.Year < _businessTime.Today.Year)
            return ApiResponse<LeavePolicyResponseDto>.Error(
                "Past-year policies cannot be updated.",
                statusCode: 400);

        var validationError = ValidateCarryForward(
            dto.AnnualAllocation,
            dto.AllowCarryForward,
            dto.MaxCarryForwardDays,
            dto.CreditFrequency,
            dto.CreditTiming);

        if (validationError is not null)
            return ApiResponse<LeavePolicyResponseDto>.Error(validationError, statusCode: 400);

        var hasCredits = await _context.LeaveBalanceCredits
            .AnyAsync(x => x.LeavePolicyId == id);

        if (hasCredits)
            return ApiResponse<LeavePolicyResponseDto>.Error(
                "This policy already has credit history and cannot be changed. Create a policy for a future year instead.",
                statusCode: 400);

        var newerPolicyExists = await _context.LeavePolicies
            .AnyAsync(x =>
                x.LeaveTypeId == policy.LeaveTypeId &&
                x.Year > policy.Year);

        if (dto.IsActive && newerPolicyExists)
            return ApiResponse<LeavePolicyResponseDto>.Error(
                "This policy has been superseded by a newer policy and cannot be reactivated.",
                statusCode: 409);

        policy.AnnualAllocation = dto.AnnualAllocation;
        policy.AllowCarryForward = dto.AllowCarryForward;
        policy.MaxCarryForwardDays = dto.MaxCarryForwardDays;
        policy.CreditFrequency = dto.CreditFrequency;
        policy.CreditTiming = dto.CreditTiming;
        policy.IsActive = dto.IsActive;
        policy.UpdatedAt = _businessTime.UtcNow;
        policy.UpdatedBy = GetCurrentUserId();

        await _context.SaveChangesAsync();

        return ApiResponse<LeavePolicyResponseDto>.Success(
            MapToResponse(policy),
            "Leave policy updated successfully.");
    }

    public async Task<ApiResponse<int?>> DeleteAsync(int id)
    {
        var policy = await _context.LeavePolicies.FirstOrDefaultAsync(x => x.Id == id);
        if (policy is null)
            return ApiResponse<int?>.Error("Leave policy not found.", statusCode: 404);

        if (policy.Year < _businessTime.Today.Year)
            return ApiResponse<int?>.Error("Past-year policies cannot be deleted.", statusCode: 400);

        var hasCredits = await _context.LeaveBalanceCredits.AnyAsync(x => x.LeavePolicyId == id);
        if (hasCredits)
            return ApiResponse<int?>.Error("This policy has credit history and cannot be deleted.", statusCode: 400);

        var balancesExist = await _context.LeaveBalance
            .AnyAsync(x => x.LeaveTypeId == policy.LeaveTypeId && x.Year == policy.Year);

        if (balancesExist)
            return ApiResponse<int?>.Error("This policy already has generated employee balances and cannot be deleted.", statusCode: 409);

        policy.IsActive = false;
        policy.UpdatedAt = _businessTime.UtcNow;
        policy.UpdatedBy = GetCurrentUserId();

        await _context.SaveChangesAsync();
        return ApiResponse<int?>.Success(policy.Id, "Leave policy deleted successfully.");
    }

    private static string? ValidateCarryForward(
        decimal annualAllocation,
        bool allowCarryForward,
        decimal maxCarryForwardDays,
        LeaveCreditFrequency frequency,
        LeaveCreditTiming timing)
    {
        if (annualAllocation < 0 || annualAllocation > 365)
            return "Annual allocation must be between 0 and 365 days.";

        if (maxCarryForwardDays < 0 || maxCarryForwardDays > annualAllocation)
            return "Maximum carry-forward days cannot exceed annual allocation.";

        if (!allowCarryForward && maxCarryForwardDays != 0)
            return "Maximum carry-forward days must be zero when carry-forward is disabled.";

        if (!Enum.IsDefined(frequency) || !Enum.IsDefined(timing))
            return "Invalid credit frequency or timing.";

        return null;
    }

    public async Task<ApiResponse<LeavePolicyResponseDto?>> GetApplicablePolicyAsync(int leaveTypeId, int year)
    {
        var policy = await _context.LeavePolicies
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .Where(x =>
                x.LeaveTypeId == leaveTypeId &&
                x.IsActive &&
                x.Year <= year)
            .OrderByDescending(x => x.Year)
            .FirstOrDefaultAsync();

        if (policy is null)
            return ApiResponse<LeavePolicyResponseDto?>.Error($"Policy not found of the year {year}", statusCode: 404);

        return ApiResponse<LeavePolicyResponseDto?>.Success(MapToResponse(policy), "Policy found");
    }
    private static LeavePolicyResponseDto MapToResponse(LeavePolicy policy)
    {
        return new LeavePolicyResponseDto
        {
            Id = policy.Id,
            LeaveTypeId = policy.LeaveTypeId,
            LeaveTypeName = policy.LeaveType.Name,
            Year = policy.Year,
            AnnualAllocation = policy.AnnualAllocation,
            CreditFrequency = policy.CreditFrequency,
            CreditTiming = policy.CreditTiming,
            AllowCarryForward = policy.AllowCarryForward,
            MaxCarryForwardDays = policy.MaxCarryForwardDays,
            IsActive = policy.IsActive,
            CreatedAt = policy.CreatedAt,
            UpdatedAt = policy.UpdatedAt
        };
    }
}