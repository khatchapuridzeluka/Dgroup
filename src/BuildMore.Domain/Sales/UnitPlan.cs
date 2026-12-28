namespace BuildMore.Domain.Sales;

/// <summary>A unit's plan picture: the file as it was uploaded, and a lighter copy for showing it on a page.</summary>
public class UnitPlan
{
    private UnitPlan()
    {
    }

    public UnitPlan(Guid unitId)
    {
        UnitId = unitId;
    }

    public Guid UnitId { get; private set; }

    public byte[] Original { get; private set; } = [];

    public string OriginalType { get; private set; } = "";

    public byte[] Preview { get; private set; } = [];

    public string PreviewType { get; private set; } = "";

    public int Width { get; private set; }

    public int Height { get; private set; }

    public void Replace(byte[] original, string originalType, byte[] preview, string previewType, int width, int height)
    {
        Original = original;
        OriginalType = originalType;
        Preview = preview;
        PreviewType = previewType;
        Width = width;
        Height = height;
    }
}
