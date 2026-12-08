namespace Dgroup.WebAPI.Requests;

public record WorkbookUpload
{
    public IFormFile? File { get; init; }
}
