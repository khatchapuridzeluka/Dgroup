using System.Text;
using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Models;
using BuildMore.Application.Services;
using BuildMore.Tests.Application.Fakes;

namespace BuildMore.Tests.Application.Services;

public class DocumentServiceTests
{
    private readonly FakeData _data = new();
    private readonly FakeDocumentFiles _files = new();
    private readonly DocumentService _service;

    public DocumentServiceTests()
    {
        _service = new DocumentService(
            new FakeDocumentGroupStore(_data), new FakeDocumentStore(_data), _files, new FakeUnitStore(_data), new FakeProjectStore(_data));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Groups_AreMadeAndRenamed_WithUniqueNames()
    {
        var plans = await _service.AddGroupAsync(_data.Project.Id, new DocumentGroupRequest { Name = " გეგმები " }, Token);
        await _service.AddGroupAsync(_data.Project.Id, new DocumentGroupRequest { Name = "კონტრაქტები" }, Token);

        var taken = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.RenameGroupAsync(plans.Id, new DocumentGroupRequest { Name = "კონტრაქტები" }, Token));
        var renamed = await _service.RenameGroupAsync(plans.Id, new DocumentGroupRequest { Name = "სამშენებლო გეგმები" }, Token);
        var groups = await _service.GetGroupsAsync(_data.Project.Id, Token);

        Assert.Equal(ErrorCode.NameTaken, taken.Code);
        Assert.Equal("სამშენებლო გეგმები", renamed.Name);
        Assert.Equal(["სამშენებლო გეგმები", "კონტრაქტები"], groups.Select(g => g.Name));
    }

    [Fact]
    public async Task Upload_KeepsTheFile_UnderTheDocumentsId_AndNamesItAfterTheFile()
    {
        var group = _data.AddDocumentGroup("გეგმები");
        var unit = _data.AddUnit(8);
        var content = Encoding.UTF8.GetBytes("%PDF plan");

        var document = await _service.UploadAsync(_data.Project.Id, Upload(group.Id, @"C:\fakepath\ბინა 8 გეგმა.pdf", content, unit.Id), Token);
        var file = await _service.GetFileAsync(document.Id, Token);
        using var read = new MemoryStream();
        await file.Content.CopyToAsync(read, Token);

        Assert.Equal(("ბინა 8 გეგმა", "ბინა 8 გეგმა.pdf", "application/pdf"), (document.Name, document.FileName, document.ContentType));
        Assert.True(document.OpensInBrowser);
        Assert.Equal((unit.Id, unit.Title), (document.UnitId, document.UnitTitle));
        Assert.Equal(content, read.ToArray());
        Assert.Equal(content, _files.Files[document.Id]);
        Assert.Equal(1, (await _service.GetGroupsAsync(_data.Project.Id, Token))[0].DocumentCount);
    }

    [Fact]
    public async Task Upload_RefusesAnEmptyFile_OneTooLarge_AndKindsThatAreNotKept()
    {
        var group = _data.AddDocumentGroup("გეგმები");

        var empty = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.UploadAsync(_data.Project.Id, Upload(group.Id, "a.pdf", []), Token));
        var large = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.UploadAsync(_data.Project.Id, Upload(group.Id, "a.pdf", [1], size: DocumentService.MaxFileSize + 1), Token));
        var page = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.UploadAsync(_data.Project.Id, Upload(group.Id, "a.html", [1]), Token));

        Assert.Equal([ErrorCode.FileMissing, ErrorCode.FileTooLarge, ErrorCode.FileTypeNotAllowed], [empty.Code, large.Code, page.Code]);
        Assert.Empty(_data.Documents);
        Assert.Empty(_files.Files);
    }

    [Fact]
    public async Task Update_RenamesMovesAndLinks_AndAnotherProjectsUnitIsNotFound()
    {
        var plans = _data.AddDocumentGroup("გეგმები");
        var contracts = _data.AddDocumentGroup("კონტრაქტები");
        var unit = _data.AddUnit(3);
        var document = await _service.UploadAsync(_data.Project.Id, Upload(plans.Id, "scan.jpg", [1, 2]), Token);

        var updated = await _service.UpdateAsync(
            document.Id, new DocumentRequest { Name = "ხელშეკრულება", GroupId = contracts.Id, UnitId = unit.Id }, Token);
        await Assert.ThrowsAsync<RecordNotFoundException>(
            () => _service.UpdateAsync(document.Id, new DocumentRequest { Name = "x", GroupId = contracts.Id, UnitId = Guid.NewGuid() }, Token));

        Assert.Equal(("ხელშეკრულება", contracts.Id, unit.Id), (updated.Name, updated.GroupId, updated.UnitId));
        Assert.Single(await _service.GetAllAsync(_data.Project.Id, null, unit.Id, null, Token));
        Assert.Empty(await _service.GetAllAsync(_data.Project.Id, plans.Id, null, null, Token));
    }

    [Fact]
    public async Task DeletingAGroup_HidesItsDocuments_AndBringingItBack_ShowsThemAgain()
    {
        var group = _data.AddDocumentGroup("ნებართვები");
        var document = await _service.UploadAsync(_data.Project.Id, Upload(group.Id, "ნებართვა.pdf", [1]), Token);

        await _service.DeleteGroupAsync(group.Id, Token);
        var whileDeleted = await _service.GetAllAsync(_data.Project.Id, null, null, null, Token);
        await Assert.ThrowsAsync<RecordNotFoundException>(() => _service.GetFileAsync(document.Id, Token));
        group.Restore();

        Assert.Empty(whileDeleted);
        Assert.Single(await _service.GetAllAsync(_data.Project.Id, null, null, "ნებართ", Token));
        Assert.True(_files.Files.ContainsKey(document.Id));
    }

    private static DocumentUpload Upload(Guid groupId, string fileName, byte[] content, Guid? unitId = null, long? size = null)
    {
        return new DocumentUpload
        {
            GroupId = groupId,
            UnitId = unitId,
            FileName = fileName,
            Size = size ?? content.Length,
            Content = new MemoryStream(content),
        };
    }
}
