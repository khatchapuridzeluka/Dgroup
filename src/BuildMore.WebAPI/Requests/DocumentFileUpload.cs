namespace BuildMore.WebAPI.Requests;

public record DocumentFileUpload
{
    public IFormFile? File { get; init; }
    public Guid GroupId { get; init; }
    public Guid? UnitId { get; init; }
}
