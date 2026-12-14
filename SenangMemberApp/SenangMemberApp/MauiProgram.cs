using SenangMemberApp.Services;
using SenangMemberApp.Shared.ApiClient;
using SenangMemberApp.Shared.Repositories.IRepository;
using SenangMemberApp.Shared.Repositories.Repository;
using SenangMemberApp.Shared.Services;
using SenangMemberApp.Shared.Services.ConcreteService;
using SenangMemberApp.Shared.Services.IService;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SenangMemberApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });


            // Add device-specific services used by the SenangMemberApp.Shared project
            builder.Services.AddSingleton<IFormFactor, FormFactor>();

            //all the services are build here
            //all the services are build here
            builder.Services.AddScoped<IServiceProducts, ServiceProducts>();
            //builder.Services.AddScoped<IStoreService, StoreService>();
            builder.Services.AddScoped<IAppointmentState, AppointmentState>();
            builder.Services.AddScoped<IAppointmentService, AppointmentService>();
            builder.Services.AddScoped<IShopState, ShopState>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<ICreditService, CreditService>();
            builder.Services.AddScoped<ICompanyService, CompanyService>();
            builder.Services.AddScoped<IShopStateLocalManagement, MobileShopStateLocalManagement>();
            builder.Services.AddScoped<IAppointmentDetailState, AppointmentDetailState>();
            builder.Services.AddScoped<IUserProfileService, UserProfileService>();
            builder.Services.AddScoped<IThemeService, ThemeService>();
            builder.Services.AddScoped<IUrlLauncher, MobileUrlLauncher>();
            builder.Services.AddScoped<ITokenService, MobileTokenService>();
            builder.Services.AddScoped<IAppVersionService>(sp =>
            {
                var httpClient = sp.GetRequiredService<HttpClient>();
                var platform = Microsoft.Maui.Devices.DeviceInfo.Platform == Microsoft.Maui.Devices.DevicePlatform.Android
                    ? "Android"
                    : (Microsoft.Maui.Devices.DeviceInfo.Platform == Microsoft.Maui.Devices.DevicePlatform.iOS ? "iOS" : Microsoft.Maui.Devices.DeviceInfo.Platform.ToString());
                var version = Microsoft.Maui.ApplicationModel.AppInfo.Current.VersionString;
                return new AppVersionService(httpClient, platform, version);
            });
            builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
            builder.Services.AddScoped<LanguageService>();
            builder.Services.AddAuthorizationCore();
            builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

            //repository
            builder.Services.AddScoped<IStoreOutletRepository, StoreOutletRepository>();
            builder.Services.AddScoped<IProductServicesRepository, ProductServicesRepository>();
            builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
            builder.Services.AddScoped<IOutletRepository, OutletRepository>();
            builder.Services.AddScoped<IStaffRepository, StaffRepository>();

            // Apply the shared SSL handler (bundled Sectigo R46 trust for Android 13) to all
            // IHttpClientFactory clients (AuthAC, CompanyAC, etc.). Clients that set their own
            // primary handler, like the member verification client below, keep theirs.
            builder.Services.ConfigureHttpClientDefaults(clientBuilder =>
                clientBuilder.ConfigurePrimaryHttpMessageHandler(ApiHttpHandlerFactory.Create));

            // Plain HttpClient used by Chat.razor and AppVersionService
            builder.Services.AddScoped(sp => new HttpClient(ApiHttpHandlerFactory.Create()));

            // Only a public backend URL and a public development certificate pin are embedded.
            var verificationBaseUrl = builder.Configuration["MemberVerification:BaseUrl"];
            var verificationCertificatePin = builder.Configuration["MemberVerification:CertificateSha256"];
#if DEBUG
            verificationCertificatePin ??= builder.Configuration["MemberVerification:DebugCertificateSha256"];
#endif
            using (var stream = typeof(MauiProgram).Assembly.GetManifestResourceStream("SenangMemberApp.member-verification.json"))
            {
                if (stream is not null)
                {
                    using var config = System.Text.Json.JsonDocument.Parse(stream);
                    if (string.IsNullOrWhiteSpace(verificationBaseUrl))
                        verificationBaseUrl = config.RootElement.GetProperty("BaseUrl").GetString();
                    if (string.IsNullOrWhiteSpace(verificationCertificatePin) &&
                        config.RootElement.TryGetProperty("CertificateSha256", out var configuredPin))
                        verificationCertificatePin = configuredPin.GetString();
#if DEBUG
                    if (string.IsNullOrWhiteSpace(verificationCertificatePin) &&
                        config.RootElement.TryGetProperty("DebugCertificateSha256", out var legacyPin))
                        verificationCertificatePin = legacyPin.GetString();
#endif
                }
            }
#if DEBUG
            if (string.IsNullOrWhiteSpace(verificationBaseUrl))
            {
#if ANDROID
                verificationBaseUrl = "http://10.0.2.2:5012/";
#else
                verificationBaseUrl = "http://localhost:5012/";
#endif
            }
#endif
            var verificationClient = builder.Services.AddHttpClient<IMemberVerificationService, MemberVerificationApiClient>(client =>
            {
                if (Uri.TryCreate(verificationBaseUrl, UriKind.Absolute, out var backend) && MemberVerificationBackendAddress.IsAllowed(backend))
                    client.BaseAddress = new Uri(backend.AbsoluteUri.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(30);
            });
            // Explicit trust for this backend certificate, including Release builds.
            // The policy scopes the pin to its HTTPS authority and rejects expired certificates.
            if (Uri.TryCreate(verificationBaseUrl, UriKind.Absolute, out var pinnedBackend) &&
                pinnedBackend.Scheme == Uri.UriSchemeHttps && !string.IsNullOrWhiteSpace(verificationCertificatePin))
            {
#if IOS
                // Keep iOS on a managed transport with the same authority-scoped certificate policy.
                verificationClient.ConfigurePrimaryHttpMessageHandler(() =>
                    new MemberVerificationPinnedHandler(pinnedBackend, verificationCertificatePin));
#else
                verificationClient.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
                        MemberVerificationCertificatePolicy.IsTrusted(request.RequestUri, pinnedBackend,
                            certificate, errors, verificationCertificatePin)
                });
#endif
            }

            //get base url to be reused in the API client
            var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"]
                             ?? "https://ebisoftware.com.my:9088/";

            //AC
            builder.Services.AddHttpClient<AuthAC>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });

            builder.Services.AddHttpClient<CreditBalanceAC>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });

            builder.Services.AddHttpClient<CompanyAC>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });

            builder.Services.AddHttpClient<AppointmentAC>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });

            builder.Services.AddHttpClient<PurchaseHistoryAC>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });

            builder.Services.AddHttpClient<ProfileAC>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
