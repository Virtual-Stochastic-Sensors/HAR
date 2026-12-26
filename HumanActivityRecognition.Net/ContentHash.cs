using System.IO.Compression;
using System.Security.Cryptography;

namespace HumanActivityRecognition.Net;

/// <summary>
/// SHA256 of the content of a text file. Files ending with .gz are decompressed first and carriage returns are skipped,
/// so the hash does not depend on the compression or on the line endings git uses on the current system.
/// </summary>
public static class ContentHash
{
    public static string Compute(FileInfo file) => Compute([file], string.Empty);

    /// <summary>One hash for several files and an additional text.</summary>
    public static string Compute(IEnumerable<FileInfo> files, string suffix)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (FileInfo file in files)
            Append(hash, file);
        hash.AppendData(System.Text.Encoding.UTF8.GetBytes(suffix));
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static void Append(IncrementalHash hash, FileInfo file)
    {
        using Stream raw = file.OpenRead();
        using Stream stream = file.Extension.Equals(".gz", StringComparison.OrdinalIgnoreCase) ? new GZipStream(raw, CompressionMode.Decompress) : raw;
        byte[] buffer = new byte[1 << 16];
        int length;
        while ((length = stream.Read(buffer)) > 0)
        {
            int count = 0;
            for (int i = 0; i < length; i++)
                if (buffer[i] != (byte)'\r')
                    buffer[count++] = buffer[i];
            hash.AppendData(buffer, 0, count);
        }
    }
}
