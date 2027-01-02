using System.Globalization;

namespace BuildMore.Application.WhatsApp;

/// <summary>What a button under a draft does. The version is in it because old messages keep their buttons after the draft changes.</summary>
internal record DraftButton
{
    public const string Confirm = "confirm";
    public const string Discard = "discard";
    public const string Undo = "undo";

    private const string Prefix = "draft";

    public required string Action { get; init; }

    public required Guid DraftId { get; init; }

    public required int Version { get; init; }

    public static DraftButton? Read(string? id)
    {
        var parts = (id ?? "").Split(':');
        return parts is [Prefix, Confirm or Discard or Undo, _, _] && Guid.TryParse(parts[2], out var draftId)
            && int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var version)
            ? new DraftButton { Action = parts[1], DraftId = draftId, Version = version }
            : null;
    }

    public string ToId()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Prefix}:{Action}:{DraftId:N}:{Version}");
    }
}
