namespace IIIF.POC.EventSourcedManifestStore.Infrastructure;

public sealed record ManifestActivityRecord(
    string StreamKey,
    string ManifestId,
    string EventType,
    DateTimeOffset CommittedAtUtc);
