# Endpoints

## Contents

- [Overview](#overview)
- [Files](#files)
- [Routes](#routes)
- [How events become activities](#how-events-become-activities)
- [Response behavior](#response-behavior)
- [Limits](#limits)
- [Diagrams](#diagrams)
- [See also](#see-also)

## Overview

This folder maps the public JSON endpoints: an [IIIF Change Discovery API 1.0](https://iiif.io/api/discovery/1.0/) level 2 feed of every stored Manifest event, and the current JSON of each Manifest the feed points to. A harvester starts at the collection, walks the pages backwards from `last`, and stops at the time of its previous visit. The handlers stay thin and call [Services](../Services/README.md).

## Files

| File | Primary type(s) | Responsibility |
|---|---|---|
| `IiifEndpoints.cs` | `IiifEndpoints` | `MapIiifEndpoints()` maps the routes below and sets media type, CORS, and status codes. |

## Routes

| Route | Returns |
|---|---|
| `GET /iiif/discovery/activity.json` | The `OrderedCollection`: `first`, `last`, `totalItems`. |
| `GET /iiif/discovery/pages/{page}` | One `OrderedCollectionPage`, numbered from 0, oldest activity first. |
| `GET /iiif/manifests/{key}` | The current Presentation 3.0 JSON. `key` is the SHA-256 part of the stream name. |

## How events become activities

Every stored event is one activity, in KurrentDB commit order.

| Event type | Activity |
|---|---|
| `iiif.manifest.imported.v1` | `Create` |
| `iiif.manifest.label-changed.v1`, `iiif.manifest.rights-changed.v1`, `iiif.canvas.height-changed.v1`, `iiif.canvas.added.v1`, `iiif.canvas.removed.v1` | `Update` |
| `iiif.manifest.deleted.v1` | `Delete` |

- `object.id` is this application's `/iiif/manifests/{key}` URL, because that is where the changed Manifest can be fetched. The imported Manifest's own URI usually belongs to another server that knows nothing about changes made here.
- `object.canonical` is the Manifest's own IIIF URI, so a harvester can match it with the same Manifest from other sources.
- `endTime` is the time KurrentDB recorded the event, not the event's `OccurredAtUtc`, so it follows the feed order even when commands run concurrently.
- `summary` says in a few words what changed.

## Response behavior

- The default media type is `application/ld+json` with the matching `profile`. A request whose `Accept` names `application/json` but not `application/ld+json` gets `application/json`.
- All three routes allow any origin and support response compression.
- An empty store returns 404 for the collection: the specification requires a `last` page and at least one activity per page, so an empty feed has no valid form.
- A deleted Manifest returns 410; an unknown key or page returns 404.

## Limits

- The feed reads the `$ce-iiif` category stream, so KurrentDB must run its standard projections. `compose.yaml` turns them on. The projection follows writes with a short delay.
- URLs use the scheme and host of the request. Behind a reverse proxy, configure forwarded headers.
- `Discovery:PageSize` in `appsettings.json` defaults to 50. Changing it moves activities to other pages.

## Diagrams

```mermaid
sequenceDiagram
    participant H as Harvester
    participant E as IiifEndpoints
    participant S as Services.ChangeDiscoveryService
    participant L as Infrastructure.KurrentManifestActivityLog
    participant DB as KurrentDB $ce-iiif

    H->>E: GET /iiif/discovery/activity.json
    E->>S: GetCollectionAsync
    S->>L: CountAsync
    L->>DB: read last link
    E-->>H: OrderedCollection (last)
    H->>E: GET /iiif/discovery/pages/{last}
    E->>S: GetPageAsync
    S->>L: ReadAsync(start, pageSize + 1)
    L->>DB: read links, resolve events
    E-->>H: OrderedCollectionPage (prev)
```

## See also

- [Services](../Services/README.md#changediscoveryservice) — builds the documents.
- [Infrastructure](../Infrastructure/README.md#kurrentmanifestactivitylog) — reads the category stream.

[↑ Back to top](#contents)
