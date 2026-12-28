using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SilverMoon.Application.Tools;

public partial class CalculatorTools
{
    private readonly ChatContext _context;

    public CalculatorTools(ChatContext context)
    {
        _context = context;
    }

    [AgentTool("calculate")]
    [Description(
        "Works out an arithmetic expression exactly: + - * / and brackets, with a dot for decimals and no thousands separators, "
        + "for example (89.3 * 800) - 5000. Use it for every sum, difference, product, share or average, instead of working it "
        + "out yourself.")]
    public string Calculate([Description("The expression, for example 89.3 * 800")] string expression)
    {
        if (!_context.TryCall("calculate"))
        {
            return ToolText.TooManyCalls;
        }

        var text = expression?.Trim() ?? "";
        if (text.Length is 0 or > 200 || !Arithmetic().IsMatch(text))
        {
            return "Not run: use only numbers with a dot for decimals, + - * / and brackets.";
        }

        try
        {
            using var table = new DataTable { Locale = CultureInfo.InvariantCulture };
            var result = Convert.ToDecimal(table.Compute(text, null), CultureInfo.InvariantCulture);
            return $"{text} = {Math.Round(result, 4).ToString("#,0.####", CultureInfo.InvariantCulture)}";
        }
        catch (Exception ex) when (ex is EvaluateException or SyntaxErrorException or OverflowException or DivideByZeroException
                                       or InvalidCastException)
        {
            return $"Not run: the expression could not be worked out ({ex.Message}).";
        }
    }

    [GeneratedRegex(@"^[0-9.+\-*/()\s]+$")]
    private static partial Regex Arithmetic();
}
