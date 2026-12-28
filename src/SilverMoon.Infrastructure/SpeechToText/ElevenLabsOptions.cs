namespace SilverMoon.Infrastructure.SpeechToText;

public class ElevenLabsOptions
{
    public const string SectionName = "ElevenLabs";

    public string? ApiKey { get; set; }

    public string Model { get; set; } = "scribe_v2";

    /// <summary>The language of the recordings, ISO 639-1; empty lets ElevenLabs guess it.</summary>
    public string? LanguageCode { get; set; } = "ka";

    public string ApiUrl { get; set; } = "https://api.elevenlabs.io/v1/";
}
