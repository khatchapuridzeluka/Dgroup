namespace SilverMoon.Application.WhatsApp;

/// <summary>The WhatsApp Business connection, from the "WhatsApp" configuration section. Without all four keys it is off.</summary>
public class WhatsAppSettings
{
    public const string SectionName = "WhatsApp";

    /// <summary>The text chosen when the webhook was added in Meta's dashboard; Meta sends it back to prove the address.</summary>
    public string? VerifyToken { get; set; }

    /// <summary>The Meta app's secret, which signs every message Meta sends.</summary>
    public string? AppSecret { get; set; }

    /// <summary>The token answers are sent with.</summary>
    public string? AccessToken { get; set; }

    /// <summary>The ID of the business phone number answers are sent from.</summary>
    public string? PhoneNumberId { get; set; }

    /// <summary>The project the questions are about; the newest project when it is not set.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>The app's address, for the links under an answer, e.g. https://silvermoon.gradewise.ge; no links when it is not set.</summary>
    public string? AppUrl { get; set; }

    /// <summary>Meta's Graph API, with its version; only tests change it.</summary>
    public string ApiUrl { get; set; } = "https://graph.facebook.com/v23.0/";

    /// <summary>Who may write; a message from any other number is ignored.</summary>
    public List<WhatsAppContact> Contacts { get; set; } = [];

    public bool IsConfigured => !string.IsNullOrWhiteSpace(VerifyToken) && !string.IsNullOrWhiteSpace(AppSecret)
                                && !string.IsNullOrWhiteSpace(AccessToken) && !string.IsNullOrWhiteSpace(PhoneNumberId);

    public WhatsAppContact? Find(string number)
    {
        var digits = WhatsAppNumbers.Digits(number);
        return Contacts.FirstOrDefault(c => digits.Length > 0 && WhatsAppNumbers.Digits(c.Number) == digits);
    }
}
