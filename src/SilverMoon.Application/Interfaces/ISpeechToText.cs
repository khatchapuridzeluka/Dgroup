using SilverMoon.Application.Models;

namespace SilverMoon.Application.Interfaces;

/// <summary>Turns a recording into text. Throws <see cref="Exceptions.SpeechToTextException"/> when it cannot.</summary>
public interface ISpeechToText
{
    bool IsConfigured { get; }

    Task<string> TranscribeAsync(MediaFile recording, CancellationToken cancellationToken = default);
}
