using System.Globalization;
using System.Text;

namespace HumanActivityRecognition.Net;
internal static class ASCIITable
{
    private const char HORIZONTAL = '\u2500';
    private const char VERTICAL = '\u2502';
    private const char INTERSECTION = '\u253c';
    private const char CORNER_TOP_LEFT = '\u250c';
    private const char CORNER_TOP_RIGHT = '\u2510';
    private const char CORNER_BOTTOM_LEFT = '\u2514';
    private const char CORNER_BOTTOM_RIGHT = '\u2518';
    private const char INTERSECTION_LEFT = '\u251C';
    private const char INTERSECTION_RIGHT = '\u2524';
    private const char INTERSECTION_BOTTOM = '\u2534';
    private const char INTERSECTION_TOP = '\u252c';

    private static IEnumerable<T> Flatten<T>(T[,] data)
    {
        foreach (T? d in data)
            yield return d;
    }

    public static string PrintTable<T>(T[,] data, CultureInfo? info = null)
    {
        info ??= CultureInfo.CurrentCulture;
        int[] cellsize = GetCellSize(data, info);
        StringBuilder sb = new();
        // print table Top:
        PrintTableTop(sb, cellsize);
        PrintDataLine(sb, data, 0, cellsize, info);
        for (int y = 1; y < data.GetLength(0); y++)
        {
            PrintInner(sb, cellsize);
            PrintDataLine(sb, data, y, cellsize, info);
        }
        PrintTableBottom(sb, cellsize);
        return sb.ToString();
    }

    private static int[] GetCellSize<T>(T[,] data, CultureInfo info)
    {
        int[] cellsizes = new int[data.GetLength(1)];
        for (int row = 0; row < data.GetLength(0); row++)
            for (int column = 0; column < cellsizes.Length; column++)
                cellsizes[column] = Math.Max(cellsizes[column], string.Format(info, "{0}", data[row, column]).Length);
        return cellsizes;
    }

    private static void PrintTableBottom(StringBuilder sb, int[] cellsize)
    {
        _ = sb.Append(CORNER_BOTTOM_LEFT);
        _ = sb.Append(HORIZONTAL, cellsize[0] + 2);
        for (int x = 1; x < cellsize.Length; x++)
        {
            _ = sb.Append(INTERSECTION_BOTTOM);
            _ = sb.Append(HORIZONTAL, cellsize[x] + 2);
        }
        _ = sb.Append(CORNER_BOTTOM_RIGHT);
        _ = sb.AppendLine();
    }
    private static void PrintInner(StringBuilder sb, int[] cellsize)
    {
        _ = sb.Append(INTERSECTION_LEFT);
        _ = sb.Append(HORIZONTAL, cellsize[0] + 2);
        for (int x = 1; x < cellsize.Length; x++)
        {
            _ = sb.Append(INTERSECTION);
            _ = sb.Append(HORIZONTAL, cellsize[x] + 2);
        }
        _ = sb.Append(INTERSECTION_RIGHT);
        _ = sb.AppendLine();
    }

    private static void PrintTableTop(StringBuilder sb, int[] cellsize)
    {
        _ = sb.Append(CORNER_TOP_LEFT);
        _ = sb.Append(HORIZONTAL, cellsize[0] + 2);
        for (int x = 1; x < cellsize.Length; x++)
        {
            _ = sb.Append(INTERSECTION_TOP);
            _ = sb.Append(HORIZONTAL, cellsize[x] + 2);
        }
        _ = sb.Append(CORNER_TOP_RIGHT);
        _ = sb.AppendLine();
    }

    private static void PrintDataLine<T>(StringBuilder sb, T[,] data, int row, int[] cellsize, CultureInfo info)
    {
        _ = sb.Append(VERTICAL);
        for (int x = 0; x < data.GetLength(1); x++)
        {
            _ = sb.Append($" {Format(data[row, x], cellsize[x], info)} ");
            _ = sb.Append(VERTICAL);
        }
        _ = sb.AppendLine();
    }

    private static object Format<T>(T? t, int cellsize, CultureInfo info)
    {
        string data = (t as IFormattable)?.ToString(null, info) ?? t?.ToString() ?? "";
        return data.PadLeft(cellsize, ' ');
    }

    public static string ToCSV<T>(T[,] table, CultureInfo? info = null, char? seperator = null)
    {
        if (table.Length == 0) return string.Empty;
        if (info == null && seperator == null)
            info = CultureInfo.CurrentCulture;
        seperator ??= info!.NumberFormat.NumberDecimalSeparator.Contains(',') ? ';' : ',';
        info ??= !CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator.Contains(seperator.Value) ? CultureInfo.CurrentCulture : CultureInfo.InvariantCulture;
        if (info.NumberFormat.NumberDecimalSeparator.Contains(seperator.Value)) seperator = ';';
        StringBuilder sb = new();
        for (int row = 0; row < table.GetLength(0); row++)
        {
            _ = sb.Append(info, $"{table[row, 0]}");
            for (int column = 1; column < table.GetLength(1); column++)
            {
                _ = sb.Append(seperator);
                _ = sb.Append(info, $"{table[row, column]}");
            }
            _ = sb.AppendLine();
        }
        return sb.ToString();
    }

    public static T[,] ReadCSV<T>(StreamReader sr, CultureInfo? info = null, char? seperator = null)
    {

        if (sr.EndOfStream) return new T[0, 0];
        if (info == null && seperator == null)
            info = CultureInfo.CurrentCulture;
        seperator ??= info!.NumberFormat.NumberDecimalSeparator.Contains(',') ? ';' : ',';
        info ??= !CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator.Contains(seperator.Value) ? CultureInfo.CurrentCulture : CultureInfo.InvariantCulture;
        if (info.NumberFormat.NumberDecimalSeparator.Contains(seperator.Value)) seperator = ';';
        List<string[]> rows = [];
        string? line;
        while (!string.IsNullOrEmpty(line = sr.ReadLine()))
        {
            rows.Add(line.Split(seperator.Value, StringSplitOptions.TrimEntries));
            if (rows.First().Length != rows.Last().Length)
                throw new ArgumentException();
        }
        if (rows.Count == 0) return new T[0, 0];
        T[,] array = new T[rows.Count, rows.First().Length];
        for (int row = 0; row < array.GetLength(0); row++)
            for (int column = 0; column < array.GetLength(1); column++)
            {
                array[row, column] = (T)Convert.ChangeType(rows[row][column], typeof(T), info);
            }

        return array;
    }


    public static string[,] ReadCsv(string path, char seperator)
    {
        using StreamReader sr = File.OpenText(path);
        return ReadCsv(sr, seperator);
    }
    public static string[,] ReadCsv(Stream stream, char seperator)
    {
        using StreamReader sr = new(stream);
        return ReadCsv(sr, seperator);
    }

    public static string[,] ReadCsv(StreamReader sr, char seperator)
    {
        List<string[]> file = [];
        string? str;
        int columns = -1;
        while (!string.IsNullOrWhiteSpace(str = sr.ReadLine()))
        {
            file.Add(str.Split(seperator, StringSplitOptions.TrimEntries));
            if (columns == -1) columns = file.Last().Length;
            else if (columns != file.Last().Length) throw new ArgumentException();
        }

        string[,] ret = new string[file.Count, columns];
        for (int y = 0; y < file.Count; y++)
            for (int x = 0; x < columns; x++)
                ret[y, x] = file[y][x];
        return ret;
    }
}
