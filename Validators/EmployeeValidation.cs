using System.ComponentModel.DataAnnotations;
namespace EmployeeManagement.Api.Validators;

public static class EmployeeValidation
{
    public static ValidationResult? ValidateDateOfBirth(DateOnly? dateOfBirth, ValidationContext context)
    {
        if (dateOfBirth is null)
            return ValidationResult.Success;

        return dateOfBirth.Value < DateOnly.FromDateTime(DateTime.UtcNow)
            ? ValidationResult.Success
            : new ValidationResult("Date of birth must be in the past.");
    }

    public static ValidationResult? ValidateJoiningDate(DateOnly? joiningDate, ValidationContext context)
    {
        if (joiningDate is null)
            return ValidationResult.Success;

        return joiningDate.Value <= DateOnly.FromDateTime(DateTime.UtcNow)
            ? ValidationResult.Success
            : new ValidationResult("Joining date cannot be in the future.");
    }

    public static ValidationResult? ValidateResignationDate(DateOnly? resignationDate, ValidationContext context)
    {
        if (resignationDate is null)
            return ValidationResult.Success;

        var instance = context.ObjectInstance;
        var joiningDate = instance.GetType().GetProperty("JoiningDate")?.GetValue(instance) as DateOnly?;

        if (joiningDate.HasValue && resignationDate.Value < joiningDate.Value)
        {
            return new ValidationResult("Resignation date cannot be earlier than joining date.");
        }

        return ValidationResult.Success;
    }
}