namespace ASPN.Net.SingleToken;

public record struct OutputSymbolId(int Id) : IComparable<OutputSymbolId>
{
    public int CompareTo(OutputSymbolId other) => Id.CompareTo(other.Id);

    public static bool operator <(OutputSymbolId left, OutputSymbolId right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator <=(OutputSymbolId left, OutputSymbolId right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >(OutputSymbolId left, OutputSymbolId right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator >=(OutputSymbolId left, OutputSymbolId right)
    {
        return left.CompareTo(right) >= 0;
    }
}

public record struct OutputSymbol(string Symbol);
