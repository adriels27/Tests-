using Api.Domain.Common;

namespace Api.Domain.ValueObjects;

public class Email : ValueObject
{
    public string Value { get; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("El email no puede estar vacío.");
        }
        
        var trimmed = email.Trim().ToLower();
        if (!trimmed.Contains("@"))
        {
            throw new ArgumentException("El email no tiene un formato válido.");
        }

        return new Email(trimmed);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
