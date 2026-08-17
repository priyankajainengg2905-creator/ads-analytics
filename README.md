# Ads Analytics - Insights API

Code sample for the real-time retail media streaming platform design. This repository contains the
**Analytics service** from the HLD: the read side that marketers and retailer dashboards call to get
campaign engagement numbers.

The write path (Interaction service, Kafka / Event Hubs, Flink sessionization, lake + nightly
reconciliation) is part of the design document only. This service consumes what that pipeline
produces.

## What the service does

The pipeline maintains two things the read side depends on:

| Layer | Written by | Used for |
| --- | --- | --- |
| Live counters, keyed `live:{tenant:campaign}:click` | stream processor, 1-2s flush | "right now" numbers |
| Minute buckets per tenant / campaign / type / day | stream processor, closed windows | date range queries |

The Analytics service reads the live counters first, falls back to the aggregate store on a cache
miss and rewarms the cache, and serves range queries straight from the aggregate store.

In this repository both layers are in-memory implementations that keep the production shape:

* `InMemoryCacheClient` is a Redis-style key/value client (`GET`, `SET`, per-key TTL) and the keys
  use the Redis hash tag layout `live:{t1:cmp8812}:click`, so the tenant and campaign hash to one
  slot. Swapping in `StackExchange.Redis` means one new `ICacheClient` implementation.
* `InMemoryAggregateStore` is a document/NoSQL style store partitioned exactly like the Cassandra
  table in the design: partition key `(tenant, campaign, interaction_type, day)`, clustered by
  minute bucket. Swapping in Cassandra / Cosmos DB means one new `IAggregateStore` implementation.

## Endpoints

All routes require a tenant, taken from the `tenant_id` claim or the `X-Tenant-Id` header.

| Method | Route | Description |
| --- | --- | --- |
| GET | `/v1/ad/{campaign_id}/clicks` | customers who clicked the ad |
| GET | `/v1/ad/{campaign_id}/impressions` | customers who viewed the ad |
| GET | `/v1/ad/{campaign_id}/click_to_basket` | customers who added a product to the cart after the click |
| GET | `/v1/ad/{campaign_id}/interactions?type=` | generic counter, any interaction type over a date range |

The three named endpoints answer live by default and take an optional window:

* no parameters - live window, served from the cache
* `from` / `to` (ISO 8601) - historical window, served from the aggregate store

The generic endpoint always answers over a range. `type` is required, and when `from` / `to` are
omitted it falls back to the last `Insights:DefaultRangeHours` hours.

```
curl -H "X-Tenant-Id: t1" http://localhost:5080/v1/ad/cmp8812/clicks
curl -H "X-Tenant-Id: t1" http://localhost:5080/v1/ad/cmp8812/click_to_basket
curl -H "X-Tenant-Id: t1" "http://localhost:5080/v1/ad/cmp8812/interactions?type=click&from=2026-08-10T00:00:00Z&to=2026-08-17T00:00:00Z"
```

Response:

```json
{
  "campaignId": "cmp8812",
  "interactionType": "click",
  "count": 184,
  "uniqueCustomers": 121,
  "window": "live",
  "from": null,
  "to": null,
  "finalized": false,
  "source": "cache",
  "generatedAt": "2026-08-17T10:15:04.221Z"
}
```

`finalized` tells the caller whether the numbers can still move. Live answers and buckets that the
nightly reconciliation job has not rewritten yet come back as `false`; a fully reconciled historical
range comes back as `true`. `source` says whether the answer came from the cache or the store, which
is what the cache hit ratio dashboards are built on.

## Layout

```
src/Ads.Analytics.Api
  Controllers/      HTTP surface, no business logic
  Contracts/        request and response models
  Domain/           interaction types and their wire values
  Insights/         query orchestration: live vs range, cache rewarm
  Storage/          cache client, live counter store, aggregate store
  Tenancy/          tenant resolution middleware, per-tenant config
deploy/k8s          namespace, config, deployment, service, hpa, pdb, ingress
```

Controllers depend on `IInsightsService`, and the service depends on `ILiveCounterStore` and
`IAggregateStore`. Every storage choice sits behind one of those interfaces, so the backing
technology changes without touching the query logic or the controllers.

## Multi-tenancy

`TenantResolutionMiddleware` resolves the tenant before any handler runs, rejects unknown or
disabled tenants with 403, and puts the tenant into the request scope. Nothing below the middleware
accepts a tenant from the caller: every cache key and every storage partition key is built from the
resolved tenant, so one retailer cannot read another's campaign data. Per-tenant configuration
(retention window, enabled state) comes from `Tenancy:Tenants`, which in production is backed by the
tenant config store from the design instead of app settings.

## Running

```bash
dotnet run --project src/Ads.Analytics.Api
```

Swagger is on `/swagger` in Development. `Insights:SeedSampleData` fills the in-memory store with
four hours of sample traffic for the configured tenants so the endpoints return data on a fresh
start; it is off in the Kubernetes config.

## Container and Kubernetes

```bash
docker build -f src/Ads.Analytics.Api/Dockerfile -t analytics-api:0.1.0 .
kubectl apply -k deploy/k8s
```

The deployment runs three replicas as non-root with a read-only root filesystem, spreads pods across
zones, and keeps `/health/live` and `/health/ready` on separate probes. The HPA scales on CPU and
memory between 3 and 30 replicas and is allowed to double the pod count every 30 seconds to absorb
peak-event traffic, while scale down is deliberately slow.
