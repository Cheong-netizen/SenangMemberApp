using SenangMemberApp.Shared.Services;

namespace SenangMemberApp.Web.Services;

public static class MemberVerificationEndpoints
{
    public static void MapMemberVerification(this WebApplication app)
    {
        var group = app.MapGroup("/api/member-verification").RequireRateLimiting("member-verification");
        group.MapPost("/send", async (MemberVerificationRequest request, IMemberVerificationService service, CancellationToken ct) =>
        {
            try { return Results.Ok(await service.RequestCodeAsync(request.Phone, request.Purpose, ct)); }
            catch (ArgumentException) { return Results.BadRequest(new MemberVerificationError("Please enter a valid phone number including the country code.")); }
            catch (MemberVerificationException ex) { return Results.Json(new MemberVerificationError(ex.Message), statusCode: (int)ex.StatusCode); }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
            {
                return Results.Json(new MemberVerificationError("WhatsApp verification is temporarily unavailable. Please try again later."), statusCode: 503);
            }
        });
        group.MapPost("/verify", async (MemberVerificationCheck request, IMemberVerificationService service, CancellationToken ct) =>
            Results.Ok(new MemberVerificationResult(await service.VerifyCodeAsync(request.ChallengeId, request.Code, ct))));
    }
}
