using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Dgroup.Application.Exceptions;
using Dgroup.Application.Interfaces;
using Dgroup.Application.WhatsApp;
using Microsoft.Extensions.Logging;

namespace Dgroup.Infrastructure.WhatsApp;

/// <summary>Sends through Meta's WhatsApp Cloud API, as the business phone number in the settings.</summary>
public class WhatsAppCloudSender(HttpClient http, WhatsAppSettings settings, ILogger<WhatsAppCloudSender> logger) : IWhatsAppSender
{
    public async Task SendTextAsync(string to, string text, CancellationToken cancellationToken = default)
    {
        var body = new Dictionary<string, object>
        {
            ["messaging_product"] = "whatsapp",
            ["recipient_type"] = "individual",
            ["to"] = to,
            ["type"] = "text",
            ["text"] = new Dictionary<string, object> { ["preview_url"] = false, ["body"] = text },
        };
        using var response = await PostAsync(body, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var problem = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new WhatsAppException($"WhatsApp refused the message ({(int)response.StatusCode}): {Shorten(problem)}");
        }
    }

    public async Task ShowTypingAsync(string messageId, CancellationToken cancellationToken = default)
    {
        var body = new Dictionary<string, object>
        {
            ["messaging_product"] = "whatsapp",
            ["status"] = "read",
            ["message_id"] = messageId,
            ["typing_indicator"] = new Dictionary<string, object> { ["type"] = "text" },
        };
        try
        {
            using var response = await PostAsync(body, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogInformation("WhatsApp did not show the typing indicator ({Status}).", (int)response.StatusCode);
            }
        }
        catch (HttpRequestException ex)
        {
            logger.LogInformation("WhatsApp did not show the typing indicator: {Problem}", ex.Message);
        }
    }

    private static string Shorten(string text)
    {
        return text.Length <= 500 ? text : text[..500];
    }

    private async Task<HttpResponseMessage> PostAsync(Dictionary<string, object> body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{settings.PhoneNumberId}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        try
        {
            return await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new WhatsAppException("WhatsApp could not be reached.", ex);
        }
    }
}
