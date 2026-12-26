namespace HumanActivityRecognition.Net;
public struct DataSetEntry
{
    public DateTime Time { get; set; }
    public string Emission { get; set; }

    public string? Activity { get; set; }

    public static DataSetEntry[] ReadFile(string path)
    {
        using StreamReader sr = new(path);
        _ = sr.ReadLine(); // skip header
        string? line;
        List<DataSetEntry> entries = [];
        while (!string.IsNullOrWhiteSpace(line = sr.ReadLine()))
        {
            string[] parts = line.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            entries.Add(new()
            {
                Time = DateTime.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture),
                Emission = parts[1],
                Activity = parts.Length == 3 ? MüllerToAruba(parts[2]) : null,
            });
        }
        return entries.ToArray();
    }

    public static string MüllerToAruba(string activity) => MüllerToARUBA_MAP[activity];
    public static string ArubaToMüller(string activity) => ARUBAToMüller_MAP[activity];

    private static readonly Dictionary<string, string> MüllerToARUBA_MAP = new()
    {
        { "sleeping","Sleeping"},
        { "bed_to_toilet","Bed_to_Toilet" },
        { "relax","Relax"},
        { "eating","Eating"},
        { "housekeeping","Housekeeping"},
        { "meal_preparation","Meal_Preparation"},
        { "work","Work"},
        {"wash_dishes","Wash_Dishes"},
        {"leave_home","Leave_Home"},
        {"enter_home","Enter_Home"},
        {"respirate","Respirate"}
    };

    private static readonly Dictionary<string, string> ARUBAToMüller_MAP = MüllerToARUBA_MAP.ToDictionary(kv => kv.Value, kv => kv.Key);
}
