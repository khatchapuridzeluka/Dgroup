using SilverMoon.Application.Exceptions;

namespace SilverMoon.Application.Services;

/// <summary>The checks every form shares. Each returns the cleaned value or throws with the code the interface translates.</summary>
internal static class Checks
{
    private const decimal LargestAmount = 1_000_000_000;

    private static readonly DateOnly FirstDate = new(2000, 1, 1);
    private static readonly DateOnly LastDate = new(2100, 12, 31);

    public static string Name(string? value, int maxLength)
    {
        var name = (value ?? "").Trim();
        if (name.Length == 0)
        {
            throw new InvalidRequestException(ErrorCode.NameRequired, "A name is required.");
        }

        Length(name, maxLength);
        return name;
    }

    public static string Buyer(string? value, int maxLength)
    {
        var buyer = (value ?? "").Trim();
        if (buyer.Length == 0)
        {
            throw new InvalidRequestException(ErrorCode.BuyerRequired, "The buyer's name is required.");
        }

        Length(buyer, maxLength);
        return buyer;
    }

    public static void Length(string? value, int maxLength)
    {
        if (value is not null && value.Trim().Length > maxLength)
        {
            throw new InvalidRequestException(ErrorCode.TextTooLong, $"The text can have at most {maxLength} characters.");
        }
    }

    /// <summary>An amount that may be negative (money that came back) but not 0.</summary>
    public static decimal Amount(decimal value)
    {
        var amount = Cents(value);
        if (amount == 0 || Math.Abs(amount) > LargestAmount)
        {
            throw new InvalidRequestException(ErrorCode.AmountRequired, "An amount other than 0 is required.");
        }

        return amount;
    }

    public static decimal PositiveAmount(decimal value)
    {
        var amount = Amount(value);
        if (amount < 0)
        {
            throw new InvalidRequestException(ErrorCode.AmountRequired, "An amount above 0 is required.");
        }

        return amount;
    }

    /// <summary>A price, or another figure that may be missing but never negative.</summary>
    public static decimal? Price(decimal? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value < 0 || value > LargestAmount)
        {
            throw new InvalidRequestException(ErrorCode.PriceInvalid, "A price cannot be negative.");
        }

        return Cents(value.Value);
    }

    public static decimal? Percent(decimal? value)
    {
        if (value is < 0 or > 100)
        {
            throw new InvalidRequestException(ErrorCode.PercentInvalid, "A percentage is between 0 and 100.");
        }

        return value;
    }

    public static DateOnly? Date(DateOnly? value)
    {
        if (value is not null && (value < FirstDate || value > LastDate))
        {
            throw new InvalidRequestException(ErrorCode.DateInvalid, "The date is not valid.");
        }

        return value;
    }

    public static void Known<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new InvalidRequestException(ErrorCode.UnknownValue, $"Unknown {typeof(TEnum).Name}.");
        }
    }

    public static void Known<TEnum>(TEnum? value)
        where TEnum : struct, Enum
    {
        if (value is not null)
        {
            Known(value.Value);
        }
    }

    public static decimal Cents(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
