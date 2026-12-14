using System.Net;
using System.Net.Http.Json;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Serialization;

namespace SenangMemberApp.Shared.Services;

public sealed record MemberVerificationRequest(string Phone, string Purpose);
public sealed record MemberVerificationChallenge(string ChallengeId, int ResendAfterSeconds);
public sealed record MemberVerificationCheck(string ChallengeId, string Code);
public sealed record MemberVerificationResult(bool Verified);
public sealed record MemberVerificationError(string Message);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MemberVerificationRequest))]
[JsonSerializable(typeof(MemberVerificationChallenge))]
[JsonSerializable(typeof(MemberVerificationCheck))]
[JsonSerializable(typeof(MemberVerificationResult))]
[JsonSerializable(typeof(MemberVerificationError))]
internal partial class MemberVerificationJsonContext : JsonSerializerContext { }

public static class MemberVerificationCertificatePolicy
{
    public static bool IsTrusted(Uri? requestUri, Uri backend, X509Certificate2? certificate,
        SslPolicyErrors errors, string? certificateSha256)
    {
        if (errors == SslPolicyErrors.None) return true;
        if (requestUri is null || requestUri.Scheme != Uri.UriSchemeHttps ||
            backend.Scheme != Uri.UriSchemeHttps ||
            !requestUri.Host.Equals(backend.Host, StringComparison.OrdinalIgnoreCase) ||
            requestUri.Port != backend.Port || certificate is null ||
            string.IsNullOrWhiteSpace(certificateSha256)) return false;

        var now = DateTime.UtcNow;
        return now >= certificate.NotBefore.ToUniversalTime() && now <= certificate.NotAfter.ToUniversalTime() &&
            certificate.GetCertHashString(HashAlgorithmName.SHA256)
                .Equals(certificateSha256, StringComparison.OrdinalIgnoreCase);
    }
}

public interface IMemberVerificationService
{
    Task<MemberVerificationChallenge> RequestCodeAsync(string phone, string purpose, CancellationToken ct = default);
    Task<bool> VerifyCodeAsync(string challengeId, string code, CancellationToken ct = default);
}

public sealed class MemberVerificationException(string message, HttpStatusCode statusCode) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public static class MemberVerificationBackendAddress
{
    public static bool IsAllowed(Uri uri)
    {
        if (uri.Scheme == Uri.UriSchemeHttps) return true;
#if DEBUG
        // Local HTTP is only available in debug builds, including Android's host bridge.
        if (uri.Scheme == Uri.UriSchemeHttp)
        {
            if (uri.IsLoopback) return true;
            if (IPAddress.TryParse(uri.Host, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                var bytes = ip.GetAddressBytes();
                return bytes[0] == 10 || (bytes[0] == 192 && bytes[1] == 168) ||
                       (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31);
            }
        }
#endif
        return false;
    }
}

/// <summary>Public mobile clients call the member backend; only that backend holds the WAHA key.</summary>
public sealed class MemberVerificationApiClient(HttpClient httpClient) : IMemberVerificationService
{
    public async Task<MemberVerificationChallenge> RequestCodeAsync(string phone, string purpose, CancellationToken ct = default)
    {
        ValidateBackend();
        using var response = await httpClient.PostAsJsonAsync("api/member-verification/send",
            new MemberVerificationRequest(phone, purpose), MemberVerificationJsonContext.Default.MemberVerificationRequest, ct);
        await CheckResponseAsync(response, ct);
        return await response.Content.ReadFromJsonAsync(MemberVerificationJsonContext.Default.MemberVerificationChallenge, ct)
            ?? throw new HttpRequestException("The verification service returned an empty response.");
    }

    public async Task<bool> VerifyCodeAsync(string challengeId, string code, CancellationToken ct = default)
    {
        ValidateBackend();
        using var response = await httpClient.PostAsJsonAsync("api/member-verification/verify",
            new MemberVerificationCheck(challengeId, code), MemberVerificationJsonContext.Default.MemberVerificationCheck, ct);
        await CheckResponseAsync(response, ct);
        return (await response.Content.ReadFromJsonAsync(MemberVerificationJsonContext.Default.MemberVerificationResult, ct))?.Verified == true;
    }

    private void ValidateBackend()
    {
        if (httpClient.BaseAddress is null || !MemberVerificationBackendAddress.IsAllowed(httpClient.BaseAddress))
            throw new InvalidOperationException("The member verification backend address is not configured. Release builds require HTTPS.");
    }

    private static async Task CheckResponseAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        // Only display our small error contract; never display raw proxy/provider HTML or JSON.
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.TooManyRequests)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync(MemberVerificationJsonContext.Default.MemberVerificationError, ct);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                    throw new MemberVerificationException(error.Message, response.StatusCode);
            }
            catch (System.Text.Json.JsonException) { }
        }
        throw new MemberVerificationException("Unable to send or verify the WhatsApp code. Please try again later.", response.StatusCode);
    }
}
