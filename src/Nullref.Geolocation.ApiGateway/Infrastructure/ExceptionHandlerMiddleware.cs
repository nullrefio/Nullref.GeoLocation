using System.Net;
using Nullref.Common.ModelBases.Exceptions;

namespace Nullref.Geolocation.ApiGateway.Infrastructure;

/// <summary>Maps exceptions to ProblemDetails-style JSON responses with a trace id.</summary>
public class ExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlerMiddleware> _logger;

    public ExceptionHandlerMiddleware(RequestDelegate next, ILogger<ExceptionHandlerMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var status = ToStatusCode(ex);
            // Expected failures are Debug noise; anything else is a defect.
            _logger.Log(status == HttpStatusCode.InternalServerError ? LogLevel.Error : LogLevel.Debug, ex, "Request failed with {StatusCode}", (int)status);
            context.Response.Clear();
            context.Response.StatusCode = (int)status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ErrorResponse
            {
                Status = (int)status,
                Title = status == HttpStatusCode.InternalServerError ? "An unexpected error occurred." : ex.Message,
                TraceId = context.TraceIdentifier,
            });
        }
    }

    private static HttpStatusCode ToStatusCode(Exception ex) => ex switch
    {
        EntityNotFoundException => HttpStatusCode.NotFound,
        EntityExistsException or EntityInUseException => HttpStatusCode.Conflict,
        RequestValidationException => HttpStatusCode.UnprocessableEntity,
        _ => HttpStatusCode.InternalServerError,
    };
}

/// <summary>The body written for an error response.</summary>
public class ErrorResponse
{
    public int Status { get; set; }

    public string Title { get; set; } = string.Empty;

    public string TraceId { get; set; } = string.Empty;
}

public static class ExceptionHandlerExtensions
{
    /// <summary>Registers <see cref="ExceptionHandlerMiddleware"/>; call it after the developer exception page.</summary>
    public static IApplicationBuilder ConfigureExceptionHandler(this IApplicationBuilder app)
        => app.UseMiddleware<ExceptionHandlerMiddleware>();
}
