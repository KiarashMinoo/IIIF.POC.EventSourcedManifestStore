using System.Globalization;
using IIIF.Manifests.Serializer.Properties.Services;
using IIIF.Manifests.Serializer.Properties.Services.Discovery;
using IIIF.POC.EventSourcedManifestStore.Domain.Events;
using IIIF.POC.EventSourcedManifestStore.Infrastructure;
using Microsoft.Extensions.Options;

namespace IIIF.POC.EventSourcedManifestStore.Services;

/// <summary>
///     Presents the stored Manifest events as a IIIF Change Discovery API 1.0 level 2 feed.
/// </summary>
public sealed class ChangeDiscoveryService(
    KurrentManifestActivityLog activityLog,
    IOptions<ChangeDiscoveryOptions> options)
{
    private const string Collection = "OrderedCollection";
    private const string CollectionPage = "OrderedCollectionPage";

    private readonly int _pageSize = options.Value.PageSize;

    /// <returns>
    ///     The collection, or <c>null</c> while there are no events: the specification requires a last
    ///     page and at least one activity on every page, so an empty feed cannot be expressed.
    /// </returns>
    public async Task<string?> GetCollectionAsync(
        DiscoveryUris uris,
        CancellationToken cancellationToken)
    {
        var total =
            await activityLog.CountAsync(cancellationToken);

        if (total == 0)
            return null;

        var lastPage = (total - 1) / _pageSize;

        var collection =
            new DiscoveryService(
                    DiscoveryCollectionPage.DefaultContext,
                    uris.Collection,
                    PageReference(uris, lastPage))
                .SetFirst(PageReference(uris, 0))
                .SetTotalItems(checked((int)total));

        return DiscoveryJson.Serialize(collection);
    }

    /// <returns>The page, or <c>null</c> if it does not exist.</returns>
    public async Task<string?> GetPageAsync(
        DiscoveryUris uris,
        int pageNumber,
        CancellationToken cancellationToken)
    {
        var start = (long)pageNumber * _pageSize;

        // One extra record tells whether a next page exists.
        var records =
            await activityLog.ReadAsync(
                start,
                _pageSize + 1,
                cancellationToken);

        if (records.Count == 0)
            return null;

        var activities =
            records
                .Take(_pageSize)
                .Select(x => ToActivity(uris, x))
                .ToList();

        var page =
            new DiscoveryCollectionPage(
                    uris.Page(pageNumber),
                    activities)
                .SetContext(DiscoveryCollectionPage.DefaultContext)
                .SetPartOf(
                    new DiscoveryResourceReference(
                        uris.Collection,
                        Collection))
                .SetStartIndex(checked((int)start));

        if (pageNumber > 0)
            page.SetPrev(PageReference(uris, pageNumber - 1));

        if (records.Count > _pageSize)
            page.SetNext(PageReference(uris, pageNumber + 1L));

        return DiscoveryJson.Serialize(page);
    }

    private static Activity ToActivity(
        DiscoveryUris uris,
        ManifestActivityRecord record)
    {
        var (type, summary) =
            record.EventType switch
            {
                ManifestEventTypes.Imported => ("Create", "Manifest imported"),
                ManifestEventTypes.LabelChanged => ("Update", "Manifest label changed"),
                ManifestEventTypes.RightsChanged => ("Update", "Manifest rights changed"),
                ManifestEventTypes.CanvasHeightChanged => ("Update", "Canvas height changed"),
                ManifestEventTypes.CanvasAdded => ("Update", "Canvas added"),
                ManifestEventTypes.CanvasRemoved => ("Update", "Canvas removed"),
                ManifestEventTypes.Deleted => ("Delete", "Manifest deleted"),
                _ => throw new NotSupportedException(
                    $"Event type '{record.EventType}' has no Change Discovery activity type.")
            };

        return new Activity(
                type,
                new ActivityObject(
                        uris.Manifest(record.StreamKey),
                        "Manifest")
                    .SetCanonical(record.ManifestId),
                record.CommittedAtUtc.UtcDateTime.ToString(
                    "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
                    CultureInfo.InvariantCulture))
            .SetSummary(summary);
    }

    private static DiscoveryResourceReference PageReference(
        DiscoveryUris uris,
        long pageNumber) =>
        new(uris.Page(pageNumber), CollectionPage);
}
