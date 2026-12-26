namespace ASPN.Net.Math;
public class ShiftedDistribution<TBaseDist> : MathNet.Numerics.Distributions.IContinuousDistribution where TBaseDist : MathNet.Numerics.Distributions.IContinuousDistribution
{
    public ShiftedDistribution(TBaseDist dist, double shift, double min, double max)
    {
        _exponential = dist;
        this.shift = shift;
        this.Maximum = max;
        this.Minimum = min;
    }

    public ShiftedDistribution(TBaseDist dist) : this(dist, 0, 0, double.PositiveInfinity)
    {
    }
    public ShiftedDistribution(TBaseDist dist, double shift) : this(dist, shift, shift, double.PositiveInfinity)
    {
    }

    private readonly double shift;
    private readonly MathNet.Numerics.Distributions.IContinuousDistribution _exponential;


    public double Mode => System.Math.Max(shift, Minimum);

    public double Minimum { get; }

    public double Maximum { get; }

    public double Mean => _exponential.Mean + shift;

    public double Variance => _exponential.Variance;

    public double StdDev => _exponential.StdDev;

    public double Entropy => _exponential.Entropy;

    public double Skewness => _exponential.Skewness;

    public double Median => _exponential.Median + shift;

    public Random RandomSource { get => _exponential.RandomSource; set => _exponential.RandomSource = value; }

    public double CumulativeDistribution(double x)
    {
        return x < shift || x < Minimum ? 0 : x > Maximum ? 1 : _exponential.CumulativeDistribution(x - shift);
    }
    public double Density(double x)
    {
        return x < shift || x < Minimum ? 0 : x > Maximum ? 0 : _exponential.Density(x - shift);
    }
    public double DensityLn(double x)
    {
        return x < shift || x < Minimum ? 0 : x > Maximum ? 0 : _exponential.DensityLn(x - shift);
    }
    public double Sample()
    {
        double sample;
        do
        {
            sample = _exponential.Sample() + shift;
        } while (sample < Minimum || sample > Maximum);
        return sample;
    }
    public void Samples(double[] values)
    {
        for (int i = 0; i < values.Length; i++)
            values[i] = Sample();
    }
    public IEnumerable<double> Samples()
    {
        while (true)
            yield return Sample();
    }
}
