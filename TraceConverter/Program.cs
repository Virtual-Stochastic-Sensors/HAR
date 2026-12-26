// See https://aka.ms/new-console-template for more information
using System.IO;

string inFile = args[0];
string outFile = args[1];
TextReader sr;
TextWriter sw;

if (inFile == "-")
    sr = Console.In;
else sr = new StreamReader(inFile);

if(outFile == "-") sw = Console.Out;
else sw = new StreamWriter(outFile);
var start = DateTime.Now;
string? str;
sr.ReadLine(); // skip header line
sw.WriteLine("timestamp,sensor,current_activity"); // write header line
while((str = sr.ReadLine()) != null)
{
    if (string.IsNullOrWhiteSpace(str)) continue;
    string[] parts = str.Split('\t');
    if (parts.Length != 3)
        throw new NotSupportedException();

    int timestep = int.Parse(parts[0]);
    string[] sensors = parts[1].Split(',',StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    string activity = parts[2];

    for(int i = 0; i < sensors.Length; i++)
    {
        var time = TimeSpan.FromSeconds(timestep + i / 100.0);
        sw.WriteLine($"{(start+time):yyyy-MM-dd HH:mm:ss.FFFFFF},{sensors[i]},{activity}");
    }
  
}
sw.Flush(); // otherwise the end of the file is missing
