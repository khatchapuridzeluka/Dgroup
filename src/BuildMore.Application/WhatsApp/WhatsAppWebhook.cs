using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BuildMore.Application.WhatsApp;

/// <summary>Reads what Meta sends to the webhook: the check of the address, the signature and the messages.</summary>
public class WhatsAppWebhook(WhatsAppSettings settings)
{
    private const string SignaturePrefix = "sha256=";

    /// <summary>The challenge to send back when Meta checks the address with the right token, otherwise null.</summary>
    public string? Verify(string? mode, string? token, string? challenge)
    {
        var expected = settings.VerifyToken;
        return mode == "subscribe" && !string.IsNullOrEmpty(expected) && !string.IsNullOrEmpty(challenge) && token is not null
               && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(expected))
            ? challenge
            : null;
    }

    /// <summary>Whether the body was signed with the app secret, as the X-Hub-Signature-256 header says.</summary>
    public bool IsSigned(byte[] body, string? signature)
    {
        if (string.IsNullOrEmpty(settings.AppSecret) || signature is null || !signature.StartsWith(SignaturePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        byte[] given;
        try
        {
            given = Convert.FromHexString(signature[SignaturePrefix.Length..]);
        }
        catch (FormatException)
        {
            return false;
        }

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(settings.AppSecret), body);
        return CryptographicOperations.FixedTimeEquals(expected, given);
    }

    /// <summary>The messages in a notification; delivery and read receipts and anything unreadable give none.</summary>
    public IReadOnlyList<WhatsAppMessage> Read(byte[] body)
    {
        var messages = new List<WhatsAppMessage>();
        try
        {
            using var document = JsonDocument.Parse(body);
            foreach (var entry in Items(document.RootElement, "entry"))
            {
                foreach (var change in Items(entry, "changes"))
                {
                    if (!change.TryGetProperty("value", out var value))
                    {
                        continue;
                    }

                    foreach (var message in Items(value, "messages"))
                    {
                        var id = Text(message, "id");
                        var from = WhatsAppNumbers.Digits(Text(message, "from"));
                        var type = Text(message, "type");
                        if (id is null || from.Length == 0 || type is null)
                        {
                            continue;
                        }

                        var text = type == "text" && message.TryGetProperty("text", out var content) ? Text(content, "body") : null;
                        var audio = type == "audio" && message.TryGetProperty("audio", out var recording) ? Text(recording, "id") : null;
                        var button = type == "interactive" && message.TryGetProperty("interactive", out var reply)
                                     && reply.ValueKind == JsonValueKind.Object && reply.TryGetProperty("button_reply", out var pressed)
                            ? Text(pressed, "id")
                            : null;
                        messages.Add(new WhatsAppMessage
                        {
                            Id = id, From = from, Type = type, Text = text, AudioId = audio, ButtonId = button,
                        });
                    }
                }
            }
        }
        catch (JsonException)
        {
            return [];
        }

        return messages;
    }

    private static IEnumerable<JsonElement> Items(JsonElement element, string name)
    {
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var items) && items.ValueKind == JsonValueKind.Array
            ? items.EnumerateArray()
            : [];
    }

    private static string? Text(JsonElement element, string name)
    {
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }
}
