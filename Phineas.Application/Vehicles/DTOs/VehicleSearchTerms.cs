using System.Globalization;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>
/// Parses a free-text vehicle search into independent terms.
/// Every term must match somewhere (logical AND), which lets several words such
/// as "civic 2020" or "témoin moteur" describe one vehicle. Numeric terms are
/// compared to <see cref="Domain.Entities.Vehicle.Year"/> and
/// <see cref="Domain.Entities.Vehicle.Mileage"/> instead of the text columns.
/// </summary>
public sealed record VehicleSearchTerms(
    string? Raw,
    IReadOnlyList<string> TextTerms,
    IReadOnlyList<int> NumericTerms)
{
    public bool IsEmpty => TextTerms.Count == 0 && NumericTerms.Count == 0;

    public static VehicleSearchTerms Parse(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return new VehicleSearchTerms(null, [], []);
        }

        var textTerms = new List<string>();
        var numericTerms = new List<int>();

        foreach (var token in search.Split(
                     (char[]?)null,
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(
                    token,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var number))
            {
                if (!numericTerms.Contains(number))
                {
                    numericTerms.Add(number);
                }
            }
            else if (!textTerms.Contains(token, StringComparer.OrdinalIgnoreCase))
            {
                textTerms.Add(token);
            }
        }

        return new VehicleSearchTerms(search, textTerms, numericTerms);
    }

    /// <summary>
    /// Escapes PostgreSQL <c>LIKE</c> wildcards so user input is matched
    /// literally. The escape character is passed separately to <c>ILIKE</c>.
    /// </summary>
    public static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
