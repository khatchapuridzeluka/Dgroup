using BuildMore.Application.Contracts;
using BuildMore.Application.Models;

namespace BuildMore.Application.Interfaces.Services;

public interface IDocumentService
{
    Task<IReadOnlyList<DocumentGroupResponse>> GetGroupsAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<DocumentGroupResponse> AddGroupAsync(Guid projectId, DocumentGroupRequest request, CancellationToken cancellationToken = default);

    Task<DocumentGroupResponse> RenameGroupAsync(Guid id, DocumentGroupRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a group; its documents go with it and come back with it.</summary>
    Task DeleteGroupAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DocumentResponse>> GetAllAsync(
        Guid projectId, Guid? groupId, Guid? unitId, string? search, CancellationToken cancellationToken = default);

    Task<DocumentResponse> UploadAsync(Guid projectId, DocumentUpload upload, CancellationToken cancellationToken = default);

    Task<DocumentResponse> UpdateAsync(Guid id, DocumentRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DocumentFile> GetFileAsync(Guid id, CancellationToken cancellationToken = default);
}
