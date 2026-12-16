namespace NerdLandia.Application.Common;

/// <summary>Resource does not exist or does not belong to the caller (HTTP 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>State conflict detected by the application, e.g. e-mail already registered (HTTP 409).</summary>
public sealed class ConflictException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Invalid credentials or missing user (HTTP 401).</summary>
public sealed class UnauthorizedException(string message) : Exception(message);

/// <summary>
/// Validation failure detected outside FluentValidation (e.g. by ASP.NET Core Identity or by a catalog lookup) (HTTP 400).
/// </summary>
public sealed class RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("Um ou mais campos são inválidos.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;

    public static RequestValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>An external catalog provider (TMDb or IGDB) failed or timed out.</summary>
public sealed class CatalogProviderException(string provider, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public string Provider { get; } = provider;
}

/// <summary>Details could not be served because the provider is unavailable (HTTP 503).</summary>
public sealed class CatalogUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>An optional external service (e.g. Steam) is unavailable or not configured (HTTP 503 with a <c>code</c>).</summary>
public sealed class ServiceUnavailableException(string code, string message, Exception? inner = null) : Exception(message, inner)
{
    public string Code { get; } = code;
}
