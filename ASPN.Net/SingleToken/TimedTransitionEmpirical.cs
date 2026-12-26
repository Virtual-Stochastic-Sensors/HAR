using MathNet.Numerics.Statistics;

namespace ASPN.Net.SingleToken;
public class TimedTransitionEmpirical : TimedTransition, IEquatable<TimedTransitionEmpirical?>
{
    private readonly double[] data;
    public TimedTransitionEmpirical(string id, IEnumerable<double> data) : base(id)
    {
        this.data = data.ToArray();
        Array.Sort(this.data);
    }

    private double Lerp(double firstValue, double secondValue, double by)
    {
        return (firstValue * (1 - by)) + (secondValue * by);
    }

    private double EmpiricalCDF(double x)
    {
        if (x < data[0])
            return 0.0;

        if (x >= data[^1])
            return 1.0;

        int right = Array.BinarySearch(data, x);
        if (right >= 0)
        {
            while (right < data.Length - 1 && data[right + 1] == data[right])
                right++;
            return (right + 1) / (double)data.Length;
        }

        right = ~right;
        int left = right - 1;
        while (right < data.Length - 1 && data[right + 1] == data[right])
            right++;

        double by = (x - data[left]) / (data[right] - data[left]);
        return Lerp(left + 1, right + 1, by) / data.Length;
    }

    private double EmpiricalPDF(double x)
    {
        if (x < data[0])
            return 0.0;

        if (x >= data[^1])
            return 1.0;

        int right = Array.BinarySearch(data, x);
        if (right < 0)
            right = ~right;
        int left = right - 1;
        while (right < data.Length - 1 && data[right + 1] == data[right])
            right++;

        double area = (double)(right - left) / data.Length;
        double width = data[right] - data[left];
        return area / width;
    }


    public override double CDF(double tau) => EmpiricalCDF(tau);
    public override bool Equals(object? obj) => Equals(obj as TimedTransitionEmpirical);
    public bool Equals(TimedTransitionEmpirical? other) => other is not null && base.Equals(other) && EqualityComparer<double[]>.Default.Equals(data, other.data);
    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), data);
    public override double PDF(double tau) => EmpiricalPDF(tau);
    public override double Sample() => SortedArrayStatistics.Quantile(data, Random.Shared.NextDouble());

    public static bool operator ==(TimedTransitionEmpirical? left, TimedTransitionEmpirical? right) => EqualityComparer<TimedTransitionEmpirical>.Default.Equals(left, right);
    public static bool operator !=(TimedTransitionEmpirical? left, TimedTransitionEmpirical? right) => !(left == right);
}
