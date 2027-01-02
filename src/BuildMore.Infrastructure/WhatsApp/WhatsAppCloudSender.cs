using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Models;
using BuildMore.Application.WhatsApp;
using Microsoft.Extensions.Logging;

namespace BuildMore.Infrastructure.WhatsApp;

/// <summary>Sends through Meta's WhatsApp Cloud API, as the business phone number in the settings.</summary>
public class WhatsAppCloudSender(HttpClient http, WhatsAppSettings settings, ILogger<WhatsAppCloudSender> logger) : IWhatsAppSender
{
    public Task SendTextAsync(string to, string text, CancellationToken cancellationToken = default)
    {
        return SendMessageAsync(new Dictionary<string, object>
        {
            ["messaging_product"] = "whatsapp",
            ["recipient_type"] = "individual",
            ["to"] = to,
            ["type"] = "text",
            ["text"] = new Dictionary<string, object> { ["preview_url"] = false, ["body"] = text },
        }, cancellationToken);
    }

    public Task SendButtonsAsync(
        string to, string text, IReadOnlyList<WhatsAppButton> buttons, CancellationToken cancellationToken = default)
    {
        return SendMessageAsync(new Dictionary<string, object>
        {
            ["messaging_product"] = "whatsapp",
            ["recipient_type"] = "individual",
            ["to"] = to,
            ["type"] = "interactive",
            ["interactive"] = new Dictionary<string, object>
            {
                ["type"] = "button",
                ["body"] = new Dictionary<string, object> { ["text"] = text },
                ["action"] = new Dictionary<string, object>
                {
                    ["buttons"] = buttons
                        .Select(b => new Dictionary<string, object>
                        {
                            ["type"] = "reply", ["reply"] = new Dictionary<string, object> { ["id"] = b.Id, ["title"] = b.Title },
                        })
                        .ToList(),
                },
            },
        }, cancellationToken);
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
        catch (WhatsAppException ex)
        {
            logger.LogInformation("WhatsApp did not show the typing indicator: {Problem}", ex.Message);
        }
    }

    public async Task<MediaFile> DownloadAsync(string mediaId, CancellationToken cancellationToken = default)
    {
        string url;
        string mimeType;
        using (var request = new HttpRequestMessage(HttpMethod.Get, Uri.EscapeDataString(mediaId)))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
            using var response = await SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new WhatsAppException($"WhatsApp did not give the recording ({(int)response.StatusCode}).");
            }

            using var info = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            url = info.RootElement.TryGetProperty("url", out var link) ? link.GetString() ?? "" : "";
            mimeType = info.RootElement.TryGetProperty("mime_type", out var type) ? type.GetString() ?? "audio/ogg" : "audio/ogg";
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme != http.BaseAddress?.Scheme)
        {
            throw new WhatsAppException("WhatsApp gave no address for the recording.");
        }

        using var download = new HttpRequestMessage(HttpMethod.Get, address);
        download.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
        using var file = await SendAsync(download, cancellationToken);
        if (!file.IsSuccessStatusCode)
        {
            throw new WhatsAppException($"The recording could not be downloaded ({(int)file.StatusCode}).");
        }

        return new MediaFile { Content = await file.Content.ReadAsByteArrayAsync(cancellationToken), MimeType = mimeType };
    }

    private static string Shorten(string text)
    {
        return text.Length <= 500 ? text : text[..500];
    }

    private async Task SendMessageAsync(Dictionary<string, object> body, CancellationToken cancellationToken)
    {
        using var response = await PostAsync(body, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var problem = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new WhatsAppException($"WhatsApp refused the message ({(int)response.StatusCode}): {Shorten(problem)}");
        }
    }

    private async Task<HttpResponseMessage> PostAsync(Dictionary<string, object> body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{settings.PhoneNumberId}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return await SendAsync(request, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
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
