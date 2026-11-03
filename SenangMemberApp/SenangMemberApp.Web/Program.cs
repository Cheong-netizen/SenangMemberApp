using SenangMemberApp.Services;
using SenangMemberApp.Shared.ApiClient;
using SenangMemberApp.Shared.Repositories.IRepository;
using SenangMemberApp.Shared.Repositories.Repository;
using SenangMemberApp.Shared.Services;
using SenangMemberApp.Shared.Services.ConcreteService;
using SenangMemberApp.Shared.Services.IService;
using SenangMemberApp.Web.Components;
using SenangMemberApp.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var verificationSettingsPath = Environment.GetEnvironmentVariable("SENANGMEMBER_PROTECTED_SETTINGS_PATH");
if (!string.IsNullOrWhiteSpace(verificationSettingsPath))
{
    builder.Configuration.AddJsonFile(verificationSettingsPath, optional: false, reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables();
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("member-verification", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
            }));
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddHubOptions(options =>
    {
        // Voice recordings are returned from JavaScript as Base64. Even a short
        // recording exceeds SignalR's small default incoming-message limit and
        // otherwise disconnects the interactive server circuit.
        options.MaximumReceiveMessageSize = 10 * 1024 * 1024;
    });

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // This overrides the default "/Account/Login" path
        options.LoginPath = "/";

        // Optional: If you ever add roles and someone tries to access an admin page, 
        // they will be sent here instead of crashing
        options.AccessDeniedPath = "/access-denied";
    });

// Add device-specific services used by the SenangMemberApp.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

//all the services are build here
builder.Services.AddScoped<IServiceProducts, ServiceProducts>();
//builder.Services.AddScoped<IStoreService, StoreService>();
builder.Services.AddScoped<IAppointmentState, AppointmentState>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IShopState, ShopState>();
builder.Services.AddScoped<ITokenService, WebStoreTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICreditService, CreditService>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddScoped<IShopStateLocalManagement, WebShopStateLocalManagement>();
builder.Services.AddScoped<IAppointmentDetailState, AppointmentDetailState>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IThemeService, ThemeService>();
builder.Services.AddScoped<IUrlLauncher, WebUrlLauncher>();
builder.Services.AddScoped<IAppVersionService>(sp =>
{
    var httpClient = sp.GetRequiredService<HttpClient>();
    var version = builder.Configuration["AppVersion"] ?? "1.1";
    return new AppVersionService(httpClient, "Web", version);
});
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddAuthorizationCore();
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

//repository
builder.Services.AddScoped<IStoreOutletRepository, StoreOutletRepository>();
builder.Services.AddScoped<IProductServicesRepository, ProductServicesRepository>();
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IOutletRepository, OutletRepository>();
builder.Services.AddScoped<IStaffRepository, StaffRepository>();

builder.Services.AddScoped(sp =>
{
    var handler = new System.Net.Http.HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
        {
            if (message.RequestUri != null && (
                message.RequestUri.Host == "localhost" ||
                message.RequestUri.Host == "127.0.0.1" ||
                message.RequestUri.Host == "60.49.248.21" ||
                message.RequestUri.Host.StartsWith("192.168.") ||
                message.RequestUri.Host.StartsWith("10.")))
            {
                return true;
            }
            return errors == System.Net.Security.SslPolicyErrors.None;
        }
    };
    return new System.Net.Http.HttpClient(handler);
});

// Dedicated WAHA client: do not reuse the business API client's headers or TLS handler.
builder.Services.AddSingleton(new WahaOptions
{
    BaseUrl = builder.Configuration["Waha:BaseUrl"] ?? "http://127.0.0.1:3000",
    ApiKey = builder.Configuration["Waha:ApiKey"] ?? string.Empty,
    SessionName = builder.Configuration["Waha:SessionName"] ?? "waha-56h4txkr1i-wa1"
});
builder.Services.AddHttpClient<IWahaVerificationSender, WahaVerificationSender>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IMemberVerificationService, MemberVerificationService>();

//get base url to be reused in the API client
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"]
                 ?? "https://ebisoftware.com.my:5014/";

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

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAntiforgery();
app.MapMemberVerification();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(SenangMemberApp.Shared._Imports).Assembly);

app.MapGet("/api/app-version", async (IAppVersionService versionService) =>
{
    var versionInfo = await versionService.GetLatestVersionInfoAsync();
    return Results.Ok(new
    {
        platform = versionService.GetPlatform(),
        currentVersion = versionService.GetCurrentVersion(),
        latestVersion = versionInfo?.web_latest_version ?? string.Empty,
        isUpdateAvailable = await versionService.IsUpdateAvailableAsync()
    });
});

app.Run();
