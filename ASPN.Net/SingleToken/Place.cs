namespace ASPN.Net.SingleToken;

public record struct PlaceId(int Id) : IComparable<PlaceId>
{
    public int CompareTo(PlaceId other) => Id.CompareTo(other.Id);

    public static bool operator <(PlaceId left, PlaceId right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator <=(PlaceId left, PlaceId right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >(PlaceId left, PlaceId right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator >=(PlaceId left, PlaceId right)
    {
        return left.CompareTo(right) >= 0;
    }
}

public record struct Place(string Name);
