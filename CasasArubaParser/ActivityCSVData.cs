namespace CasasArubaParser;

struct ActivityCSVData : IEquatable<ActivityCSVData>
{
    public DateTime Time;
    public string Activity;
    public bool Begin;

    public override bool Equals(object? obj)
    {
        return obj is ActivityCSVData data && Equals(data);
    }

    public bool Equals(ActivityCSVData other)
    {
        return Time == other.Time &&
               Activity == other.Activity &&
               Begin == other.Begin;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Time, Activity, Begin);
    }

    public override string ToString() => $"{Time} {Activity} {(Begin?"begin":"end")}";

    public static bool operator ==(ActivityCSVData left, ActivityCSVData right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ActivityCSVData left, ActivityCSVData right)
    {
        return !(left == right);
    }
}

struct ActivityData : IEquatable<ActivityData>
{
    public DateTime Begin;
    public DateTime End;

    public string Activity;

    public ActivityData(DateTime begin, DateTime end, string activity)
    {
        Begin = begin;
        End = end;
        Activity = activity;
    }

    public override bool Equals(object? obj)
    {
        return obj is ActivityData data && Equals(data);
    }

    public bool Equals(ActivityData other)
    {
        return Begin == other.Begin &&
               End == other.End &&
               Activity == other.Activity;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Begin, End, Activity);
    }

    public static bool operator ==(ActivityData left, ActivityData right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ActivityData left, ActivityData right)
    {
        return !(left == right);
    }

    public TimeSpan Duration => End - Begin;

    public override string ToString()
    {
        return $"{Activity} {Begin} -> {End}";
    }
}
