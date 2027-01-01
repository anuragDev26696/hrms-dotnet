using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using EmployeeManagement.Api.Services.Interfaces;

namespace EmployeeManagement.Api.Converters;

public class DateConverter(IBusinessTimeService businessTime) : JsonConverter<DateOnly>
{
    public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Date must be a string in yyyy-MM-dd format.");
        }

        var value = reader.GetString();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new JsonException("Date cannot be empty.");
        }

        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }
        if (DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var timestamp))
        {
            return DateOnly.FromDateTime(businessTime.ToIst(timestamp));
        }

        throw new JsonException("Invalid date. Use yyyy-MM-dd format.");
    }

    public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }
}