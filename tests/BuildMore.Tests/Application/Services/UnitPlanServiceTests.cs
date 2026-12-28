using System.Text;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Services;
using BuildMore.Tests.Application.Fakes;

namespace BuildMore.Tests.Application.Services;

public class UnitPlanServiceTests
{
    private readonly FakeData _data = new();
    private readonly FakePictureReader _reader = new();
    private readonly FakeTimeProvider _time = new();
    private readonly UnitPlanService _service;

    public UnitPlanServiceTests()
    {
        _service = new UnitPlanService(new FakeUnitStore(_data), new FakeDealStore(_data), new FakeUnitPlanStore(_data), _reader, _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Upload_KeepsTheFile_AndAPreview_AndMarksTheUnit()
    {
        var unit = _data.AddUnit(10);
        var file = Encoding.ASCII.GetBytes("PNG plan of 10");

        var response = await _service.UploadAsync(unit.Id, file, Token);
        var original = await _service.GetAsync(unit.Id, original: true, Token);
        var preview = await _service.GetAsync(unit.Id, original: false, Token);

        Assert.Equal(_time.Now, response.PlanAt);
        Assert.Equal(_time.Now, unit.PlanAt);
        Assert.Equal(UnitPlanService.PreviewSize, _reader.AskedSize);
        Assert.Equal(file, original.Content);
        Assert.Equal(file.Reverse(), preview.Content);
        Assert.Equal(("image/png", "image/webp"), (original.ContentType, preview.ContentType));
        Assert.Equal(1, _data.Saves);
    }

    [Fact]
    public async Task Upload_Again_ReplacesThePlan_AndItsTime()
    {
        var unit = _data.AddUnit(10);
        await _service.UploadAsync(unit.Id, Encoding.ASCII.GetBytes("PNG first"), Token);
        _time.Now = _time.Now.AddHours(1);

        await _service.UploadAsync(unit.Id, Encoding.ASCII.GetBytes("PNG second"), Token);

        Assert.Equal("PNG second", Encoding.ASCII.GetString(Assert.Single(_data.Plans).Original));
        Assert.Equal(_time.Now, unit.PlanAt);
    }

    [Fact]
    public async Task Upload_RefusesAnEmptyFile_AndOneThatIsNoPicture()
    {
        var unit = _data.AddUnit(10);

        var empty = await Assert.ThrowsAsync<InvalidRequestException>(() => _service.UploadAsync(unit.Id, [], Token));
        var text = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.UploadAsync(unit.Id, Encoding.ASCII.GetBytes("%PDF-1.7"), Token));

        Assert.Equal((ErrorCode.FileMissing, ErrorCode.PictureUnreadable), (empty.Code, text.Code));
        Assert.Empty(_data.Plans);
        Assert.Null(unit.PlanAt);
    }

    [Fact]
    public async Task Delete_RemovesThePlan_AndGetThenFindsNone()
    {
        var unit = _data.AddUnit(10);
        await _service.UploadAsync(unit.Id, Encoding.ASCII.GetBytes("PNG plan"), Token);

        var response = await _service.DeleteAsync(unit.Id, Token);

        Assert.Null(response.PlanAt);
        Assert.Empty(_data.Plans);
        await Assert.ThrowsAsync<RecordNotFoundException>(() => _service.GetAsync(unit.Id, original: false, Token));
    }

    [Fact]
    public async Task AnUnknownUnit_IsNotFound()
    {
        await Assert.ThrowsAsync<RecordNotFoundException>(
            () => _service.UploadAsync(Guid.CreateVersion7(), Encoding.ASCII.GetBytes("PNG plan"), Token));
    }
}
