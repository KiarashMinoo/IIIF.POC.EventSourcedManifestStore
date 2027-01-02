namespace IIIF.POC.EventSourcedManifestStore.Services;

/// <summary>
///     Absolute URIs of the feed and the Manifests it points to, under the address the client used.
/// </summary>
public sealed record DiscoveryUris(string BaseUri)
{
    public const string CollectionPath = "/iiif/discovery/activity.json";
    public const string PagePath = "/iiif/discovery/pages";
    public const string ManifestPath = "/iiif/manifests";

    public string Collection => $"{BaseUri}{CollectionPath}";

    public string Page(long pageNumber) =>
        $"{BaseUri}{PagePath}/{pageNumber}";

    public string Manifest(string streamKey) =>
        $"{BaseUri}{ManifestPath}/{streamKey}";
}
