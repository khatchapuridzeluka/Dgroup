using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.Models;
using BuildMore.Domain.Documents;
using BuildMore.Domain.Sales;

namespace BuildMore.Application.Services;

public class DocumentService : IDocumentService
{
    public const long MaxFileSize = 50 * 1024 * 1024;

    private readonly IDocumentGroupStore _groups;
    private readonly IDocumentStore _documents;
    private readonly IDocumentFiles _files;
    private readonly IUnitStore _units;
    private readonly IProjectStore _projects;

    public DocumentService(IDocumentGroupStore groups, IDocumentStore documents, IDocumentFiles files, IUnitStore units, IProjectStore projects)
    {
        _groups = groups;
        _documents = documents;
        _files = files;
        _units = units;
        _projects = projects;
    }

    public async Task<IReadOnlyList<DocumentGroupResponse>> GetGroupsAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var counts = await _documents.CountByGroupAsync(projectId, cancellationToken);
        return (await _groups.GetAllAsync(projectId, cancellationToken))
            .Select(g => ToResponse(g, counts.GetValueOrDefault(g.Id)))
            .ToList();
    }

    public async Task<DocumentGroupResponse> AddGroupAsync(
        Guid projectId, DocumentGroupRequest request, CancellationToken cancellationToken = default)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        var name = await CheckGroupNameAsync(projectId, request.Name, Guid.Empty, cancellationToken);
        var position = await _groups.GetLastPositionAsync(projectId, cancellationToken) + 1;
        var group = new DocumentGroup(Guid.CreateVersion7(), projectId, position, name);
        _groups.Add(group);
        await _groups.SaveChangesAsync(cancellationToken);
        return ToResponse(group, 0);
    }

    public async Task<DocumentGroupResponse> RenameGroupAsync(
        Guid id, DocumentGroupRequest request, CancellationToken cancellationToken = default)
    {
        var group = await FindGroupAsync(id, cancellationToken);
        group.Rename(await CheckGroupNameAsync(group.ProjectId, request.Name, id, cancellationToken));
        await _groups.SaveChangesAsync(cancellationToken);
        var counts = await _documents.CountByGroupAsync(group.ProjectId, cancellationToken);
        return ToResponse(group, counts.GetValueOrDefault(id));
    }

    public async Task DeleteGroupAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var group = await FindGroupAsync(id, cancellationToken);
        group.Delete();
        await _groups.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DocumentResponse>> GetAllAsync(
        Guid projectId, Guid? groupId, Guid? unitId, string? search, CancellationToken cancellationToken = default)
    {
        var documents = await _documents.GetAllAsync(projectId, groupId, unitId, search?.Trim(), cancellationToken);
        var units = (await _units.GetAllAsync(projectId, cancellationToken)).ToDictionary(u => u.Id);
        return documents.Select(d => ToResponse(d, units)).ToList();
    }

    public async Task<DocumentResponse> UploadAsync(Guid projectId, DocumentUpload upload, CancellationToken cancellationToken = default)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        var fileName = Path.GetFileName(upload.FileName.Replace('\\', '/')).Trim();
        if (upload.Size <= 0 || fileName.Length == 0)
        {
            throw new InvalidRequestException(ErrorCode.FileMissing, "Choose a file.");
        }

        if (upload.Size > MaxFileSize)
        {
            throw new InvalidRequestException(ErrorCode.FileTooLarge, $"A file may have at most {MaxFileSize / 1024 / 1024} MB.");
        }

        var kind = DocumentKinds.Of(fileName)
            ?? throw new InvalidRequestException(ErrorCode.FileTypeNotAllowed, $"Files like {fileName} cannot be kept.");
        if (fileName.Length > Document.MaxFileNameLength)
        {
            fileName = DocumentKinds.NameOf(fileName)[..(Document.MaxFileNameLength - 10)] + Path.GetExtension(fileName);
        }

        var group = await FindGroupAsync(upload.GroupId, cancellationToken);
        if (group.ProjectId != projectId)
        {
            throw new RecordNotFoundException($"Group {upload.GroupId} is not in project {projectId}.");
        }

        var unit = await FindUnitAsync(projectId, upload.UnitId, cancellationToken);
        var document = new Document(Guid.CreateVersion7(), projectId, group.Id, fileName, kind.ContentType, upload.Size, unit?.Id);
        if (document.Name.Length > Document.MaxNameLength)
        {
            document.Edit(document.Name[..Document.MaxNameLength], group.Id, unit?.Id);
        }

        await _files.SaveAsync(document.Id, upload.Content, cancellationToken);
        _documents.Add(document);
        await _documents.SaveChangesAsync(cancellationToken);
        return ToResponse(document, unit is null ? [] : new Dictionary<Guid, Unit> { [unit.Id] = unit });
    }

    public async Task<DocumentResponse> UpdateAsync(Guid id, DocumentRequest request, CancellationToken cancellationToken = default)
    {
        var document = await FindAsync(id, cancellationToken);
        var name = Checks.Name(request.Name, Document.MaxNameLength);
        var group = await FindGroupAsync(request.GroupId, cancellationToken);
        if (group.ProjectId != document.ProjectId)
        {
            throw new RecordNotFoundException($"Group {request.GroupId} is not in the document's project.");
        }

        var unit = await FindUnitAsync(document.ProjectId, request.UnitId, cancellationToken);
        document.Edit(name, group.Id, unit?.Id);
        await _documents.SaveChangesAsync(cancellationToken);
        return ToResponse(document, unit is null ? [] : new Dictionary<Guid, Unit> { [unit.Id] = unit });
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await FindAsync(id, cancellationToken);
        document.Delete();
        await _documents.SaveChangesAsync(cancellationToken);
    }

    public async Task<DocumentFile> GetFileAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await FindAsync(id, cancellationToken);
        var content = _files.OpenRead(document.Id) ?? throw new RecordNotFoundException($"The file of document {id} is missing.");
        return new DocumentFile
        {
            Content = content,
            ContentType = document.ContentType,
            FileName = document.FileName,
            OpensInBrowser = DocumentKinds.OpensInBrowser(document.ContentType),
        };
    }

    private static DocumentGroupResponse ToResponse(DocumentGroup group, int documents)
    {
        return new DocumentGroupResponse { Id = group.Id, Name = group.Name, DocumentCount = documents };
    }

    private static DocumentResponse ToResponse(Document document, IReadOnlyDictionary<Guid, Unit> units)
    {
        var unit = document.UnitId is { } unitId ? units.GetValueOrDefault(unitId) : null;
        return new DocumentResponse
        {
            Id = document.Id,
            GroupId = document.GroupId,
            Name = document.Name,
            FileName = document.FileName,
            ContentType = document.ContentType,
            Size = document.Size,
            OpensInBrowser = DocumentKinds.OpensInBrowser(document.ContentType),
            UnitId = unit?.Id,
            UnitTitle = unit?.Title,
            UploadedAt = document.CreatedAt,
            UploadedBy = document.CreatedBy,
        };
    }

    private async Task<string> CheckGroupNameAsync(Guid projectId, string? value, Guid exceptId, CancellationToken cancellationToken)
    {
        var name = Checks.Name(value, DocumentGroup.MaxNameLength);
        var existing = await _groups.GetAllAsync(projectId, cancellationToken);
        if (existing.Any(g => g.Id != exceptId && string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidRequestException(ErrorCode.NameTaken, $"There is already a group called {name}.");
        }

        return name;
    }

    private async Task<DocumentGroup> FindGroupAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _groups.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Group {id} does not exist.");
    }

    private async Task<Document> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _documents.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Document {id} does not exist.");
    }

    private async Task<Unit?> FindUnitAsync(Guid projectId, Guid? unitId, CancellationToken cancellationToken)
    {
        if (unitId is not { } id)
        {
            return null;
        }

        var unit = await _units.FindAsync(id, cancellationToken);
        return unit is not null && unit.ProjectId == projectId ? unit : throw new RecordNotFoundException($"Unit {id} does not exist.");
    }
}
