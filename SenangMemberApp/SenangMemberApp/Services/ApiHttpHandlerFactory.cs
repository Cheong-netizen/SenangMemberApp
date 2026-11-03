using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace SenangMemberApp.Services;

/// <summary>
/// Builds the HTTP transport shared by the API clients and the plain HttpClient.
/// Android 13 and older don't ship Sectigo Public Server Authentication Root R46, which
/// ebisoftware.com.my chains to, so a failed system validation for that domain is retried
/// against the root/intermediate bundled in Platforms/Android/Resources/raw.
/// SocketsHttpHandler (managed) is used because iOS's native handler doesn't support a validation callback.
/// </summary>
internal static class ApiHttpHandlerFactory
{
    private static readonly Lazy<(X509Certificate2Collection Roots, X509Certificate2Collection Intermediates)> BundledSectigo =
        new(LoadBundledSectigo);

    public static HttpMessageHandler Create() => new SocketsHttpHandler
    {
        SslOptions = new SslClientAuthenticationOptions
        {
            RemoteCertificateValidationCallback = (sender, certificate, chain, errors) =>
            {
                if (errors == SslPolicyErrors.None) return true;
                var host = (sender as SslStream)?.TargetHostName ?? "";

                // Development backends (including the chatbot API at https://60.49.248.21:43250)
                // serve certificates a raw IP can't validate; trust the same hosts SenangMemberApp.Web does.
                if (host == "localhost"
                    || host == "127.0.0.1"
                    || host == "60.49.248.21"
                    || host.StartsWith("192.168.")
                    || host.StartsWith("10."))
                    return true;

                // Only an untrusted chain is recoverable; a name mismatch or missing certificate is not.
                if ((host == "ebisoftware.com.my" || host.EndsWith(".ebisoftware.com.my"))
                    && errors == SslPolicyErrors.RemoteCertificateChainErrors
                    && certificate is not null)
                    return ChainsToBundledSectigoRoot(certificate, chain);

                return false;
            }
        }
    };

    private static bool ChainsToBundledSectigoRoot(X509Certificate certificate, X509Chain? serverChain)
    {
        var (roots, intermediates) = BundledSectigo.Value;
        if (roots.Count == 0) return false;

        using var leaf = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
        using var customChain = new X509Chain();
        customChain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        customChain.ChainPolicy.CustomTrustStore.AddRange(roots);
        customChain.ChainPolicy.ExtraStore.AddRange(intermediates);
        if (serverChain is not null)
        {
            foreach (var element in serverChain.ChainElements)
                customChain.ChainPolicy.ExtraStore.Add(element.Certificate);
        }
        // Revocation endpoints may be unreachable for the same reason the system chain failed.
        customChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return customChain.Build(leaf);
    }

    private static (X509Certificate2Collection, X509Certificate2Collection) LoadBundledSectigo()
    {
        var roots = new X509Certificate2Collection();
        var intermediates = new X509Certificate2Collection();
#if ANDROID
        var resources = Android.App.Application.Context.Resources!;
        roots.Add(LoadPem(resources, Resource.Raw.sectigo_root_r46));
        intermediates.Add(LoadPem(resources, Resource.Raw.sectigo_intermediate_r36));
#endif
        return (roots, intermediates);
    }

#if ANDROID
    private static X509Certificate2 LoadPem(Android.Content.Res.Resources resources, int id)
    {
        using var stream = resources.OpenRawResource(id);
        using var reader = new StreamReader(stream);
        return X509Certificate2.CreateFromPem(reader.ReadToEnd());
    }
#endif
}
