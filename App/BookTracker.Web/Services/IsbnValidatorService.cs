namespace BookTracker.Web.Services;

public sealed record IsbnValidationResult(bool IsValid, string? NormalizedIsbn, string Format, string? ErrorMessage);

/// <summary>
/// Validación matemática de códigos bibliográficos ISBN-13 (Módulo 10) e ISBN-10 (Módulo 11) según diagrama S02.
/// </summary>
public interface IIsbnValidatorService
{
    string Normalize(string? rawIsbn);
    bool IsValidIsbn13(string? rawIsbn);
    bool IsValidIsbn10(string? rawIsbn);
    IsbnValidationResult Validate(string? rawIsbn);
}

public sealed class IsbnValidatorService : IIsbnValidatorService
{
    public string Normalize(string? rawIsbn)
    {
        if (string.IsNullOrWhiteSpace(rawIsbn))
        {
            return string.Empty;
        }

        return new string(rawIsbn
            .Trim()
            .ToUpperInvariant()
            .Where(c => char.IsDigit(c) || c == 'X')
            .ToArray());
    }

    public bool IsValidIsbn13(string? rawIsbn)
    {
        var clean = Normalize(rawIsbn);
        if (clean.Length != 13 || !clean.All(char.IsDigit))
        {
            return false;
        }

        if (!clean.StartsWith("978", StringComparison.Ordinal) &&
            !clean.StartsWith("979", StringComparison.Ordinal))
        {
            return false;
        }

        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var digit = clean[i] - '0';
            sum += (i % 2 == 0) ? digit : digit * 3;
        }

        var checkDigit = (10 - (sum % 10)) % 10;
        return checkDigit == (clean[12] - '0');
    }

    public bool IsValidIsbn10(string? rawIsbn)
    {
        var clean = Normalize(rawIsbn);
        if (clean.Length != 10)
        {
            return false;
        }

        var sum = 0;
        for (var i = 0; i < 10; i++)
        {
            int value;
            if (i == 9 && clean[i] == 'X')
            {
                value = 10;
            }
            else if (char.IsDigit(clean[i]))
            {
                value = clean[i] - '0';
            }
            else
            {
                return false;
            }

            sum += (10 - i) * value;
        }

        return sum % 11 == 0;
    }

    public IsbnValidationResult Validate(string? rawIsbn)
    {
        var clean = Normalize(rawIsbn);
        if (clean.Length == 13)
        {
            return IsValidIsbn13(clean)
                ? new IsbnValidationResult(true, clean, "ISBN-13", null)
                : new IsbnValidationResult(false, clean, "ISBN-13", "ISBN-13 matemáticamente inválido (dígito verificador Módulo 10 incorrecto).");
        }

        if (clean.Length == 10)
        {
            return IsValidIsbn10(clean)
                ? new IsbnValidationResult(true, clean, "ISBN-10", null)
                : new IsbnValidationResult(false, clean, "ISBN-10", "ISBN-10 matemáticamente inválido (dígito verificador Módulo 11 incorrecto).");
        }

        return new IsbnValidationResult(false, clean, "DESCONOCIDO", "El ISBN debe tener 10 o 13 caracteres válidos.");
    }
}
