using Microsoft.AspNetCore.Http;
using WagerLedger.Application;
using WagerLedger.Domain;

namespace WagerLedger.Api;

/// <summary>
/// Maps domain and application errors to HTTP status codes and the error envelope,
/// so endpoints can stay free of try/catch. Domain rule violations are 400, a
/// concurrency conflict is 409; everything else is a generic 500.
/// </summary>
public sealed class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ErrorHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ConcurrencyException ex)
        {
            await Write(context, StatusCodes.Status409Conflict, "concurrency_conflict", ex.Message);
        }
        catch (DomainException ex)
        {
            await Write(context, StatusCodes.Status400BadRequest, Code(ex), ex.Message);
        }
    }

    private static string Code(DomainException ex) => ex switch
    {
        InsufficientFundsException => "insufficient_funds",
        DepositLimitExceededException => "deposit_limit_exceeded",
        InvalidAmountException => "invalid_amount",
        _ => "domain_error",
    };

    private static Task Write(HttpContext context, int statusCode, string code, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsJsonAsync(new { ok = false, error = new { code, message } });
    }
}
