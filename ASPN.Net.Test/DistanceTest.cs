using HumanActivityRecognition.Net;
using HumanActivityRecognition.Net.Distances;

namespace ASPN.Net.Test;

[TestClass]
public class DistanceTest
{
    // 9 slices sleeping (8 correct), 1 slice eating (wrong)
    private static readonly string[] actual = [.. Enumerable.Repeat("sleeping", 9), "eating"];
    private static readonly string[] decoded = [.. Enumerable.Repeat("Sleeping", 8), "Relax", "Relax"];

    [TestMethod]
    public void HammingIsAccuracy()
    {
        Distance distance = Distance.Parse("hamming");
        Assert.AreEqual(2, distance.Calculate(actual, decoded));
        Assert.AreEqual(10, distance.NormalizationFactor(actual));
        Assert.AreEqual(StatisticalAnalysis.GetResults(actual, decoded).Accuracy, distance.ReconstructionQuality(actual, decoded), 1e-12);
    }

    [TestMethod]
    public void EqualWeightsIsMacroRecall()
    {
        Distance distance = Distance.Parse("EqualWeights");
        Assert.AreEqual(((1 / 9.0) + 1) / 2, distance.Calculate(actual, decoded), 1e-12);
        Assert.AreEqual(StatisticalAnalysis.GetResults(actual, decoded).Recall(Results.AverageType.MarcoAverage), distance.ReconstructionQuality(actual, decoded), 1e-12);
    }

    [TestMethod]
    public void QualityLimits()
    {
        string[] wrong = Enumerable.Repeat("Work", actual.Length).ToArray();
        foreach (Distance distance in Distance.All)
        {
            Assert.AreEqual(1, distance.ReconstructionQuality(actual, actual), 1e-12);
            Assert.AreEqual(0, distance.ReconstructionQuality(actual, wrong), 1e-12);
            Assert.Throws<ArgumentException>(() => distance.Calculate(actual, wrong[1..]));
        }
        Assert.Throws<ArgumentException>(() => Distance.Parse("unknown"));
    }

    [TestMethod]
    public void DecodedPathsAreSavedAndLinkedToTrace()
    {
        DirectoryInfo dir = Directory.CreateTempSubdirectory();
        try
        {
            FileInfo file = new(System.IO.Path.Combine(dir.FullName, "Real", "+all.csv.gz"));
            string[] places = ["Sleeping", "Sleeping", "Sleeping -> Eating", "Eating", "Sleeping"];
            SingleToken.Path path = [];
            for (int i = 0; i < places.Length; i++) path.Add(i * 60, new(places[i]));

            DecodedPathFile decodedPaths = new(file, "model", 60);
            decodedPaths.Set("trace_1.csv", "hash", 0, path);
            decodedPaths.Set("trace_1.csv", "hash", 4, path);
            decodedPaths.Save();

            decodedPaths = new(new FileInfo(file.FullName), "model", 60);
            CollectionAssert.AreEqual(path.ToArray(), decodedPaths.GetPath("trace_1.csv", "hash", 0)!.ToArray());
            Assert.IsTrue(decodedPaths.Contains("trace_1.csv", "hash", 4));
            Assert.IsFalse(decodedPaths.Contains("trace_1.csv", "hash", 5));
            Assert.IsFalse(decodedPaths.Contains("trace_1.csv", "changed trace", 0));
            Assert.IsFalse(new DecodedPathFile(new FileInfo(file.FullName), "changed model", 60).Contains("trace_1.csv", "hash", 0));
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [TestMethod]
    public void ContentHashIgnoresLineEndingsAndCompression()
    {
        DirectoryInfo dir = Directory.CreateTempSubdirectory();
        try
        {
            string lf = System.IO.Path.Combine(dir.FullName, "lf.csv"), crlf = System.IO.Path.Combine(dir.FullName, "crlf.csv.gz");
            File.WriteAllText(lf, "abc\n");
            using (StreamWriter writer = new(new System.IO.Compression.GZipStream(File.Create(crlf), System.IO.Compression.CompressionMode.Compress)))
                writer.Write("abc\r\n");
            Assert.AreEqual("edeaaff3f1774ad2888673770c6d64097e391bc362d7d6fb34982ddf0efd18cb", ContentHash.Compute(new FileInfo(lf))); // sha256sum
            Assert.AreEqual(ContentHash.Compute(new FileInfo(lf)), ContentHash.Compute(new FileInfo(crlf)));
        }
        finally
        {
            dir.Delete(true);
        }
    }
}
