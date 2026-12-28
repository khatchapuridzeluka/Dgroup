using BuildMore.Domain.Documents;

namespace BuildMore.Tests.Domain;

public class DocumentKindsTests
{
    [Theory]
    [InlineData("გეგმა.PDF", "application/pdf", true)]
    [InlineData("photo.jpeg", "image/jpeg", true)]
    [InlineData("ხარჯთაღრიცხვა.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", false)]
    [InlineData("plan.dwg", "application/acad", false)]
    public void Of_KnowsTheType_AndWhetherItOpens(string fileName, string contentType, bool opens)
    {
        var kind = DocumentKinds.Of(fileName);

        Assert.NotNull(kind);
        Assert.Equal((contentType, opens), (kind.ContentType, kind.OpensInBrowser));
        Assert.Equal(opens, DocumentKinds.OpensInBrowser(contentType));
    }

    [Theory]
    [InlineData("page.html")]
    [InlineData("drawing.svg")]
    [InlineData("setup.exe")]
    [InlineData("no-extension")]
    public void Of_RefusesFiles_ThatCouldRunInTheBrowser_OrAreUnknown(string fileName)
    {
        Assert.Null(DocumentKinds.Of(fileName));
    }

    [Theory]
    [InlineData("ნებართვა 2026.pdf", "ნებართვა 2026")]
    [InlineData(".pdf", ".pdf")]
    public void NameOf_DropsTheExtension(string fileName, string expected)
    {
        Assert.Equal(expected, DocumentKinds.NameOf(fileName));
    }
}
