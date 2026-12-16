namespace NerdLandia.Domain.Common;

/// <summary>Base type for violations of domain rules.</summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>An input value breaks an invariant (maps to HTTP 400).</summary>
public sealed class DomainValidationException(string field, string message) : DomainException(message)
{
    public string Field { get; } = field;
}

/// <summary>The operation conflicts with the current state (maps to HTTP 409).</summary>
public sealed class DomainConflictException(string code, string message) : DomainException(message)
{
    public string Code { get; } = code;
}
