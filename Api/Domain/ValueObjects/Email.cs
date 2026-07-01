using Vogen;

namespace Api.Domain.ValueObjects;

[ValueObject(typeof(string))]
public partial struct Email
{
    private static Validation Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Validation.Invalid("El email no puede estar vacío.");
        }

        var trimmed = value.Trim();
        if (!trimmed.Contains("@"))
        {
            return Validation.Invalid("El email no tiene un formato válido.");
        }

        return Validation.Ok;
    }
}
