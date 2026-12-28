namespace BuildMore.WebAPI.Requests;

public record PlanUpload
{
    public IFormFile? File { get; init; }
}
