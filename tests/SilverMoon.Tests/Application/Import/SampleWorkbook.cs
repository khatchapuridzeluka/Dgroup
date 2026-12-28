using SilverMoon.Application.Models;

namespace SilverMoon.Tests.Application.Import;

/// <summary>A small workbook with the company's layout and invented people, with one of each oddity the real one has.</summary>
public static class SampleWorkbook
{
    public static Workbook Create()
    {
        return new Workbook { Sheets = [Journal(), Money(), Sales(), Register(), Sums()] };
    }

    private static WorkbookSheet Journal()
    {
        return new SheetBuilder("ანგარიში")
            .Row(2, null, "ბანკი", "მასალის დასახელება", "კომპანია", "გასავალი", "გასავალი", "გასავალი", "გასავალი ლარი")
            .Row(3, null, null, null, null, "ლარში", "დოლარი", "არასამშენებლო", "არასამშენებლო")
            .Row(4, null, null, null, null, 9_190, 4_000, 45_000, 1_231)
            .Row(5, null, null, "პროექტი", "გეოლოგი", null, null, null, 1_500)
            .Row(6, "14.01.2026", null, "ალმატურა", "28ტ", 5_000)
            .Row(7, null, null, "წებოცემენტი", 70, 485, null, null, null, null, null, null, "485ლ თორნიკე")
            .Row(8, null, null, "ხელფასი", "დღიური მუშა", 140, null, null, 3_000)
            .Row(9, null, null, "საპენსიო")
            .Row(10, "29.02.2026", null, "მანქანა", null, 565)
            .Row(11, "31.01.2026", null, "ფიცარი")
            .Row(12, "16.02.26", null, "გაზი", null, 3_000)
            .Row(13, null, null, "მე 2 სართული", "60.4კვ. მოიტანა", null, null, 1_000)
            .Row(14, null, null, "თორნიკეს", null, null, null, 15_000)
            .Row(15, "20.02.2026", null, "ბერიძემ", null, null, null, 9_000)
            .Row(16, null, null, "კომერციული", "36კვ", null, null, 20_000)
            .Row(17, null, null, "მე 3 სართული", "60კვ", null, null, null, 500)
            .Row(18, null, null, "ნოტარიუსი", null, null, null, null, 231)
            .Row(19, null, null, "ვიტრაჟები", null, null, 4_000)
            .Build();
    }

    private static WorkbookSheet Money()
    {
        return new SheetBuilder("Sheet3")
            .Row(2, null, "ხარჯი", "გელა", "დათუჩი", "ბანკი", null, null, null, "გასტუმრება პროცენტი", null, "პროცენტი")
            .Row(4, null, null, 100_000, 0, 165_000, null, null, null, 4_000, 500, 1_000)
            .Row(5, "არქიტექტორი", 26_000, 100_000, 50_000, 200_000, null, null, null, 4_000, 500, 1_000, "კრედო")
            .Row(6, "დღგ", 300_000, null, -50_000, -35_000)
            .Build();
    }

    private static WorkbookSheet Sales()
    {
        var sheet = new SheetBuilder("განშლა2")
            .Set("G4", "მესხის  ქუჩა   19").Set("I4", "ს/კ 03.01.23.084")
            .Set("C7", "ავტოსადგომი").Set("F7", 4).Set("G7", "შპს.დ გრუპი").Set("I7", 8_000)
            .Set("C9", "კომერციული").Set("E9", 300).Set("I9", 240_000)
            .Set("N3", "ბინა").Set("O3", 130_000).Set("O4", 60_185).Set("O5", 69_815)
            .Set("S2", "ბანკში").Set("S3", 30_000).Set("T3", "ანა 60.44").Set("S5", 260).Set("S6", 30_260);
        return sheet
            .Row(11, 598_111_222, null, "ბინა N1", null, 60.44, "კვ", null, null, 48_000, "ანაბერიძე", 1_000, 39_000, "დასრულდა")
            .Row(12, null, null, "ბინა N2", null, 44.4, "კვ", null, null, 35_520)
            .Row(13, null, null, "ბინა N3", null, 60.44, "კვ", null, null, 50_000, "ლევან ბერიძე", 9_000, null, 185, "იპოთეკა", null, null, null, 258_598)
            .Row(14, null, null, "ბინა N4", null, null, "კვ", null, null, null, "თორნიკე(65.7კვ)", "დასრულდა")
            .Row(15, null, null, "ბინა N5", null, 60.45, "კვ", null, null, 32_000, "გიგა", 11_000)
            .Row(18, 551_111_222, "კომეციული", "N=1", null, 36.5, "კვ", null, null, 36_500, "თემური", 20_000)
            .Row(20, null, "კომუნალური", 60.44, "ბინა N1", "ანა", 3_150, null, 21_585, "აპრილი", null, 2_610, null, null, "N1", "გიგა(ბინა5)")
            .Row(21, null, null, 60.44, "ბინა N3", "ლევან", 3_150, null, null, null, null, null, null, null, "N2")
            .Row(22, null, null, 65.7, "ბინა N4", "თორნიკე")
            .Row(23, null, null, 60.45, "ბინა N5", "გიგა", null, 1)
            .Row(24, null, 1, "კომერციული", null, null, 3_000)
            .Row(26, null, null, null, null, null, 9_300, null, 21_585, null, null, 2_610)
            .Row(27, null, null, null, null, null, 2_600)
            .Row(28, null, null, null, null, null, 6_700)
            .Build();
    }

    private static WorkbookSheet Register()
    {
        return new SheetBuilder("Sheet1")
            .Row(3, null, "კომერციული", "N1", "თეიმურაზ ლომიძე", 36.7, 36_700, 20_000, 16_500, "გაფორმებული")
            .Row(4, null, "კომერციული", "N2", null, 100)
            .Row(7, null, "ბინა", "N1", "ანა ბერიძე", 60.44, 48_000)
            .Row(8, null, "ბინა", "N2", null, 44.4)
            .Row(9, null, "ბინა", "N3", "ნინო კაპანაძე", 60.44, 50_000, null, null, "გაფორმებული", null, 39_286)
            .Row(10, null, "ბინა", "N4", null, 65.7)
            .Row(11, null, "ბინა", "N5", "გიგა მელაძე", 60.45)
            .Row(13, null, null, null, null, null, null, null, null, null, null, 39_286)
            .Row(14, null, null, null, null, null, null, null, null, null, null, 30_260)
            .Row(15, null, null, null, null, null, null, null, null, null, null, 69_546)
            .Row(16, null, null, null, null, null, null, null, null, null, null, 30_454)
            .Build();
    }

    private static WorkbookSheet Sums()
    {
        return new SheetBuilder("Sheet2")
            .Set("E2", "აივანი").Set("D3", "კაფელი").Set("F3", 240).Set("D4", "ფუგა").Set("F4", 20).Set("D5", "ჯამი").Set("F5", 260)
            .Set("H3", "საერთო").Set("I3", 260).Set("H4", "ვალის მოკლება").Set("J4", 100).Set("H5", "დარჩა").Set("I5", 160)
            .Build();
    }
}
