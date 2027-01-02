using IIIF.Manifests.Serializer;
using IIIF.Manifests.Serializer.Properties.Services.Discovery;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace IIIF.POC.EventSourcedManifestStore.Services;

/// <summary>
///     Serializes the SDK's Change Discovery models and corrects what SDK 3.0.17 writes differently
///     from the specification. Each correction does nothing once the SDK writes the right shape itself.
/// </summary>
internal static class DiscoveryJson
{
    private static readonly JsonSerializer Serializer =
        JsonSerializer.Create(
            new JsonSerializerSettings
            {
                ContractResolver = new IIIFJsonContractResolver(),
                NullValueHandling = NullValueHandling.Ignore
            });

    public static string Serialize(object resource)
    {
        var json = JObject.FromObject(resource, Serializer);

        // The change-tracking flag is not part of the document.
        foreach (var flag in json
                     .DescendantsAndSelf()
                     .OfType<JProperty>()
                     .Where(x => x.Name == "HasChanges")
                     .ToList())
        {
            flag.Remove();
        }

        // The SDK collapses a one-item list to a single object, but orderedItems must be an array.
        if (json[DiscoveryCollectionPage.OrderedItemsJName] is JObject single)
            json[DiscoveryCollectionPage.OrderedItemsJName] = new JArray(single);

        // @context should be the first key.
        if (json.Property(DiscoveryCollectionPage.ContextJName) is { } context)
        {
            context.Remove();
            json.AddFirst(context);
        }

        return json.ToString(Formatting.Indented);
    }
}
