using System.Globalization;
using System.Text;

namespace Phineas.Domain.Rules;

/// <summary>
/// Turns a typed make or model name into its canonical form, so « honda », « HONDA »
/// and «  Honda  » all resolve to the same reference row.
///
/// The canonical display keeps an existing casing for names that carry digits or
/// separators (« CX-5 » stays « CX-5 » rather than becoming « Cx-5 »); anything else
/// is title-cased word by word. Uniqueness relies on <see cref="NormalizeKey"/>,
/// not on the displayed form.
/// </summary>
public static class ReferenceNameRules
{
    /// <summary>Canonical label shown in the UI and stored on the vehicle.</summary>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var words = value.Trim().Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return string.Join(" ", words.Select(TitleCaseWord));
    }

    /// <summary>
    /// Comparison key used for uniqueness: case, spacing and diacritics insensitive.
    /// PostgreSQL `unaccent()` folds accents; the remaining differences are handled
    /// here so the application rule stays testable without a database.
    /// </summary>
    public static string NormalizeKey(string? value) =>
        RemoveDiacritics(Normalize(value)).ToUpperInvariant();

    private static string TitleCaseWord(string word)
    {
        // Names with digits or separators keep their shape: « CX-5 » must not become
        // « Cx-5 », but « cx-5 » still resolves onto the existing « CX-5 » through the
        // comparison key.
        if (word.Any(char.IsDigit) || word.Contains('-'))
        {
            return char.ToUpperInvariant(word[0]) + word[1..];
        }

        if (word.Length == 1)
        {
            return word.ToUpperInvariant();
        }

        return string.Create(
            word.Length,
            word,
            (span, source) =>
            {
                span[0] = char.ToUpperInvariant(source[0]);

                for (var index = 1; index < source.Length; index++)
                {
                    span[index] = char.ToLowerInvariant(source[index]);
                }
            });
    }

    private static string RemoveDiacritics(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            if (GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static UnicodeCategory GetUnicodeCategory(char character) =>
        System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character);
}
