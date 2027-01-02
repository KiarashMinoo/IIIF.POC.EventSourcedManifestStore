using System.Security.Cryptography;
using System.Text;

namespace IIIF.POC.EventSourcedManifestStore.Infrastructure;

public static class ManifestStreamName
{
    private const string Prefix = "iiif-manifest-";

    /// <summary>
    ///     The stream KurrentDB's $by_category system projection maintains for every "iiif-*" stream.
    ///     It links to all Manifest events in the order they were committed.
    /// </summary>
    public const string AllManifests = "$ce-iiif";

    public static string For(string manifestId)
    {
        var bytes =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(manifestId));

        var hash =
            Convert.ToHexString(bytes)
                .ToLowerInvariant();

        return ForKey(hash);
    }

    public static string ForKey(string key) =>
        $"{Prefix}{key}";

    public static string KeyOf(string streamName) =>
        streamName.StartsWith(Prefix, StringComparison.Ordinal)
            ? streamName[Prefix.Length..]
            : throw new ArgumentException(
                $"'{streamName}' is not a Manifest stream.",
                nameof(streamName));
}
