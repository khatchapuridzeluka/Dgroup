using SilverMoon.Application.Import;

namespace SilverMoon.Tests.Application.Import;

public class BuyerCluesTests
{
    [Theory]
    [InlineData("მე-3 სართული53კვ გაიყიდა", 3, 53)]
    [InlineData("მე-2.ს.53კვ კობა", 2, 53)]
    [InlineData("მე-2ს,44.4კვ გიორგი", 2, 44.4)]
    [InlineData("მე 2 სართული 60,44კვ", 2, 60.44)]
    [InlineData("მე 2 სართული  55.9გულნაზიმ", 2, 55.9)]
    [InlineData("ლელამ მე4 სარ.60.44", 4, 60.44)]
    [InlineData("მეორე სართულმა 71.6კვ", 2, 71.6)]
    [InlineData("დადიანმა მეოთხე 71.6", 4, 71.6)]
    public void FloorAndArea_AreReadHoweverTheyAreWritten(string text, int floor, decimal area)
    {
        var clues = BuyerClues.Read(text);

        Assert.Equal(floor, clues.Floor);
        Assert.Equal([area], clues.Areas);
    }

    [Theory]
    [InlineData("მესხის ადგილი შეძენა მაია")]
    [InlineData("არქიტექტორი")]
    [InlineData("თორნიკეს")]
    [InlineData("41 ე დადგენილება")]
    public void AnExpense_IsNotAboutAUnit(string text)
    {
        Assert.False(BuyerClues.Read(text).IsAboutUnit);
    }

    [Theory]
    [InlineData("დანელიამ", "ნოდარ დანელია", true)]
    [InlineData("დადიანმა", "ზურაბ დადიანი", true)]
    [InlineData("გულნაზიმ", "გულნარა", true)]
    [InlineData("მარიამი", "მარინა", true)]
    [InlineData("ლელამ", "ლელა თევდორაძე", true)]
    [InlineData("თორნიკეს", "თორნიკე", false)]
    [InlineData("კობა", "გიორგი", false)]
    public void AWord_MentionsABuyer_UnlessTheMoneyWentToThem(string word, string buyer, bool expected)
    {
        Assert.Equal(expected, PersonNames.Mentions(word, buyer));
    }
}
