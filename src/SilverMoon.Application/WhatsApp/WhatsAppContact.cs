namespace SilverMoon.Application.WhatsApp;

public class WhatsAppContact
{
    /// <summary>The number with its country code, e.g. 995599123456; spaces, + and dashes are ignored.</summary>
    public string Number { get; set; } = "";

    /// <summary>The name the history shows for this person's questions.</summary>
    public string Name { get; set; } = "";
}
