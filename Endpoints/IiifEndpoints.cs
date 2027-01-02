using System.Text;
using IIIF.Manifests.Serializer.Properties.Services.Discovery;
using IIIF.POC.EventSourcedManifestStore.Services;

namespace IIIF.POC.EventSourcedManifestStore.Endpoints;

/// <summary>
///     The JSON endpoints harvesters call: the Change Discovery feed and the Manifests it points to.
/// </summary>
public static class IiifEndpoints
{
    public const string CorsPolicy = "iiif";

    private const string Presentation3Context =
        "http://iiif.io/api/presentation/3/context.json";

    public static void MapIiifEndpoints(
        this IEndpointRouteBuilder routes)
    {
        var group =
            routes.MapGroup("")
                .RequireCors(CorsPolicy);

        group.MapGet(
            DiscoveryUris.CollectionPath,
            async (
                HttpContext context,
                ChangeDiscoveryService discovery,
                CancellationToken cancellationToken) =>
            {
                var json =
                    await discovery.GetCollectionAsync(
                        UrisFor(context.Request),
                        cancellationToken);

                return json is null
                    ? NotFound(
                        "The feed has no activities yet. If Manifests have been imported, check that the KurrentDB $by_category projection is running.")
                    : LinkedData(
                        context,
                        json,
                        DiscoveryCollectionPage.DefaultContext);
            });

        group.MapGet(
            $"{DiscoveryUris.PagePath}/{{page:int:min(0)}}",
            async (
                int page,
                HttpContext context,
                ChangeDiscoveryService discovery,
                CancellationToken cancellationToken) =>
            {
                var json =
                    await discovery.GetPageAsync(
                        UrisFor(context.Request),
                        page,
                        cancellationToken);

                return json is null
                    ? NotFound($"The feed has no page {page}.")
                    : LinkedData(
                        context,
                        json,
                        DiscoveryCollectionPage.DefaultContext);
            });

        group.MapGet(
            $"{DiscoveryUris.ManifestPath}/{{key:regex(^[0-9a-f]{{{{64}}}}$)}}",
            async (
                string key,
                HttpContext context,
                ManifestApplicationService manifests,
                CancellationToken cancellationToken) =>
            {
                var published =
                    await manifests.GetPublishedAsync(
                        key,
                        cancellationToken);

                if (published is null)
                    return NotFound("No Manifest has this key.");

                return published.Presentation3Json is null
                    ? Results.Problem(
                        "The Manifest was deleted.",
                        statusCode: StatusCodes.Status410Gone)
                    : LinkedData(
                        context,
                        published.Presentation3Json,
                        Presentation3Context);
            });
    }

    private static DiscoveryUris UrisFor(HttpRequest request) =>
        new($"{request.Scheme}://{request.Host}{request.PathBase}");

    private static IResult NotFound(string detail) =>
        Results.Problem(
            detail,
            statusCode: StatusCodes.Status404NotFound);

    private static IResult LinkedData(
        HttpContext context,
        string json,
        string profile)
    {
        // application/ld+json is the default; a client that only asks for plain JSON gets that.
        var accept =
            context.Request.GetTypedHeaders().Accept;

        var wantsPlainJson =
            accept.Any(x => x.MediaType.Equals(
                "application/json",
                StringComparison.OrdinalIgnoreCase)) &&
            !accept.Any(x => x.MediaType.Equals(
                "application/ld+json",
                StringComparison.OrdinalIgnoreCase));

        context.Response.Headers.Append("Vary", "Accept");

        return Results.Bytes(
            Encoding.UTF8.GetBytes(json),
            wantsPlainJson
                ? "application/json"
                : $"application/ld+json;profile=\"{profile}\"");
    }
}
