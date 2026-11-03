using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using SenangMemberApp.Shared.Services;

namespace SenangMemberApp.Services;

/// <summary>
/// Uses the managed HTTP transport for the iOS verification client while retaining
/// the configured certificate pin. Requests and TLS trust stay within one authority.
/// </summary>
internal sealed class MemberVerificationPinnedHandler : DelegatingHandler
{
    private readonly Uri backend;

    public MemberVerificationPinnedHandler(Uri backend, string certificateSha256)
    {
        if (!backend.IsAbsoluteUri || backend.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(backend.UserInfo))
            throw new ArgumentException("The verification backend must use HTTPS.", nameof(backend));
        if (string.IsNullOrWhiteSpace(certificateSha256))
            throw new ArgumentException("A verification certificate fingerprint is required.", nameof(certificateSha256));

        this.backend = backend;
        InnerHandler = new SocketsHttpHandler
        {
            // A redirect must never carry this backend's certificate trust to another authority.
            AllowAutoRedirect = false,
            SslOptions = new SslClientAuthenticationOptions
            {
                RemoteCertificateValidationCallback = (_, certificate, _, errors) =>
                {
                    using var certificate2 = certificate is null ? null :
                        X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
                    // SendAsync checks the request authority before the TLS handshake.
                    return MemberVerificationCertificatePolicy.IsTrusted(backend, backend,
                        certificate2, errors, certificateSha256);
                }
            }
        };
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri;
        if (uri is null || !uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps ||
            !uri.IdnHost.Equals(backend.IdnHost, StringComparison.OrdinalIgnoreCase) ||
            uri.Port != backend.Port || !string.IsNullOrEmpty(uri.UserInfo))
            throw new HttpRequestException("The verification request must use its configured HTTPS backend.");

        return base.SendAsync(request, cancellationToken);
    }
}
