using System.Security.Cryptography;
using System.Text;

namespace Ironbees.Core;

/// <summary>
/// A fingerprint of file contents, for deciding whether a cached parse still matches what is on disk.
/// </summary>
/// <remarks>
/// A write time cannot decide this: when the path is a link (a mounted ConfigMap or secret volume swaps a directory link
/// underneath it), the time read is the link's own and does not move, and a rewrite can keep the time it had.
/// </remarks>
internal static class ContentFingerprint
{
    /// <summary>The fingerprint of these contents, in order. Each content is length-prefixed, so contents do not run together.</summary>
    public static string Of(params string[] contents)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[sizeof(int)];
        foreach (var content in contents)
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            BitConverter.TryWriteBytes(length, bytes.Length);
            hash.AppendData(length);
            hash.AppendData(bytes);
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>
    /// The fingerprint of these files as they read now (as text, like the loaders read them), or <c>null</c> when one
    /// cannot be read - a caller then treats the cache as stale and lets the load report the problem.
    /// </summary>
    public static string? OfFiles(params string[] paths)
    {
        var contents = new string[paths.Length];
        for (var i = 0; i < paths.Length; i++)
        {
            try
            {
                contents[i] = File.ReadAllText(paths[i]);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        return Of(contents);
    }
}
