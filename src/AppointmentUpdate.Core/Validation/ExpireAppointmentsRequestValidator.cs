using AppointmentUpdate.Core.Models;

namespace AppointmentUpdate.Core.Validation;

public static class ExpireAppointmentsRequestValidator
{
    public static IReadOnlyList<string> Validate(ExpireAppointmentsRequest? request)
    {
        var errors = new List<string>();
        if (request is null)
        {
            errors.Add("Request body is required.");
            return errors;
        }

        if (request.ClinicId <= 0)
        {
            errors.Add("ClinicId must be a positive integer.");
        }

        if (request.CutoffUtc == default)
        {
            errors.Add("CutoffUtc is required.");
        }
        else if (request.CutoffUtc.Kind == DateTimeKind.Local)
        {
            errors.Add("CutoffUtc must be UTC.");
        }

        if (request.UpdatedAtUtc is { Kind: DateTimeKind.Local })
        {
            errors.Add("UpdatedAtUtc must be UTC when supplied.");
        }

        return errors;
    }

    public static DateTime ResolveUpdatedAtUtc(ExpireAppointmentsRequest request)
    {
        var value = request.UpdatedAtUtc ?? DateTime.UtcNow;
        return DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    public static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            _ => value.ToUniversalTime()
        };
    }
}
