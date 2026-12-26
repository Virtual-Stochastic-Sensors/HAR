using System.Globalization;

namespace HumanActivityRecognition.Net;
public class Results
{
    public Results() { }
    private Results(ConfusionMatrix matrix) { this.matrix = matrix; }

    public enum AverageType { WeightedAverage, MarcoAverage };
    private static StringComparer Comparer => StringComparer.OrdinalIgnoreCase;

    private class ConfusionMatrix
    {
        public ConfusionMatrix() { }
        public ConfusionMatrix(Dictionary<string, Dictionary<string, long>> matrix) { this.matrix = matrix; }

        public Dictionary<string, Dictionary<string, long>> matrix = new(Comparer);
        public IReadOnlyCollection<string> Classes => matrix.Keys;

        public void Add(string actual, string prediction)
        {
            if (!matrix.TryGetValue(actual, out Dictionary<string, long>? internalDic))
                matrix.Add(actual, internalDic = new(Comparer));
            internalDic[prediction] = internalDic.GetValueOrDefault(prediction, 0) + 1;
        }
        public long this[string actual, string prediction]
        {
            get => matrix.GetValueOrDefault(actual)?.GetValueOrDefault(prediction, 0) ?? 0;
            set
            {
                if (!matrix.TryGetValue(actual, out Dictionary<string, long>? internalDic))
                    matrix.Add(actual, internalDic = new(Comparer));
                internalDic[prediction] = value;
            }
        }

        public long Total => matrix.Values.Sum(internalDic => internalDic.Sum(kv => kv.Value));
        public long Positive(string @class) => matrix.GetValueOrDefault(@class)?.Sum(kv => kv.Value) ?? 0;
        public long Negative(string @class) => Total - Positive(@class);
        public long PredictedPositive(string @class) => matrix.Sum(internalDic => internalDic.Value.GetValueOrDefault(@class, 0));
        public long PredictedNegative(string @class) => Total - PredictedPositive(@class);
        public long TruePositive(string @class) => matrix.GetValueOrDefault(@class)?.GetValueOrDefault(@class, 0) ?? 0;
        public long TrueNegative(string @class) => Negative(@class) - FalsePositive(@class);
        public long FalsePositive(string @class) => matrix.Where(kv => !Comparer.Equals(kv.Key, @class)).Sum(kv => kv.Value.GetValueOrDefault(@class, 0));
        public long FalseNegative(string @class) => matrix.GetValueOrDefault(@class)?.Where(kv => !Comparer.Equals(kv.Key, @class)).Sum(kv => kv.Value) ?? 0;

        internal string[,] GetConfusionTable(string? format = "#,#", CultureInfo? info = null)
        {
            string[] classes = Classes.Order().ToArray();
            string[] innerClasses = matrix.SelectMany(kv => kv.Value.Keys).Distinct(Comparer).Order().ToArray();
            string[,] array = new string[classes.Length + 1, innerClasses.Length + 1];
            array[0, 0] = "act \\ pred";
            for (int i = 0; i < innerClasses.Length; i++) array[0, i + 1] = innerClasses[i];
            for (int i = 0; i < classes.Length; i++) array[i + 1, 0] = classes[i];

            for (int y = 0; y < classes.Length; y++)
                for (int x = 0; x < innerClasses.Length; x++)
                    array[y + 1, x + 1] = this[classes[y], innerClasses[x]].ToString(format, info);
            return array;

        }

        internal static ConfusionMatrix Read(string[,] array, CultureInfo? culture = null)
        {
            ConfusionMatrix matrix = new();
            for (int y = 1; y < array.GetLength(0); y++)
                for (int x = 1; x < array.GetLength(1); x++)
                    matrix[array[y, 0], array[0, x]] = string.IsNullOrWhiteSpace(array[y, x]) ? 0 : long.Parse(array[y, x], NumberStyles.Any, culture);
            return matrix;
        }

        internal string PrintTable(string? format = "#,#", CultureInfo? info = null)
        {
            string[,] array = GetConfusionTable(format, info);
            return ASCIITable.PrintTable(array);
        }

        internal void Add(ConfusionMatrix other)
        {
            foreach (KeyValuePair<string, Dictionary<string, long>> kv in other.matrix)
                foreach (KeyValuePair<string, long> kv2 in kv.Value)
                {
                    if (!matrix.TryGetValue(kv.Key, out Dictionary<string, long>? internalDic))
                        matrix.Add(kv.Key, internalDic = new(Comparer));
                    internalDic[kv2.Key] = internalDic.GetValueOrDefault(kv2.Key, 0) + kv2.Value;
                }
        }
    }

    private readonly ConfusionMatrix matrix = new();

    public IReadOnlyCollection<string> Classes => matrix.Classes;

    public void Add(string actual, string predicted) => matrix.Add(actual, predicted);

    public long Total => matrix.Total;

    public long TruePositive(string className) => matrix.TruePositive(className);
    public long TrueNegative(string className) => matrix.TrueNegative(className);

    public long FalsePositive(string className) => matrix.FalsePositive(className);
    public long FalseNegative(string className) => matrix.FalseNegative(className);

    public long Positive(string className) => matrix.Positive(className);
    public long Negative(string className) => matrix.Negative(className);

    public long PredictedPositive(string className) => matrix.PredictedPositive(className);
    public long PredictedNegative(string className) => matrix.PredictedNegative(className);

    public double Recall(string className) => (double)TruePositive(className) / Positive(className);
    public double Precision(string className) => (double)TruePositive(className) / PredictedPositive(className);
    public double FScore(string className, double beta = 1)
    {
        beta *= beta; // betaSquared
        double p = Precision(className);
        double r = Recall(className);
        return (1 + beta) * p * r / ((beta * p) + r); // betaSquared ;)
    }

    public double Precision(AverageType averageType) => averageType switch
    {
        AverageType.WeightedAverage => matrix.matrix.Sum(kv => NanToZero(Precision(kv.Key)) * Positive(kv.Key)) / Total,
        AverageType.MarcoAverage => matrix.matrix.Sum(kv => NanToZero(Precision(kv.Key))) / Classes.Count,
        _ => throw new ArgumentOutOfRangeException(),
    };
    private static double NanToZero(double v) => double.IsNaN(v) ? 0 : v;
    public double Recall(AverageType averageType) => averageType switch
    {
        AverageType.WeightedAverage => matrix.matrix.Sum(kv => NanToZero(Recall(kv.Key)) * Positive(kv.Key)) / Total,
        AverageType.MarcoAverage => matrix.matrix.Sum(kv => NanToZero(Recall(kv.Key))) / Classes.Count,
        _ => throw new ArgumentOutOfRangeException(),
    };

    public double FScore(AverageType averageType, double beta = 1) => averageType switch
    {
        AverageType.WeightedAverage => matrix.matrix.Sum(kv => NanToZero(FScore(kv.Key, beta)) * Positive(kv.Key)) / Total,
        AverageType.MarcoAverage => matrix.matrix.Sum(kv => NanToZero(FScore(kv.Key, beta))) / Classes.Count,
        _ => throw new ArgumentOutOfRangeException(),
    };

    public double Accuracy => Recall(AverageType.WeightedAverage);


    public Results RemoveNone(string noneLabel) => new(new(new(matrix.matrix.Where(kv => !Comparer.Equals(kv.Key, noneLabel)), Comparer)));
    public Results RemoveLabels(params string[] label) => new(new(new(matrix.matrix.Where(kv => !label.Contains(kv.Key, Comparer)), Comparer)));


    public string[,] GetConfusionTable(string? format = "#,#", CultureInfo? info = null) => matrix.GetConfusionTable(format, info);
    public string PrintTable(string? format = "#,#", CultureInfo? info = null) => matrix.PrintTable(format, info);

    public string[,] GetResultTable(string? format = "P2", CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        string[] classes = Classes.Order().ToArray();
        string[,] array = new string[classes.Length + 3, 5];
        array[0, 0] = "Activity";
        array[0, 1] = "Precision";
        array[0, 2] = "Recall";
        array[0, 3] = "F1-Score";
        array[0, 4] = "Samples";
        for (int i = 0; i < classes.Length; i++) array[i + 1, 0] = classes[i];

        for (int y = 0; y < classes.Length; y++)
        {
            array[y + 1, 1] = Precision(classes[y]).ToString(format, culture);
            array[y + 1, 2] = Recall(classes[y]).ToString(format, culture);
            array[y + 1, 3] = FScore(classes[y]).ToString(format, culture);
            array[y + 1, 4] = this.Positive(classes[y]).ToString("#,#", culture);
        }
        array[classes.Length + 1, 0] = "Macro Average";
        array[classes.Length + 1, 1] = Precision(AverageType.MarcoAverage).ToString(format, culture);
        array[classes.Length + 1, 2] = Recall(AverageType.MarcoAverage).ToString(format, culture);
        array[classes.Length + 1, 3] = FScore(AverageType.MarcoAverage).ToString(format, culture);


        array[classes.Length + 2, 0] = "Weighted Average";
        array[classes.Length + 2, 1] = Precision(AverageType.WeightedAverage).ToString(format, culture);
        array[classes.Length + 2, 2] = Recall(AverageType.WeightedAverage).ToString(format, culture);
        array[classes.Length + 2, 3] = FScore(AverageType.WeightedAverage).ToString(format, culture);

        return array;
    }

    public string PrintResultTable(string? format = "P2", CultureInfo? culture = null)
    {
        string[,] array = GetResultTable(format, culture);
        return ASCIITable.PrintTable(array);
    }

    public static Results ReadConfusionMatrix(FileInfo file, CultureInfo? culture = null)
    {
        return new Results(ConfusionMatrix.Read(ASCIITable.ReadCsv(file.FullName, ';'), culture));
    }

    public static Results ReadConfusionMatrix(string path, CultureInfo? culture = null)
    {
        return new Results(ConfusionMatrix.Read(ASCIITable.ReadCsv(path, ';'), culture));
    }

    public static Results ReadConfusionMatrix(Stream stream, CultureInfo? culture = null)
    {
        return new Results(ConfusionMatrix.Read(ASCIITable.ReadCsv(stream, ';'), culture));
    }

    public void Add(Results other)
    {
        matrix.Add(other.matrix);
    }
}
