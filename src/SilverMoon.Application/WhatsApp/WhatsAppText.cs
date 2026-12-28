namespace SilverMoon.Application.WhatsApp;

/// <summary>What the bot writes itself, in Georgian like the app.</summary>
internal static class WhatsAppText
{
    public const string OnlyText = "ჯერჯერობით მხოლოდ ტექსტურ და ხმოვან შეტყობინებებს ვკითხულობ. დამიწერე ან ჩამიწერე კითხვა.";

    public const string VoiceOff = "ხმოვან შეტყობინებებს ჯერ ვერ ვკითხულობ. დამიწერე კითხვა.";

    public const string VoiceNotUnderstood = "ხმოვანი შეტყობინება ვერ გავიგე. სცადე თავიდან ან დამიწერე.";

    public const string StartedOver = "დავიწყეთ ახალი საუბარი. რისი გაგება გინდა?";

    public const string LimitReached = "დღევანდელი კითხვების ლიმიტი ამოიწურა. ხვალ ისევ შეგიძლია მკითხო.";

    public const string NotConfigured = "ასისტენტი ჯერ არ არის ჩართული სერვერზე.";

    public const string Unavailable = "ასისტენტი ახლა ვერ პასუხობს. სცადე ცოტა ხანში.";

    public const string NoProject = "აპში ჯერ არცერთი პროექტი არ არის.";

    public const string TooLong = "შეტყობინება ძალიან გრძელია. დამიწერე უფრო მოკლედ.";

    public const string SeeInApp = "აპში:";

    public static readonly string[] StartOverWords = ["ახალი", "new", "/new"];
}
