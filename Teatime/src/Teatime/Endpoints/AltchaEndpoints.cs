using Teatime.Configuration;
using Teatime.Services.Extensions;

namespace Teatime.Endpoints;

internal static class AltchaEndpoints
{
    public static IEndpointRouteBuilder MapAltchaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/altcha").RequireRateLimiting(RateLimitPolicies.Altcha);
        group.MapGet("/challenge", (AltchaService service) => Results.Json(service.Create()));
        group.MapPost("/verify", VerifyAsync);
        return app;
    }

    private static async Task<IResult> VerifyAsync(HttpContext context, AltchaService service)
    {
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        if (!service.Verify(form["altcha"].ToString()))
            return Results.BadRequest();

        AltchaGate.IssueSessionCookie(context);
        return Results.Ok();
    }
}
