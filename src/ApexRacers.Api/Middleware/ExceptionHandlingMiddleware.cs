using System.Text.Json;
using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Core;
using Microsoft.AspNetCore.Mvc;

namespace ApexRacers.Api.Middleware;

/// <summary>
/// Converts unhandled exceptions into RFC-7807 <c>application/problem+json</c>
/// responses, with the status code chosen by <see cref="ExceptionStatusMapper"/>. Two typed 409s
/// keep their own JSON instead: iRacing-not-linked its established <c>{ code, message }</c>, and
/// pending deletion <c>{ code, message, deletionDueAt }</c> with <c>no-store</c>. Registered
/// inside only <see cref="RequestLoggingMiddleware"/>, so it wraps everything downstream. Controllers
/// may still return explicit status results (e.g. 404, 501) — those are
/// ordinary results, not exceptions, and bypass this layer untouched.
/// </summary>
public class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            // Checked before the HasStarted branch below: a disconnect must never take the
            // rethrow-at-Error path either. There is no client left to answer, so this is
            // recorded and swallowed rather than escalated. Kept at Debug because
            // RequestLoggingMiddleware already emits the per-request line (at 499, and at
            // Information) — this only carries the exception detail for anyone who wants it.
            if (ClientDisconnectDetector.IsClientDisconnect(ex, context.RequestAborted.IsCancellationRequested))
            {
                logger.LogDebug("Client disconnected before the response completed ({FailureType}).", ex.GetType().Name);

                if (!context.Response.HasStarted)
                    context.Response.StatusCode = ClientDisconnectDetector.StatusClientClosedRequest;

                return;
            }

            if (context.Response.HasStarted)
            {
                logger.LogError("Exception thrown after the response started; cannot write ProblemDetails ({FailureType}).", ex.GetType().Name);
                throw;
            }

            if (ex is IRacingNotLinkedException notLinked)
            {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(
                    JsonSerializer.Serialize(
                        new NotLinkedDto(IRacingNotLinkedException.Code, notLinked.Message),
                        JsonOptions),
                    context.RequestAborted);
                return;
            }

            if (ex is AccountPendingDeletionException pending)
            {
                // Reached only after the password was verified, so the distinct shape tells the
                // account owner nothing a stranger could learn (see AccountPendingDeletionException).
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                context.Response.ContentType = "application/json";
                context.Response.Headers.CacheControl = "no-store";
                await context.Response.WriteAsync(
                    JsonSerializer.Serialize(
                        new PendingDeletionDto(AccountPendingDeletionException.Code, pending.Message, pending.DueAt),
                        JsonOptions),
                    context.RequestAborted);
                return;
            }

            var statusCode = ExceptionStatusMapper.MapStatusCode(ex);
            if (statusCode >= StatusCodes.Status500InternalServerError)
                logger.LogError("Unhandled exception ({FailureType}).", ex.GetType().Name);
            else
                logger.LogWarning("Request failed with status {StatusCode} ({FailureType}).", statusCode, ex.GetType().Name);

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = TitleFor(statusCode),
                // Mapped exceptions carry intentional, safe messages; only the catch-all
                // 500 hides its message so internal details never leak to the client.
                Detail = statusCode == StatusCodes.Status500InternalServerError
                    ? "An unexpected error occurred."
                    : ex.Message,
            };

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";
            // A refusal to write or read while the journal can't confirm it (#637) is never cached.
            if (ex is FieldExclusionUnavailableException) context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsync(
                JsonSerializer.Serialize(problem, JsonOptions), context.RequestAborted);
        }
    }

    private static string TitleFor(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Bad Request",
        StatusCodes.Status401Unauthorized => "Unauthorized",
        StatusCodes.Status409Conflict => "Conflict",
        StatusCodes.Status404NotFound => "Not Found",
        StatusCodes.Status503ServiceUnavailable => "Service Unavailable",
        _ => "Internal Server Error",
    };
}
