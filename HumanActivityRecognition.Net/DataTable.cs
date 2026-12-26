namespace HumanActivityRecognition.Net;
public class DataTable
{
    public int Width => Data.GetLength(1);
    public int Height => Data.GetLength(0);

    public string[] Headers { get; }
    public string[] Categories { get; }

    public double[,] Data { get; }

    public int FindColumn(string columnName) => Array.IndexOf(Headers, columnName);
    public int FindRow(string categoria) => Array.IndexOf(Categories, categoria);

    public int FindColumn(string columnName, IEqualityComparer<string?> comparer) => FindColumn((ele) => comparer.Equals(ele, columnName));
    public int FindRow(string categoria, IEqualityComparer<string?> comparer) => FindRow((ele) => comparer.Equals(ele, categoria));

    public int FindColumn(Predicate<string> match) => Array.FindIndex(Headers, match);
    public int FindRow(Predicate<string> match) => Array.FindIndex(Categories, match);

    public double this[int row, int column] { get => Data[row, column]; set => Data[row, column] = value; }

    public DataTable(int width, int height) : this(new double[height, width]) { }
    public DataTable(double[,] data, string[] headers, string[] categories)
    {
        if (data.GetLength(1) != headers.Length)
            throw new ArgumentException("The length of the header must be the same as the width of the data", nameof(headers));
        if (data.GetLength(0) != categories.Length)
            throw new ArgumentException("The length of the categories must be the same as the height of the data", nameof(categories));
        this.Data = data;
        this.Headers = headers;
        this.Categories = categories;
    }

    public DataTable(double[,] data) : this(data, new string[data.GetLength(1)], new string[data.GetLength(0)]) { }

    private void SwapColumn(int i, int j)
    {
        (Headers[i], Headers[j]) = (Headers[j], Headers[i]);
        for (int y = 0; y < Height; y++)
            (Data[y, i], Data[y, j]) = (Data[y, j], Data[y, i]);
    }

    public void SortColumnsBy(int rowIndex) =>
        MultiArrayKeySort<double>.InsertionSort(Data, rowIndex, SwapColumn);

    private static bool ContainsSensor(string sensor, string sensors)
    {
        if (sensors == "+all") return true;
        if (sensors == "-all") return false;
        bool inc = sensors.StartsWith('+');
        // compare whole sensor names, not substrings
        return inc == sensors[1..].Split(',', StringSplitOptions.TrimEntries).Contains(sensor, StringComparer.OrdinalIgnoreCase);
    }

    public double[] GetSensorsHeatMap(int iSimulated, int iReal)
    {
        string[] sensors = Enumerable.Range(1, 31).Select(i => $"M{i:000}").ToArray();
        double[] heatMap = new double[sensors.Length];
        for (int i = 0; i < sensors.Length; i++)
            heatMap[i] = GetSensorHeatMap(sensors[i], iSimulated, iReal);
        return heatMap;
    }

    private double GetSensorHeatMap(string sensor, int iSimulated, int iReal)
    {
        if (iSimulated == -1 || iReal == -1)
            if (iSimulated == iReal)
            {
                throw new ArgumentOutOfRangeException(nameof(iSimulated), "At least one of the indices must be >= 0.");
            }
            else
                (iReal, iSimulated) = (Math.Max(iReal, iSimulated), -1);
        double sumInc = 0;
        int iInc = 0;
        double sumExc = 0;
        int iExc = 0;

        for (int i = 0; i < Width; i++)
            if (ContainsSensor(sensor, Headers[i]))
            {
                sumInc += (iSimulated == -1 ? 0 : -Data[iSimulated, i]) + Data[iReal, i];
                iInc++;
            }
            else
            {
                sumExc += (iSimulated == -1 ? 0 : -Data[iSimulated, i]) + Data[iReal, i];
                iExc++;
            }


        return (sumInc / iInc) - (sumExc / iExc);
    }
}
