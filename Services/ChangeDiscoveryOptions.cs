using System.ComponentModel.DataAnnotations;

namespace IIIF.POC.EventSourcedManifestStore.Services;

public sealed class ChangeDiscoveryOptions
{
    public const string SectionName = "Discovery";

    /// <summary>
    ///     Activities per page. Changing it moves activities to other pages, so keep it fixed once
    ///     harvesters use the feed.
    /// </summary>
    [Range(1, 1000)]
    public int PageSize { get; set; } = 50;
}
