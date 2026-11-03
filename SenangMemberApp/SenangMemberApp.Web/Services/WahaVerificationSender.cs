using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace SenangMemberApp.Web.Services;

public sealed class WahaOptions
{
    public string BaseUrl { get; set; } = "http://127.0.0.1:3000";
    public string ApiKey { get; set; } = string.Empty;
    public string SessionName { get; set; } = string.Empty;
}

/// <summary>Uses the same WAHA sendText contract as AppointmentApp.</summary>
public interface IWahaVerificationSender
{
    Task SendAsync(string phone, string message, CancellationToken cancellationToken = default);
}

public sealed class WahaVerificationSender(HttpClient httpClient, WahaOptions options) : IWahaVerificationSender
{
    public static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone) || phone.Length > 64)
            throw new ArgumentException("Please enter a valid phone number including the country code.", nameof(phone));
        var number = Regex.Replace(phone.Trim(), @"[\s+()\-]", "");
        if (!Regex.IsMatch(number, @"^[1-9][0-9]{7,14}$"))
            throw new ArgumentException("Please enter a valid phone number including the country code.", nameof(phone));
        return number;
    }

    public async Task SendAsync(string phone, string message, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment) ||
            !string.IsNullOrEmpty(baseUri.UserInfo) ||
            string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.SessionName))
        {
            throw new InvalidOperationException("WhatsApp verification is not configured. Please contact support.");
        }

        var number = NormalizePhone(phone);

        var endpoint = new Uri(new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/"), "api/sendText");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new
            {
                session = options.SessionName,
                chatId = $"{number}@c.us",
                text = message
            })
        };
        request.Headers.Add("X-Api-Key", options.ApiKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // WAHA errors can contain request details, including the verification code.
            throw new HttpRequestException(
                $"Failed to send WhatsApp verification code (HTTP {(int)response.StatusCode}). Please try again.",
                null, response.StatusCode);
        }
    }
}
