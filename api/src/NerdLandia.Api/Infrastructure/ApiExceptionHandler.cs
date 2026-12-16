using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NerdLandia.Application.Common;
using NerdLandia.Domain.Common;

namespace NerdLandia.Api.Infrastructure;

/// <summary>Translates application/domain exceptions into RFC 9457 ProblemDetails.</summary>
internal sealed partial class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            // Client went away; nothing to write.
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var problem = Map(exception);
        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            if (exception is CatalogUnavailableException or ServiceUnavailableException)
            {
                httpContext.Response.Headers.RetryAfter = "30";
                LogUnavailable(exception.Message);
            }
            else
            {
                LogUnhandled(exception, httpContext.Request.Method, httpContext.Request.Path);
            }
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    internal static ProblemDetails Map(Exception exception) => exception switch
    {
        ValidationException validation => Validation(validation.Errors
            .GroupBy(e => CamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray())),
        RequestValidationException request => Validation(request.Errors.ToDictionary(e => e.Key, e => e.Value)),
        DomainValidationException domain => Validation(new Dictionary<string, string[]> { [domain.Field] = [domain.Message] }),
        DomainConflictException conflict => Problem(StatusCodes.Status409Conflict, "Conflito", conflict.Message, conflict.Code),
        ConflictException conflict => Problem(StatusCodes.Status409Conflict, "Conflito", conflict.Message, conflict.Code),
        NotFoundException notFound => Problem(StatusCodes.Status404NotFound, "Não encontrado", notFound.Message),
        UnauthorizedException unauthorized => Problem(StatusCodes.Status401Unauthorized, "Não autorizado", unauthorized.Message),
        CatalogUnavailableException unavailable => Problem(StatusCodes.Status503ServiceUnavailable, "Catálogo indisponível", unavailable.Message),
        ServiceUnavailableException unavailable => Problem(StatusCodes.Status503ServiceUnavailable, "Serviço indisponível", unavailable.Message, unavailable.Code),
        BadHttpRequestException badRequest => Problem(badRequest.StatusCode, "Requisição inválida", "O corpo ou os parâmetros da requisição são inválidos."),
        _ => Problem(StatusCodes.Status500InternalServerError, "Erro inesperado", "Ocorreu um erro inesperado. Tente novamente."),
    };

    private static HttpValidationProblemDetails Validation(IDictionary<string, string[]> errors) => new(errors)
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Um ou mais campos são inválidos.",
    };

    private static ProblemDetails Problem(int status, string title, string detail, string? code = null)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        if (code is not null)
        {
            problem.Extensions["code"] = code;
        }

        return problem;
    }

    private static string CamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception on {Method} {Path}")]
    private partial void LogUnhandled(Exception exception, string method, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "External service unavailable: {Reason}")]
    private partial void LogUnavailable(string reason);
}
