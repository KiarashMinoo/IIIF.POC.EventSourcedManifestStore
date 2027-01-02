using System.Collections.Concurrent;
using IIIF.POC.EventSourcedManifestStore.Domain.Events;
using KurrentDB.Client;

namespace IIIF.POC.EventSourcedManifestStore.Infrastructure;

/// <summary>
///     Reads the events of all Manifests, in commit order, from the category stream.
///     Event numbers there are contiguous from zero, so they double as feed positions.
/// </summary>
public sealed class KurrentManifestActivityLog(
    KurrentDBClient client,
    ManifestEventSerializer serializer)
{
    // A stream belongs to one Manifest id for its whole life, so entries never go stale.
    private readonly ConcurrentDictionary<string, string> _manifestIds = new();

    public async Task<long> CountAsync(
        CancellationToken cancellationToken)
    {
        var read =
            client.ReadStreamAsync(
                Direction.Backwards,
                ManifestStreamName.AllManifests,
                StreamPosition.End,
                maxCount: 1,
                cancellationToken: cancellationToken);

        if (await read.ReadState == ReadState.StreamNotFound)
            return 0;

        await foreach (var resolved in read
                           .WithCancellation(cancellationToken))
        {
            return resolved.OriginalEventNumber.ToInt64() + 1;
        }

        return 0;
    }

    public async Task<IReadOnlyList<ManifestActivityRecord>> ReadAsync(
        long start,
        int count,
        CancellationToken cancellationToken)
    {
        var read =
            client.ReadStreamAsync(
                Direction.Forwards,
                ManifestStreamName.AllManifests,
                StreamPosition.FromInt64(start),
                maxCount: count,
                resolveLinkTos: true,
                cancellationToken: cancellationToken);

        if (await read.ReadState == ReadState.StreamNotFound)
            return [];

        var records = new List<ManifestActivityRecord>();

        await foreach (var resolved in read
                           .WithCancellation(cancellationToken))
        {
            var recorded = resolved.Event;

            records.Add(
                new ManifestActivityRecord(
                    ManifestStreamName.KeyOf(recorded.EventStreamId),
                    await GetManifestIdAsync(
                        recorded,
                        cancellationToken),
                    recorded.EventType,
                    new DateTimeOffset(
                        DateTime.SpecifyKind(
                            recorded.Created,
                            DateTimeKind.Utc))));
        }

        return records;
    }

    private async Task<string> GetManifestIdAsync(
        EventRecord recorded,
        CancellationToken cancellationToken)
    {
        var streamName = recorded.EventStreamId;

        if (_manifestIds.TryGetValue(streamName, out var known))
            return known;

        // Only the import event, always the first one on a stream, carries the Manifest id.
        if (recorded.EventType != ManifestEventTypes.Imported)
        {
            var first =
                await client.ReadStreamAsync(
                        Direction.Forwards,
                        streamName,
                        StreamPosition.Start,
                        maxCount: 1,
                        cancellationToken: cancellationToken)
                    .SingleAsync(cancellationToken);

            recorded = first.Event;
        }

        var imported =
            serializer.Deserialize(
                    recorded.EventType,
                    recorded.Data)
                .Data as ManifestImportedV1
            ?? throw new InvalidOperationException(
                $"Stream '{streamName}' does not start with a Manifest import event.");

        return _manifestIds.GetOrAdd(
            streamName,
            imported.ManifestId);
    }
}
