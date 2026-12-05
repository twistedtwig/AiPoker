using AiPoker.Contracts;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Api.Hosting;

/// <summary>Another change to the same table or account won the race; the client should reload and try again.</summary>
public sealed class ConcurrencyConflictMiddleware
{
    private readonly RequestDelegate _next;

    public ConcurrencyConflictMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DbUpdateConcurrencyException) when (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new ValidationResponse(
                false,
                new Dictionary<string, List<string>> { ["general"] = ["Something else changed the table or your credits at the same time. Please try again."] }));
        }
    }
}
