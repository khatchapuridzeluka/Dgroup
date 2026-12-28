using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Models;

namespace BuildMore.Tests.Application.Fakes;

/// <summary>"Hears" the recording's bytes as UTF-8 text; empty bytes cannot be understood.</summary>
public class FakeSpeechToText : ISpeechToText
{
    public bool IsConfigured { get; set; } = true;

    public Task<string> TranscribeAsync(MediaFile recording, CancellationToken cancellationToken = default)
    {
        return recording.Content.Length == 0
            ? throw new SpeechToTextException("Nothing to hear.")
            : Task.FromResult(System.Text.Encoding.UTF8.GetString(recording.Content));
    }
}
