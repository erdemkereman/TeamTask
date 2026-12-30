using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using Microsoft.AspNetCore.Mvc;

namespace TeamTask.Api.Middleware;

public class CurrentUserMiddleware
{
    private readonly RequestDelegate _next;

    public CurrentUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context, AppDbContext dbContext)
    {
        if (context.Request.Path.StartsWithSegments("/openapi") ||
            context.Request.Path.StartsWithSegments("/swagger"))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(
                "X-User-Id", out var headerValue)
            || !int.TryParse(headerValue.ToString(), out var userId))
        {
            await WriteUnauthorizedAsync(
                context, "Invalid or missing X-User-Id.");

            return;
        }

        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            await WriteUnauthorizedAsync(
                context, "User not found.");

            return;
        }

        context.Items["CurrentUser"] = user;

        await _next(context);
    }

    private static async Task WriteUnauthorizedAsync(
        HttpContext context, string message)
    {
        context.Response.StatusCode =
            StatusCodes.Status401Unauthorized;

        await context.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = message,
                Instance = context.Request.Path
            },
            options: null,
            contentType: "application/problem+json");
    }
}