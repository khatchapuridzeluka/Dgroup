using System.Net.Http.Headers;
using System.Text.Json;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;

namespace SilverMoon.Infrastructure.SpeechToText;

/// <summary>ElevenLabs Scribe, which reads Georgian well. Each recording is a paid call.</summary>
public class ElevenLabsSpeechToText(HttpClient http, ElevenLabsOptions options) : ISpeechToText
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.ApiKey);

    public async Task<string> TranscribeAsync(MediaFile recording, CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(options.Model), "model_id");
        if (!string.IsNullOrWhiteSpace(options.LanguageCode))
        {
            form.Add(new StringContent(options.LanguageCode), "language_code");
        }

        form.Add(new StringContent("false"), "tag_audio_events");
        var file = new ByteArrayContent(recording.Content);
        if (MediaTypeHeaderValue.TryParse(recording.MimeType, out var type))
        {
            file.Headers.ContentType = type;
        }

        form.Add(file, "file", "voice" + Extension(recording.MimeType));
        using var request = new HttpRequestMessage(HttpMethod.Post, "speech-to-text") { Content = form };
        request.Headers.Add("xi-api-key", options.ApiKey);
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new SpeechToTextException("ElevenLabs could not be reached.", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new SpeechToTextException($"ElevenLabs refused the recording ({(int)response.StatusCode}): {body[..Math.Min(body.Length, 300)]}");
            }

            using var result = JsonDocument.Parse(body);
            return result.RootElement.TryGetProperty("text", out var text) ? text.GetString() ?? "" : "";
        }
    }

    private static string Extension(string mimeType)
    {
        return mimeType switch
        {
            _ when mimeType.StartsWith("audio/ogg", StringComparison.OrdinalIgnoreCase) => ".ogg",
            _ when mimeType.StartsWith("audio/mpeg", StringComparison.OrdinalIgnoreCase) => ".mp3",
            _ when mimeType.StartsWith("audio/mp4", StringComparison.OrdinalIgnoreCase) => ".m4a",
            _ when mimeType.StartsWith("audio/aac", StringComparison.OrdinalIgnoreCase) => ".aac",
            _ when mimeType.StartsWith("audio/amr", StringComparison.OrdinalIgnoreCase) => ".amr",
            _ => ".ogg",
        };
    }
}
