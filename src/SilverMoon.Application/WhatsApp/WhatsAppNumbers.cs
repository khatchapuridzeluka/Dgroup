namespace SilverMoon.Application.WhatsApp;

internal static class WhatsAppNumbers
{
    public static string Digits(string? number)
    {
        return new string((number ?? "").Where(char.IsAsciiDigit).ToArray());
    }
}
