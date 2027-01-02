namespace IIIF.POC.EventSourcedManifestStore.Models;

public sealed record PublishedManifest(
    string ManifestId,
    string? Presentation3Json);
